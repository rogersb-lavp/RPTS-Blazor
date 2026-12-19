namespace Designs.Web.Services;

public static class Csv
{
    /// <summary>One CSV cell, quoted when it holds a comma, quote or line break.</summary>
    public static string Cell(string? v)
    {
        v ??= "";
        return v.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }
}
