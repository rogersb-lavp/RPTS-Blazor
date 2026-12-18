using System.Text.RegularExpressions;

namespace RPTS.Web.Services;

/// <summary>Sorts "26-57" before "26-681" and "9" before "88".</summary>
public sealed partial class NaturalComparer : IComparer<string?>
{
    public static readonly NaturalComparer Instance = new();

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;
        var a = Parts().Split(x);
        var b = Parts().Split(y);
        for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            int c;
            if (long.TryParse(a[i], out var na) && long.TryParse(b[i], out var nb)) c = na.CompareTo(nb);
            else c = string.Compare(a[i], b[i], StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
        }
        return a.Length.CompareTo(b.Length);
    }

    [GeneratedRegex(@"(\d+)")]
    private static partial Regex Parts();
}
