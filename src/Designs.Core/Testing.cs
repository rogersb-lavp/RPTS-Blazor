using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Designs.Core;

public enum TestOutcome { Passed, Failed, Skipped }

/// <summary>One imported set of results: a test run, a coverage report, or both.</summary>
public sealed class TestRun
{
    public int Id { get; set; }
    public DateTime Imported { get; set; } = DateTime.Now;
    public string ImportedBy { get; set; } = "";
    /// <summary>The file(s) it came from.</summary>
    public string Source { get; set; } = "";
    /// <summary>What produced it: "JUnit XML", "Visual Studio TRX", "Cobertura".</summary>
    public string Format { get; set; } = "";
    /// <summary>The version or commit it was run against, as typed or read from the file.</summary>
    public string Version { get; set; } = "";
    public List<TestCaseResult> Cases { get; set; } = [];
    public Coverage? Coverage { get; set; }
    public string Note { get; set; } = "";

    public int Passed => Cases.Count(c => c.Outcome == TestOutcome.Passed);
    public int Failed => Cases.Count(c => c.Outcome == TestOutcome.Failed);
    public int Skipped => Cases.Count(c => c.Outcome == TestOutcome.Skipped);
}

public sealed class TestCaseResult
{
    /// <summary>Suite or class, e.g. "Crc8Tests".</summary>
    public string Suite { get; set; } = "";
    public string Name { get; set; } = "";
    public TestOutcome Outcome { get; set; }
    public double Seconds { get; set; }
    public string Message { get; set; } = "";
    public string FullName => Suite.Length > 0 ? $"{Suite}.{Name}" : Name;
}

/// <summary>Structural coverage from a coverage report. Lines are statement coverage; branches are decision coverage.</summary>
public sealed class Coverage
{
    public double LineRate { get; set; }
    public double? BranchRate { get; set; }
    public int LinesValid { get; set; }
    public int LinesCovered { get; set; }
    public int BranchesValid { get; set; }
    public int BranchesCovered { get; set; }
    public List<FileCoverage> Files { get; set; } = [];
}

public sealed class FileCoverage
{
    public string File { get; set; } = "";
    public double LineRate { get; set; }
    public double? BranchRate { get; set; }
}

/// <summary>A test case's requirement links and robustness mark, set by hand (they win over what the name says).</summary>
public sealed class TestLink
{
    public int Id { get; set; }
    /// <summary>Suite.Name of the test case.</summary>
    public string Test { get; set; } = "";
    public List<string> Requirements { get; set; } = [];
    /// <summary>True for a robustness test (bad inputs, out-of-range values, failure modes); null to go by the name.</summary>
    public bool? Robust { get; set; }
}

/// <summary>Reads test results and coverage from the files test tools write, and ties tests to requirements.</summary>
public static partial class TestResults
{
    public const long MaxCases = 20000;

