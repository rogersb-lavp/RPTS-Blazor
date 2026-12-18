using RPTS.Core.Domain;
using RPTS.Core.Entities;

namespace RPTS.Core.Demo;

/// <summary>Fictional sample data. Names, numbers and amounts are invented.</summary>
public static class DemoData
{
    private static readonly (string First, string Last, string Role)[] PeopleSeed =
    [
        ("Dana", "Whitfield", "PI"), ("Marcus", "Okafor", "PI"), ("Priya", "Raman", "PI"), ("Elliot", "Brandt", "PI"),
        ("Sofia", "Delgado", "PI"), ("Gavin", "Tran", "PI"), ("Helen", "Marsh", "PI"), ("Owen", "Kessler", "PI"),
        ("Rachel", "Nguyen", "SAC"), ("Tom", "Ballard", "SAC"), ("Lena", "Fischer", "SAC"), ("Victor", "Hale", "SAC"),
        ("Grace", "Albright", "SAC"), ("Nate", "Corbin", "SAC"), ("Iris", "Pope", "FHWA"), ("Caleb", "Stone", "FHWA"),
    ];

    public static List<RptsUser> People()
    {
        var id = 1;
        return PeopleSeed.Select(p => new RptsUser
        {
            ID = id++,
            FirstName = p.First,
            LastName = p.Last,
            Name = $"{p.First} {p.Last}",
            Email = $"{p.First.ToLowerInvariant()}.{p.Last.ToLowerInvariant()}@example.edu",
            // The demo "pi" sign-in is Dana Whitfield.
            LinkBlueID = p.Last == "Whitfield" ? "pi" : (p.First[..1] + p.Last).ToLowerInvariant(),
            Roles = p.Role,
            Permissions = p.Role == "PI" ? "Edit own projects" : "View",
        }).ToList();
    }

    private static readonly (string Type, string Number, string Name, string Category)[] ProjectSeed =
    [
        ("SPR", "25-701", "Corrosion Monitoring of Weathering Steel Girders", "Structures"),
        ("SPR", "25-702", "Drone-Based Bridge Deck Delamination Survey", "Bridge Preservation"),
        ("SPR", "25-703", "Balanced Mix Design Field Validation", "Pavements and Materials"),
        ("SPR", "25-704", "Rural Roadway Departure Countermeasures", "Traffic-Safety"),
        ("SPR", "26-705", "Work Zone Queue Warning Evaluation", "ITS"),
        ("SPR", "26-706", "Culvert Inspection Data Modernization", "Structures"),
        ("SPR", "26-707", "Recycled Asphalt Shingles in Surface Mixes", "Pavements and Materials"),
        ("SPR", "26-708", "Right-of-Way Acquisition Timeline Study", "Project Development"),
        ("SPR", "26-709", "Snow and Ice Brine Optimization", "Other"),
        ("SPR", "26-710", "Pedestrian Hybrid Beacon Effectiveness", "Traffic-Safety"),
        ("SPR", "26-711", "LiDAR Asset Inventory for Guardrail", "Planning"),
        ("SPR", "27-712", "Electric Vehicle Charging Corridor Planning", "Emerging Vehicle Technologies"),
        ("SPR", "27-713", "Geotechnical Data Portal Phase 2", "Project Development"),
        ("SPR", "27-714", "Concrete Overlay Bond Performance", "Pavements and Materials"),
        ("RSF", "88", "Roadside Inspection Station Upgrades", "CV Technology-Policy"),
        ("RSF", "89", "Commercial Vehicle Credential Data Quality", "CV Technology-Policy"),
        ("RSF", "90", "Truck Parking Availability Signs", "CV Technology-Policy"),
        ("LTAP", "2026", "Local Technical Assistance Program 2026", "Technology Transfer"),
        ("LTAP", "2027", "Local Technical Assistance Program 2027", "Technology Transfer"),
        ("FRT", "214", "Pavement Friction Testing Program", "Pavements and Materials"),
        ("KHIT", "115", "Highway Safety Data Dashboard", "Traffic-Safety"),
        ("OHS", "31", "Maintenance Crew Heat Stress Study", "Occupational Safety-Health"),
        ("PL", "42", "Freight Network Resilience Measures", "Planning"),
        ("ADM", "9", "Research Program Administration", "Research Program Mgmt"),
        ("SPR", "24-690", "Bridge Joint Replacement Practices", "Bridge Preservation"),
        ("SPR", "24-691", "Traffic Signal Retiming Benefits", "ITS"),
    ];

