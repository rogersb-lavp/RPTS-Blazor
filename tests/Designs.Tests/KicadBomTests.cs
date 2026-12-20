using Designs.Core;

namespace Designs.Tests;

public class KicadBomTests
{
    // kicad-cli sch export bom (KiCad 8/9) default columns, grouped by value and footprint.
    private const string Grouped =
        "\"Refs\",\"Value\",\"Footprint\",\"Qty\",\"DNP\",\"MPN\",\"Manufacturer\"\n" +
        "\"C1,C2,C3,C4\",\"100n\",\"Capacitor_SMD:C_0603_1608Metric\",\"4\",\"\",\"GRM188R71C104KA01D\",\"Murata\"\n" +
        "\"R1,R2\",\"10k\",\"Resistor_SMD:R_0603_1608Metric\",\"2\",\"\",\"\",\"\"\n" +
        "\"R9\",\"0R\",\"Resistor_SMD:R_0603_1608Metric\",\"1\",\"DNP\",\"\",\"\"\n" +
        "\"U2\",\"RYLR896\",\"P139:REYAX_RYLR896\",\"1\",\"\",\"RYLR896\",\"REYAX\"\n";

    // The old bom_csv_grouped_by_value plugin (KiCad 5/6): preamble lines, then the header.
    private const string Legacy =
        "\"Source:\",\"/home/brad/p139/p139.sch\"\n\"Date:\",\"Sun 20 Dec 2026\"\n\"Tool:\",\"Eeschema 5.1.12\"\n\"Generator:\",\"bom_csv_grouped_by_value\"\n\"Component Count:\",\"5\"\n" +
        "\"Ref\",\"Qnty\",\"Value\",\"Cmp name\",\"Footprint\",\"Description\",\"Vendor\"\n" +
        "\"C1 C2 C3 \",\"3\",\"100n\",\"C\",\"Capacitor_SMD:C_0603\",\"Unpolarized capacitor\",\"\"\n" +
        "\"J1 \",\"1\",\"USB_C\",\"USB_C_Receptacle\",\"Connector_USB:USB_C\",\"USB 2.0 Type-C receptacle\",\"\"\n";

    [Fact]
    public void Reads_a_grouped_kicad_cli_export()
    {
        var r = KicadBom.Read(Grouped);
        Assert.Empty(r.Problems);
        Assert.Equal(4, r.Lines.Count);
        var caps = r.Lines.Single(l => l.Value == "100n");
        Assert.Equal(4, caps.Qty);
        Assert.Equal("C1-C4", caps.RefText);
        Assert.Equal("GRM188R71C104KA01D", caps.Mpn);
        Assert.Equal("Murata", caps.Manufacturer);
        Assert.True(r.Lines.Single(l => l.Value == "0R").Dnp);
        Assert.Equal(1, r.DnpCount);
        Assert.Equal("10k · R_0603_1608Metric", r.Lines.Single(l => l.Value == "10k").Text);
    }

    [Fact]
    public void Reads_the_old_plugin_format_with_its_preamble()
    {
        var r = KicadBom.Read(Legacy);
        Assert.Equal(2, r.Lines.Count);
        Assert.Equal("C1-C3", r.Lines[0].RefText);
        Assert.Equal(3, r.Lines[0].Qty);
        Assert.Equal("Unpolarized capacitor", r.Lines[0].Text);
        Assert.Equal("J1", r.Lines[1].RefText);
    }

    [Fact]
    public void Puts_one_per_row_exports_back_together_and_sorts_R2_before_R10()
    {
        var text = "Reference;Value;Footprint\nR10;10k;R_0603\nR2;10k;R_0603\nR3;10k;R_0603\nC1;1u;C_0805\n";
        var r = KicadBom.Read(text);
        Assert.Equal(2, r.Lines.Count);
        var res = r.Lines.Single(l => l.Value == "10k");
        Assert.Equal(3, res.Qty);
        Assert.Equal("R2, R3, R10", res.RefText);
    }

    [Fact]
    public void Tab_separated_with_quoted_commas_and_a_populate_column()
    {
        var text = "Designator\tComment\tDescription\tPopulate\nU1\tSTM32\t\"MCU, 32-bit, LQFP48\"\tyes\nTP1\tTP\tTest point\tno\n";
        var r = KicadBom.Read(text);
        Assert.Equal("MCU, 32-bit, LQFP48", r.Lines.Single(l => l.RefText == "U1").Description);
        Assert.True(r.Lines.Single(l => l.RefText == "TP1").Dnp);
        Assert.False(r.Lines.Single(l => l.RefText == "U1").Dnp);
    }

    [Fact]
    public void A_file_without_a_reference_column_says_so()
    {
        var r = KicadBom.Read("Value,Footprint\n10k,R_0603\n");
        Assert.Empty(r.Lines);
        Assert.Contains("No reference column", r.Problems.Single());
    }

