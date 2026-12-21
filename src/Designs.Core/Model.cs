namespace Designs.Core;

/// <summary>Where a design is in its life.</summary>
public enum Stage { Concept, Research, Schematic, Layout, Prototype, Test, Production, OnHold }

/// <summary>Whether a part is still made.</summary>
public enum Lifecycle { Active, NotForNewDesigns, Obsolete, Unknown }

public enum Channel { Email, Call, Meeting, Message }

/// <summary>Whether a project is a piece of hardware (with any firmware on it) or software on its own.</summary>
public enum ProjectKind { Hardware, Software, Part3D }

public enum FileKind { Schematic, Gerber, Drill, BomExport, PickAndPlace, Cad3D, Firmware, Datasheet, TestReport, Other, PrintModel, PrintJob, SourceCode }

/// <summary>
/// Something being designed and built (a board, a module, a device). Notes, requirements, the BOM,
/// conversations, tasks, builds and change requests live inside it; its files live in the vault
/// (<see cref="DesignFile"/>) and its released revisions are frozen <see cref="Release"/> snapshots.
/// <see cref="Revision"/> is the revision now in work; it gets its letter for good when it is released.
/// </summary>
public sealed class Design
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Hardware (a board, module, cable or device, firmware included) or a software-only project.</summary>
    public ProjectKind Kind { get; set; } = ProjectKind.Hardware;
    /// <summary>For software projects: the toolchain, language, what it builds into, and its Git repo.</summary>
    public SoftwareProfile Software { get; set; } = new();
    /// <summary>For hardware: the KiCad project the design's files come from.</summary>
    public KicadLink Kicad { get; set; } = new();
    /// <summary>For 3D parts: the CAD tool, material and print settings.</summary>
    public PrintProfile Print { get; set; } = new();
    /// <summary>Named numbers (supply voltage, current, mass…) that requirements are checked against.</summary>
    public List<Parameter> Parameters { get; set; } = [];
    /// <summary>Imported test results (unit tests, robustness tests, coverage), newest last.</summary>
    public List<TestRun> TestRuns { get; set; } = [];
    /// <summary>Requirement links and robustness marks set by hand for test cases, by test name.</summary>
    public List<TestLink> TestLinks { get; set; } = [];
    public string Summary { get; set; } = "";
    public string Revision { get; set; } = "A";
    public Stage Stage { get; set; } = Stage.Concept;
    public string Owner { get; set; } = "";
    public DateTime? StartDate { get; set; }
    public DateTime? TargetDate { get; set; }
    /// <summary>Money set aside for the design (parts, boards, tools, tests).</summary>
    public decimal Budget { get; set; }
    /// <summary>Money spent so far.</summary>
    public decimal Spent { get; set; }
    /// <summary>How many units the next build will make; BOM cost per build uses it.</summary>
    public int BuildQty { get; set; } = 5;
    public DateTime LastChanged { get; set; } = DateTime.Now;

    public List<ResearchNote> Notes { get; set; } = [];
    public List<Requirement> Requirements { get; set; } = [];
    public List<BomLine> Bom { get; set; } = [];
    public List<Conversation> Conversations { get; set; } = [];
    public List<DesignTask> Tasks { get; set; } = [];
    public List<Build> Builds { get; set; } = [];
    public List<ChangeRequest> Changes { get; set; } = [];

    // ---- Requirements area
    /// <summary>The requirements tree: folders (e.g. "1 System Requirements") holding documents (e.g. "FMU_Requirements").</summary>
    public List<ReqNode> ReqNodes { get; set; } = [];
    /// <summary>How requirements get verified on this design (HW Test, Design Review, Simulation…).</summary>
    public List<VvMethod> VvMethods { get; set; } = [];
    /// <summary>Planned reviews, tests and analyses, each with a result per requirement it covers.</summary>
    public List<VvActivity> VvActivities { get; set; } = [];
    /// <summary>Scraps of notes, waiting to be pieced together into requirements.</summary>
    public List<Scrap> Scraps { get; set; } = [];
    /// <summary>Requirement interviews: the wizard's questions and the answers given, step by step.</summary>
    public List<Interview> Interviews { get; set; } = [];
}

