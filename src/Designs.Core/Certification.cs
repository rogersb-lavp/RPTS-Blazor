namespace Designs.Core;

public sealed record SafetyStandard(string Name, string Field, string[] Levels, string LevelName);

public sealed record LevelRules(string Level, string Failure, string Coverage, bool Statement, bool Decision, bool Mcdc, bool Robustness, bool Independence, int Objectives);

public enum TraceGap { None, NoParent, NoChildren, NoCode, NoTest, NoRobustTest, TestFails }

/// <summary>One requirement's row in the trace matrix: up to its parent, down to code and tests.</summary>
public sealed record TraceRow(Requirement Req, string Layer, List<Requirement> Parents, List<Requirement> Children, List<string> Code,
    List<TestCaseResult> Normal, List<TestCaseResult> Robust, List<TraceGap> Gaps);

public sealed record Objective(string Ref, string Text, bool? Met, string Evidence);

/// <summary>DO-178C and similar standards: levels, what each level asks for, the trace chain and its gaps.</summary>
public static class Certification
{
    public static readonly SafetyStandard[] Standards =
    [
        new("DO-178C", "Airborne software", ["A", "B", "C", "D", "E"], "Software level (DAL)"),
        new("DO-278A", "Ground and space air-traffic systems", ["AL1", "AL2", "AL3", "AL4", "AL5", "AL6"], "Assurance level"),
        new("IEC 62304", "Medical device software", ["A", "B", "C"], "Safety class"),
        new("ISO 26262", "Road vehicles", ["ASIL A", "ASIL B", "ASIL C", "ASIL D", "QM"], "ASIL"),
        new("IEC 61508", "Industrial functional safety", ["SIL 1", "SIL 2", "SIL 3", "SIL 4"], "SIL"),
        new("EN 50128", "Railway software", ["SIL 0", "SIL 1", "SIL 2", "SIL 3", "SIL 4"], "SIL"),
    ];

    public static readonly string[] CodingStandards = ["MISRA C:2012", "MISRA C++:2023", "AUTOSAR C++14", "SEI CERT C", "SEI CERT C++", "JSF AV C++", "Company standard"];
    public static readonly string[] TestFrameworks = ["GoogleTest", "Unity (C)", "CppUTest", "Catch2", "xUnit.net", "NUnit", "MSTest", "pytest", "VectorCAST (qualified)", "LDRA Testbed (qualified)", "Rapita RVS (qualified)", "Parasoft C/C++test (qualified)"];

