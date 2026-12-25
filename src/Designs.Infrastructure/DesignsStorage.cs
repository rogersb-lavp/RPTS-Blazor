using System.Text;
using Designs.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Designs.Infrastructure;

/// <summary>Settings under "Designs" in appsettings.json.</summary>
public sealed class DesignsStorageOptions
{
    /// <summary>"Sqlite" (a single file, the default) or "SqlServer".</summary>
    public string Database { get; set; } = "Sqlite";
    /// <summary>For SqlServer: the connection string. For Sqlite: optional; defaults to designs.db in <see cref="DataFolder"/>.</summary>
    public string? ConnectionString { get; set; }
    /// <summary>Folder for the SQLite file and the file-vault bytes. On Azure App Service use /home/data (it survives restarts).</summary>
    public string DataFolder { get; set; } = "App_Data";
    /// <summary>Fill an empty database with the demo designs, parts and suppliers.</summary>
    public bool SeedDemo { get; set; } = true;
    /// <summary>The public sample site: nothing may be added to the file vault once the samples are in.</summary>
    public bool LockFiles { get; set; }
}

public static class DesignsStorage
{
    public static IServiceCollection AddDesignsStorage(this IServiceCollection services, DesignsStorageOptions o, string contentRoot)
    {
        var folder = Path.IsPathRooted(o.DataFolder) ? o.DataFolder : Path.Combine(contentRoot, o.DataFolder);
        Directory.CreateDirectory(folder);
        services.AddSingleton(o);

        if (o.Database.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            var cs = o.ConnectionString ?? throw new InvalidOperationException("Designs:ConnectionString is required when Designs:Database is SqlServer.");
            services.AddDbContextFactory<DesignsDbContext>(b => b.UseSqlServer(cs));
        }
        else
        {
            var cs = o.ConnectionString ?? $"Data Source={Path.Combine(folder, "designs.db")}";
            services.AddDbContextFactory<DesignsDbContext>(b => b.UseSqlite(cs));
        }

        services.AddSingleton<IDesignStore, EfDesignStore>();
        services.AddSingleton<IPartStore, EfPartStore>();
        services.AddSingleton<ISupplierStore, EfSupplierStore>();
        services.AddSingleton<IFileStore, EfFileStore>();
        services.AddSingleton<IReleaseStore, EfReleaseStore>();
        services.AddSingleton<ICommentStore, EfCommentStore>();
        var vault = new FolderBlobStore(folder);
        services.AddSingleton<IBlobStore>(vault);
        return services;
    }

