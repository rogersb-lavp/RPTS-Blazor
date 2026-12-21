using System.Text;
using System.Text.RegularExpressions;

namespace Designs.Core;

/// <summary>One part line read from a KiCad BOM: the references it covers and what goes there.</summary>
public sealed record KicadLine
{
    public List<string> Refs { get; init; } = [];
    public int Qty { get; init; }
    public string Value { get; init; } = "";
    public string Footprint { get; init; } = "";
    public string Mpn { get; init; } = "";
    public string Manufacturer { get; init; } = "";
    public string Description { get; init; } = "";
    /// <summary>A distributor's part number (DigiKey, Mouser, LCSC) when the schematic carries one.</summary>
    public string SupplierPart { get; init; } = "";
    public bool Dnp { get; init; }

    /// <summary>"R1-R4, R7"</summary>
    public string RefText => KicadBom.CompactRefs(Refs);

    /// <summary>What the BOM line says when no library part matches: "10k · R_0603_1608Metric".</summary>
    public string Text => Description.Length > 0 ? Description
        : string.Join(" · ", new[] { Value, KicadBom.ShortFootprint(Footprint) }.Where(x => x.Length > 0));
}

public sealed record KicadRead(List<KicadLine> Lines, List<string> Columns, List<string> Problems)
{
    public int DnpCount => Lines.Count(l => l.Dnp);
}

public enum BomImportKind { Add, Update, Same, Remove }

/// <summary>What importing will do to one BOM line.</summary>
public sealed record BomImportStep(BomImportKind Kind, KicadLine? From, BomLine? Existing, Part? Match, List<string> Changes)
{
    public string Refs => From?.RefText ?? Existing?.RefDes ?? "";
}

/// <summary>
/// Reads a BOM exported from KiCad (Schematic editor, Tools → Generate Bill of Materials, or <c>kicad-cli sch export bom</c>)
/// and works out how it changes a design's BOM. Grouped and one-per-row exports both work, and so do the older
/// "bom_csv_grouped_by_value" plugin files with their preamble lines. Columns are found by name.
/// </summary>
public static partial class KicadBom
{
    private static readonly string[] RefNames = ["reference", "references", "ref", "refs", "designator", "designators", "refdes", "reference designators"];
    private static readonly string[] QtyNames = ["qty", "quantity", "qnty", "${quantity}", "count", "#", "quantity per pcb"];
    private static readonly string[] ValueNames = ["value", "val", "comment"];
    private static readonly string[] FootprintNames = ["footprint", "package", "footprint name"];
    private static readonly string[] MpnNames = ["mpn", "mfr part number", "mfr. part #", "mfr part #", "manufacturer part number", "manufacturer_part_number", "mfr_pn", "mfrpn", "mfn", "pn", "part number", "partnumber", "manf#", "mpn1"];
    private static readonly string[] MakerNames = ["manufacturer", "mfr", "mfr.", "manufacturer_name", "manf", "maker"];
    private static readonly string[] DescNames = ["description", "desc"];
    private static readonly string[] DnpNames = ["dnp", "${dnp}", "do not populate", "exclude from bom", "${exclude_from_bom}", "populate"];
    private static readonly string[] SupplierNames = ["digikey", "digi-key", "digikey_pn", "digi-key_pn", "digi-key part number", "dk", "mouser", "mouser part number", "lcsc", "lcsc part", "lcsc part #", "supplier part", "spn"];

    /// <summary>Reads the file's text. Problems lists anything skipped, in words a person can act on.</summary>
    /// <summary>Turns KiCad's BOM netlist XML into a grouped CSV the BOM import reads.</summary>
    public static string FromNetlist(System.Xml.Linq.XDocument x)
    {
        var comps = x.Descendants("comp").Select(c =>
        {
            var fields = c.Element("fields")?.Elements("field").ToDictionary(f => (string?)f.Attribute("name") ?? "", f => f.Value, StringComparer.OrdinalIgnoreCase)
                         ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string F(params string[] names) => names.Select(n => fields.GetValueOrDefault(n, "")).FirstOrDefault(v => v.Length > 0) ?? "";
            var props = c.Elements("property").ToDictionary(p => (string?)p.Attribute("name") ?? "", p => (string?)p.Attribute("value") ?? "", StringComparer.OrdinalIgnoreCase);
            var dnp = props.ContainsKey("dnp") || props.ContainsKey("exclude_from_bom") || F("DNP", "Do Not Populate").Length > 0;
            return new
            {
                Ref = (string?)c.Attribute("ref") ?? "",
                Value = c.Element("value")?.Value ?? "",
                Footprint = c.Element("footprint")?.Value ?? "",
                Mpn = F("MPN", "Mfr Part Number", "Manufacturer Part Number", "PN", "Part Number"),
                Maker = F("Manufacturer", "MFR", "Mfr"),
                Desc = F("Description") is { Length: > 0 } d ? d : c.Element("description")?.Value ?? "",
                Dnp = dnp,
            };
        }).Where(c => c.Ref.Length > 0 && !c.Ref.StartsWith('#')).ToList();
        var sb = new System.Text.StringBuilder("Reference,Qty,Value,Footprint,MPN,Manufacturer,Description,DNP\n");
        static string C(string s) => s.Contains(',') || s.Contains('"') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
        foreach (var g in comps.GroupBy(c => (c.Value, c.Footprint, c.Mpn, c.Dnp)))
        {
            // Written one by one, as KiCad's own BOM export does; the BOM page compacts them for display.
            var refs = string.Join(" ", g.Select(c => c.Ref).Order(RefOrder.Instance));
            var f = g.First();
            sb.AppendLine(string.Join(",", C(refs), g.Count(), C(f.Value), C(f.Footprint), C(f.Mpn), C(f.Maker), C(f.Desc), f.Dnp ? "DNP" : ""));
        }
        return sb.ToString();
    }


