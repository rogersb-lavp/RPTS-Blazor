using System.Collections.Concurrent;
using System.Reflection;
using RPTS.Core.Entities;

namespace RPTS.Core.Domain;

/// <summary>
/// The live RPTS table stores repeating data in numbered columns (Task 1..10, FY 1..7, …).
/// The schema must not change, so the app presents each numbered group as a list of rows
/// that read and write those same columns. Rows are compacted on save so they stay 1..n,
/// matching how the MVC app's "Delete" buttons shuffled values up.
/// </summary>
public sealed class SlotGroup
{
    public string Key { get; }
    public string Title { get; }
    public int Capacity { get; }
    public IReadOnlyList<SlotField> Fields { get; }

    public SlotGroup(string key, string title, int capacity, params SlotField[] fields)
    {
        Key = key; Title = title; Capacity = capacity; Fields = fields;
    }

    public SlotField this[string fieldKey] => Fields.First(f => f.Key == fieldKey);

    /// <summary>All slots (1..Capacity) as row objects, including empty ones.</summary>
    public IEnumerable<SlotRow> AllRows(ProjReport p) => Enumerable.Range(1, Capacity).Select(i => new SlotRow(this, p, i));

    /// <summary>Rows that hold any value.</summary>
    public List<SlotRow> Rows(ProjReport p) => AllRows(p).Where(r => !r.IsEmpty).ToList();

    public int Count(ProjReport p) => AllRows(p).Count(r => !r.IsEmpty);

    /// <summary>First empty slot, or null when the group is full.</summary>
    public SlotRow? NextFree(ProjReport p) => AllRows(p).FirstOrDefault(r => r.IsEmpty);

    /// <summary>Clears a slot and moves later rows up one place.</summary>
    public void RemoveAt(ProjReport p, int index)
    {
        for (var i = index; i < Capacity; i++)
            foreach (var f in Fields) f.Set(p, i, f.Get(p, i + 1));
        foreach (var f in Fields) f.Set(p, Capacity, f.Kind == SlotKind.Bool ? false : null);
    }

    /// <summary>Moves a row up (toward slot 1) by swapping with the previous slot.</summary>
    public void MoveUp(ProjReport p, int index)
    {
        if (index <= 1) return;
        foreach (var f in Fields)
        {
            var a = f.Get(p, index - 1);
            f.Set(p, index - 1, f.Get(p, index));
            f.Set(p, index, a);
        }
    }

    /// <summary>Packs non-empty rows into slots 1..n, keeping their order.</summary>
    public void Compact(ProjReport p)
    {
        var values = AllRows(p).Where(r => !r.IsEmpty)
            .Select(r => Fields.Select(f => f.Get(p, r.Index)).ToArray()).ToList();
        for (var i = 1; i <= Capacity; i++)
        {
            var row = i <= values.Count ? values[i - 1] : null;
            for (var k = 0; k < Fields.Count; k++)
                Fields[k].Set(p, i, row?[k] ?? (Fields[k].Kind == SlotKind.Bool ? false : null));
        }
    }
}

public enum SlotKind { Text, LongText, Date, Money, Percent, YesNo, Bool, Person, Url, Year }

public sealed class SlotField
{
    private static readonly ConcurrentDictionary<string, PropertyInfo?> Cache = new();
    private readonly Func<int, string> _column;

    public string Key { get; }
    public string Label { get; }
    public SlotKind Kind { get; }
    /// <summary>Whether a value in this field alone makes a row "non-empty".</summary>
    public bool Defines { get; }

    public SlotField(string key, string label, SlotKind kind, Func<int, string> column, bool defines = true)
    {
        Key = key; Label = label; Kind = kind; _column = column; Defines = defines;
    }

    public string Column(int index) => _column(index);

    private static PropertyInfo? Prop(string column) =>
        Cache.GetOrAdd(column, c => typeof(ProjReport).GetProperty(c, BindingFlags.Public | BindingFlags.Instance));

    public bool Exists(int index) => Prop(Column(index)) is not null;

    public object? Get(ProjReport p, int index) => Prop(Column(index))?.GetValue(p);

    public void Set(ProjReport p, int index, object? value)
    {
        var prop = Prop(Column(index));
        if (prop is null) return;
        if (prop.PropertyType == typeof(bool) || prop.PropertyType == typeof(bool?)) prop.SetValue(p, value is true);
        else prop.SetValue(p, value is string s && string.IsNullOrWhiteSpace(s) ? null : value?.ToString());
    }

    public string? GetText(ProjReport p, int index) => Get(p, index)?.ToString();
}

public sealed class SlotRow
{
    public SlotGroup Group { get; }
    public ProjReport Project { get; }
    public int Index { get; }

    public SlotRow(SlotGroup group, ProjReport project, int index)
    {
        Group = group; Project = project; Index = index;
    }

    public string? this[string fieldKey]
    {
        get => Group[fieldKey].GetText(Project, Index);
        set => Group[fieldKey].Set(Project, Index, value);
    }

    public bool IsEmpty => Group.Fields.Where(f => f.Defines && f.Kind != SlotKind.Bool)
        .All(f => string.IsNullOrWhiteSpace(f.GetText(Project, Index)));
}

/// <summary>Every numbered group in the RPTS table.</summary>
public static class Slots
{
    public static readonly SlotGroup Objectives = new("objectives", "Project objectives", 7,
        new SlotField("text", "Objective", SlotKind.LongText, i => $"ProjectObjective{i}"));

    public static readonly SlotGroup Accounts = new("accounts", "UK account numbers", 5,
        new SlotField("number", "UK account number", SlotKind.Text, i => $"UKAccountNumber{i}"),
        new SlotField("active", "Active", SlotKind.Bool, i => $"UKAcct{i}Active", defines: false));

