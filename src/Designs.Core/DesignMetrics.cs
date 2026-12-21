namespace Designs.Core;

public enum DesignHealth { OnTrack, Watch, AtRisk, Late, Done, OnHold }

/// <summary>Numbers and warnings worked out from a design; no UI, no database.</summary>
public sealed record DesignMetrics
{
    public decimal UnitCost { get; init; }
    public decimal BuildCost { get; init; }
    public int BomLines { get; init; }
    public int PartsAtRisk { get; init; }
    public int LongLead { get; init; }
    public int Obsolete { get; init; }
    public int ReqTotal { get; init; }
    public int ReqVerified { get; init; }
    public int TasksLate { get; init; }
    public double WorkPct { get; init; }
    public double TimePct { get; init; }
    public int FollowUpsDue { get; init; }
    public int FollowUpsLate { get; init; }
    public bool PastTarget { get; init; }
    public DesignHealth Health { get; init; }
    public List<string> Reasons { get; init; } = [];

    /// <summary>A part is "long lead" at this many weeks or more.</summary>
    public const int LongLeadWeeks = 12;

    public static DesignMetrics For(Design d, IReadOnlyDictionary<int, Part> parts, DateTime? today = null)
    {
        var now = (today ?? DateTime.Today).Date;
        var bom = Bom.Rows(d, parts);
        var unit = bom.Sum(b => b.Extended);
        var obsolete = bom.Count(b => b.AtRisk);
        var longLead = bom.Count(b => b.LongLead);
        var atRisk = bom.Count(b => b.AtRisk || b.LongLead);
        var work = d.Tasks.Where(t => !t.Milestone).ToList();
        var tasksLate = d.Tasks.Count(t => t.Pct < 100 && t.Due is { } due && due < now);
        var openFollow = d.Conversations.Where(c => !c.Done && c.FollowUp is not null).ToList();
        var due7 = openFollow.Count(c => c.FollowUp!.Value <= now.AddDays(7));
        var late = openFollow.Count(c => c.FollowUp!.Value < now);
        var finished = d.Stage == Stage.Production;
        var pastTarget = !finished && d.TargetDate is { } t0 && t0 < now;

        double timePct = 0;
        if (d.StartDate is { } s && d.TargetDate is { } e && e > s)
            timePct = Math.Clamp((now - s).TotalDays / (e - s).TotalDays * 100, 0, 999);

        var reasons = new List<string>();
        if (pastTarget) reasons.Add($"Past target date ({d.TargetDate:MMM d})");
        if (obsolete > 0) reasons.Add($"{obsolete} BOM {(obsolete == 1 ? "part is" : "parts are")} obsolete or not for new designs");
        if (tasksLate > 0) reasons.Add($"{tasksLate} {(tasksLate == 1 ? "task is" : "tasks are")} overdue");
        if (longLead > 0) reasons.Add($"{longLead} {(longLead == 1 ? "part has" : "parts have")} a lead time of {LongLeadWeeks}+ weeks");
        if (late > 0) reasons.Add($"{late} supplier follow-up{(late == 1 ? " is" : "s are")} overdue");

        var health =
            d.Stage == Stage.OnHold ? DesignHealth.OnHold :
            finished ? DesignHealth.Done :
            pastTarget ? DesignHealth.Late :
            obsolete > 0 || tasksLate > 0 ? DesignHealth.AtRisk :
            longLead > 0 || late > 0 ? DesignHealth.Watch :
            DesignHealth.OnTrack;

        return new DesignMetrics
        {
            UnitCost = unit,
            BuildCost = unit * Math.Max(1, d.BuildQty),
            BomLines = d.Bom.Count,
            PartsAtRisk = atRisk,
            LongLead = longLead,
            Obsolete = obsolete,
            ReqTotal = d.Requirements.Count,
            ReqVerified = d.Requirements.Count(r => Reqs.Status(d, r).Verified),
            TasksLate = tasksLate,
            WorkPct = work.Count == 0 ? 0 : work.Average(t => t.Pct),
            TimePct = timePct,
            FollowUpsDue = due7,
            FollowUpsLate = late,
            PastTarget = pastTarget,
            Health = health,
            Reasons = reasons,
        };
    }
}

public static class Labels
{
    public static string Label(this DesignHealth h) => h switch
    {
        DesignHealth.OnTrack => "On track",
        DesignHealth.Watch => "Watch",
        DesignHealth.AtRisk => "At risk",
        DesignHealth.Late => "Past target",
        DesignHealth.Done => "In production",
        _ => "On hold",
    };

