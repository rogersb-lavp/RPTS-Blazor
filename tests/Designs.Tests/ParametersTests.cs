using Designs.Core;

namespace Designs.Tests;

public class ParametersTests
{
    private static Design WithParams(params (string Name, string Expr)[] ps) => new()
    {
        Parameters = ps.Select((p, i) => new Parameter { Id = i + 1, Name = p.Name, Expr = p.Expr }).ToList(),
    };

    [Theory]
    [InlineData("3.3", 3.3)]
    [InlineData("500m", 0.5)]
    [InlineData("4.7k", 4700)]
    [InlineData("4k7", 4700)]
    [InlineData("2.2u", 2.2e-6)]
    [InlineData("1e-3", 0.001)]
    [InlineData("12V", 12)]
    [InlineData("180mA", 0.18)]
    [InlineData("1,200", 1200)]
    public void Reads_numbers_with_prefixes(string text, double want) =>
        Assert.Equal(want, Parameters.ParseNumber(text)!.Value, 9);

    [Fact]
    public void Formulas_use_other_parameters_in_any_order()
    {
        var d = WithParams(("P", "=V * I"), ("V", "12"), ("I", "180m"), ("Margin", "=round((2.5 - P) / 2.5 * 100, 1)"));
        var v = Parameters.Evaluate(d);
        Assert.Equal(2.16, v["P"].Value!.Value, 9);
        Assert.Equal(13.6, v["Margin"].Value!.Value, 9);
    }

    [Fact]
    public void Loops_and_bad_names_give_errors_not_crashes()
    {
        var d = WithParams(("A", "=B + 1"), ("B", "=A * 2"), ("C", "=Nope + 1"), ("D", "=2 *"), ("E", "abc"));
        var v = Parameters.Evaluate(d);
        Assert.Contains("itself", v["A"].Error);
        Assert.Contains("Nope", v["C"].Error);
        Assert.NotNull(v["D"].Error);
        Assert.NotNull(v["E"].Error);
    }

    [Fact]
    public void Checks_pass_and_fail_and_follow_a_change()
    {
        var d = WithParams(("V", "12"), ("I", "180m"), ("P", "=V*I"));
        var r = new Requirement { Identifier = "PWR-001", Check = new ReqCheck { Param = "P", Op = CheckOp.AtMost, Limit = "2.5" } };
        d.Requirements.Add(r);
        Assert.Equal(CheckState.Pass, Parameters.Check(r.Check, Parameters.Evaluate(d), d).State);
        d.Parameters.First(p => p.Name == "I").Expr = "250m";   // 3 W now
        Assert.Equal(CheckState.Fail, Parameters.Check(r.Check, Parameters.Evaluate(d), d).State);
        Assert.Single(Parameters.UsedBy(d, "I"));
    }

    [Fact]
    public void Between_and_equal_with_tolerance()
    {
        var d = WithParams(("V", "12"));
        var v = Parameters.Evaluate(d);
        Assert.Equal(CheckState.Pass, Parameters.Check(new ReqCheck { Param = "V", Op = CheckOp.Between, Limit = "9", Limit2 = "16" }, v, d).State);
        Assert.Equal(CheckState.Fail, Parameters.Check(new ReqCheck { Param = "V", Op = CheckOp.Between, Limit = "13", Limit2 = "16" }, v, d).State);
        Assert.Equal(CheckState.Pass, Parameters.Check(new ReqCheck { Param = "V", Op = CheckOp.Equal, Limit = "12.1", TolerancePct = 1 }, v, d).State);
        Assert.Equal(CheckState.NoValue, Parameters.Check(new ReqCheck { Param = "X", Op = CheckOp.AtMost, Limit = "1" }, v, d).State);
    }

    [Fact]
    public void Builtins_come_from_the_design()
    {
        var d = WithParams(("Per", "=bom_cost / 2"));
        d.Bom.Add(new BomLine { Qty = 2, UnitCost = 1.5m });
        Assert.Equal(1.5, Parameters.Evaluate(d)["Per"].Value!.Value, 9);
    }

    [Theory]
    [InlineData("https://github.com/rogersb-lavp/RPTS-Blazor", "rogersb-lavp", "RPTS-Blazor")]
    [InlineData("rogersb-lavp/P139PacketGenerator", "rogersb-lavp", "P139PacketGenerator")]
    [InlineData("git@github.com:a/b.git", "a", "b")]
    [InlineData("https://github.com/a/b/tree/main", "a", "b")]
    [InlineData("https://github.com/rogersb-lavp/RPTS-Blazor?tab=readme-ov-file", "rogersb-lavp", "RPTS-Blazor")]
    [InlineData("  https://github.com/rogersb-lavp/RPTS-Blazor/  ", "rogersb-lavp", "RPTS-Blazor")]
    [InlineData("github.com/rogersb-lavp/P139PacketGenerator#readme", "rogersb-lavp", "P139PacketGenerator")]
    public void Reads_github_repos(string text, string owner, string repo)
    {
        var r = SoftwareCatalog.ParseRepo(text);
        Assert.Equal((owner, repo), r!.Value);
    }

    [Fact]
    public void Explains_one_name_and_reads_the_branch()
    {
        Assert.Contains("only one name", SoftwareCatalog.ReadRepo("https://github.com/rogersb-lavp").Problem);
        Assert.Contains("only one name", SoftwareCatalog.ReadRepo("RPTS-Blazor").Problem);
        Assert.Equal("telemetry-blazor", SoftwareCatalog.ReadRepo("https://github.com/rogersb-lavp/P139PacketGenerator/tree/telemetry-blazor").Branch);
    }

    [Fact]
    public void Rejects_non_repos() => Assert.Null(SoftwareCatalog.ParseRepo("https://example.com/a/b"));
}