    [Fact]
    public void Quantity_that_disagrees_with_the_references_is_reported()
    {
        var r = KicadBom.Read("Reference,Value,Qty\n\"R1,R2\",10k,3\n");
        Assert.Equal(3, r.Lines.Single().Qty);
        Assert.Contains("quantity says 3", r.Problems.Single());
    }

    [Theory]
    [InlineData("C4-C7", "C4,C5,C6,C7")]
    [InlineData("R1", "R1")]
    [InlineData("C4-7", "C4,C5,C6,C7")]
    public void Ranges_expand(string range, string expected) =>
        Assert.Equal(expected, string.Join(",", KicadBom.ExpandRange(range)));

    [Fact]
    public void Compacts_runs_of_three_or_more()
    {
        Assert.Equal("C1-C4, C7", KicadBom.CompactRefs(["C3", "C1", "C2", "C4", "C7"]));
        Assert.Equal("R1, R2", KicadBom.CompactRefs(["R2", "R1"]));
        Assert.Equal("C1-C4, J1", KicadBom.CompactRefs(["C1-C4", "J1"]));
    }

    private static (Design D, List<Part> Lib) P139()
    {
        var lib = new List<Part>
        {
            new() { Id = 3, Number = "P-0003", Description = "LoRa module", Sources = [new() { Manufacturer = "REYAX", Mpn = "RYLR896" }] },
            new() { Id = 7, Number = "P-0007", Description = "100 nF 0603", Sources = [new() { Manufacturer = "Murata", Mpn = "GRM188R71C104KA01D" }] },
        };
        var d = new Design
        {
            Bom =
            [
                new() { Id = 1, RefDes = "U1", Description = "STM32 development board (on hand)", Qty = 1 },
                new() { Id = 2, PartId = 3, RefDes = "U2", Qty = 1 },
                new() { Id = 3, RefDes = "C1, C2", Description = "100n", Qty = 2 },
                new() { Id = 5, RefDes = "FW1", PartId = 99, Qty = 1 },
                new() { Id = 6, RefDes = "", Description = "Enclosure screws", Qty = 4 },
            ],
        };
        return (d, lib);
    }

    [Fact]
    public void Plan_adds_updates_keeps_and_offers_removals()
    {
        var (d, lib) = P139();
        var lines = KicadBom.Read(Grouped).Lines.Where(l => !l.Dnp).ToList();
        var plan = KicadBom.Plan(d, lines, lib);

        var caps = plan.Single(s => s.From?.Value == "100n");
        Assert.Equal(BomImportKind.Update, caps.Kind);
        Assert.Same(lib[1], caps.Match);
        Assert.Contains(caps.Changes, c => c.StartsWith("refs C1, C2 → C1-C4"));
        Assert.Contains(caps.Changes, c => c == "qty 2 → 4");

        Assert.Equal(BomImportKind.Same, plan.Single(s => s.From?.Value == "RYLR896").Kind);
        Assert.Equal(BomImportKind.Add, plan.Single(s => s.From?.Value == "10k").Kind);

        var removals = plan.Where(s => s.Kind == BomImportKind.Remove).Select(s => s.Existing!.RefDes).ToList();
        Assert.Equal(["U1", "FW1"], removals); // the line with no refs is never offered
    }

    [Fact]
    public void Apply_keeps_unmatched_lines_unless_asked_and_links_library_parts()
    {
        var (d, lib) = P139();
        var plan = KicadBom.Plan(d, KicadBom.Read(Grouped).Lines.Where(l => !l.Dnp), lib);
        var (added, updated, removed) = KicadBom.Apply(d, plan, remove: false);
        Assert.Equal((1, 1, 0), (added, updated, removed));
        Assert.Equal(6, d.Bom.Count);
        var caps = d.Bom.Single(b => b.RefDes == "C1-C4");
        Assert.Equal(7, caps.PartId);
        Assert.Equal(4, caps.Qty);
        Assert.Equal("", caps.Description);
        var res = d.Bom.Single(b => b.RefDes == "R1, R2");
        Assert.Null(res.PartId);
        Assert.Equal("10k · R_0603_1608Metric", res.Description);
        Assert.Equal(7, res.Id); // a new id after the highest

        var (d2, _) = P139();
        KicadBom.Apply(d2, KicadBom.Plan(d2, KicadBom.Read(Grouped).Lines.Where(l => !l.Dnp), lib), remove: true);
        Assert.DoesNotContain(d2.Bom, b => b.RefDes is "U1" or "FW1");
        Assert.Contains(d2.Bom, b => b.Description == "Enclosure screws");
    }

    [Fact]
    public void Importing_the_same_file_twice_changes_nothing_the_second_time()
    {
        var (d, lib) = P139();
        var lines = KicadBom.Read(Grouped).Lines.Where(l => !l.Dnp).ToList();
        KicadBom.Apply(d, KicadBom.Plan(d, lines, lib), remove: true);
        var again = KicadBom.Plan(d, lines, lib);
        Assert.All(again, s => Assert.Equal(BomImportKind.Same, s.Kind));
    }
}
