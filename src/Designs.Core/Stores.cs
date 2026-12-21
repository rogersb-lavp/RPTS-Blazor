namespace Designs.Core;

/// <summary>Designs, each saved and loaded whole (notes, requirements, BOM, conversations, tasks, builds, changes).</summary>
public interface IDesignStore
{
    Task<List<Design>> ListAsync(CancellationToken ct = default);
    Task<Design?> GetAsync(int id, CancellationToken ct = default);
    Task<int> AddAsync(Design design, CancellationToken ct = default);
    Task UpdateAsync(Design design, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface ISupplierStore
{
    Task<List<Supplier>> ListAsync(CancellationToken ct = default);
    Task<Supplier?> GetAsync(int id, CancellationToken ct = default);
    Task<int> AddAsync(Supplier supplier, CancellationToken ct = default);
    Task UpdateAsync(Supplier supplier, CancellationToken ct = default);
}

/// <summary>The shared parts library.</summary>
public interface IPartStore
{
    Task<List<Part>> ListAsync(CancellationToken ct = default);
    Task<Part?> GetAsync(int id, CancellationToken ct = default);
    /// <summary>Adds a part; gives it the next "P-0000" number when it has none.</summary>
    Task<int> AddAsync(Part part, CancellationToken ct = default);
    Task UpdateAsync(Part part, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>Released revisions. Releases are added, never changed.</summary>
public interface IReleaseStore
{
    Task<List<Release>> ListAsync(int designId, CancellationToken ct = default);
    Task<int> AddAsync(Release release, CancellationToken ct = default);
}

/// <summary>The file vault's records; the bytes live in <see cref="IBlobStore"/>.</summary>
public interface IFileStore
{
    Task<List<DesignFile>> ListAsync(int designId, CancellationToken ct = default);
    Task<DesignFile?> GetAsync(int id, CancellationToken ct = default);
    Task<int> AddAsync(DesignFile file, CancellationToken ct = default);
    Task UpdateAsync(DesignFile file, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>Where file bytes are kept (a folder on disk today; cloud storage later).</summary>
public interface IBlobStore
{
    /// <summary>Saves the stream and returns its key and size.</summary>
    Task<(string Key, long Size)> SaveAsync(Stream content, CancellationToken ct = default);
    /// <summary>Opens a saved blob for reading; null when it is missing.</summary>
    Stream? OpenRead(string key);
}

public static class Ids
{
    /// <summary>Gives every item in a list without an id the next free number.</summary>
    public static void Fill<T>(List<T> items, Func<T, int> get, Action<T, int> set)
    {
        var next = items.Count == 0 ? 1 : items.Max(get) + 1;
        foreach (var i in items.Where(i => get(i) == 0)) set(i, next++);
    }

    public static void FillAll(Design d)
    {
        Fill(d.Notes, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Requirements, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Bom, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Conversations, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Tasks, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Builds, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Changes, x => x.Id, (x, v) => x.Id = v);
        Fill(d.ReqNodes, x => x.Id, (x, v) => x.Id = v);
        Fill(d.VvMethods, x => x.Id, (x, v) => x.Id = v);
        Fill(d.VvActivities, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Scraps, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Interviews, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Parameters, x => x.Id, (x, v) => x.Id = v);
        Fill(d.TestRuns, x => x.Id, (x, v) => x.Id = v);
        Fill(d.TestLinks, x => x.Id, (x, v) => x.Id = v);
    }
}
