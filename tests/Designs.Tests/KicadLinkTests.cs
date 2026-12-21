using System.Xml.Linq;
using Designs.Core;

namespace Designs.Tests;

public class KicadLinkTests
{
    [Fact]
    public void Kicad_netlist_becomes_a_bom_the_import_reads()
    {
        var csv = KicadBom.FromNetlist(XDocument.Load(Path.Combine(AppContext.BaseDirectory, "kicad-bom-sample.xml")));
        var read = KicadBom.Read(csv);
        Assert.Empty(read.Problems);
        Assert.True(read.Lines.Count > 10);
        Assert.Contains(read.Lines, l => l.Refs.Count > 1);   // grouped, e.g. C1-C4
        Assert.DoesNotContain(read.Lines, l => l.RefText.StartsWith('#'));
    }

    [Theory]
    [InlineData("Resistors", "10k 1% 0603 resistor", "Device:R", "Resistor_SMD:R_0603_1608Metric", "10k")]
    [InlineData("Capacitors", "100nF 50V X7R 0402", "Device:C", "Capacitor_SMD:C_0402_1005Metric", "100nF")]
    [InlineData("Diodes", "Schottky diode 40V 1A", "Device:D_Schottky", "", "")]
    [InlineData("Capacitors", "Ceramic capacitors, assorted 0402", "Device:C", "Capacitor_SMD:C_0402_1005Metric", "")]
    public void Guesses_symbols_and_footprints(string cat, string desc, string sym, string fp, string val)
    {
        var g = KicadLib.Guess(new Part { Category = cat, Description = desc });
        Assert.Equal(sym, g.Symbol);
        Assert.Equal(fp, g.Footprint);
        Assert.Equal(val, g.Value);
    }

    [Fact]
    public void Set_values_win_and_obsolete_parts_are_left_out()
    {
        var p = new Part { Category = "Resistors", Description = "10k 0603 resistor", Kicad = new() { Symbol = "MyLib:R_Special" } };
        Assert.Equal("MyLib:R_Special", KicadLib.Effective(p).Symbol);
        Assert.True(KicadLib.Ready(p));
        p.Lifecycle = Lifecycle.Obsolete;
        Assert.False(KicadLib.Ready(p));
        Assert.False(KicadLib.Ready(new Part { Description = "Mystery box" }));
    }

    [Fact]
    public void Httplib_file_points_at_the_tracker()
    {
        var json = KicadLib.HttpLibFile("http://localhost:5341/kicad/v1/", "abc");
        Assert.Contains("\"REST_API\"", json);
        Assert.Contains("http://localhost:5341/kicad/v1/", json);
    }
}