public sealed class ResearchNote
{
    public int Id { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public string Tags { get; set; } = "";
    public string? Link { get; set; }
}

public sealed class Requirement
{
    public int Id { get; set; }
    /// <summary>Its name on paper, e.g. "FMU-001": the document's prefix and a number.</summary>
    public string Identifier { get; set; } = "";
    /// <summary>The requirements document it belongs to.</summary>
    public int? DocId { get; set; }
    public string Category { get; set; } = "";
    /// <summary>The requirement itself, as a "shall" statement.</summary>
    public string Text { get; set; } = "";
    /// <summary>The number or condition to meet, e.g. "9–16 V".</summary>
    public string Target { get; set; } = "";
    public string Rationale { get; set; } = "";
    public string Priority { get; set; } = "Should";
    /// <summary>Higher-level requirements this one comes from (its parents in the Connections view).</summary>
    public List<int> ParentIds { get; set; } = [];
    /// <summary>The V&amp;V methods that will show it is met.</summary>
    public List<int> MethodIds { get; set; } = [];
    /// <summary>Which part of the product it applies to, e.g. "Camera PCB".</summary>
    public string Blocks { get; set; } = "";
    /// <summary>Where the design meets it: BOM lines, files, library parts.</summary>
    public List<DesignRef> DesignRefs { get; set; } = [];
    /// <summary>The scraps of notes it was pieced together from.</summary>
    public List<int> ScrapIds { get; set; } = [];
    /// <summary>Set by hand when no V&amp;V activity covers it yet; activities' results win once there are any.</summary>
    public bool Verified { get; set; }
    /// <summary>How it was shown to be met when verified by hand.</summary>
    public string VerifiedBy { get; set; } = "";
    /// <summary>The interview this came from, with the wizard step's text and the answer given.</summary>
    public int? InterviewId { get; set; }
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
    /// <summary>An automatic check against one of the design's parameters, e.g. P_total ≤ 2.5 W.</summary>
    public ReqCheck? Check { get; set; }
    /// <summary>Where the code does it: "src/crc.c: crc8()", one per line (the code end of the trace).</summary>
    public string Code { get; set; } = "";
}

/// <summary>A folder or a document in the requirements tree.</summary>
public sealed class ReqNode
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Name { get; set; } = "";
    /// <summary>For documents: the identifier prefix, e.g. "FMU" gives FMU-001, FMU-002…</summary>
    public string Prefix { get; set; } = "";
    public bool IsFolder { get; set; }
    public int Sort { get; set; }
}

public sealed class VvMethod
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
}

public enum VvResult { NotRun, Passed, Failed }

/// <summary>A review, test or analysis, and what it showed for each requirement it covers.</summary>
public sealed class VvActivity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string ExpectedResults { get; set; } = "";
    public List<int> MethodIds { get; set; } = [];
    public string Owner { get; set; } = "";
    public string Tags { get; set; } = "";
    public List<VvCheck> Checks { get; set; } = [];
}

/// <summary>One requirement covered by an activity, and its latest result.</summary>
public sealed class VvCheck
{
    public int RequirementId { get; set; }
    public VvResult Result { get; set; }
    public DateTime? Date { get; set; }
    public string Note { get; set; } = "";
}

public enum RefKind { BomLine, File, Part, Other }

/// <summary>A link from a requirement to the thing in the design that meets it.</summary>
public sealed class DesignRef
{
    public RefKind Kind { get; set; }
    /// <summary>BOM line id, file id or part id, depending on <see cref="Kind"/>.</summary>
    public int? TargetId { get; set; }
    public string Label { get; set; } = "";
}