    public static KicadRead Read(string text)
    {
        var problems = new List<string>();
        var rows = ParseDelimited(text);
        var head = rows.FindIndex(r => r.Any(c => RefNames.Contains(Norm(c))));
        if (head < 0)
            return new([], [], ["No reference column found. The file needs a column named Reference, Ref or Designator."]);

        var cols = rows[head].Select(Norm).ToList();
        int Col(string[] names) => cols.FindIndex(names.Contains);
        int cRef = Col(RefNames), cQty = Col(QtyNames), cVal = Col(ValueNames), cFp = Col(FootprintNames), cMpn = Col(MpnNames),
            cMak = Col(MakerNames), cDesc = Col(DescNames), cDnp = Col(DnpNames), cSup = Col(SupplierNames);
        var populateCol = cDnp >= 0 && cols[cDnp] == "populate";

        var raw = new List<KicadLine>();
        for (var i = head + 1; i < rows.Count; i++)
        {
            var r = rows[i];
            string At(int c) => c >= 0 && c < r.Count ? r[c].Trim() : "";
            if (r.All(string.IsNullOrWhiteSpace)) continue;
            var refs = SplitRefs(At(cRef));
            if (refs.Count == 0)
            {
                problems.Add($"Row {i + 1} has no reference designator and was skipped.");
                continue;
            }
            var qtyText = At(cQty);
            var qty = int.TryParse(qtyText, out var q) && q > 0 ? q : refs.Count;
            if (qtyText.Length > 0 && q > 0 && q != refs.Count)
                problems.Add($"{CompactRefs(refs)}: quantity says {q} but there are {refs.Count} references; using {q}.");
            var dnpText = At(cDnp).ToLowerInvariant();
            var dnp = populateCol
                ? dnpText is "no" or "false" or "0" or "dnp"
                : dnpText is "dnp" or "yes" or "true" or "1" or "x" or "excluded";
            raw.Add(new KicadLine
            {
                Refs = refs, Qty = qty, Value = At(cVal), Footprint = At(cFp), Mpn = Blank(At(cMpn)), Manufacturer = Blank(At(cMak)),
                Description = At(cDesc), SupplierPart = Blank(At(cSup)), Dnp = dnp,
            });
        }

        // One-per-row exports: put identical parts back together.
        var lines = raw
            .GroupBy(l => (Key: l.Mpn.Length > 0 ? "mpn:" + l.Mpn.ToUpperInvariant() : $"vf:{l.Value.ToUpperInvariant()}|{l.Footprint.ToUpperInvariant()}", l.Dnp, l.Manufacturer.ToUpperInvariant()))
            .Select(g =>
            {
                var first = g.First();
                var refs = g.SelectMany(l => l.Refs).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(r => r, RefOrder.Instance).ToList();
                return first with { Refs = refs, Qty = g.Sum(l => l.Qty), Description = g.Select(l => l.Description).FirstOrDefault(d => d.Length > 0) ?? "" };
            })
            .OrderBy(l => l.Refs.FirstOrDefault() ?? "", RefOrder.Instance)
            .ToList();
        return new(lines, rows[head].ToList(), problems);
    }