    public static readonly SlotGroup FundingStrips = new("funding", "Funding strips", 5,
        new SlotField("strip", "Funding strip", SlotKind.Text, i => $"ProjFundingStrip{i}"),
        new SlotField("active", "Active", SlotKind.Bool, i => $"ProjFunding{i}Active", defines: false));

    public static readonly SlotGroup Budget = new("budget", "Budget by fiscal year", 7,
        new SlotField("fy", "Fiscal year", SlotKind.Year, i => $"PBFiscalYr{i}"),
        new SlotField("budgeted", "Budgeted", SlotKind.Money, i => $"PBBudgetedAmt{i}"),
        new SlotField("spent", "Actual expended", SlotKind.Money, i => $"PBActualExpended{i}"));

    public static readonly SlotGroup Tasks = new("tasks", "Task breakdown", 10,
        new SlotField("name", "Task", SlotKind.LongText, i => $"PTBTaskName{i}"),
        new SlotField("start", "Scheduled start", SlotKind.Date, i => $"PTBSchedStartDate{i}"),
        new SlotField("due", "Scheduled completion", SlotKind.Date, i => $"PTBschedCompleteDate{i}"),
        new SlotField("done", "Actual completion", SlotKind.Date, i => $"PTBActualCompletedate{i}", defines: false),
        new SlotField("pct", "% complete", SlotKind.Percent, i => $"PTBPercentComplete{i}", defines: false),
        new SlotField("effort", "% of total effort", SlotKind.Percent, i => $"PTBpercentEffort{i}", defines: false),
        new SlotField("budget", "% of budget", SlotKind.Percent, i => $"PTBpercentBudget{i}", defines: false),
        new SlotField("behind", "Behind schedule?", SlotKind.YesNo, i => $"PTBBehindSchedule{i}", defines: false),
        new SlotField("status", "Status", SlotKind.Text, i => $"PTBStatus{i}", defines: false),
        new SlotField("comments", "Comments", SlotKind.LongText, i => $"PTBComments{i}", defines: false));

    public static readonly SlotGroup Milestones = new("milestones", "Milestones", 8,
        new SlotField("desc", "Milestone", SlotKind.LongText, i => $"PMDescription{i}"),
        new SlotField("scheduled", "Scheduled", SlotKind.Date, i => $"PMScheduledDate{i}"),
        new SlotField("actual", "Actual", SlotKind.Date, i => $"PMActualDate{i}", defines: false),
        new SlotField("completed", "Completed?", SlotKind.YesNo, i => $"PMCompleted{i}", defines: false),
        new SlotField("deliverable", "Also a deliverable?", SlotKind.YesNo, i => $"PMalsoDeliverable{i}", defines: false),
        new SlotField("comments", "Comments", SlotKind.LongText, i => $"PMComments{i}", defines: false));

    public static readonly SlotGroup Revisions = new("revisions", "Revisions to work plan", 7,
        new SlotField("date", "Date approved", SlotKind.Date, i => $"RWPRevisionDate{i}"),
        new SlotField("desc", "Revision", SlotKind.LongText, i => $"RWPDescription{i}"),
        new SlotField("funds", "Funds added?", SlotKind.YesNo, i => $"RWPFundsAdded{i}", defines: false),
        new SlotField("time", "Time extension?", SlotKind.YesNo, i => $"RWPTimeExtension{i}", defines: false),
        new SlotField("by", "Approved by", SlotKind.Person, i => $"RWPWorkPlanAprby{i}", defines: false));

    public static readonly SlotGroup Comments = new("comments", "Comments and updates", 12,
        new SlotField("date", "Date", SlotKind.Date, i => $"OPCDate{i}"),
        new SlotField("text", "Comment / update", SlotKind.LongText, i => $"OPCCommentUpdate{i}"));

    public static readonly SlotGroup Implementation = new("implementation", "Implementation record", 6,
        new SlotField("date", "Date implemented", SlotKind.Date, i => $"IRDateofImplement{i}"),
        new SlotField("desc", "Description", SlotKind.LongText, i => $"IRDescriptionofImpl{i}"),
        new SlotField("cost", "Cost", SlotKind.Money, i => $"IRCostofImplement{i}", defines: false),
        new SlotField("value", "Value", SlotKind.Money, i => $"IRValueofImplement{i}", defines: false));

    public static readonly SlotGroup Monthly = new("monthly", "Monthly reports", 4,
        new SlotField("title", "Title", SlotKind.Text, i => $"mTitle{i}"),
        new SlotField("date", "Date", SlotKind.Date, i => i == 1 ? "mDate" : $"mDate{i}"),
        new SlotField("report", "Report", SlotKind.LongText, i => $"mReport{i}"));

    public static readonly SlotGroup Documents = new("documents", "Document links", 30,
        new SlotField("url", "Link", SlotKind.Url, i => $"docLink{i}"),
        new SlotField("desc", "Description", SlotKind.Text, i => $"docDescr{i}"));

    public static readonly SlotGroup Images = new("images", "Website images", 8,
        new SlotField("url", "Image link", SlotKind.Url, i => $"imgWeb{i}"),
        new SlotField("desc", "Caption", SlotKind.Text, i => $"imgWeb{i}Desc"));

    public static readonly IReadOnlyList<SlotGroup> All =
        [Objectives, Accounts, FundingStrips, Budget, Tasks, Milestones, Revisions, Comments, Implementation, Monthly, Documents, Images];

    /// <summary>Compacts every group so rows sit in slots 1..n (call before saving).</summary>
    public static void CompactAll(ProjReport p)
    {
        foreach (var g in All) g.Compact(p);
    }
}
