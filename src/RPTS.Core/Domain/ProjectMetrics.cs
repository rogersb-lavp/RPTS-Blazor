using RPTS.Core.Entities;

namespace RPTS.Core.Domain;

public enum Health { NotStarted, OnTrack, Watch, AtRisk, Overdue, Completed, Pending }

/// <summary>
/// Progress figures for one project. The formulas follow the MVC app's Executive Summary
/// (ExecReportsController.DataExcel) and project website (KYSPR11423Controller):
///   % work  = Σ round(task effort × task % complete)
///   % funds = round(Σ expended ÷ Σ budgeted × 100)
///   % time  = (as-of − start) ÷ (scheduled end − start) × 100
/// One fix: the website computed % time from DateTime.Now but often showed 0%; here it is
/// computed the same way for every page, as of a chosen date.
/// </summary>
public sealed record ProjectMetrics
{
    public DateTime AsOf { get; init; }
    public DateTime? Start { get; init; }
    public DateTime? ScheduledEnd { get; init; }
    public DateTime? ActualEnd { get; init; }
    public double TimeElapsedPct { get; init; }
    public double WorkPct { get; init; }
    public double FundsPct { get; init; }
    public decimal TotalBudget { get; init; }
    public decimal TotalSpent { get; init; }
    public double TotalEffort { get; init; }
    public int TaskCount { get; init; }
    public int TasksBehind { get; init; }
    public int TasksDone { get; init; }
    public int MilestoneCount { get; init; }
    public int MilestonesDone { get; init; }
    public bool PastCompletion { get; init; }
    public int DaysPastSchedule { get; init; }
    public int? DaysRemaining { get; init; }
    public Health Health { get; init; }
    public string Status { get; init; } = "";
    public bool IsActive => Status.Equals("Active", StringComparison.OrdinalIgnoreCase);
    public bool EffortMismatch => TotalEffort > 0 && Math.Abs(TotalEffort - 100) > 0.5;
    public double WorkVsTime => WorkPct - TimeElapsedPct;
    public double WorkVsFunds => WorkPct - FundsPct;
    public decimal Remaining => TotalBudget - TotalSpent;

    public static ProjectMetrics For(ProjReport p, DateTime? asOf = null)
    {
        var date = (asOf ?? DateTime.Today).Date;
        var start = Parse.Date(p.StartDate);
        var end = Parse.Date(p.SchEndDate);
        var actualEnd = Parse.Date(p.ActualEndDate);
        var status = (p.CurrentStatus ?? "").Trim();
        var completed = status.Contains("Completed", StringComparison.OrdinalIgnoreCase);

        double timePct = 0;
        if (start is { } s && end is { } e && e > s)
        {
            var stop = completed && actualEnd is { } ae ? ae : date;
            timePct = Math.Max(0, (stop - s).TotalDays / (e - s).TotalDays * 100);
        }

        double work = 0, effortTotal = 0;
        int taskCount = 0, behind = 0, done = 0;
        foreach (var t in Slots.Tasks.Rows(p))
        {
            taskCount++;
            var pct = Parse.Number(t["pct"]);
            var effort = Parse.Number(t["effort"]);
            effortTotal += effort;
            if (pct > 0) work += Math.Round(effort * (pct / 100));
            if (pct >= 100) { done++; continue; }
            if (Parse.IsYes(t["behind"])) { behind++; continue; }
            if (Parse.Date(t["due"]) is { } due && due <= date && !completed) behind++;
        }

        decimal budget = 0, spent = 0;
        foreach (var b in Slots.Budget.Rows(p))
        {
            budget += Parse.Money(b["budgeted"]);
            spent += Parse.Money(b["spent"]);
        }
        var funds = budget > 0 && spent > 0 ? Math.Round((double)(spent / budget) * 100) : 0;

        var ms = Slots.Milestones.Rows(p);
        var msDone = ms.Count(m => Parse.IsYes(m["completed"]));

        var past = !completed && end is { } se && se < date;
        var daysPast = end is { } se2 ? (int)(date - se2).TotalDays : 0;

        Health health;
        if (completed) health = Health.Completed;
        else if (status.Equals("Pending", StringComparison.OrdinalIgnoreCase)) health = Health.Pending;
        else if (past) health = Health.Overdue;
        else if (start is { } st && st > date) health = Health.NotStarted;
        else if (behind > 0 || (taskCount > 0 && work + 25 < timePct)) health = Health.AtRisk;
        else if (taskCount > 0 && work + 10 < timePct) health = Health.Watch;
        else health = Health.OnTrack;

        return new ProjectMetrics
        {
            AsOf = date,
            Start = start,
            ScheduledEnd = end,
            ActualEnd = actualEnd,
            TimeElapsedPct = Math.Round(timePct),
            WorkPct = work,
            FundsPct = funds,
            TotalBudget = budget,
            TotalSpent = spent,
            TotalEffort = effortTotal,
            TaskCount = taskCount,
            TasksBehind = behind,
            TasksDone = done,
            MilestoneCount = ms.Count,
            MilestonesDone = msDone,
            PastCompletion = past,
            DaysPastSchedule = daysPast,
            DaysRemaining = end is { } e3 && !completed ? (int)(e3 - date).TotalDays : null,
            Health = health,
            Status = status,
        };
    }
}

public static class HealthText
{
    public static string Label(this Health h) => h switch
    {
        Health.NotStarted => "Not started",
        Health.OnTrack => "On track",
        Health.Watch => "Watch",
        Health.AtRisk => "At risk",
        Health.Overdue => "Past end date",
        Health.Completed => "Completed",
        Health.Pending => "Pending",
        _ => h.ToString(),
    };

    public static string Css(this Health h) => h switch
    {
        Health.OnTrack => "ok",
        Health.Watch => "watch",
        Health.AtRisk => "risk",
        Health.Overdue => "late",
        Health.Completed => "done",
        Health.Pending => "pending",
        _ => "idle",
    };

    /// <summary>Colour of the kit's progress bar (&lt;Road&gt;) for this health.</summary>
    public static string RoadTone(this Health h) => h switch
    {
        Health.AtRisk => "risk",
        Health.Overdue => "late",
        Health.Completed => "done",
        _ => "",
    };
}
