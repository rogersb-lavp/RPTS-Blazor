using Designs.Core;
using Tracker.Kit;

namespace Designs.Web.Services;

/// <summary>Ctrl+K: designs by number or name, and parts by MPN or description.</summary>
public sealed class DesignSearch(IDesignStore store) : ISearchProvider
{
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string q, int max)
    {
        var all = await store.ListAsync();
        if (q.Length == 0)
        {
            return all.Where(d => d.Stage != Stage.OnHold).OrderBy(d => d.Number)
                .Select(Hit).Take(max).ToList();
        }
        var designs = all
            .Where(d => d.Number.Contains(q, StringComparison.OrdinalIgnoreCase) || d.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
            .Select(Hit);
        var parts = all.SelectMany(d => d.Bom.Select(b => (d, b)))
            .Where(x => x.b.Mpn.Contains(q, StringComparison.OrdinalIgnoreCase) || x.b.Description.Contains(q, StringComparison.OrdinalIgnoreCase))
            .Select(x => new SearchHit(x.b.Mpn, $"{x.b.Description} · in {x.d.Number}", $"/designs/{x.d.Id}?tab=bom"));
        return designs.Concat(parts).Take(max).ToList();
    }

    private static SearchHit Hit(Design d)
    {
        var m = DesignMetrics.For(d);
        return new SearchHit(d.Number, d.Name, $"/designs/{d.Id}", m.Health.Css(), m.Health.Label());
    }
}
