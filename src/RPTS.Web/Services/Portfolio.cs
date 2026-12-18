using RPTS.Core.Domain;
using RPTS.Core.Entities;
using RPTS.Core.Services;

namespace RPTS.Web.Services;

public sealed record ProjectItem(ProjReport Project, ProjectMetrics Metrics)
{
    public int Id => Project.ID;
    public string Number => Project.ProjNumber ?? "";
    public string Type => Project.ProjType ?? "";
    public string Code => string.IsNullOrWhiteSpace(Type) ? Number : $"{Type} {Number}";
    public string Name => Project.ProjName ?? "(untitled project)";
    public string PI => Project.NamePI ?? "";
    public string Sac => Project.NameSACchair ?? "";
    public string Status => Project.CurrentStatus ?? "";
    public bool IsTest =>
        Number.Contains("TEST", StringComparison.OrdinalIgnoreCase) ||
        Name.Contains("test project", StringComparison.OrdinalIgnoreCase) ||
        Name.Contains("ok to delete", StringComparison.OrdinalIgnoreCase) ||
        Name.StartsWith("test ", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Per-circuit cache of all projects with their computed metrics.</summary>
public sealed class Portfolio(IProjectStore store)
{
    private List<ProjectItem>? _items;
    private DateTime _loaded;

    public async Task<IReadOnlyList<ProjectItem>> AllAsync(bool refresh = false)
    {
        if (refresh || _items is null || DateTime.UtcNow - _loaded > TimeSpan.FromMinutes(2))
        {
            var today = DateTime.Today;
            _items = (await store.ListAsync()).Select(p => new ProjectItem(p, ProjectMetrics.For(p, today))).ToList();
            _loaded = DateTime.UtcNow;
        }
        return _items;
    }

    public void Invalidate() => _items = null;

    public async Task<ProjectItem?> GetAsync(int id)
    {
        var p = await store.GetAsync(id);
        return p is null ? null : new ProjectItem(p, ProjectMetrics.For(p));
    }
}

/// <summary>Short-lived messages shown at the bottom of the screen.</summary>
public sealed class Toasts
{
    public event Action? Changed;
    public List<(Guid Id, string Text, bool Error)> Items { get; } = [];

    public void Show(string text, bool error = false)
    {
        var id = Guid.NewGuid();
        Items.Add((id, text, error));
        Changed?.Invoke();
        _ = Task.Delay(error ? 8000 : 4500).ContinueWith(_ =>
        {
            Items.RemoveAll(i => i.Id == id);
            Changed?.Invoke();
        });
    }
}