    /// <summary>Style for the kit's status marker.</summary>
    public static string Css(this DesignHealth h) => h switch
    {
        DesignHealth.OnTrack => "ok",
        DesignHealth.Watch => "watch",
        DesignHealth.AtRisk => "risk",
        DesignHealth.Late => "late",
        DesignHealth.Done => "done",
        _ => "idle",
    };

    public static string Label(this Stage s) => s == Stage.OnHold ? "On hold" : s.ToString();

    /// <summary>The stage's name as a software project uses it (Schematic is Design, Layout is Coding…).</summary>
    public static string Label(this Stage s, ProjectKind kind) => kind switch
    {
        ProjectKind.Software => s switch
        {
            Stage.Research => "Requirements",
            Stage.Schematic => "Design",
            Stage.Layout => "Coding",
            Stage.Prototype => "Alpha / beta",
            Stage.Test => "Testing",
            Stage.Production => "Released",
            _ => s.Label(),
        },
        ProjectKind.Part3D => s switch
        {
            Stage.Schematic => "Modeling",
            Stage.Layout => "Slicing",
            Stage.Prototype => "Test print",
            Stage.Test => "Fit check",
            Stage.Production => "Released",
            _ => s.Label(),
        },
        _ => s.Label(),
    };

    /// <summary>The stages a design moves through, in order (On hold sits outside the line).</summary>
    public static readonly Stage[] Line = [Stage.Concept, Stage.Research, Stage.Schematic, Stage.Layout, Stage.Prototype, Stage.Test, Stage.Production];

    public static string Label(this Lifecycle l) => l switch
    {
        Lifecycle.NotForNewDesigns => "Not for new designs",
        _ => l.ToString(),
    };

    public static string Label(this FileKind k) => k switch
    {
        FileKind.BomExport => "BOM export",
        FileKind.PickAndPlace => "Pick and place",
        FileKind.Cad3D => "3D / CAD",
        FileKind.PrintModel => "Print model",
        FileKind.PrintJob => "G-code",
        FileKind.SourceCode => "Source code",
        FileKind.TestReport => "Test report",
        _ => k.ToString(),
    };

    /// <summary>The files a board revision needs before it can be sent to fabrication and assembly.</summary>
    public static readonly FileKind[] ReleaseSet = [FileKind.Schematic, FileKind.Gerber, FileKind.Drill, FileKind.BomExport, FileKind.PickAndPlace];

    /// <summary>The files a release of this kind of project needs: a board's fab set, a 3D part's CAD and print model, nothing fixed for software.</summary>
    public static FileKind[] SetFor(ProjectKind k) => k switch
    {
        ProjectKind.Part3D => [FileKind.Cad3D, FileKind.PrintModel],
        ProjectKind.Software => [],
        _ => ReleaseSet,
    };

    /// <summary>The kinds offered when adding a file, most likely first.</summary>
    public static FileKind[] KindsFor(ProjectKind k) => k switch
    {
        ProjectKind.Part3D => [FileKind.Cad3D, FileKind.PrintModel, FileKind.PrintJob, FileKind.Datasheet, FileKind.TestReport, FileKind.Other],
        ProjectKind.Software => [FileKind.SourceCode, FileKind.Firmware, FileKind.Datasheet, FileKind.TestReport, FileKind.Other],
        _ => [.. Enum.GetValues<FileKind>().Where(x => x is not (FileKind.PrintModel or FileKind.PrintJob or FileKind.SourceCode)), FileKind.PrintModel, FileKind.PrintJob],
    };

    /// <summary>Guesses a file's kind from its name, for the project's kind.</summary>
    public static FileKind? GuessKind(string fileName)
    {
        var e = Path.GetExtension(fileName).ToLowerInvariant();
        return e switch
        {
            ".fcstd" or ".step" or ".stp" or ".iges" or ".igs" or ".f3d" or ".scad" or ".blend" or ".skp" or ".sldprt" or ".brep" => FileKind.Cad3D,
            ".stl" or ".3mf" or ".obj" or ".amf" or ".ply" => FileKind.PrintModel,
            ".gcode" or ".gco" or ".g" or ".bgcode" => FileKind.PrintJob,
            ".kicad_sch" or ".sch" => FileKind.Schematic,
            ".gbr" or ".gtl" or ".gbl" or ".gto" or ".gbo" or ".gts" or ".gbs" or ".gko" or ".gm1" => FileKind.Gerber,
            ".drl" or ".xln" => FileKind.Drill,
            ".hex" or ".bin" or ".elf" or ".uf2" => FileKind.Firmware,
            ".cs" or ".cpp" or ".c" or ".h" or ".ino" or ".py" or ".js" or ".ts" or ".sln" or ".csproj" => FileKind.SourceCode,
            _ => null,
        };
    }
}