    /// <summary>The run read from one file, or a plain-words reason it couldn't be read.</summary>
    public static (TestRun? Run, string? Problem) Read(string fileName, string text)
    {
        XDocument x;
        try
        {
            using var r = XmlReader.Create(new StringReader(text), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            x = XDocument.Load(r);
        }
        catch (XmlException ex) { return (null, $"{fileName} isn't valid XML ({ex.Message.Split('.')[0]})."); }
        var root = x.Root!;
        var name = root.Name.LocalName;
        if (name is "testsuites" or "testsuite") return (Junit(root, fileName), null);
        if (name == "TestRun") return (Trx(root, fileName), null);
        if (name == "coverage" && root.Attribute("line-rate") is not null) return (Cobertura(root, fileName), null);
        return (null, $"{fileName} isn't a test result file this can read. Use JUnit XML (GoogleTest --gtest_output=xml, pytest --junitxml, most CI tools), a Visual Studio .trx, or a Cobertura coverage XML (gcovr --cobertura, coverlet).");
    }

    private static TestRun Junit(XElement root, string file)
    {
        var run = new TestRun { Source = file, Format = "JUnit XML" };
        foreach (var tc in root.DescendantsAndSelf().Where(e => e.Name.LocalName == "testcase").Take((int)MaxCases))
        {
            var suite = (string?)tc.Attribute("classname") ?? (string?)tc.Parent?.Attribute("name") ?? "";
            var fail = tc.Elements().FirstOrDefault(e => e.Name.LocalName is "failure" or "error");
            var skip = tc.Elements().Any(e => e.Name.LocalName == "skipped") || (string?)tc.Attribute("status") is "notrun" or "disabled" or "skipped" || (string?)tc.Attribute("result") == "skipped";
            run.Cases.Add(new TestCaseResult
            {
                Suite = suite, Name = (string?)tc.Attribute("name") ?? "",
                Outcome = fail is not null ? TestOutcome.Failed : skip ? TestOutcome.Skipped : TestOutcome.Passed,
                Seconds = Num((string?)tc.Attribute("time")),
                Message = Clip(fail is null ? "" : (string?)fail.Attribute("message") ?? fail.Value),
            });
        }
        run.Version = (string?)root.Attribute("timestamp") ?? "";
        return run;
    }

    private static TestRun Trx(XElement root, string file)
    {
        var run = new TestRun { Source = file, Format = "Visual Studio TRX" };
        var defs = root.Descendants().Where(e => e.Name.LocalName == "UnitTest")
            .ToDictionary(e => (string?)e.Attribute("id") ?? "", e => e.Descendants().FirstOrDefault(d => d.Name.LocalName == "TestMethod"));
        foreach (var r in root.Descendants().Where(e => e.Name.LocalName == "UnitTestResult").Take((int)MaxCases))
        {
            var outcome = (string?)r.Attribute("outcome") ?? "";
            var method = defs.GetValueOrDefault((string?)r.Attribute("testId") ?? "");
            var cls = (string?)method?.Attribute("className") ?? "";
            if (cls.Contains(',')) cls = cls[..cls.IndexOf(',')];
            var testName = (string?)r.Attribute("testName") ?? "";
            if (cls.Length > 0 && testName.StartsWith(cls + ".")) testName = testName[(cls.Length + 1)..];
            run.Cases.Add(new TestCaseResult
            {
                Suite = cls.Contains('.') ? cls[(cls.LastIndexOf('.') + 1)..] : cls, Name = testName,
                Outcome = outcome switch { "Passed" => TestOutcome.Passed, "Failed" or "Error" or "Timeout" or "Aborted" => TestOutcome.Failed, _ => TestOutcome.Skipped },
                Seconds = TimeSpan.TryParse((string?)r.Attribute("duration"), CultureInfo.InvariantCulture, out var t) ? t.TotalSeconds : 0,
                Message = Clip(r.Descendants().FirstOrDefault(e => e.Name.LocalName == "Message")?.Value ?? ""),
            });
        }
        return run;
    }

    private static TestRun Cobertura(XElement root, string file)
    {
        int I(string n) => int.TryParse((string?)root.Attribute(n), out var v) ? v : 0;
        var cov = new Coverage
        {
            LineRate = Num((string?)root.Attribute("line-rate")),
            LinesValid = I("lines-valid"), LinesCovered = I("lines-covered"),
            BranchesValid = I("branches-valid"), BranchesCovered = I("branches-covered"),
        };
        cov.BranchRate = cov.BranchesValid > 0 || Num((string?)root.Attribute("branch-rate")) > 0 ? Num((string?)root.Attribute("branch-rate")) : null;
        foreach (var g in root.Descendants().Where(e => e.Name.LocalName == "class").GroupBy(c => (string?)c.Attribute("filename") ?? "").Where(g => g.Key.Length > 0).Take(2000))
        {
            var lines = g.SelectMany(c => c.Descendants().Where(e => e.Name.LocalName == "line")).ToList();
            var hit = lines.Count(l => Num((string?)l.Attribute("hits")) > 0);
            var cond = lines.Select(l => Regex.Match((string?)l.Attribute("condition-coverage") ?? "", @"\((\d+)/(\d+)\)")).Where(m => m.Success).ToList();
            var bTot = cond.Sum(m => int.Parse(m.Groups[2].Value));
            cov.Files.Add(new FileCoverage
            {
                File = g.Key,
                LineRate = lines.Count == 0 ? Num((string?)g.First().Attribute("line-rate")) : (double)hit / lines.Count,
                BranchRate = bTot == 0 ? null : (double)cond.Sum(m => int.Parse(m.Groups[1].Value)) / bTot,
            });
        }
        cov.Files = [.. cov.Files.OrderBy(f => f.LineRate)];
        return new TestRun { Source = file, Format = "Cobertura", Coverage = cov };
    }

    /// <summary>Puts several files from one run together (e.g. a JUnit file and its coverage report).</summary>
    public static TestRun Merge(IReadOnlyList<TestRun> runs)
    {
        if (runs.Count == 1) return runs[0];
        return new TestRun
        {
            Source = string.Join(", ", runs.Select(r => r.Source)),
            Format = string.Join(" + ", runs.Select(r => r.Format).Distinct()),
            Cases = [.. runs.SelectMany(r => r.Cases)],
            Coverage = runs.Select(r => r.Coverage).LastOrDefault(c => c is not null),
            Version = runs.Select(r => r.Version).FirstOrDefault(v => v.Length > 0) ?? "",
        };
    }

    [GeneratedRegex(@"(robust|invalid|illegal|bad|abnormal|out_?of_?range|outofrange|overflow|underflow|boundary|malformed|corrupt|negative|fault|reject|null|empty|timeout|too_?(big|long|large|small))", RegexOptions.IgnoreCase)]
    private static partial Regex RobustWords();

    /// <summary>Whether a test is a robustness test: marked by hand, or its name says it feeds bad input or a failure.</summary>
    public static bool IsRobust(Design d, TestCaseResult c) =>
        Link(d, c)?.Robust ?? RobustWords().IsMatch(c.FullName);

    public static TestLink? Link(Design d, TestCaseResult c) =>
        d.TestLinks.FirstOrDefault(l => l.Test.Equals(c.FullName, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The requirements a test verifies: set by hand, or named in the test (HLR_012, LLR-3, "SYS001": the
    /// prefix and number of an existing requirement, written with -, _ or nothing between).
    /// </summary>
    public static List<Requirement> Verifies(Design d, TestCaseResult c)
    {
        if (Link(d, c) is { Requirements.Count: > 0 } l)
            return d.Requirements.Where(r => l.Requirements.Contains(r.Identifier, StringComparer.OrdinalIgnoreCase)).ToList();
        var text = c.FullName;
        return d.Requirements.Where(r => r.Identifier.Length > 0 && Mentions(text, r.Identifier)).ToList();
    }

    private static bool Mentions(string text, string id)
    {
        var m = Regex.Match(id, @"^([A-Za-z]+)[-_ ]?0*(\d+)$");
        if (!m.Success) return text.Contains(id, StringComparison.OrdinalIgnoreCase);
        return Regex.IsMatch(text, $@"(?<![A-Za-z]){Regex.Escape(m.Groups[1].Value)}[-_]?0*{m.Groups[2].Value}(?!\d)", RegexOptions.IgnoreCase);
    }

    /// <summary>Each requirement's tests in the newest run that has test cases, normal and robustness, with results.</summary>
    public static Dictionary<int, List<(TestCaseResult Case, bool Robust)>> ByRequirement(Design d)
    {
        var run = Latest(d);
        var map = new Dictionary<int, List<(TestCaseResult, bool)>>();
        if (run is null) return map;
        foreach (var c in run.Cases)
            foreach (var r in Verifies(d, c))
            {
                if (!map.TryGetValue(r.Id, out var list)) map[r.Id] = list = [];
                list.Add((c, IsRobust(d, c)));
            }
        return map;
    }

    public static TestRun? Latest(Design d) => d.TestRuns.LastOrDefault(r => r.Cases.Count > 0);
    public static Coverage? LatestCoverage(Design d) => d.TestRuns.LastOrDefault(r => r.Coverage is not null)?.Coverage;

    private static double Num(string? s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
    private static string Clip(string s) { s = s.Trim(); return s.Length > 600 ? s[..600] + "…" : s; }
}
