using Designs.Core;
using Microsoft.EntityFrameworkCore;

namespace Designs.Infrastructure;

// Each call opens its own short-lived DbContext (the Blazor Server pattern), so screens open at once never share one.

public sealed class EfDesignStore(IDbContextFactory<DesignsDbContext> f) : IDesignStore
{
    public async Task<List<Design>> ListAsync(CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Designs.AsNoTracking().OrderBy(d => d.Number).ToListAsync(ct);
    }

    public async Task<Design?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Designs.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public async Task<int> AddAsync(Design design, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        design.Id = 0;
        Ids.FillAll(design);
        design.LastChanged = DateTime.Now;
        db.Designs.Add(design);
        await db.SaveChangesAsync(ct);
        if (string.IsNullOrWhiteSpace(design.Number))
        {
            design.Number = $"{design.Kind switch { ProjectKind.Software => "S", ProjectKind.Part3D => "M", _ => "D" }}-{design.Id:000}";
            await db.SaveChangesAsync(ct);
        }
        return design.Id;
    }

    public async Task UpdateAsync(Design design, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        var row = await db.Designs.FirstOrDefaultAsync(d => d.Id == design.Id, ct) ?? throw new InvalidOperationException($"Design {design.Id} no longer exists.");
        Ids.FillAll(design);
        design.LastChanged = DateTime.Now;
        db.Entry(row).CurrentValues.SetValues(design);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await db.Designs.Where(d => d.Id == id).ExecuteDeleteAsync(ct);
        await db.Files.Where(x => x.DesignId == id).ExecuteDeleteAsync(ct);
        await db.Releases.Where(x => x.DesignId == id).ExecuteDeleteAsync(ct);
        await db.Comments.Where(x => x.DesignId == id).ExecuteDeleteAsync(ct);
    }
}

public sealed class EfPartStore(IDbContextFactory<DesignsDbContext> f) : IPartStore
{
    public async Task<List<Part>> ListAsync(CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Parts.AsNoTracking().OrderBy(p => p.Number).ToListAsync(ct);
    }

    public async Task<Part?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Parts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<int> AddAsync(Part part, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        part.Id = 0;
        part.Updated = DateTime.Now;
        if (string.IsNullOrWhiteSpace(part.Number))
        {
            var numbers = await db.Parts.Select(p => p.Number).ToListAsync(ct);
            var max = numbers.Select(n => n.StartsWith("P-") && int.TryParse(n[2..], out var v) ? v : 0).DefaultIfEmpty(0).Max();
            part.Number = $"P-{max + 1:0000}";
        }
        db.Parts.Add(part);
        await db.SaveChangesAsync(ct);
        return part.Id;
    }

    public async Task UpdateAsync(Part part, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        var row = await db.Parts.FirstOrDefaultAsync(p => p.Id == part.Id, ct) ?? throw new InvalidOperationException($"Part {part.Id} no longer exists.");
        part.Updated = DateTime.Now;
        db.Entry(row).CurrentValues.SetValues(part);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await db.Parts.Where(p => p.Id == id).ExecuteDeleteAsync(ct);
    }
}

public sealed class EfSupplierStore(IDbContextFactory<DesignsDbContext> f) : ISupplierStore
{
    public async Task<List<Supplier>> ListAsync(CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Suppliers.AsNoTracking().OrderBy(s => s.Company).ToListAsync(ct);
    }

    public async Task<Supplier?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<int> AddAsync(Supplier supplier, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        supplier.Id = 0;
        FillContacts(supplier, await NextContactId(db, ct));
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(ct);
        return supplier.Id;
    }

    public async Task UpdateAsync(Supplier supplier, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        var row = await db.Suppliers.FirstOrDefaultAsync(s => s.Id == supplier.Id, ct) ?? throw new InvalidOperationException($"Supplier {supplier.Id} no longer exists.");
        FillContacts(supplier, await NextContactId(db, ct));
        db.Entry(row).CurrentValues.SetValues(supplier);
        await db.SaveChangesAsync(ct);
    }

