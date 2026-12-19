namespace Tracker.Kit;

/// <summary>One line in the Ctrl+K search box.</summary>
/// <param name="Code">Short id shown first, e.g. "SPR 27-715".</param>
/// <param name="Name">The item's name.</param>
/// <param name="Href">Where Enter or a click goes.</param>
/// <param name="StatusCss">Optional status style (ok, watch, risk, late, done, idle).</param>
/// <param name="StatusLabel">Optional status words shown with the style.</param>
public sealed record SearchHit(string Code, string Name, string Href, string? StatusCss = null, string? StatusLabel = null);

/// <summary>Each app tells the shared search box how to find its things.</summary>
public interface ISearchProvider
{
    /// <summary>Best matches for <paramref name="query"/>; an empty query returns a useful default list.</summary>
    Task<IReadOnlyList<SearchHit>> SearchAsync(string query, int max);
}

/// <summary>Used when an app registers no search: the box simply finds nothing.</summary>
internal sealed class NoSearch : ISearchProvider
{
    public Task<IReadOnlyList<SearchHit>> SearchAsync(string query, int max) => Task.FromResult<IReadOnlyList<SearchHit>>([]);
}
