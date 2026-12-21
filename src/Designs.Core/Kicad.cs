using System.Text.RegularExpressions;

namespace Designs.Core;

/// <summary>A hardware design's KiCad project, on the machine the tracker runs on.</summary>
public sealed class KicadLink
{
    /// <summary>The project folder or its .kicad_pro file.</summary>
    public string ProjectPath { get; set; } = "";
    public DateTime? LastSync { get; set; }
    public string LastSyncBy { get; set; } = "";
    /// <summary>What each sync makes: any of pdf, bom, gerbers, pos, step, project.</summary>
    public List<string> Outputs { get; set; } = ["pdf", "bom", "gerbers", "pos", "project"];
}

/// <summary>How a library part shows up in KiCad.</summary>
public sealed class KicadPartInfo
{
    /// <summary>Library:Symbol, e.g. "Device:R".</summary>
    public string Symbol { get; set; } = "";
    /// <summary>Library:Footprint, e.g. "Resistor_SMD:R_0603_1608Metric".</summary>
    public string Footprint { get; set; } = "";
    /// <summary>The Value field, e.g. "10k"; the description's value is used when empty.</summary>
    public string Value { get; set; } = "";
    public string Datasheet { get; set; } = "";
    public bool ExcludeFromBom { get; set; }
}

/// <summary>Guesses KiCad symbols and footprints for library parts, and lists what a KiCad HTTP library serves.</summary>
public static partial class KicadLib
{
    [GeneratedRegex(@"\b(0201|0402|0603|0805|1206|1210|2010|2512)\b")] private static partial Regex Size();
    [GeneratedRegex(@"(?<![\w.])(\d+(?:\.\d+)?\s?(?:[pnuµmkKMGR](?:Ω|ohms?|F|H)?|Ω|ohms?|F|H))(?![\w])", RegexOptions.IgnoreCase)] private static partial Regex ValueRx();

    private static readonly Dictionary<string, string> Metric = new()
    {
        ["0201"] = "0603Metric", ["0402"] = "1005Metric", ["0603"] = "1608Metric", ["0805"] = "2012Metric",
        ["1206"] = "3216Metric", ["1210"] = "3225Metric", ["2010"] = "5025Metric", ["2512"] = "6332Metric",
    };

    /// <summary>The symbol, footprint and value KiCad would use for this part: what's set on it, else a guess from its category and description.</summary>
    public static KicadPartInfo Effective(Part p)
    {
        var k = p.Kicad ?? new();
        var g = Guess(p);
        return new KicadPartInfo
        {
            Symbol = k.Symbol.Trim().Length > 0 ? k.Symbol.Trim() : g.Symbol,
            Footprint = k.Footprint.Trim().Length > 0 ? k.Footprint.Trim() : g.Footprint,
            Value = k.Value.Trim().Length > 0 ? k.Value.Trim() : g.Value,
            Datasheet = k.Datasheet,
            ExcludeFromBom = k.ExcludeFromBom,
        };
    }

    public static KicadPartInfo Guess(Part p)
    {
        var text = $"{p.Category} {p.Description}".ToLowerInvariant();
        var size = Size().Match(p.Description) is { Success: true } m ? m.Value : "";
        string Fp(string lib, string pre) => size.Length > 0 ? $"{lib}:{pre}_{size}_{Metric[size]}" : "";
        string val = ValueRx().Match(p.Description) is { Success: true } v ? v.Value.Replace(" ", "") : "";
        if (text.Contains("resistor") && !text.Contains("array")) return new() { Symbol = "Device:R", Footprint = Fp("Resistor_SMD", "R"), Value = val };
        if (text.Contains("capacitor")) return new() { Symbol = text.Contains("electrolytic") || text.Contains("tantalum") ? "Device:C_Polarized" : "Device:C", Footprint = Fp("Capacitor_SMD", "C"), Value = val };
        if (text.Contains("inductor") || text.Contains("ferrite")) return new() { Symbol = text.Contains("ferrite") ? "Device:FerriteBead" : "Device:L", Footprint = Fp("Inductor_SMD", "L"), Value = val };
        if (text.Contains("led")) return new() { Symbol = "Device:LED", Footprint = Fp("LED_SMD", "LED") };
        if (text.Contains("diode") || text.Contains("tvs") || text.Contains("esd")) return new() { Symbol = text.Contains("schottky") ? "Device:D_Schottky" : text.Contains("tvs") || text.Contains("esd") ? "Device:D_TVS" : "Device:D" };
        if (text.Contains("crystal") || text.Contains("resonator")) return new() { Symbol = "Device:Crystal" };
        if (text.Contains("fuse")) return new() { Symbol = "Device:Fuse" };
        if (text.Contains("mosfet")) return new() { Symbol = text.Contains("p-channel") || text.Contains("p-ch") ? "Device:Q_PMOS_GSD" : "Device:Q_NMOS_GSD" };
        if (text.Contains("transistor")) return new() { Symbol = "Device:Q_NPN_BEC" };
        if (text.Contains("battery")) return new() { Symbol = "Device:Battery_Cell" };
        return new();
    }

    /// <summary>Categories as KiCad lists them: the library's categories that hold at least one part ready for KiCad.</summary>
    public static List<(int Id, string Name, int Count)> Categories(IEnumerable<Part> parts) =>
        parts.Where(Ready).GroupBy(p => p.Category.Length > 0 ? p.Category : "Uncategorized")
            .OrderBy(g => g.Key).Select((g, i) => (i + 1, g.Key, g.Count())).ToList();

    /// <summary>A part KiCad can place: it has a symbol (set or guessed) and isn't obsolete.</summary>
    public static bool Ready(Part p) => Effective(p).Symbol.Length > 0 && p.Lifecycle != Lifecycle.Obsolete;

    /// <summary>The .kicad_httplib file that points KiCad at this tracker's parts.</summary>
    public static string HttpLibFile(string rootUrl, string token) =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            meta = new { version = 1.0 },
            name = "DTS Parts",
            description = "Parts from the Design Tracker library (approved parts, with P-numbers and MPNs)",
            source = new { type = "REST_API", api_version = "v1", root_url = rootUrl, token, timeout_parts_seconds = 60, timeout_categories_seconds = 600 },
        }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
}
