namespace Designs.Core;

/// <summary>Where designs are kept. The demo store keeps them in memory; a database store can replace it later.</summary>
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
        Fill(d.Files, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Tasks, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Builds, x => x.Id, (x, v) => x.Id = v);
        Fill(d.Changes, x => x.Id, (x, v) => x.Id = v);
    }
}