    private static readonly string[] TaskNames =
    [
        "Literature review and survey of state DOT practice",
        "Develop data collection plan and site selection",
        "Field data collection, phase 1",
        "Laboratory testing and analysis",
        "Field data collection, phase 2",
        "Statistical analysis and model development",
        "Draft guidance and specifications",
        "Final report and implementation plan",
    ];

    public static List<ProjReport> Projects(DateTime today)
    {
        var rnd = new Random(42);
        var pis = PeopleSeed.Where(p => p.Role == "PI").Select(p => $"{p.First} {p.Last}").ToArray();
        var sacs = PeopleSeed.Where(p => p.Role == "SAC").Select(p => $"{p.First} {p.Last}").ToArray();
        var fhwa = PeopleSeed.Where(p => p.Role == "FHWA").Select(p => $"{p.First} {p.Last}").ToArray();
        var list = new List<ProjReport>();
        var id = 100;
        var qtrEnd = Parse.LastCompletedQuarterEnd(today);

        for (var n = 0; n < ProjectSeed.Length; n++)
        {
            var s = ProjectSeed[n];
            // Most active projects are mid-stream; a few have run past their end date.
            var status = n switch
            {
                22 or 23 => "Pending",
                24 or 25 => "Completed",
                _ => "Active",
            };
            var months = rnd.Next(14, 36);
            var end = status switch
            {
                "Completed" => today.AddDays(-rnd.Next(60, 300)),
                "Pending" => today.AddMonths(rnd.Next(26, 30)),
                _ => n % 7 == 3 ? today.AddDays(-rnd.Next(20, 140)) : today.AddDays(rnd.Next(25, 620)),
            };
            var start = end.AddMonths(-months);
            if (status == "Pending") start = today.AddMonths(rnd.Next(1, 4));
            if (status == "Active" && start > today.AddMonths(-2)) start = today.AddMonths(-rnd.Next(2, 6));

            var p = new ProjReport
            {
                ID = id++,
                ProjType = s.Type,
                ProjNumber = s.Number,
                ProjName = s.Name,
                programCategory = s.Category,
                ProjEntity = "KTC",
                CurrentStatus = status,
                StartDate = Parse.DateText(start),
                SchEndDate = Parse.DateText(end),
                ActualEndDate = status == "Completed" ? Parse.DateText(end.AddDays(rnd.Next(-20, 40))) : null,
                DateApproved = Parse.DateText(start.AddDays(-30)),
                NamePI = n % 3 == 0 ? pis[0] : pis[rnd.Next(pis.Length)],
                NameSACchair = sacs[rnd.Next(sacs.Length)],
                FHWAName = s.Type == "SPR" ? fhwa[rnd.Next(fhwa.Length)] : null,
                CoPI = rnd.Next(3) == 0 ? pis[rnd.Next(pis.Length)] : null,
                QtrEnding = status == "Active" ? Parse.DateText(rnd.Next(5) == 0 ? qtrEnd.AddMonths(-3) : qtrEnd) : null,
                DateLastChanged = today.AddDays(-rnd.Next(1, 60)).ToString("MM/dd/yyyy HH:mm:ss"),
                FinalReportFlag = "No",
                ProjMatch = rnd.Next(4) == 0 ? "Yes" : "No",
                txtProjectDescr = $"This study addresses {s.Name.ToLowerInvariant()} for the Kentucky Transportation Cabinet. " +
                                  "It reviews current practice, collects field and laboratory data, and delivers guidance the Cabinet can put into use.",
                ProjWEBDescription = $"Research on {s.Name.ToLowerInvariant()}.",
                txtBackgrProbStatement = "Current practice varies across districts and lacks performance data to guide decisions.",
                ProjectObjective1 = "Document current practice and performance.",
                ProjectObjective2 = "Develop recommendations and specifications ready for implementation.",
                UKAccountNumber1 = $"30481{rnd.Next(10000, 99999)}",
                UKAcct1Active = true,
                ProjFundingStrip1 = $"FD{rnd.Next(100, 999)}-{rnd.Next(1000, 9999)}",
                ProjFunding1Active = true,
                WorkAccomplishedandProblsEnc = status == "Active" ? "Field data collection continued at three sites; preliminary analysis is under way." : null,
                ExplforTasksBehindSch = null,
                BilledthisQtr = status == "Active" ? rnd.Next(8, 60).ToString() + "000" : null,
            };
            if (p.NamePI == p.CoPI) p.CoPI = null;
            static string Mail(string? name) => name is null ? "" : name.ToLowerInvariant().Replace(' ', '.') + "@example.edu";
            p.NamePIemail = Mail(p.NamePI);
            p.NameSACemail = Mail(p.NameSACchair);
            p.NameFHWAemail = p.FHWAName is null ? null : Mail(p.FHWAName);

            // Budget by fiscal year (July–June).
            var total = rnd.Next(6, 40) * 10_000m;
            var years = Math.Max(1, (int)Math.Ceiling(months / 12.0));
            var fy0 = start.Month >= 7 ? start.Year + 1 : start.Year;
            var elapsed = Math.Clamp((today - start).TotalDays / Math.Max(1, (end - start).TotalDays), 0, 1);
            var burn = status == "Completed" ? 0.97 : elapsed * (0.75 + rnd.NextDouble() * 0.5);
            for (var y = 1; y <= Math.Min(years, 7); y++)
            {
                var share = Math.Round(total / years, 0);
                var spentShare = y <= Math.Ceiling(years * elapsed) ? share * (decimal)Math.Min(1, burn * years - (y - 1)) : 0;
                Slots.Budget["fy"].Set(p, y, (fy0 + y - 1).ToString());
                Slots.Budget["budgeted"].Set(p, y, share.ToString("0"));
                Slots.Budget["spent"].Set(p, y, Math.Max(0, Math.Round(spentShare, 0)).ToString("0"));
            }

            // Tasks spread across the schedule.
            var taskCount = rnd.Next(4, 8);
            var effortLeft = 100;
            var lag = rnd.NextDouble() < 0.3 ? 0.25 : 0.0; // some projects run behind
            for (var t = 1; t <= taskCount; t++)
            {
                var ts = start.AddDays((end - start).TotalDays * (t - 1) / taskCount);
                var te = start.AddDays((end - start).TotalDays * t / taskCount);
                var effort = t == taskCount ? effortLeft : Math.Min(effortLeft, 100 / taskCount);
                effortLeft -= effort;
                var progress = status == "Completed" ? 1.0 :
                    Math.Clamp(((today - ts).TotalDays / Math.Max(1, (te - ts).TotalDays)) - lag, 0, 1);
                var pct = (int)(Math.Round(progress * 20) * 5);
                var row = Slots.Tasks.AllRows(p).ElementAt(t - 1);
                row["name"] = TaskNames[(t - 1) % TaskNames.Length];
                row["start"] = Parse.DateText(ts);
                row["due"] = Parse.DateText(te);
                row["pct"] = pct.ToString();
                row["effort"] = effort.ToString();
                row["budget"] = effort.ToString();
                row["behind"] = pct < 100 && te < today ? "Yes" : "No";
                if (pct >= 100) row["done"] = Parse.DateText(te.AddDays(rnd.Next(-10, 20)));
            }

            // Milestones.
            string[] ms = ["Kick-off meeting with SAC", "Interim report", "Draft final report", "Final report"];
            for (var m = 1; m <= ms.Length; m++)
            {
                var due = start.AddDays((end - start).TotalDays * m / ms.Length);
                var row = Slots.Milestones.AllRows(p).ElementAt(m - 1);
                row["desc"] = ms[m - 1];
                row["scheduled"] = Parse.DateText(due);
                var done = status == "Completed" || due < today.AddDays(-30);
                row["completed"] = done ? "Yes" : "No";
                row["deliverable"] = m >= 2 ? "Yes" : "No";
                if (done) row["actual"] = Parse.DateText(due.AddDays(rnd.Next(-5, 25)));
            }

            if (rnd.Next(3) == 0)
            {
                p.RWPRevisionDate1 = Parse.DateText(start.AddMonths(8));
                p.RWPDescription1 = "No-cost time extension of six months to complete field testing.";
                p.RWPTimeExtension1 = "Yes";
                p.RWPFundsAdded1 = "No";
                p.RWPWorkPlanAprby1 = p.NameSACchair;
            }
            p.OPCDate1 = Parse.DateText(today.AddDays(-rnd.Next(5, 80)));
            p.OPCCommentUpdate1 = "SAC meeting held; the committee approved the data collection plan.";
            p.docLink1 = "https://uknowledge.uky.edu/ktc_researchreports/";
            p.docDescr1 = "KTC research reports (UKnowledge)";
            list.Add(p);
        }
        return list;
    }
}
