using System.Text.Json;
using Designs.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Designs.Infrastructure;

/// <summary>
/// The Design Tracker database. Each design's lists (notes, requirements, BOM, conversations, tasks, builds, changes)
/// are stored as JSON in its own row, because a design is always loaded and saved whole. Parts, suppliers, files and
/// releases have their own tables so they can be shared and queried.
/// </summary>
public sealed class DesignsDbContext(DbContextOptions<DesignsDbContext> options) : DbContext(options)
{
    public DbSet<Design> Designs => Set<Design>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<DesignFile> Files => Set<DesignFile>();
    public DbSet<Release> Releases => Set<Release>();
    public DbSet<ReviewComment> Comments => Set<ReviewComment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Design>(e =>
        {
            e.ToTable("Designs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Number).HasMaxLength(40);
            e.HasIndex(x => x.Number);
            e.Property(x => x.Name).HasMaxLength(300);
            e.Property(x => x.Revision).HasMaxLength(20);
            e.Property(x => x.Owner).HasMaxLength(200);
            e.Property(x => x.Stage).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Budget).HasPrecision(18, 2);
            e.Property(x => x.Spent).HasPrecision(18, 2);
            Json(e.Property(x => x.Notes));
            Json(e.Property(x => x.Requirements));
            Json(e.Property(x => x.Bom));
            Json(e.Property(x => x.Conversations));
            Json(e.Property(x => x.Tasks));
            Json(e.Property(x => x.Builds));
            Json(e.Property(x => x.Changes));
            Json(e.Property(x => x.ReqNodes));
            Json(e.Property(x => x.VvMethods));
            Json(e.Property(x => x.VvActivities));
            Json(e.Property(x => x.Scraps));
            Json(e.Property(x => x.Interviews));
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20);
            Json(e.Property(x => x.Software));
            Json(e.Property(x => x.Parameters));
            Json(e.Property(x => x.Print));
            Json(e.Property(x => x.Kicad));
            Json(e.Property(x => x.TestRuns));
            Json(e.Property(x => x.TestLinks));
        });

        b.Entity<Part>(e =>
        {
            e.ToTable("Parts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Number).HasMaxLength(40);
            e.HasIndex(x => x.Number).IsUnique();
            e.Property(x => x.Description).HasMaxLength(400);
            e.Property(x => x.Category).HasMaxLength(100);
            e.Property(x => x.Lifecycle).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.UnitCost).HasPrecision(18, 4);
            e.Ignore(x => x.Preferred);
            Json(e.Property(x => x.Sources));
            Json(e.Property(x => x.Kicad));
        });

        b.Entity<Supplier>(e =>
        {
            e.ToTable("Suppliers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Company).HasMaxLength(200);
            Json(e.Property(x => x.Contacts));
        });

        b.Entity<DesignFile>(e =>
        {
            e.ToTable("Files");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.DesignId);
            e.Property(x => x.Name).HasMaxLength(300);
            e.Property(x => x.Revision).HasMaxLength(20);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
            e.Ignore(x => x.Latest);
            Json(e.Property(x => x.Versions));
        });

        b.Entity<Release>(e =>
        {
            e.ToTable("Releases");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.DesignId, x.Revision }).IsUnique();
            e.Property(x => x.Revision).HasMaxLength(20);
            Json(e.Property(x => x.Snapshot));
        });

        // An older database gets this table from DesignsStorage.AddCommentsTableAsync: keep the two the same.
        b.Entity<ReviewComment>(e =>
        {
            e.ToTable("Comments");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.DesignId);
            e.Property(x => x.FileName).HasMaxLength(320);
            e.Property(x => x.Author).HasMaxLength(200);
            e.Property(x => x.Text).HasMaxLength(ReviewComment.MaxLength);
        });
    }

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = false };

    /// <summary>Stores a list or object as a JSON text column, compared by content so edits are noticed.</summary>
    private static void Json<T>(PropertyBuilder<T> p) where T : class
    {
        p.HasConversion(
            v => JsonSerializer.Serialize(v, JsonOpts),
            s => JsonSerializer.Deserialize<T>(s, JsonOpts)!,
            new ValueComparer<T>(
                (a, c) => JsonSerializer.Serialize(a, JsonOpts) == JsonSerializer.Serialize(c, JsonOpts),
                v => JsonSerializer.Serialize(v, JsonOpts).GetHashCode(),
                v => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(v, JsonOpts), JsonOpts)!));
        p.IsRequired();
    }
}
