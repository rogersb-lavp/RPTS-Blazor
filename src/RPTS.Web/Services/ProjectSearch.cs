using RPTS.Core.Domain;
using Tracker.Kit;

namespace RPTS.Web.Services;

/// <summary>Tells the kit's Ctrl+K box how to find RPTS projects: by number, name, PI or SAC chair.</summary>
public sealed class ProjectSearch(Portfolio portfolio) : ISearchProvider
{
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, int max)
    {
        var all = await portfolio.AllAsync();
        IEnumerable<ProjectItem> r = query.Length > 0
            ? all.Select(p => (p, s: Score(p, query))).Where(x => x.s > 0).OrderByDescending(x => x.s).Select(x => x.p)
            : all.Where(p => p.Metrics.IsActive).OrderBy(p => p.Code);
        return r.Take(max)
            .Select(p => new SearchHit(p.Code, p.Name, $"/projects/{p.Id}", p.Metrics.Health.Css(), p.Metrics.Health.Label()))
            .ToList();
    }

    private static int Score(ProjectItem p, string q)
    {
        var s = 0;
        if (p.Number.StartsWith(q, StringComparison.OrdinalIgnoreCase) || p.Code.StartsWith(q, StringComparison.OrdinalIgnoreCase)) s += 100;
        else if (p.Code.Contains(q, StringComparison.OrdinalIgnoreCase)) s += 60;
        if (p.Name.Contains(q, StringComparison.OrdinalIgnoreCase)) s += 40;
        if (p.PI.Contains(q, StringComparison.OrdinalIgnoreCase)) s += 30;
        if (p.Sac.Contains(q, StringComparison.OrdinalIgnoreCase)) s += 20;
        if (s > 0 && p.Metrics.IsActive) s += 5;
        return s;
    }
}
