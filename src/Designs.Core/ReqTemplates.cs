namespace Designs.Core;

/// <summary>A starting folder layout for a kind of design. Folders run from the customer's words down
/// to each part of the design, with company standards kept at 9 so they sort last.</summary>
public sealed record ReqTemplate(string Key, string Name, string Blurb, IReadOnlyList<ReqTemplateFolder> Folders);

public sealed record ReqTemplateFolder(string Name, IReadOnlyList<(string Doc, string Prefix)> Docs);

public static class ReqTemplates
{
    private static ReqTemplateFolder F(string name, params (string, string)[] docs) => new(name, docs);

    private static readonly ReqTemplateFolder Customer = F("0 Customer Requirements", ("Customer_Requirements", "CUS"));
    private static readonly ReqTemplateFolder System = F("1 System Requirements", ("System_Requirements", "SYS"));
    private static readonly ReqTemplateFolder Standards = F("9 Company Standards",
        ("Electronics_Standards", "CES"), ("Documentation_Standards", "DOC"));

    public static readonly IReadOnlyList<ReqTemplate> All =
    [
        new("board", "Circuit board",
            "A single PCB assembly: schematic, layout, power on the board, firmware and test.",
            [
                Customer, System,
                F("2 Electronics Requirements", ("Schematic_and_Components", "HW"), ("PCB_Layout_and_Fab", "PCB"), ("Board_Power", "PWR")),
                F("3 Firmware Requirements", ("Firmware", "FW")),
                F("4 Test and Manufacturing", ("Test_and_Programming", "TST"), ("Assembly", "MFG")),
                Standards,
            ]),
        new("module", "Complete module",
            "Board plus enclosure, power supply, cables and connectors, built and tested as one unit.",
            [
                Customer, System,
                F("2 Subsystem Requirements", ("Electronics", "ELE"), ("Power_Supply", "PSU"), ("Enclosure_and_Mechanical", "MEC"), ("Cables_and_Connectors", "CON")),
                F("3 Firmware and Software", ("Firmware", "FW"), ("Host_Software", "SW")),
                F("4 Environment and Compliance", ("Environmental", "ENV"), ("EMC_and_Safety", "EMC")),
                F("5 Test and Manufacturing", ("Production_Test", "TST"), ("Assembly", "MFG")),
                Standards,
            ]),
        new("power", "Power supply",
            "A converter or supply: input and protection, conversion, outputs, heat and safety.",
            [
                Customer, System,
                F("2 Power Requirements", ("Input_and_Protection", "IN"), ("Conversion", "CNV"), ("Outputs", "OUT"), ("Thermal", "THM")),
                F("3 Safety and EMC", ("Safety", "SAF"), ("EMC", "EMC")),
                F("4 Test and Manufacturing", ("Production_Test", "TST")),
                Standards,
            ]),
        new("firmware", "Firmware or software",
            "Code-only work on existing hardware: behaviour, interfaces and tests.",
            [
                Customer, System,
                F("2 Software Requirements", ("Functions", "SW"), ("Interfaces", "IF"), ("Performance", "PRF")),
                F("3 Verification", ("Software_Tests", "SWT")),
                F("9 Company Standards", ("Coding_Standards", "CSS")),
            ]),
        new("do178", "Airborne software (DO-178C)",
            "The DO-178C chain: system requirements allocated to software, high-level requirements, low-level requirements, derived ones flagged for the safety assessment, and the verification cases.",
            [
                F("1 System Requirements Allocated to Software", ("System_Requirements", "SYS")),
                F("2 High-Level Requirements", ("High_Level_Requirements", "HLR")),
                F("3 Low-Level Requirements", ("Low_Level_Requirements", "LLR")),
                F("4 Derived Requirements", ("Derived_Requirements", "DER")),
                F("5 Verification", ("Test_Cases_and_Procedures", "TC")),
                F("9 Standards", ("Software_Coding_Standard", "SCS"), ("Software_Design_Standard", "SDS")),
            ]),
    ];

    /// <summary>True when the tree is still the starting one: a single folder with an empty or single document.</summary>
    public static bool IsBare(Design d) => d.ReqNodes.Count(n => n.IsFolder) <= 1 && d.ReqNodes.Count(n => !n.IsFolder) <= 1;

    /// <summary>Adds the template's folders and documents. Folders and documents that already exist by name
    /// are reused, so applying twice adds nothing. An empty starting "General requirements" document is
    /// removed once the template gives requirements somewhere better to live; one that holds requirements stays.</summary>
    public static int Apply(Design d, ReqTemplate t)
    {
        var added = 0;
        int NextId() => d.ReqNodes.Count == 0 ? 1 : d.ReqNodes.Max(n => n.Id) + 1;
        var topSort = d.ReqNodes.Where(n => n.ParentId is null).Select(n => n.Sort).DefaultIfEmpty(0).Max();

        foreach (var (folder, i) in t.Folders.Select((f, i) => (f, i)))
        {
            var f = d.ReqNodes.FirstOrDefault(n => n.IsFolder && n.ParentId is null && n.Name.Equals(folder.Name, StringComparison.OrdinalIgnoreCase));
            if (f is null)
            {
                f = new ReqNode { Id = NextId(), Name = folder.Name, IsFolder = true, Sort = SortOf(folder.Name, topSort + i + 1) };
                d.ReqNodes.Add(f);
                added++;
            }
            foreach (var (doc, j) in folder.Docs.Select((x, j) => (x, j)))
            {
                if (d.ReqNodes.Any(n => !n.IsFolder && n.Name.Equals(doc.Doc, StringComparison.OrdinalIgnoreCase))) continue;
                d.ReqNodes.Add(new ReqNode { Id = NextId(), ParentId = f.Id, Name = doc.Doc, Prefix = doc.Prefix, Sort = j + 1 });
                added++;
            }
        }

        // Tidy away the empty starter document and its folder, if nothing else lives there.
        var starter = d.ReqNodes.FirstOrDefault(n => !n.IsFolder && n.Name == "General requirements");
        // A starter folder that still holds requirements moves below the new folders, waiting to be sorted.
        if (added > 0 && starter is not null && d.ReqNodes.FirstOrDefault(n => n.Id == starter.ParentId) is { Name: "Requirements" } holder
            && d.Requirements.Any(r => r.DocId == starter.Id))
            holder.Sort = 99;
        if (added > 0 && starter is not null && d.Requirements.All(r => r.DocId != starter.Id))
        {
            d.ReqNodes.Remove(starter);
            var parent = d.ReqNodes.FirstOrDefault(n => n.Id == starter.ParentId);
            if (parent is { Name: "Requirements" } && d.ReqNodes.All(n => n.ParentId != parent.Id)) d.ReqNodes.Remove(parent);
        }
        return added;
    }

    /// <summary>Folders named "2 Something" sort by their number; others go after what's there.</summary>
    private static int SortOf(string name, int fallback)
    {
        var digits = new string(name.TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(digits, out var n) ? n : fallback;
    }
}
