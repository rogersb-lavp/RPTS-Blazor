using System.Globalization;

namespace RPTS.Core.Domain;

/// <summary>Lenient parsing for the text-typed columns of the RPTS table.</summary>
public static class Parse
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    private static readonly string[] DateFormats =
    [
        "M/d/yyyy", "MM/dd/yyyy", "M/d/yy", "MM/dd/yy", "yyyy-MM-dd", "M/d/yyyy h:mm:ss tt", "MM/dd/yyyy HH:mm:ss",
        "MMMM d, yyyy", "MMM d, yyyy", "d MMM yyyy", "M-d-yyyy",
    ];

    public static DateTime? Date(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var t = text.Trim();
        if (DateTime.TryParseExact(t, DateFormats, Us, DateTimeStyles.AllowWhiteSpaces, out var d)) return d.Date;
        if (DateTime.TryParse(t, Us, DateTimeStyles.AllowWhiteSpaces, out d)) return d.Date;
        return null;
    }

    /// <summary>Formats a date the way the MVC app stored it (MM/dd/yyyy).</summary>
    public static string? DateText(DateTime? d) => d?.ToString("MM/dd/yyyy", Us);

    public static decimal Money(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0m;
        var t = text.Replace("$", "").Replace(",", "").Trim();
        return decimal.TryParse(t, NumberStyles.Number, Us, out var v) ? v : 0m;
    }

    public static decimal? MoneyOrNull(string? text) => string.IsNullOrWhiteSpace(text) ? null : Money(text);

    public static double Number(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        var t = text.Replace("%", "").Replace(",", "").Trim();
        return double.TryParse(t, NumberStyles.Float, Us, out var v) ? v : 0;
    }

    public static bool IsYes(string? text) => text is not null && text.Trim().StartsWith("Y", StringComparison.OrdinalIgnoreCase);

    public static string Currency(decimal v) => v.ToString("C0", Us);
    public static string CurrencyShort(decimal v) => Math.Abs(v) switch
    {
        >= 1_000_000m => (v / 1_000_000m).ToString("$0.0#", Us) + "M",
        >= 10_000m => (v / 1_000m).ToString("$0", Us) + "K",
        _ => v.ToString("C0", Us),
    };

    /// <summary>Quarter-end date on or before <paramref name="d"/> (Mar 31, Jun 30, Sep 30, Dec 31).</summary>
    public static DateTime QuarterEndOnOrBefore(DateTime d)
    {
        var q = new DateTime(d.Year, ((d.Month - 1) / 3) * 3 + 1, 1).AddDays(-1);
        var thisQuarterEnd = new DateTime(d.Year, ((d.Month - 1) / 3 + 1) * 3, 1).AddMonths(1).AddDays(-1);
        return d.Date == thisQuarterEnd ? thisQuarterEnd : q;
    }

    /// <summary>The most recent quarter that has ended (what the MVC Reports page offered).</summary>
    public static DateTime LastCompletedQuarterEnd(DateTime today) => QuarterEndOnOrBefore(today);

    public static DateTime NextQuarterEnd(DateTime today)
    {
        var start = new DateTime(today.Year, ((today.Month - 1) / 3) * 3 + 1, 1);
        return start.AddMonths(3).AddDays(-1);
    }
}
