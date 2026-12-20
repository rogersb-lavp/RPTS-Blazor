using System.Text.RegularExpressions;

namespace Designs.Core;

/// <summary>
/// Change request numbers are one series across the whole tracker, so each one is unique whatever design it
/// belongs to: CR-0001, CR-0002 and so on. Older numbers such as "CR-1" stay as they are and count toward the series.
/// </summary>
public static partial class ChangeNumbers
{
    [GeneratedRegex(@"^\s*CR-(\d+)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Pattern();

    public static int? Parse(string number) =>
        Pattern().Match(number) is { Success: true } m && int.TryParse(m.Groups[1].Value, out var n) ? n : null;

    /// <summary>The next free number, looking at every design (use the open copy of <paramref name="current"/>,
    /// which may hold changes not saved yet, in place of its saved copy).</summary>
    public static string Next(IEnumerable<Design> all, Design current)
    {
        var max = all.Where(d => d.Id != current.Id).Append(current)
            .SelectMany(d => d.Changes)
            .Select(c => Parse(c.Number) ?? 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"CR-{max + 1:0000}";
    }
}
