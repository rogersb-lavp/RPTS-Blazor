using Designs.Core;

namespace Designs.Tests;

public class AiQueryTests
{
    private static Design Sample()
    {
        var d = new Design { Id = 1, Number = "D-139", Name = "P139 node", Summary = "LoRa hazard beacon" };
        Reqs.Ensure(d);
        d.Requirements.Add(new Requirement { Id = 1, Identifier = "SYS-001", Text = "The node shall run from 9 to 16 V.", Target = "9-16 V" });
        d.Bom.Add(new BomLine { Id = 1, RefDes = "C1, C2", Description = "100 nF 0402", Qty = 2 });
        d.Bom.Add(new BomLine { Id = 2, RefDes = "U1", Description = "LDO 3.3 V", Mpn = "OLD123", Qty = 1 });
        return d;
    }

    [Fact]
    public void Query_has_the_design_and_the_answer_format()
    {
        var md = AiQuery.Build(Sample(), new AiQueryOptions { Topic = AiTopic.ReviewBom, Question = "Is U1 ok?" });
        Assert.Contains("D-139", md);
        Assert.Contains("SYS-001", md);
        Assert.Contains("OLD123", md);
        Assert.Contains("```dts-answer", md);
        Assert.Contains("Is U1 ok?", md);
    }

    private const string Reply = """
        Here's what I found. U1 is end of life.

        ```dts-answer
        {
          "dts_answer": 1,
          "design": "D-139",
          "summary": "Replace U1, add input protection.",
          "requirements": [ { "text": "The node shall survive reverse polarity.", "target": "-16 V", "priority": "Must", "parent": "SYS-001" } ],
          "requirement_changes": [ { "id": "SYS-001", "target": "9-16 V continuous", "why": "clearer" }, { "id": "NOPE-9", "target": "x" } ],
          "bom_changes": [
            { "action": "update", "refdes": "U1", "mpn": "AP2112K-3.3", "manufacturer": "Diodes Inc", "description": "LDO 3.3 V 600 mA", "why": "active part" },
            { "action": "add", "refdes": "D1", "description": "Schottky reverse-polarity diode", "qty": 1 },
            { "action": "remove", "refdes": "C9" },
          ],
          "tasks": [ { "name": "Bench test reverse polarity", "days": 2 } ],
          "notes": [ { "title": "Why", "body": "OLD123 is NRND." } ]
        }
        ```
        """;

    [Fact]
    public void Reads_the_block_and_plans_steps()
    {
        var (a, problem) = AiQuery.Parse(Reply);
        Assert.Null(problem);
        var d = Sample();
        var steps = AiQuery.Plan(d, a!, "me");
        Assert.Equal(8, steps.Count);
        Assert.Equal(2, steps.Count(s => s.Problem is not null));   // NOPE-9 and C9
        Assert.All(steps.Where(s => s.Problem is not null), s => Assert.False(s.Take));
    }

    [Fact]
    public void Applies_only_what_is_kept()
    {
        var (a, _) = AiQuery.Parse(Reply);
        var d = Sample();
        var steps = AiQuery.Plan(d, a!, "me");
        steps.First(s => s.Kind == "New task").Take = false;
        var n = AiQuery.Apply(d, steps, a!, AiTopic.ReviewBom, "me");
        Assert.Equal(5, n);
        var added = d.Requirements.Single(r => r.Identifier.StartsWith("AI-"));
        Assert.Equal([1], added.ParentIds);
        Assert.Equal("9-16 V continuous", d.Requirements.First(r => r.Identifier == "SYS-001").Target);
        Assert.Equal("AP2112K-3.3", d.Bom.First(b => b.RefDes == "U1").Mpn);
        Assert.Contains(d.Bom, b => b.RefDes == "D1");
        Assert.Empty(d.Tasks);
        Assert.Equal(2, d.Notes.Count);   // the AI's note and the summary note
        Assert.All(d.Requirements, r => Assert.NotEqual(0, r.Id));
    }

    [Theory]
    [InlineData("no block here")]
    [InlineData("```dts-answer\n{ not json\n```")]
    public void Explains_what_is_wrong(string reply) => Assert.NotNull(AiQuery.Parse(reply).Problem);

    [Fact]
    public void Takes_bare_json_too() => Assert.Null(AiQuery.Parse("""{ "dts_answer": 1, "summary": "x" }""").Problem);
}
