namespace Designs.Core;

/// <summary>Where a design is in its life.</summary>
public enum Stage { Concept, Research, Schematic, Layout, Prototype, Test, Production, OnHold }

/// <summary>Whether a part is still made.</summary>
public enum Lifecycle { Active, NotForNewDesigns, Obsolete, Unknown }

public enum Channel { Email, Call, Meeting, Message }

public enum FileKind { Schematic, Gerber, Drill, BomExport, PickAndPlace, Cad3D, Firmware, Datasheet, TestReport, Other }

/// <summary>
/// Something being designed and built (a board, a module, a device). Everything about it lives inside it:
/// notes, requirements, the BOM, conversations, files, tasks, builds and changes.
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
    public List<DesignFile> Files { get; set; } = [];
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

public sealed class BomLine
{
    public int Id { get; set; }
    /// <summary>Reference designators, e.g. "C1, C4-C7".</summary>
    public string RefDes { get; set; } = "";
    /// <summary>Manufacturer part number.</summary>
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

public sealed class DesignFile
{
    public int Id { get; set; }
    public string Revision { get; set; } = "A";
    public FileKind Kind { get; set; }
    public string Name { get; set; } = "";
    public DateTime Added { get; set; } = DateTime.Today;
    public string Note { get; set; } = "";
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
    public string Status { get; set; } = "Open";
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
