namespace Designs.Web.Services;

/// <summary>What the file viewer can do with a file, from its name and kind.</summary>
public enum ViewAs { Image, Svg, Pdf, Gerber, Text, KicadNative, Model3D, None }

public static class FileTypes
{
    private static readonly HashSet<string> Images = [".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp", ".ico"];
    private static readonly HashSet<string> Texts =
    [
        ".txt", ".csv", ".tsv", ".md", ".json", ".xml", ".ini", ".cfg", ".conf", ".log", ".pos", ".rpt", ".net", ".xy",
        ".gcode", ".gco", ".scad", ".c", ".h", ".cpp", ".hpp", ".cc", ".cs", ".py", ".js", ".ts", ".ino", ".s", ".asm", ".ld", ".mk", ".cmake", ".yml", ".yaml", ".toml", ".sh", ".bat", ".ps1",
    ];
    private static readonly HashSet<string> GerberExt =
    [
        ".gbr", ".ger", ".pho", ".art", ".gtl", ".gbl", ".gto", ".gbo", ".gts", ".gbs", ".gtp", ".gbp", ".gko", ".gm1", ".gml", ".gpt", ".gpb",
        ".drl", ".xln", ".exc", ".ncd", ".drd", ".cmp", ".sol", ".stc", ".sts", ".plc", ".pls", ".oln", ".bor",
    ];
    private static readonly HashSet<string> Kicad = [".kicad_sch", ".kicad_pcb", ".sch", ".kicad_pro", ".kicad_sym", ".kicad_mod"];

    public static string Ext(string name) => Path.GetExtension(name).ToLowerInvariant();

    public static ViewAs For(string fileName, Designs.Core.FileKind kind)
    {
        var e = Ext(fileName);
        if (Images.Contains(e)) return ViewAs.Image;
        if (e == ".svg") return ViewAs.Svg;
        if (e == ".pdf") return ViewAs.Pdf;
        if (e is ".stl" or ".3mf" or ".obj") return ViewAs.Model3D;
        if (Kicad.Contains(e)) return ViewAs.KicadNative;
        if (GerberExt.Contains(e) || System.Text.RegularExpressions.Regex.IsMatch(e, @"^\.g\d+$|^\.gp\d+$|^\.gm\d+$")) return ViewAs.Gerber;
        if (e == ".zip" && kind is Designs.Core.FileKind.Gerber or Designs.Core.FileKind.Drill) return ViewAs.Gerber;
        if (e is ".txt" or ".nc" && kind == Designs.Core.FileKind.Drill) return ViewAs.Gerber;
        if (kind is Designs.Core.FileKind.Gerber && e is ".txt" or "") return ViewAs.Gerber;
        if (Texts.Contains(e)) return ViewAs.Text;
        return ViewAs.None;
    }

    /// <summary>The type to send so the browser shows the file in place.</summary>
    public static string InlineType(string fileName, string stored) => Ext(fileName) switch
    {
        ".pdf" => "application/pdf",
        ".svg" => "image/svg+xml",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        ".ico" => "image/x-icon",
        var e when Texts.Contains(e) || GerberExt.Contains(e) || Kicad.Contains(e) => "text/plain; charset=utf-8",
        _ => stored is { Length: > 0 } && !stored.Contains("html", StringComparison.OrdinalIgnoreCase) && !stored.Contains("xml", StringComparison.OrdinalIgnoreCase)
            ? stored : "application/octet-stream",
    };

    /// <summary>Types a browser would run script in if opened directly.</summary>
    public static bool NeedsSandbox(string type) =>
        type.Contains("svg", StringComparison.OrdinalIgnoreCase) || type.Contains("html", StringComparison.OrdinalIgnoreCase) || type.Contains("xml", StringComparison.OrdinalIgnoreCase);
}
