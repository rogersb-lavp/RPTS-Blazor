using Designs.Core;

namespace Designs.Tests;

public class TestingTests
{
    public const string Gtest = """
        <?xml version="1.0" encoding="UTF-8"?>
        <testsuites tests="4" failures="1" disabled="1" errors="0" time="0.01" timestamp="2026-12-21T10:00:00" name="AllTests">
          <testsuite name="Crc8" tests="4" failures="1" disabled="1" errors="0" time="0.01">
            <testcase name="HLR_001_ComputesKnownVector" status="run" result="completed" time="0" classname="Crc8" />
            <testcase name="LLR_002_TableMatchesPoly07" status="run" result="completed" time="0" classname="Crc8" />
            <testcase name="LLR_002_RejectsNullBuffer" status="run" result="completed" time="0" classname="Crc8">
              <failure message="Expected: false, actual: true" type=""><![CDATA[crc8_test.cpp:40]]></failure>
            </testcase>
            <testcase name="DISABLED_Slow" status="notrun" result="suppressed" time="0" classname="Crc8" />
          </testsuite>
        </testsuites>
        """;

    public const string Cobertura = """
        <?xml version="1.0" ?>
        <coverage line-rate="0.8" branch-rate="0.5" lines-covered="8" lines-valid="10" branches-covered="2" branches-valid="4" version="gcovr 7.2">
          <packages><package name="src"><classes>
            <class name="crc8_c" filename="src/crc8.c" line-rate="0.8" branch-rate="0.5">
              <lines>
                <line number="1" hits="3" branch="false"/>
                <line number="2" hits="0" branch="true" condition-coverage="50% (1/2)"/>
                <line number="3" hits="1" branch="true" condition-coverage="50% (1/2)"/>
              </lines>
            </class>
          </classes></package></packages>
        </coverage>
        """;

    private const string Trx = """
        <?xml version="1.0" encoding="utf-8"?>
        <TestRun id="1" xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">
          <Results>
            <UnitTestResult testId="a" testName="RoundTrip_HLR3" outcome="Passed" duration="00:00:00.012" />
            <UnitTestResult testId="b" testName="Rejects_bad_crc" outcome="Failed" duration="00:00:00.001"><Output><ErrorInfo><Message>boom</Message></ErrorInfo></Output></UnitTestResult>
          </Results>
          <TestDefinitions>
            <UnitTest id="a" name="RoundTrip_HLR3"><TestMethod className="P139.Tests.CodecTests, P139.Tests" name="RoundTrip_HLR3" /></UnitTest>
            <UnitTest id="b" name="Rejects_bad_crc"><TestMethod className="P139.Tests.CodecTests, P139.Tests" name="Rejects_bad_crc" /></UnitTest>
          </TestDefinitions>
        </TestRun>
        """;

    [Fact]
    public void Reads_googletest_junit()
    {
        var (run, p) = TestResults.Read("crc.xml", Gtest);
        Assert.Null(p);
        Assert.Equal((2, 1, 1), (run!.Passed, run.Failed, run.Skipped));
        Assert.Contains("Expected", run.Cases.Single(c => c.Outcome == TestOutcome.Failed).Message);
    }

    [Fact]
    public void Reads_trx()
    {
        var (run, p) = TestResults.Read("r.trx", Trx);
        Assert.Null(p);
        Assert.Equal("CodecTests", run!.Cases[0].Suite);
        Assert.Equal(1, run.Failed);
        Assert.Equal("boom", run.Cases[1].Message);
    }

    [Fact]
    public void Reads_cobertura()
    {
        var (run, p) = TestResults.Read("coverage.xml", Cobertura);
        Assert.Null(p);
        Assert.Equal(0.8, run!.Coverage!.LineRate, 6);
        Assert.Equal(0.5, run.Coverage.BranchRate!.Value, 6);
        Assert.Single(run.Coverage.Files);
    }

    [Fact]
    public void Refuses_other_files() => Assert.NotNull(TestResults.Read("x.xml", "<project/>").Problem);

    public static Design Do178()
    {
        var d = new Design { Kind = ProjectKind.Software, Software = new() { Standard = "DO-178C", Level = "B", CodingStandard = "MISRA C:2012" } };
        ReqTemplates.Apply(d, ReqTemplates.All.First(t => t.Key == "do178"));
        Ids.FillAll(d);
        int Doc(string prefix) => d.ReqNodes.First(n => n.Prefix == prefix).Id;
        d.Requirements.Add(new Requirement { Id = 1, Identifier = "SYS-001", DocId = Doc("SYS"), Text = "Packets shall be checked." });
        d.Requirements.Add(new Requirement { Id = 2, Identifier = "HLR-001", DocId = Doc("HLR"), Text = "The software shall compute CRC-8.", ParentIds = [1] });
        d.Requirements.Add(new Requirement { Id = 3, Identifier = "LLR-002", DocId = Doc("LLR"), Text = "CRC-8 shall use poly 0x07.", ParentIds = [2], Code = "src/crc8.c: crc8()" });
        d.Requirements.Add(new Requirement { Id = 4, Identifier = "LLR-003", DocId = Doc("LLR"), Text = "No parent, no code." });
        d.TestRuns.Add(TestResults.Read("crc.xml", Gtest).Run!);
        d.TestRuns.Add(TestResults.Read("cov.xml", Cobertura).Run!);
        return d;
    }

    [Fact]
    public void Links_tests_by_requirement_id_and_spots_robustness()
    {
        var d = Do178();
        var by = TestResults.ByRequirement(d);
        Assert.Single(by[2]);                               // HLR_001
        Assert.Equal(2, by[3].Count);                       // LLR_002 twice
        Assert.Single(by[3], x => x.Robust);                // RejectsNullBuffer
    }

    [Fact]
    public void Trace_finds_the_gaps()
    {
        var d = Do178();
        var rows = Certification.Trace(d).ToDictionary(r => r.Req.Identifier);
        Assert.Contains(TraceGap.NoRobustTest, rows["HLR-001"].Gaps);
        Assert.Contains(TraceGap.TestFails, rows["LLR-002"].Gaps);
        Assert.Contains(TraceGap.NoParent, rows["LLR-003"].Gaps);
        Assert.Contains(TraceGap.NoCode, rows["LLR-003"].Gaps);
        Assert.Contains(TraceGap.NoTest, rows["LLR-003"].Gaps);
        Assert.Empty(rows["SYS-001"].Gaps);
    }

    [Fact]
    public void Hand_links_win_over_names()
    {
        var d = Do178();
        d.TestLinks.Add(new TestLink { Test = "Crc8.HLR_001_ComputesKnownVector", Requirements = ["LLR-003"], Robust = true });
        var by = TestResults.ByRequirement(d);
        Assert.False(by.ContainsKey(2));
        Assert.True(by[4].Single().Robust);
    }

    [Fact]
    public void Level_b_needs_decision_not_mcdc()
    {
        var r = Certification.Rules("DO-178C", "B");
        Assert.True(r.Decision);
        Assert.False(r.Mcdc);
        var objs = Certification.Objectives(Do178());
        Assert.Contains(objs, o => o.Ref == "A-7.6" && o.Met == false);
        Assert.DoesNotContain(objs, o => o.Ref == "A-7.5");
        Assert.Contains("SYS-001", Certification.TraceCsv(Do178()));
    }
}