    private static async Task<int> NextContactId(DesignsDbContext db, CancellationToken ct)
    {
        var all = await db.Suppliers.AsNoTracking().Select(s => s.Contacts).ToListAsync(ct);
        return all.SelectMany(c => c).Select(c => c.Id).DefaultIfEmpty(0).Max() + 1;
    }

    private static void FillContacts(Supplier s, int next)
    {
        next = Math.Max(next, s.Contacts.Select(c => c.Id).DefaultIfEmpty(0).Max() + 1);
        foreach (var c in s.Contacts.Where(c => c.Id == 0)) c.Id = next++;
    }
}

public sealed class EfFileStore(IDbContextFactory<DesignsDbContext> f) : IFileStore
{
    public async Task<List<DesignFile>> ListAsync(int designId, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Files.AsNoTracking().Where(x => x.DesignId == designId).OrderBy(x => x.Kind).ThenBy(x => x.Name).ToListAsync(ct);
    }

    public async Task<DesignFile?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Files.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<int> AddAsync(DesignFile file, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        file.Id = 0;
        db.Files.Add(file);
        await db.SaveChangesAsync(ct);
        return file.Id;
    }

    public async Task UpdateAsync(DesignFile file, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        var row = await db.Files.FirstOrDefaultAsync(x => x.Id == file.Id, ct) ?? throw new InvalidOperationException($"File {file.Id} no longer exists.");
        db.Entry(row).CurrentValues.SetValues(file);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await db.Files.Where(x => x.Id == id).ExecuteDeleteAsync(ct);
    }
}

public sealed class EfReleaseStore(IDbContextFactory<DesignsDbContext> f) : IReleaseStore
{
    public async Task<List<Release>> ListAsync(int designId, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Releases.AsNoTracking().Where(r => r.DesignId == designId).OrderByDescending(r => r.Released).ToListAsync(ct);
    }

    public async Task<int> AddAsync(Release release, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        release.Id = 0;
        db.Releases.Add(release);
        await db.SaveChangesAsync(ct);
        return release.Id;
    }
}

public sealed class EfCommentStore(IDbContextFactory<DesignsDbContext> f) : ICommentStore
{
    public async Task<List<ReviewComment>> ListAsync(int designId, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Comments.AsNoTracking().Where(c => c.DesignId == designId).OrderBy(c => c.Id).ToListAsync(ct);
    }

    public async Task<int> AddAsync(ReviewComment comment, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        comment.Id = 0;
        comment.WhenUtc = DateTime.UtcNow;
        if (comment.Text.Length > ReviewComment.MaxLength) comment.Text = comment.Text[..ReviewComment.MaxLength];
        db.Comments.Add(comment);
        await db.SaveChangesAsync(ct);
        return comment.Id;
    }

    public async Task SetDoneAsync(int id, bool done, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await db.Comments.Where(c => c.Id == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Done, done), ct);
    }
}

/// <summary>Keeps file bytes in a folder, each under a random name; the database holds the real name and history.</summary>
/// <summary>Someone tried to add a file on the public sample site.</summary>
public sealed class FilesLockedException() : IOException("Adding files is turned off in this sample version.");

public sealed class FolderBlobStore(string root) : IBlobStore
{
    /// <summary>When on, files can be opened but not added.</summary>
    public bool Locked { get; set; }

    public async Task<(string Key, long Size)> SaveAsync(Stream content, CancellationToken ct = default)
    {
        if (Locked) throw new FilesLockedException();
        var key = $"{DateTime.UtcNow:yyyy/MM}/{Guid.NewGuid():N}";
        var path = PathFor(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var fs = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(fs, ct);
        return (key, fs.Length);
    }

    public Stream? OpenRead(string key)
    {
        var path = PathFor(key);
        return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true) : null;
    }

    private string PathFor(string key)
    {
        if (key.Contains("..") || Path.IsPathRooted(key)) throw new ArgumentException("Bad blob key.", nameof(key));
        return Path.Combine(root, "blobs", key.Replace('/', Path.DirectorySeparatorChar));
    }
}
