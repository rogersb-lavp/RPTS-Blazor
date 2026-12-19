namespace Designs.Core;

/// <summary>Keeps the demo designs in memory for as long as the site runs; a restart resets them.</summary>
public sealed class DemoDesignStore : IDesignStore
{
    private readonly List<Design> _items = DemoData.Designs();
    private readonly Lock _lock = new();

    public Task<List<Design>> ListAsync(CancellationToken ct = default)
    {
        lock (_lock) return Task.FromResult(_items.ToList());
    }

    public Task<Design?> GetAsync(int id, CancellationToken ct = default)
    {
        lock (_lock) return Task.FromResult(_items.FirstOrDefault(d => d.Id == id));
    }

    public Task<int> AddAsync(Design design, CancellationToken ct = default)
    {
        lock (_lock)
        {
            design.Id = _items.Count == 0 ? 1 : _items.Max(d => d.Id) + 1;
            if (string.IsNullOrWhiteSpace(design.Number)) design.Number = $"D-{design.Id:000}";
            Ids.FillAll(design);
            design.LastChanged = DateTime.Now;
            _items.Add(design);
            return Task.FromResult(design.Id);
        }
    }

    public Task UpdateAsync(Design design, CancellationToken ct = default)
    {
        lock (_lock)
        {
            Ids.FillAll(design);
            design.LastChanged = DateTime.Now;
            var i = _items.FindIndex(d => d.Id == design.Id);
            if (i >= 0) _items[i] = design;
        }
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id, CancellationToken ct = default)
    {
        lock (_lock) _items.RemoveAll(d => d.Id == id);
        return Task.CompletedTask;
    }
}

public sealed class DemoSupplierStore : ISupplierStore
{
    private readonly List<Supplier> _items = DemoData.Suppliers();
    private readonly Lock _lock = new();

    public Task<List<Supplier>> ListAsync(CancellationToken ct = default)
    {
        lock (_lock) return Task.FromResult(_items.OrderBy(s => s.Company).ToList());
    }

    public Task<Supplier?> GetAsync(int id, CancellationToken ct = default)
    {
        lock (_lock) return Task.FromResult(_items.FirstOrDefault(s => s.Id == id));
    }

    public Task<int> AddAsync(Supplier supplier, CancellationToken ct = default)
    {
        lock (_lock)
        {
            supplier.Id = _items.Count == 0 ? 1 : _items.Max(s => s.Id) + 1;
            FillContacts(supplier);
            _items.Add(supplier);
            return Task.FromResult(supplier.Id);
        }
    }

    public Task UpdateAsync(Supplier supplier, CancellationToken ct = default)
    {
        lock (_lock)
        {
            FillContacts(supplier);
            var i = _items.FindIndex(s => s.Id == supplier.Id);
            if (i >= 0) _items[i] = supplier;
        }
        return Task.CompletedTask;
    }

    private void FillContacts(Supplier s)
    {
        var next = _items.SelectMany(x => x.Contacts).Concat(s.Contacts).Select(c => c.Id).DefaultIfEmpty(0).Max() + 1;
        foreach (var c in s.Contacts.Where(c => c.Id == 0)) c.Id = next++;
    }
}