    public static SafetyStandard? Find(string name) => Standards.FirstOrDefault(s => s.Name.Equals(name?.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>What DO-178C asks at each level (Annex A); other standards get the closest DO-178C reading.</summary>
    public static LevelRules Rules(string standard, string level)
    {
        var l = (level ?? "").Trim().ToUpperInvariant();
        var dal = standard.Trim().ToUpperInvariant() switch
        {
            "DO-178C" => l,
            "DO-278A" => l switch { "AL1" => "A", "AL2" => "B", "AL3" => "C", "AL4" or "AL5" => "D", _ => "E" },
            "ISO 26262" => l switch { "ASIL D" => "A", "ASIL C" => "B", "ASIL B" => "C", "ASIL A" => "D", _ => "E" },
            "IEC 61508" or "EN 50128" => l switch { "SIL 4" => "A", "SIL 3" => "B", "SIL 2" => "C", "SIL 1" => "D", _ => "E" },
            "IEC 62304" => l switch { "C" => "B", "B" => "C", _ => "D" },
            _ => l,
        };
        return dal switch
        {
            "A" => new("A", "Catastrophic", "MC/DC, decision and statement", true, true, true, true, true, 71),
            "B" => new("B", "Hazardous", "Decision and statement", true, true, false, true, true, 69),
            "C" => new("C", "Major", "Statement", true, false, false, true, false, 62),
            "D" => new("D", "Minor", "None required (requirements-based tests only)", false, false, false, false, false, 26),
            _ => new("E", "No safety effect", "None", false, false, false, false, false, 0),
        };
    }

    /// <summary>Which layer of the chain a requirement sits in, from its document's prefix.</summary>
    public static string Layer(Design d, Requirement r)
    {
        var prefix = d.ReqNodes.FirstOrDefault(n => n.Id == r.DocId)?.Prefix.ToUpperInvariant() ?? "";
        return prefix switch
        {
            "SYS" or "CUS" => "System",
            "HLR" or "SW" or "IF" or "PRF" => "High-level",
            "LLR" => "Low-level",
            "DER" => "Derived",
            "TC" or "SWT" => "Test case",
            "SCS" or "SDS" or "CSS" => "Standard",
            _ => "Other",
        };
    }

    public static string GapText(TraceGap g) => g switch
    {
        TraceGap.NoParent => "Not traced up to a parent",
        TraceGap.NoChildren => "No low-level requirements under it",
        TraceGap.NoCode => "No code linked",
        TraceGap.NoTest => "No test verifies it",
        TraceGap.NoRobustTest => "No robustness test",
        TraceGap.TestFails => "A test fails",
        _ => "",
    };

    /// <summary>The trace matrix with every gap the level makes a gap.</summary>
    public static List<TraceRow> Trace(Design d)
    {
        var rules = Rules(d.Software.Standard, d.Software.Level);
        var tests = TestResults.ByRequirement(d);
        var rows = new List<TraceRow>();
        foreach (var r in d.Requirements.OrderBy(r => r.Identifier, StringComparer.OrdinalIgnoreCase))
        {
            var layer = Layer(d, r);
            if (layer is "Test case" or "Standard") continue;
            var parents = d.Requirements.Where(p => r.ParentIds.Contains(p.Id)).ToList();
            var children = Reqs.Children(d, r.Id);
            var code = r.Code.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            var t = tests.GetValueOrDefault(r.Id) ?? [];
            var normal = t.Where(x => !x.Robust).Select(x => x.Case).ToList();
            var robust = t.Where(x => x.Robust).Select(x => x.Case).ToList();
            var gaps = new List<TraceGap>();
            if (layer is "High-level" or "Low-level" && parents.Count == 0) gaps.Add(TraceGap.NoParent);
            if (layer == "High-level" && children.Count == 0 && code.Count == 0) gaps.Add(TraceGap.NoChildren);
            if (layer is "Low-level" or "Derived" && code.Count == 0) gaps.Add(TraceGap.NoCode);
            if (layer is not "System" && normal.Count + robust.Count == 0) gaps.Add(TraceGap.NoTest);
            if (rules.Robustness && layer is "High-level" or "Low-level" or "Derived" && robust.Count == 0 && normal.Count > 0) gaps.Add(TraceGap.NoRobustTest);
            if (t.Any(x => x.Case.Outcome == TestOutcome.Failed)) gaps.Add(TraceGap.TestFails);
            rows.Add(new TraceRow(r, layer, parents, children, code, normal, robust, gaps));
        }
        return rows;
    }

    /// <summary>The DO-178C verification objectives the tracker can see evidence for, met or not.</summary>
    public static List<Objective> Objectives(Design d)
    {
        var rules = Rules(d.Software.Standard, d.Software.Level);
        var rows = Trace(d);
        var hlr = rows.Where(r => r.Layer == "High-level").ToList();
        var llr = rows.Where(r => r.Layer is "Low-level" or "Derived").ToList();
        var testable = rows.Where(r => r.Layer != "System").ToList();
        var run = TestResults.Latest(d);
        var cov = TestResults.LatestCoverage(d);
        string Of(int n, int of) => of == 0 ? "none yet" : $"{n} of {of}";
        bool? All(int n, int of) => of == 0 ? null : n == of;

        var list = new List<Objective>
        {
            new("A-2.1", "High-level requirements are developed", hlr.Count > 0 ? true : null, $"{hlr.Count} high-level requirements"),
            new("A-3.6", "High-level requirements trace to system requirements", All(hlr.Count(r => r.Parents.Count > 0), hlr.Count), Of(hlr.Count(r => r.Parents.Count > 0), hlr.Count) + " traced up"),
            new("A-2.4", "Low-level requirements are developed", llr.Count > 0 ? true : null, $"{llr.Count} low-level and derived requirements"),
            new("A-4.6", "Low-level requirements trace to high-level requirements", All(llr.Count(r => r.Parents.Count > 0 || r.Layer == "Derived"), llr.Count), Of(llr.Count(r => r.Parents.Count > 0 || r.Layer == "Derived"), llr.Count) + " traced up (derived ones go to the safety assessment)"),
            new("A-5.5", "Source code traces to low-level requirements", All(llr.Count(r => r.Code.Count > 0), llr.Count), Of(llr.Count(r => r.Code.Count > 0), llr.Count) + " have code linked"),
            new("A-5.3", $"Code complies with the coding standard{(d.Software.CodingStandard.Length > 0 ? $" ({d.Software.CodingStandard})" : "")}", d.Software.CodingStandard.Length > 0 ? null : false,
                d.Software.CodingStandard.Length > 0 ? "Attach the static analysis report on the Files tab" : "No coding standard chosen"),
            new("A-6.1/6.2", "Executable object code complies with high-level requirements (normal and robustness)", All(hlr.Count(r => r.Normal.Count > 0 && (!rules.Robustness || r.Robust.Count > 0)), hlr.Count),
                Of(hlr.Count(r => r.Normal.Count > 0), hlr.Count) + " tested" + (rules.Robustness ? $", {hlr.Count(r => r.Robust.Count > 0)} with robustness tests" : "")),
            new("A-6.3/6.4", "Executable object code complies with low-level requirements (normal and robustness)", All(llr.Count(r => r.Normal.Count > 0 && (!rules.Robustness || r.Robust.Count > 0)), llr.Count),
                Of(llr.Count(r => r.Normal.Count > 0), llr.Count) + " tested" + (rules.Robustness ? $", {llr.Count(r => r.Robust.Count > 0)} with robustness tests" : "")),
            new("A-7.2", "Test results are correct and discrepancies explained", run is null ? null : run.Failed == 0,
                run is null ? "No test results imported" : $"{run.Passed} passed, {run.Failed} failed, {run.Skipped} skipped ({run.Imported:MMM d})"),
            new("A-7.3/7.4", "Test coverage of requirements is achieved", All(testable.Count(r => r.Normal.Count + r.Robust.Count > 0), testable.Count), Of(testable.Count(r => r.Normal.Count + r.Robust.Count > 0), testable.Count) + " requirements tested"),
        };
        if (rules.Statement)
            list.Add(new("A-7.7", "Statement coverage is achieved", cov is null ? null : cov.LineRate >= 0.999, cov is null ? "No coverage report imported" : $"{cov.LineRate:P1} of lines run"));
        if (rules.Decision)
            list.Add(new("A-7.6", "Decision coverage is achieved", cov?.BranchRate is not { } br ? null : br >= 0.999, cov?.BranchRate is { } b ? $"{b:P1} of branches run" : "No branch coverage in the report"));
        if (rules.Mcdc)
            list.Add(new("A-7.5", "MC/DC coverage is achieved", null, "Needs a qualified MC/DC tool (VectorCAST, LDRA, Rapita); gcov can't measure it. Attach its report."));
        if (rules.Independence)
            list.Add(new("Independence", $"Verification done by someone other than the author (level {rules.Level})", null, "Record reviewers on the change requests' sign-offs"));
        return list;
    }

    /// <summary>The trace matrix as CSV, for the certification package.</summary>
    public static string TraceCsv(Design d)
    {
        static string C(string s) => s.Contains(',') || s.Contains('"') || s.Contains('\n') ? $"\"{s.Replace("\"", "\"\"")}\"" : s;
        var lines = new List<string> { "Requirement,Layer,Text,Traces up to,Traces down to,Code,Normal tests,Robustness tests,Result,Gaps" };
        foreach (var r in Trace(d))
        {
            var all = r.Normal.Concat(r.Robust).ToList();
            var result = all.Count == 0 ? "Not tested" : all.Any(c => c.Outcome == TestOutcome.Failed) ? "Fail" : all.All(c => c.Outcome == TestOutcome.Passed) ? "Pass" : "Partly run";
            lines.Add(string.Join(",", C(r.Req.Identifier), r.Layer, C(r.Req.Text), C(string.Join(" ", r.Parents.Select(p => p.Identifier))), C(string.Join(" ", r.Children.Select(p => p.Identifier))),
                C(string.Join("; ", r.Code)), C(string.Join("; ", r.Normal.Select(c => c.FullName))), C(string.Join("; ", r.Robust.Select(c => c.FullName))), result, C(string.Join("; ", r.Gaps.Select(GapText)))));
        }
        return string.Join("\n", lines) + "\n";
    }
}