    /// <summary>
    /// Creates the tables if the database is new, and seeds the demo when it is empty and SeedDemo is on.
    /// (Uses EnsureCreated: fine for a new app; switch to EF migrations before changing the schema on a live database.)
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider sp, CancellationToken ct = default)
    {
        await PrepareAsync(sp, ct);
        if (sp.GetRequiredService<DesignsStorageOptions>().LockFiles && sp.GetRequiredService<IBlobStore>() is FolderBlobStore vault) vault.Locked = true;
    }

    private static async Task PrepareAsync(IServiceProvider sp, CancellationToken ct)
    {
        var f = sp.GetRequiredService<IDbContextFactory<DesignsDbContext>>();
        var o = sp.GetRequiredService<DesignsStorageOptions>();
        await using (var db = await f.CreateDbContextAsync(ct))
        {
            await db.Database.EnsureCreatedAsync(ct);
            // SQLite's write-ahead log needs shared memory, which a network folder like Azure's /home doesn't give reliably.
            if (db.Database.IsSqlite() && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME")))
                await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=DELETE;", ct);
            await AddMissingColumnsAsync(db, ct);
            await AddCommentsTableAsync(db, ct);
            await FileUnderDigiKeyAsync(db, ct);
            if (!o.SeedDemo || await db.Designs.AnyAsync(ct) || await db.Parts.AnyAsync(ct)) return;
        }
        await SeedAsync(sp, ct);
    }

    /// <summary>
    /// Moves parts typed with an older, free-form category onto DigiKey's category names, where the old
    /// category or the description makes the match clear. Anything unclear is left exactly as it was.
    /// </summary>
    private static async Task FileUnderDigiKeyAsync(DesignsDbContext db, CancellationToken ct)
    {
        var changed = 0;
        foreach (var p in await db.Parts.ToListAsync(ct))
        {
            if (p.Category.Length == 0 || PartCategories.IsKnown(p.Category)) continue;
            if (PartCategories.Suggest(p.Category, p.Description) is not { } dk) continue;
            p.Category = PartCategories.Name(dk);
            changed++;
        }
        if (changed > 0) await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Adds JSON columns that newer versions of the app expect to an older database, filled with an empty list,
    /// so a database made before the requirements area keeps working.
    /// </summary>
    private static async Task AddMissingColumnsAsync(DesignsDbContext db, CancellationToken ct)
    {
        (string Col, string Default)[] designColumns =
        [
            ("ReqNodes", "[]"), ("VvMethods", "[]"), ("VvActivities", "[]"), ("Scraps", "[]"), ("Interviews", "[]"),
            ("Kind", "Hardware"), ("Software", "{}"), ("Parameters", "[]"), ("Print", "{}"), ("TestRuns", "[]"), ("TestLinks", "[]"), ("Kicad", "{}"),
        ];
        var sqlServer = db.Database.ProviderName?.Contains("SqlServer") == true;
        var conn = db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            var have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sqlServer
                    ? "SELECT name FROM sys.columns WHERE object_id = OBJECT_ID('Designs')"
                    : "SELECT name FROM pragma_table_info('Designs')";
                await using var rd = await cmd.ExecuteReaderAsync(ct);
                while (await rd.ReadAsync(ct)) have.Add(rd.GetString(0));
            }
            foreach (var (col, def) in designColumns.Where(c => !have.Contains(c.Col)))
            {
                var type = col == "Kind" ? "nvarchar(20)" : "nvarchar(max)";
                var lit = def.Replace("{", "{{").Replace("}", "}}");   // raw SQL treats braces as placeholders
                var sql = sqlServer
                    ? $"ALTER TABLE [Designs] ADD [{col}] {type} NOT NULL DEFAULT N'{lit}'"
                    : $"ALTER TABLE \"Designs\" ADD COLUMN \"{col}\" TEXT NOT NULL DEFAULT '{lit}'";
                await db.Database.ExecuteSqlRawAsync(sql, ct);
            }
        }
        finally { await db.Database.CloseConnectionAsync(); }
        await AddPartColumnsAsync(db, ct);
    }

    /// <summary>Adds the Comments table to a database made before reviewers could comment. Does nothing when it is there.</summary>
    private static async Task AddCommentsTableAsync(DesignsDbContext db, CancellationToken ct)
    {
        string[] sql = db.Database.ProviderName?.Contains("SqlServer") == true
            ?
            [
                """
                IF OBJECT_ID('Comments') IS NULL
                BEGIN
                    CREATE TABLE [Comments] ([Id] int IDENTITY NOT NULL CONSTRAINT [PK_Comments] PRIMARY KEY, [DesignId] int NOT NULL, [FileId] int NULL,
                        [FileName] nvarchar(320) NOT NULL, [Author] nvarchar(200) NOT NULL, [Text] nvarchar(4000) NOT NULL, [WhenUtc] datetime2 NOT NULL, [Done] bit NOT NULL);
                    CREATE INDEX [IX_Comments_DesignId] ON [Comments] ([DesignId]);
                END
                """,
            ]
            :
            [
                """
                CREATE TABLE IF NOT EXISTS "Comments" ("Id" INTEGER NOT NULL CONSTRAINT "PK_Comments" PRIMARY KEY AUTOINCREMENT, "DesignId" INTEGER NOT NULL, "FileId" INTEGER NULL,
                    "FileName" TEXT NOT NULL, "Author" TEXT NOT NULL, "Text" TEXT NOT NULL, "WhenUtc" TEXT NOT NULL, "Done" INTEGER NOT NULL)
                """,
                "CREATE INDEX IF NOT EXISTS \"IX_Comments_DesignId\" ON \"Comments\" (\"DesignId\")",
            ];
        foreach (var s in sql) await db.Database.ExecuteSqlRawAsync(s, ct);
    }

    /// <summary>The same for the Parts table.</summary>
    private static async Task AddPartColumnsAsync(DesignsDbContext db, CancellationToken ct)
    {
        (string Col, string Default)[] partColumns = [("Kicad", "{}")];
        var sqlServer = db.Database.ProviderName?.Contains("SqlServer") == true;
        var conn = db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            var have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sqlServer ? "SELECT name FROM sys.columns WHERE object_id = OBJECT_ID('Parts')" : "SELECT name FROM pragma_table_info('Parts')";
                await using var rd = await cmd.ExecuteReaderAsync(ct);
                while (await rd.ReadAsync(ct)) have.Add(rd.GetString(0));
            }
            foreach (var (col, def) in partColumns.Where(c => !have.Contains(c.Col)))
            {
                var lit = def.Replace("{", "{{").Replace("}", "}}");
                await db.Database.ExecuteSqlRawAsync(sqlServer
                    ? $"ALTER TABLE [Parts] ADD [{col}] nvarchar(max) NOT NULL DEFAULT N'{lit}'"
                    : $"ALTER TABLE \"Parts\" ADD COLUMN \"{col}\" TEXT NOT NULL DEFAULT '{lit}'", ct);
            }
        }
        finally { await db.Database.CloseConnectionAsync(); }
    }

    private static async Task SeedAsync(IServiceProvider sp, CancellationToken ct)
    {
        var f = sp.GetRequiredService<IDbContextFactory<DesignsDbContext>>();
        var blobs = sp.GetRequiredService<IBlobStore>();
        var files = sp.GetRequiredService<IFileStore>();
        var releases = sp.GetRequiredService<IReleaseStore>();
        var demo = DemoData.Build();

        // Keep the demo's own ids so BOM lines, conversations and releases point at the right rows.
        await using (var db = await f.CreateDbContextAsync(ct))
        {
            var sqlServer = db.Database.ProviderName?.Contains("SqlServer") == true;
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            async Task WithIds(string table, Func<Task> add)
            {
                if (sqlServer) await db.Database.ExecuteSqlRawAsync($"SET IDENTITY_INSERT [{table}] ON", ct);
                await add();
                await db.SaveChangesAsync(ct);
                if (sqlServer) await db.Database.ExecuteSqlRawAsync($"SET IDENTITY_INSERT [{table}] OFF", ct);
            }
            await WithIds("Suppliers", () => { db.Suppliers.AddRange(demo.Suppliers); return Task.CompletedTask; });
            await WithIds("Parts", () => { db.Parts.AddRange(demo.Parts); return Task.CompletedTask; });
            await WithIds("Designs", () => { db.Designs.AddRange(demo.Designs); return Task.CompletedTask; });
            await tx.CommitAsync(ct);
        }

        foreach (var df in demo.Files)
        {
            var (key, size) = await blobs.SaveAsync(new MemoryStream(Encoding.UTF8.GetBytes(df.Content)), ct);
            await files.AddAsync(new DesignFile
            {
                DesignId = df.DesignId, Revision = df.Revision, Kind = df.Kind, Name = df.Name, Note = df.Note, Added = df.Added,
                Versions = [new FileVersion { Number = 1, BlobKey = key, FileName = df.Name, ContentType = ContentTypes.For(df.Name), Size = size, Uploaded = df.Added, UploadedBy = "Brad Rogers", Comment = "Demo file" }],
            }, ct);
        }

        var parts = demo.Parts.ToDictionary(p => p.Id);
        var suppliers = demo.Suppliers.ToDictionary(s => s.Id);
        foreach (var r in demo.Releases)
        {
            var designFiles = await files.ListAsync(r.StateAtRelease.Id, ct);
            var change = r.StateAtRelease.Changes.FirstOrDefault(c => c.Number == r.ChangeNumber);
            var rel = Releasing.Make(r.StateAtRelease, parts, suppliers, designFiles, r.By, change, r.Note, r.When);
            // The demo's older parts were current when these revisions were released; record them as they were then.
            rel.Snapshot.Bom = rel.Snapshot.Bom.Select(l => l.Lifecycle == Lifecycle.Obsolete ? l with { Lifecycle = Lifecycle.Active } : l).ToList();
            await releases.AddAsync(rel, ct);
        }
    }
}

public static class ContentTypes
{
    public static string For(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".zip" => "application/zip",
        ".csv" => "text/csv",
        ".txt" or ".drl" or ".gbr" or ".nc" => "text/plain",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".step" or ".stp" => "model/step",
        ".stl" => "model/stl",
        ".3mf" => "model/3mf",
        ".obj" => "model/obj",
        ".gcode" or ".gco" => "text/x-gcode",
        _ => "application/octet-stream",
    };
}
