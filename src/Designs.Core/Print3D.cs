namespace Designs.Core;

/// <summary>What a 3D part is made with and how it's printed.</summary>
public sealed class PrintProfile
{
    /// <summary>Where it's modeled, e.g. "FreeCAD".</summary>
    public string CadTool { get; set; } = "";
    public string Slicer { get; set; } = "";
    public string Printer { get; set; } = "";
    public string Material { get; set; } = "";
    public string Color { get; set; } = "";
    public string Nozzle { get; set; } = "0.4 mm";
    public string LayerHeight { get; set; } = "0.2 mm";
    public string Infill { get; set; } = "20%";
    public string Supports { get; set; } = "None";
    /// <summary>What it does, what it fits, sizes that matter.</summary>
    public string Purpose { get; set; } = "";
    public int Copies { get; set; } = 1;
    /// <summary>Print time and filament from the slicer, for the record.</summary>
    public string PrintTime { get; set; } = "";
    public string FilamentGrams { get; set; } = "";
    /// <summary>A hardware design it belongs to (an enclosure for a board, say).</summary>
    public int? ForDesignId { get; set; }
}

public sealed record Material(string Name, string Note);

/// <summary>The choices offered for a 3D part. Anything can still be typed by hand.</summary>
public static class PrintCatalog
{
    public static readonly string[] CadTools = ["FreeCAD", "Fusion (Autodesk)", "Onshape", "Tinkercad", "OpenSCAD", "Blender", "SolidWorks", "SketchUp", "KiCad (enclosure from the board)"];
    public static readonly string[] Slicers = ["PrusaSlicer", "OrcaSlicer", "Bambu Studio", "UltiMaker Cura", "SuperSlicer", "Simplify3D", "Chitubox (resin)", "Lychee (resin)"];
    public static readonly string[] Printers = ["Prusa MK4 / MK4S", "Prusa Mini", "Prusa Core One", "Bambu Lab X1 / P1S", "Bambu Lab A1 / A1 mini", "Creality Ender 3", "Creality K1", "Voron (Klipper)", "Elegoo Neptune", "Anycubic Kobra", "Elegoo / Anycubic resin printer", "Print service (JLCPCB, Craftcloud…)"];
    public static readonly Material[] Materials =
    [
        new("PLA", "Easiest to print; stiff; softens near 55 °C. Fine for brackets, prototypes, indoor parts."),
        new("PETG", "Tougher than PLA, handles heat to about 75 °C and some outdoor use. Good for enclosures."),
        new("ABS", "Heat to about 95 °C; needs an enclosed printer and ventilation (fumes)."),
        new("ASA", "Like ABS but UV-resistant: the pick for outdoor or in-car parts. Enclosed printer, ventilation."),
        new("TPU", "Flexible and rubbery: gaskets, bumpers, cable strain reliefs. Print slowly."),
        new("Nylon (PA)", "Very tough, wear-resistant; must be dried; enclosed printer."),
        new("PC (polycarbonate)", "Strong and heat-resistant to about 110 °C; hard to print."),
        new("CF-filled (PLA-CF, PETG-CF, PA-CF)", "Stiff and light; needs a hardened nozzle."),
        new("Standard resin", "Fine detail on a resin printer; brittle; wear gloves, cure under UV."),
        new("Tough / ABS-like resin", "Resin with better impact strength."),
    ];
    public static readonly string[] Supports = ["None", "Touching the build plate only", "Everywhere", "Tree / organic"];

    /// <summary>File types hobbyists use, and what each is for.</summary>
    public static readonly (string Ext, string What)[] Formats =
    [
        (".FCStd", "FreeCAD's own file: the editable model with its history."),
        (".step / .stp", "The standard for sharing exact CAD models between tools."),
        (".stl", "The classic print file: a triangle mesh, no units or colors. Every slicer reads it."),
        (".3mf", "The modern print file: mesh plus units, colors and print settings; preferred by PrusaSlicer, Bambu, Orca, Cura."),
        (".obj", "A mesh with optional colors and textures."),
        (".scad", "OpenSCAD's model as code."),
        (".f3d / .blend", "Fusion and Blender's own files."),
        (".gcode / .bgcode", "The sliced print job: the printer's step-by-step instructions."),
    ];
}