/// <summary>A scrap of a note: something heard, read or thought, before it becomes a requirement.</summary>
public sealed class Scrap
{
    public int Id { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Text { get; set; } = "";
    /// <summary>Where it came from: a call, a datasheet, a research note.</summary>
    public string Source { get; set; } = "";
    public string Tags { get; set; } = "";
    public bool Archived { get; set; }
}

/// <summary>
/// One line of a design's BOM. Normally it points to a part in the shared library (<see cref="PartId"/>),
/// and the part supplies the description, maker, cost, lead time and lifecycle. A line without a part
/// keeps its own values in the fields below until someone adds it to the library.
/// </summary>
public sealed class BomLine
{
    public int Id { get; set; }
    /// <summary>The library part this line uses; null for a free-text line.</summary>
    public int? PartId { get; set; }
    /// <summary>Reference designators, e.g. "C1, C4-C7".</summary>
    public string RefDes { get; set; } = "";
    /// <summary>Manufacturer part number (free-text lines only).</summary>
    public string Mpn { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>Quantity per unit.</summary>
    public int Qty { get; set; } = 1;
    public decimal UnitCost { get; set; }
    public int? SupplierId { get; set; }
    public string SupplierPart { get; set; } = "";
    public int? LeadTimeWeeks { get; set; }
    public Lifecycle Lifecycle { get; set; } = Lifecycle.Active;
    public string Alternates { get; set; } = "";
    public string Notes { get; set; } = "";
}

public sealed class Conversation
{
    public int Id { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public int? SupplierId { get; set; }
    public string With { get; set; } = "";
    public Channel Channel { get; set; } = Channel.Email;
    public string Summary { get; set; } = "";
    public DateTime? FollowUp { get; set; }
    public bool Done { get; set; }
}

/// <summary>A file in the vault, kept per design and revision, with every version ever checked in.</summary>
public sealed class DesignFile
{
    public int Id { get; set; }
    public int DesignId { get; set; }
    public string Revision { get; set; } = "A";
    public FileKind Kind { get; set; }
    public string Name { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTime Added { get; set; } = DateTime.Now;
    /// <summary>Who has it checked out (locked for editing); null when it's free.</summary>
    public string? CheckedOutBy { get; set; }
    public DateTime? CheckedOutAt { get; set; }
    public List<FileVersion> Versions { get; set; } = [];

    public FileVersion? Latest => Versions.Count == 0 ? null : Versions.MaxBy(v => v.Number);
}

public sealed class FileVersion
{
    public int Number { get; set; }
    /// <summary>Where the bytes are in blob storage.</summary>
    public string BlobKey { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public long Size { get; set; }
    public DateTime Uploaded { get; set; } = DateTime.Now;
    public string UploadedBy { get; set; } = "";
    public string Comment { get; set; } = "";
}

public sealed class DesignTask
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Owner { get; set; } = "";
    public DateTime? Start { get; set; }
    public DateTime? Due { get; set; }
    public int Pct { get; set; }
    public bool Milestone { get; set; }
}

public sealed class Build
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Today;
    public string Revision { get; set; } = "A";
    public int Qty { get; set; }
    public string Result { get; set; } = "";
    public string Issues { get; set; } = "";
}

public sealed class ChangeRequest
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Today;
    public string FromRev { get; set; } = "";
    public string ToRev { get; set; } = "";
    public string Reason { get; set; } = "";
    /// <summary>Draft, In review, Approved, Released or Rejected. Only an Approved request can release its revision.</summary>
    public string Status { get; set; } = ChangeStatus.Draft;
    /// <summary>Who must approve it. When every one has approved, the request becomes Approved (see <see cref="ChangeFlow"/>).</summary>
    public List<SignOff> SignOffs { get; set; } = [];
    /// <summary>Everything that happened to it, oldest first: who, when, what. Entries are only ever added.</summary>
    public List<AuditEntry> History { get; set; } = [];
}

/// <summary>One approval a change request needs: a role, optionally a named person, and their decision.</summary>
public sealed class SignOff
{
    /// <summary>What this approval stands for, e.g. "Engineering", "Test", "Manufacturing".</summary>
    public string Role { get; set; } = "";
    /// <summary>The person who must sign, as their sign-in display name; empty = anyone except the requester.</summary>
    public string Approver { get; set; } = "";
    public string Decision { get; set; } = SignOffDecision.Pending;
    /// <summary>Who actually signed, as signed in.</summary>
    public string SignedBy { get; set; } = "";
    public DateTime? SignedAt { get; set; }
    public string Comment { get; set; } = "";
}

public static class SignOffDecision
{
    public const string Pending = "Pending", Approved = "Approved", Rejected = "Rejected";
}

/// <summary>One line of a change request's history.</summary>
public sealed class AuditEntry
{
    public DateTime At { get; set; }
    public string By { get; set; } = "";
    /// <summary>Short name of what happened: Created, Submitted, Approved, Rejected, Reopened, Released, Edited.</summary>
    public string Action { get; set; } = "";
    public string Detail { get; set; } = "";
}

public static class ChangeStatus
{
    public const string Draft = "Draft", InReview = "In review", Approved = "Approved", Released = "Released", Rejected = "Rejected";
    /// <summary>The choices a person can set by hand; Released is set only by releasing.</summary>
    public static readonly string[] Editable = [Draft, InReview, Approved, Rejected];
}

/// <summary>A company you buy from, shared by every design.</summary>
public sealed class Supplier
{
    public int Id { get; set; }
    public string Company { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Website { get; set; } = "";
    public string Notes { get; set; } = "";
    public List<Contact> Contacts { get; set; } = [];
}

public sealed class Contact
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
}

/// <summary>A part in the shared library, used by any number of designs.</summary>
public sealed class Part
{
    public int Id { get; set; }
    /// <summary>Your own part number, e.g. "P-0012".</summary>
    public string Number { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public Lifecycle Lifecycle { get; set; } = Lifecycle.Active;
    public decimal UnitCost { get; set; }
    public int? LeadTimeWeeks { get; set; }
    public string Notes { get; set; } = "";
    public DateTime Updated { get; set; } = DateTime.Now;
    /// <summary>Approved manufacturer parts (the AML): the actual parts you may buy for this number.</summary>
    public List<ManufacturerPart> Sources { get; set; } = [];
    /// <summary>How the part appears in KiCad (symbol, footprint, value) when the library is used from KiCad.</summary>
    public KicadPartInfo Kicad { get; set; } = new();

    /// <summary>The source to buy from first: the preferred approved one, else the first approved, else the first.</summary>
    public ManufacturerPart? Preferred =>
        Sources.FirstOrDefault(s => s.Preferred && s.Approved) ?? Sources.FirstOrDefault(s => s.Approved) ?? Sources.FirstOrDefault();
}

public sealed class ManufacturerPart
{
    public string Manufacturer { get; set; } = "";
    public string Mpn { get; set; } = "";
    public int? SupplierId { get; set; }
    public string SupplierPart { get; set; } = "";
    public bool Approved { get; set; } = true;
    public bool Preferred { get; set; }
}

/// <summary>
/// A released revision, frozen. Nothing in a release changes after it is made: it records the BOM with each part's
/// values as they were, the requirements, and the exact file versions, so "what did Rev B use?" always has one answer.
/// </summary>
public sealed class Release
{
    public int Id { get; set; }
    public int DesignId { get; set; }
    public string Revision { get; set; } = "";
    public DateTime Released { get; set; } = DateTime.Now;
    public string ReleasedBy { get; set; } = "";
    /// <summary>The change request that approved it, e.g. "CR-1"; empty for a first release.</summary>
    public string ChangeNumber { get; set; } = "";
    public string Note { get; set; } = "";
    public ReleaseSnapshot Snapshot { get; set; } = new();
}

public sealed class ReleaseSnapshot
{
    public string Name { get; set; } = "";
    public Stage Stage { get; set; }
    public List<SnapBomLine> Bom { get; set; } = [];
    public List<Requirement> Requirements { get; set; } = [];
    public List<SnapFile> Files { get; set; } = [];
    public decimal UnitCost => Bom.Sum(b => b.Qty * b.UnitCost);
}

/// <summary>A BOM line with every value written out, as it stood at release.</summary>
public sealed record SnapBomLine(string RefDes, string PartNumber, string Mpn, string Manufacturer, string Description,
    int Qty, decimal UnitCost, string Supplier, int? LeadTimeWeeks, Lifecycle Lifecycle);

/// <summary>A file pinned to the exact version that was released.</summary>
public sealed record SnapFile(int FileId, FileKind Kind, string Name, int Version, string FileName, long Size);

public enum InterviewStatus { InProgress, Done }

/// <summary>One run of the "Create new requirement" wizard.</summary>
public sealed class Interview
{
    public int Id { get; set; }
    public DateTime Started { get; set; } = DateTime.Now;
    public DateTime? Finished { get; set; }
    public string By { get; set; } = "";
    public InterviewStatus Status { get; set; }
    /// <summary>The step the person was on, so an unfinished interview picks up where it stopped.</summary>
    public int Step { get; set; }
    public List<InterviewAnswer> Answers { get; set; } = [];
}

/// <summary>A wizard step as it was asked, and what was answered. The question text is stored, not just its key,
/// so the record still reads right if the wizard's wording changes later.</summary>
public sealed class InterviewAnswer
{
    public string StepKey { get; set; } = "";
    public string Section { get; set; } = "";
    public string Question { get; set; } = "";
    public string Answer { get; set; } = "";
}