    /// <summary>
    /// Matches the KiCad lines against the design's BOM. A line that shares a reference designator with a BOM line
    /// updates it; the rest are added. BOM lines whose references appear nowhere in KiCad are offered for removal
    /// (firmware, software and other non-board lines usually have none on the schematic, so they are left alone unless chosen).
    /// </summary>
    public static List<BomImportStep> Plan(Design d, IEnumerable<KicadLine> lines, IReadOnlyCollection<Part> library)
    {
        var steps = new List<BomImportStep>();
        var used = new HashSet<BomLine>();
        foreach (var k in lines)
        {
            var match = FindPart(k, library);
            var kset = new HashSet<string>(k.Refs.SelectMany(ExpandRange), StringComparer.OrdinalIgnoreCase);
            var existing = d.Bom.FirstOrDefault(b => !used.Contains(b) && SplitRefs(b.RefDes).SelectMany(ExpandRange).Any(kset.Contains));
            if (existing is null)
            {
                steps.Add(new(BomImportKind.Add, k, null, match, []));
                continue;
            }
            used.Add(existing);
            var changes = new List<string>();
            if (!SameRefs(existing.RefDes, k.Refs)) changes.Add($"refs {existing.RefDes} → {k.RefText}");
            if (existing.Qty != k.Qty) changes.Add($"qty {existing.Qty} → {k.Qty}");
            if (match is not null && existing.PartId != match.Id) changes.Add($"part → {match.Number}");
            else if (match is null && existing.PartId is null)
            {
                if (k.Mpn.Length > 0 && !k.Mpn.Equals(existing.Mpn, StringComparison.OrdinalIgnoreCase)) changes.Add($"MPN {Or(existing.Mpn)} → {k.Mpn}");
                if (k.Manufacturer.Length > 0 && !k.Manufacturer.Equals(existing.Manufacturer, StringComparison.OrdinalIgnoreCase)) changes.Add($"maker {Or(existing.Manufacturer)} → {k.Manufacturer}");
                if (existing.Description.Length == 0 && k.Text.Length > 0) changes.Add($"description → {k.Text}");
            }
            else if (match is null && existing.PartId is not null && k.Mpn.Length > 0)
                changes.Add($"unlinked from library: KiCad MPN {k.Mpn} is not this part");
            steps.Add(new(changes.Count == 0 ? BomImportKind.Same : BomImportKind.Update, k, existing, match, changes));
        }
        foreach (var b in d.Bom.Where(b => !used.Contains(b) && SplitRefs(b.RefDes).Count > 0))
            steps.Add(new(BomImportKind.Remove, null, b, null, []));
        return steps;
    }

    /// <summary>Makes the planned changes to the design's BOM. Returns (added, updated, removed).</summary>
    public static (int Added, int Updated, int Removed) Apply(Design d, IEnumerable<BomImportStep> steps, bool remove)
    {
        int add = 0, upd = 0, del = 0;
        var nextId = d.Bom.Count == 0 ? 1 : d.Bom.Max(b => b.Id) + 1;
        foreach (var s in steps)
        {
            switch (s.Kind)
            {
                case BomImportKind.Add:
                    var line = new BomLine { Id = nextId++ };
                    Fill(line, s.From!, s.Match);
                    d.Bom.Add(line);
                    add++;
                    break;
                case BomImportKind.Update:
                    Fill(s.Existing!, s.From!, s.Match);
                    upd++;
                    break;
                case BomImportKind.Remove when remove:
                    d.Bom.Remove(s.Existing!);
                    del++;
                    break;
            }
        }
        return (add, upd, del);
    }

    private static void Fill(BomLine b, KicadLine k, Part? match)
    {
        b.RefDes = k.RefText;
        b.Qty = k.Qty;
        if (match is not null)
        {
            b.PartId = match.Id;
            b.Description = b.Mpn = b.Manufacturer = "";
            b.UnitCost = 0; b.LeadTimeWeeks = null; b.SupplierId = null; b.Lifecycle = Lifecycle.Active;
            return;
        }
        if (b.PartId is not null && k.Mpn.Length == 0) return; // a linked line with no MPN in KiCad keeps its part
        b.PartId = null;
        if (k.Mpn.Length > 0) b.Mpn = k.Mpn;
        if (k.Manufacturer.Length > 0) b.Manufacturer = k.Manufacturer;
        if (b.Description.Length == 0 || k.Description.Length > 0) b.Description = k.Text;
        if (k.SupplierPart.Length > 0) b.SupplierPart = k.SupplierPart;
    }

    /// <summary>A library part whose manufacturer part number matches the KiCad MPN (or its supplier part number).</summary>
    public static Part? FindPart(KicadLine k, IEnumerable<Part> library)
    {
        if (k.Mpn.Length > 0)
            return library.FirstOrDefault(p => p.Sources.Any(s => s.Mpn.Equals(k.Mpn, StringComparison.OrdinalIgnoreCase)))
                ?? library.FirstOrDefault(p => p.Number.Equals(k.Mpn, StringComparison.OrdinalIgnoreCase));
        return null;
    }

    // ---- text helpers

