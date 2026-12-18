using RPTS.Core.Entities;

namespace RPTS.Core.Domain;

/// <summary>One row of the "Executive Summary of QPRs" workbook.</summary>
public sealed record ExecSummaryRow
{
    public int Id { get; init; }
    public string ProjectNumber { get; init; } = "";
    public string ProjectType { get; init; } = "";
    public string ProjectName { get; init; } = "";
    public string PI { get; init; } = "";
    public string Program { get; init; } = "";
    public DateTime? StartDate { get; init; }
    public DateTime? ScheduledEnd { get; init; }
    public string Status { get; init; } = "";
    public DateTime? ActualEnd { get; init; }
    public DateTime QuarterEnding { get; init; }
    public decimal TotalBudget { get; init; }
    public decimal TotalExpended { get; init; }
    public bool PastCompletion { get; init; }
    public double DaysPastSchedule { get; init; }
    public int TasksBehind { get; init; }
    /// <summary>Fractions (0.45 = 45%), as written to the workbook.</summary>
    public double PctTime { get; init; }
    public double PctWork { get; init; }
    public double PctFunding { get; init; }
    public double WorkVsTime { get; init; }
    public double WorkVsFunding { get; init; }
}

/// <summary>
/// Port of ExecReportsController.DataExcel's per-project calculation.
/// A project is included when it has a Quarter Ending date no more than 89 days before the report date
/// (that is, it reported for the quarter being summarised).
/// Differences from the MVC code, both fixes:
///  * The MVC code also flagged "past completion" for any project scheduled to end before 9/30/2016
///    (a hard-coded test date). Here "past completion" uses only the quarter-ending date.
///  * Percentages are written as numbers, so the 0% cell format applies in Excel.
/// </summary>
public static class ExecutiveSummary
{
    public const int IncludeWindowDays = 89;

    public static List<ExecSummaryRow> Compute(IEnumerable<ProjReport> projects, DateTime reportDate)
    {
        var rows = new List<ExecSummaryRow>();
        foreach (var p in projects)
        {
            if (Parse.Date(p.QtrEnding) is not { } qtr) continue;
            if ((reportDate.Date - qtr).TotalDays > IncludeWindowDays) continue;

            var start = Parse.Date(p.StartDate);
            var end = Parse.Date(p.SchEndDate);
            var status = p.CurrentStatus?.Trim() ?? "";

            // % work: Σ round(effort × complete).
            double work = 0;
            int behind = 0;
            foreach (var t in Slots.Tasks.AllRows(p))
            {
                var name = t["name"] ?? "";
                var pctText = t["pct"];
                var pct = Parse.Number(pctText);
                var effort = Parse.Number(t["effort"]);
                if (pct > 0) work += Math.Round(effort * (pct / 100));

                if (name.Length > 4 && (pctText ?? "").Trim() != "100")
                {
                    if ((t["behind"] ?? "").Contains("Yes", StringComparison.OrdinalIgnoreCase)) behind++;
                    else if (Parse.Date(t["due"]) is { } due && due <= qtr) behind++;
                }
            }

            decimal budget = 0, spent = 0;
            foreach (var b in Slots.Budget.AllRows(p))
            {
                budget += Parse.Money(b["budgeted"]);
                spent += Parse.Money(b["spent"]);
            }
            var funds = spent == 0 || budget == 0 ? 0 : Math.Round((double)(spent / budget) * 100);

            double pctTime = 0, timeX100 = 0;
            if (start is { } s && end is { } e && (e - s).TotalDays != 0)
            {
                pctTime = (qtr - s).TotalDays / (e - s).TotalDays;
                timeX100 = pctTime * 100;
            }

            var completed = status.Contains("Completed", StringComparison.OrdinalIgnoreCase);
            rows.Add(new ExecSummaryRow
            {
                Id = p.ID,
                ProjectNumber = p.ProjType is null ? "NA" : p.ProjNumber ?? "",
                ProjectType = p.ProjType ?? "",
                ProjectName = p.ProjName ?? "",
                PI = p.NamePI ?? "",
                Program = p.programCategory ?? "",
                StartDate = start,
                ScheduledEnd = end,
                Status = status,
                ActualEnd = Parse.Date(p.ActualEndDate),
                QuarterEnding = qtr,
                TotalBudget = budget,
                TotalExpended = Math.Round(spent),
                PastCompletion = !completed && end is { } pe && pe < qtr,
                DaysPastSchedule = end is { } de ? (qtr - de).TotalDays : 0,
                TasksBehind = behind,
                PctTime = pctTime,
                PctWork = work / 100,
                PctFunding = funds / 100,
                WorkVsTime = (work - timeX100) / 100,
                WorkVsFunding = (work - funds) / 100,
            });
        }
        return rows.OrderBy(r => r.ProjectNumber, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
