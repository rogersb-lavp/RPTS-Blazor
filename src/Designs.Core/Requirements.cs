using System.Text.RegularExpressions;

namespace Designs.Core;

/// <summary>Verification status of one requirement, worked out from the V&amp;V activities that cover it.</summary>
public sealed record ReqStatus(int Linked, int Passed, int Failed, bool Manual)
{
    public bool Verified => Linked > 0 ? Passed == Linked : Manual;
    public string Label => Linked > 0
        ? $"{(Verified ? "Verified" : Failed > 0 ? "Failed" : "Not verified")} {Passed}/{Linked}"
        : Manual ? "Verified (by hand)" : "Not verified";
    public string Css => Verified ? "v-ok" : Failed > 0 ? "v-bad" : "v-no";
}

public static class Reqs
{
    public static ReqStatus Status(Design d, Requirement r)
    {
        var checks = d.VvActivities.SelectMany(a => a.Checks).Where(c => c.RequirementId == r.Id).ToList();
        return new ReqStatus(checks.Count, checks.Count(c => c.Result == VvResult.Passed), checks.Count(c => c.Result == VvResult.Failed), r.Verified);
    }

    /// <summary>The default V&amp;V methods for a new design.</summary>
    public static List<VvMethod> DefaultMethods() =>
    [
        new() { Id = 1, Name = "HW Design Review", Description = "Peer review of schematic and layout against the requirement." },
        new() { Id = 2, Name = "HW Test", Description = "Bench or environmental test on built hardware." },
        new() { Id = 3, Name = "SW Test", Description = "Firmware or software test." },
        new() { Id = 4, Name = "Simulation", Description = "Analysis or simulation instead of a physical test." },
        new() { Id = 5, Name = "Inspection", Description = "Look, measure or check a document." },
        new() { Id = 6, Name = "Validation", Description = "Users confirm it solves the right problem." },
    ];

    /// <summary>
    /// Gives an older design a requirements tree: one document holding its existing requirements, identifiers
    /// for any that lack one, and the default V&amp;V methods. Safe to call every time a design is opened.
    /// </summary>
    public static bool Ensure(Design d)
    {
        var changed = false;
        if (d.VvMethods.Count == 0) { d.VvMethods = DefaultMethods(); changed = true; }
        if (d.ReqNodes.Count == 0)
        {
            d.ReqNodes =
            [
                new() { Id = 1, Name = "Requirements", IsFolder = true, Sort = 1 },
                new() { Id = 2, ParentId = 1, Name = "General requirements", Prefix = "REQ", Sort = 1 },
            ];
            changed = true;
        }
        var firstDoc = Docs(d).FirstOrDefault();
        Ids.Fill(d.Requirements, x => x.Id, (x, v) => x.Id = v);
        foreach (var r in d.Requirements.Where(r => r.DocId is null || d.ReqNodes.All(n => n.Id != r.DocId)))
        {
            r.DocId = firstDoc?.Id;
            changed = true;
        }
        foreach (var r in d.Requirements.Where(r => string.IsNullOrWhiteSpace(r.Identifier)))
        {
            r.Identifier = NextIdentifier(d, r.DocId);
            changed = true;
        }
        return changed;
    }

    /// <summary>Documents in tree order (folder order, then document order).</summary>
    public static List<ReqNode> Docs(Design d)
    {
        var result = new List<ReqNode>();
        void Walk(int? parent)
        {
            foreach (var n in d.ReqNodes.Where(n => n.ParentId == parent).OrderBy(n => n.Sort).ThenBy(n => n.Name))
            {
                if (!n.IsFolder) result.Add(n);
                Walk(n.Id);
            }
        }
        Walk(null);
        return result;
    }

    /// <summary>The documents under a folder (any depth), or the document itself.</summary>
    public static List<ReqNode> DocsUnder(Design d, int nodeId)
    {
        var node = d.ReqNodes.FirstOrDefault(n => n.Id == nodeId);
        if (node is null) return [];
        if (!node.IsFolder) return [node];
        var ids = new HashSet<int> { nodeId };
        bool grew;
        do
        {
            grew = false;
            foreach (var n in d.ReqNodes.Where(n => n.ParentId is { } p && ids.Contains(p) && ids.Add(n.Id))) grew = true;
        } while (grew);
        return Docs(d).Where(n => ids.Contains(n.Id)).ToList();
    }

    /// <summary>The next free identifier in a document: its prefix and a 3-digit number, e.g. FMU-014.</summary>
    public static string NextIdentifier(Design d, int? docId)
    {
        var prefix = d.ReqNodes.FirstOrDefault(n => n.Id == docId)?.Prefix;
        if (string.IsNullOrWhiteSpace(prefix)) prefix = "REQ";
        var max = d.Requirements
            .Select(r => r.Identifier)
            .Where(i => i.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase))
            .Select(i => int.TryParse(i[(prefix.Length + 1)..], out var n) ? n : 0)
            .DefaultIfEmpty(0).Max();
        return $"{prefix}-{max + 1:000}";
    }

    public static List<Requirement> Children(Design d, int reqId) => d.Requirements.Where(r => r.ParentIds.Contains(reqId)).ToList();

    /// <summary>Numbers with units inside a requirement's text, for highlighting ("200.00 Hz", "±8 kV", "15 m").</summary>
    public static readonly Regex Values = new(@"(?<![\w.])[±~−-]?\d+(?:[.,]\d+)?(?:\s?(?:%|°C|°|[kMmµun]?(?:Hz|V|A|W|s|m|g|Ω|B|bps)|fps|mm|cm|km|ms|µs|ns|ppm|dB|lux|MP|h|min|days?|years?|months?))?(?![\w])", RegexOptions.Compiled);

    /// <summary>Requirement text built from scraps: each scrap on its own line, to be edited into one "shall" statement.</summary>
    public static string Combine(IEnumerable<Scrap> scraps) => string.Join("\n", scraps.Select(s => s.Text.Trim()));
}