    private static string Norm(string s) => s.Trim().Trim('"').Trim().ToLowerInvariant();
    private static string Blank(string s) => s is "~" or "-" or "n/a" or "N/A" ? "" : s;
    private static string Or(string s) => s.Length > 0 ? s : "(none)";

    /// <summary>"R_0603_1608Metric" from "Resistor_SMD:R_0603_1608Metric".</summary>
    public static string ShortFootprint(string fp) => fp.Contains(':') ? fp[(fp.IndexOf(':') + 1)..] : fp;

    [GeneratedRegex(@"[\s,;]+")]
    private static partial Regex Separators();

    [GeneratedRegex(@"^([A-Za-z_#]+)(\d+)$")]
    private static partial Regex RefParts();

    [GeneratedRegex(@"^([A-Za-z_#]+)(\d+)\s*-\s*\1?(\d+)$")]
    private static partial Regex RangeParts();

    /// <summary>"C1, C4-C7 C9" → C1, C4-C7, C9 (ranges stay as written).</summary>
    public static List<string> SplitRefs(string text)
    {
        // Keep "C4-C7" and "C4 - C7" together before splitting on spaces.
        text = Regex.Replace(text ?? "", @"\s*-\s*", "-");
        return Separators().Split(text).Where(x => x.Length > 0).ToList();
    }

    /// <summary>"C4-C7" → C4, C5, C6, C7; anything else → itself.</summary>
    public static IEnumerable<string> ExpandRange(string r)
    {
        var m = RangeParts().Match(r);
        if (!m.Success) return [r];
        int a = int.Parse(m.Groups[2].Value), b = int.Parse(m.Groups[3].Value);
        if (b < a || b - a > 500) return [r];
        return Enumerable.Range(a, b - a + 1).Select(n => m.Groups[1].Value + n);
    }

    private static bool SameRefs(string a, IEnumerable<string> b) =>
        new HashSet<string>(SplitRefs(a).SelectMany(ExpandRange), StringComparer.OrdinalIgnoreCase)
            .SetEquals(b.SelectMany(ExpandRange));

    /// <summary>R1, R2, R3, R4, R7 → "R1-R4, R7".</summary>
    public static string CompactRefs(IEnumerable<string> refs)
    {
        var all = refs.SelectMany(ExpandRange).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(r => r, RefOrder.Instance).ToList();
        var parts = new List<string>();
        var i = 0;
        while (i < all.Count)
        {
            var m = RefParts().Match(all[i]);
            if (!m.Success) { parts.Add(all[i++]); continue; }
            var prefix = m.Groups[1].Value;
            var start = int.Parse(m.Groups[2].Value);
            var end = start;
            var j = i + 1;
            while (j < all.Count && RefParts().Match(all[j]) is { Success: true } n && n.Groups[1].Value == prefix && int.Parse(n.Groups[2].Value) == end + 1)
            {
                end++;
                j++;
            }
            parts.Add(end - start >= 2 ? $"{prefix}{start}-{prefix}{end}" : end > start ? $"{prefix}{start}, {prefix}{end}" : $"{prefix}{start}");
            i = j;
        }
        return string.Join(", ", parts);
    }

    /// <summary>Sorts R2 before R10.</summary>
    private sealed class RefOrder : IComparer<string>
    {
        public static readonly RefOrder Instance = new();
        public int Compare(string? x, string? y)
        {
            var a = RefParts().Match(x ?? ""); var b = RefParts().Match(y ?? "");
            if (a.Success && b.Success)
            {
                var c = string.Compare(a.Groups[1].Value, b.Groups[1].Value, StringComparison.OrdinalIgnoreCase);
                return c != 0 ? c : int.Parse(a.Groups[2].Value).CompareTo(int.Parse(b.Groups[2].Value));
            }
            return string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>CSV, semicolon or tab separated; quoted cells may hold separators, quotes ("") and line breaks.</summary>
    public static List<List<string>> ParseDelimited(string text)
    {
        text = text.TrimStart('\uFEFF');
        var sep = new[] { ',', ';', '\t' }.OrderByDescending(c => CountOutsideQuotes(text.Split('\n').Take(40), c)).First();
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else cell.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == sep) { row.Add(cell.ToString()); cell.Clear(); }
            else if (ch == '\n' || ch == '\r')
            {
                if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(cell.ToString()); cell.Clear();
                rows.Add(row); row = [];
            }
            else cell.Append(ch);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row); }
        return rows;
    }

    private static int CountOutsideQuotes(IEnumerable<string> lines, char c)
    {
        var n = 0;
        foreach (var l in lines)
        {
            var q = false;
            foreach (var ch in l) { if (ch == '"') q = !q; else if (!q && ch == c) n++; }
        }
        return n;
    }
}
