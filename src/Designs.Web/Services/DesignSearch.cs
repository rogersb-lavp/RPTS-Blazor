using Designs.Core;
using Tracker.Kit;

namespace Designs.Web.Services;

/// <summary>Ctrl+K: designs by number or name, and parts by MPN or description.</summary>
public sealed class DesignSearch(IDesignStore store, IPartStore partStore) : ISearchProvider
{
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string q, int max)
    {
        var all = await store.ListAsync();
        var lib = await partStore.ListAsync();
        var byId = lib.ToDictionary(p => p.Id);
        SearchHit Hit(Design d)
        {
            var m = DesignMetrics.For(d, byId);
            return new SearchHit(d.Number, d.Name, $"/designs/{d.Id}", m.Health.Css(), m.Health.Label());
        }
        if (q.Length == 0)
            return all.Where(d => d.Stage != Stage.OnHold).OrderBy(d => d.Number).Select(Hit).Take(max).ToList();

        var designs = all
            .Where(d => d.Number.Contains(q, StringComparison.OrdinalIgnoreCase) || d.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
            .Select(Hit);
        var parts = lib
            .Where(p => p.Number.Contains(q, StringComparison.OrdinalIgnoreCase) || p.Description.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || p.Sources.Any(s => s.Mpn.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .Select(p => new SearchHit(p.Number, $"{p.Description} ({p.Preferred?.Mpn})", $"/parts/{p.Id}",
                p.Lifecycle is Lifecycle.Obsolete or Lifecycle.NotForNewDesigns ? "late" : null,
                p.Lifecycle is Lifecycle.Obsolete or Lifecycle.NotForNewDesigns ? p.Lifecycle.Label() : null));
        return designs.Concat(parts).Take(max).ToList();
    }
}
