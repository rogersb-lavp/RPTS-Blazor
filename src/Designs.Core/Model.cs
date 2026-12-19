namespace Designs.Core;

/// <summary>Where a design is in its life.</summary>
public enum Stage { Concept, Research, Schematic, Layout, Prototype, Test, Production, OnHold }

/// <summary>Whether a part is still made.</summary>
public enum Lifecycle { Active, NotForNewDesigns, Obsolete, Unknown }

public enum Channel { Email, Call, Meeting, Message }

public enum FileKind { Schematic, Gerber, Drill, BomExport, PickAndPlace, Cad3D, Firmware, Datasheet, TestReport, Other }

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
    public string Category { get; set; } = "";
    public string Text { get; set; } = "";
    /// <summary>The number or condition to meet, e.g. "9–16 V".</summary>
    public string Target { get; set; } = "";
    public bool Verified { get; set; }
    /// <summary>How it was shown to be met, e.g. "Build 2 bench test".</summary>
    public string VerifiedBy { get; set; } = "";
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
