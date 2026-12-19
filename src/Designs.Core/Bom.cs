namespace Designs.Core;

/// <summary>A BOM line with its library part's values filled in; what every screen and calculation reads.</summary>
public sealed record BomRow(BomLine Line, Part? Part)
{
    public string PartNumber => Part?.Number ?? "";
    public string Mpn => Part?.Preferred?.Mpn ?? Line.Mpn;
    public string Manufacturer => Part?.Preferred?.Manufacturer ?? Line.Manufacturer;
    public string Description => Part?.Description ?? Line.Description;
    public decimal UnitCost => Part?.UnitCost ?? Line.UnitCost;
    public int? SupplierId => Part?.Preferred?.SupplierId ?? Line.SupplierId;
    public int? LeadTimeWeeks => Part?.LeadTimeWeeks ?? Line.LeadTimeWeeks;
    public Lifecycle Lifecycle => Part?.Lifecycle ?? Line.Lifecycle;
    public decimal Extended => Line.Qty * UnitCost;
    public bool AtRisk => Lifecycle is Lifecycle.Obsolete or Lifecycle.NotForNewDesigns;
    public bool LongLead => LeadTimeWeeks >= DesignMetrics.LongLeadWeeks;
}

public static class Bom
{
    public static List<BomRow> Rows(Design d, IReadOnlyDictionary<int, Part> parts) =>
        d.Bom.Select(l => new BomRow(l, l.PartId is { } id && parts.TryGetValue(id, out var p) ? p : null)).ToList();

    /// <summary>The BOM written out in full, as a release stores it.</summary>
    public static List<SnapBomLine> Snapshot(Design d, IReadOnlyDictionary<int, Part> parts, IReadOnlyDictionary<int, Supplier> suppliers) =>
        Rows(d, parts).Select(r => new SnapBomLine(r.Line.RefDes, r.PartNumber, r.Mpn, r.Manufacturer, r.Description, r.Line.Qty, r.UnitCost,
            r.SupplierId is { } s && suppliers.TryGetValue(s, out var sup) ? sup.Company : "", r.LeadTimeWeeks, r.Lifecycle)).ToList();

    /// <summary>The next revision letter: A → B, Z → AA, AZ → BA. Numbers count up: 1 → 2.</summary>
    public static string NextRevision(string rev)
    {
        rev = (rev ?? "").Trim().ToUpperInvariant();
        if (rev.Length == 0) return "A";
        if (int.TryParse(rev, out var n)) return (n + 1).ToString();
        var chars = rev.ToCharArray();
        for (var i = chars.Length - 1; i >= 0; i--)
        {
            if (chars[i] is < 'A' or > 'Z') return rev + "-1";
            if (chars[i] != 'Z') { chars[i]++; return new string(chars); }
            chars[i] = 'A';
        }
        return "A" + new string(chars);
    }
}

public enum DiffKind { Same, Changed, Added, Removed }

/// <summary>One line of a BOM comparison between two revisions.</summary>
public sealed record BomDiffRow(DiffKind Kind, SnapBomLine? Before, SnapBomLine? After, IReadOnlyList<string> Changes)
{
    public SnapBomLine Line => After ?? Before!;
}

public static class BomDiff
{
    /// <summary>
    /// Compares two BOMs. Lines are matched by part number (or MPN for free-text lines), so moving a part to new
    /// reference designators shows as a change, not a remove and an add.
    /// </summary>
    public static List<BomDiffRow> Compare(IReadOnlyList<SnapBomLine> before, IReadOnlyList<SnapBomLine> after)
    {
        static string Key(SnapBomLine l) => !string.IsNullOrWhiteSpace(l.PartNumber) ? "P:" + l.PartNumber
            : !string.IsNullOrWhiteSpace(l.Mpn) ? "M:" + l.Mpn.ToUpperInvariant() : "R:" + l.RefDes;

        var a = before.GroupBy(Key).ToDictionary(g => g.Key, g => g.First());
        var b = after.GroupBy(Key).ToDictionary(g => g.Key, g => g.First());
        var rows = new List<BomDiffRow>();

        foreach (var (k, old) in a)
        {
            if (!b.TryGetValue(k, out var now)) { rows.Add(new(DiffKind.Removed, old, null, [])); continue; }
            var ch = new List<string>();
            if (old.Qty != now.Qty) ch.Add($"Qty {old.Qty} → {now.Qty}");
            if (!Same(old.RefDes, now.RefDes)) ch.Add($"Ref {old.RefDes} → {now.RefDes}");
            if (!Same(old.Mpn, now.Mpn)) ch.Add($"MPN {old.Mpn} → {now.Mpn}");
            if (!Same(old.Description, now.Description)) ch.Add("Description changed");
            if (old.UnitCost != now.UnitCost) ch.Add($"Unit cost {old.UnitCost:0.00##} → {now.UnitCost:0.00##}");
            if (old.Lifecycle != now.Lifecycle) ch.Add($"Lifecycle {old.Lifecycle.Label()} → {now.Lifecycle.Label()}");
            rows.Add(new(ch.Count == 0 ? DiffKind.Same : DiffKind.Changed, old, now, ch));
        }
        foreach (var (k, now) in b)
            if (!a.ContainsKey(k)) rows.Add(new(DiffKind.Added, null, now, []));

        return rows.OrderBy(r => r.Kind switch { DiffKind.Added => 0, DiffKind.Removed => 1, DiffKind.Changed => 2, _ => 3 })
            .ThenBy(r => r.Line.RefDes, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static bool Same(string x, string y) => string.Equals((x ?? "").Trim(), (y ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
}
