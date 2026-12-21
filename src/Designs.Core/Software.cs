namespace Designs.Core;

/// <summary>What a software-only project is: how it's built, what it builds into, and where its code lives.</summary>
public sealed class SoftwareProfile
{
    /// <summary>The IDE or toolchain, e.g. "Visual Studio".</summary>
    public string Toolchain { get; set; } = "";
    public string Language { get; set; } = "";
    /// <summary>Framework or runtime, e.g. ".NET 10", "Blazor Server", "Arduino AVR core".</summary>
    public string Framework { get; set; } = "";
    /// <summary>What it is when it's done, e.g. "Installable desktop app (WinForms)".</summary>
    public string Output { get; set; } = "";
    /// <summary>Where it runs, e.g. "Windows 11", "Azure App Service", "Arduino Uno".</summary>
    public string RunsOn { get; set; } = "";
    /// <summary>What it's built on, e.g. "Visual Studio 2026 on Windows 11", "GitHub Actions".</summary>
    public string BuildsOn { get; set; } = "";
    /// <summary>What it does.</summary>
    public string Purpose { get; set; } = "";
    /// <summary>What it needs: hardware, services, access, libraries, people.</summary>
    public string Needs { get; set; } = "";
    /// <summary>The GitHub repo, as https://github.com/owner/name or owner/name.</summary>
    public string RepoUrl { get; set; } = "";
    public string Branch { get; set; } = "main";
    public string BuildCommand { get; set; } = "";
    public string RunCommand { get; set; } = "";
    /// <summary>A hardware design it runs on or talks to, if any.</summary>
    public int? HardwareDesignId { get; set; }
    /// <summary>The safety standard it's built to, e.g. "DO-178C"; empty for none.</summary>
    public string Standard { get; set; } = "";
    /// <summary>The software level under that standard, e.g. "A" (DO-178C DAL A–E).</summary>
    public string Level { get; set; } = "";
    /// <summary>The coding standard, e.g. "MISRA C:2012".</summary>
    public string CodingStandard { get; set; } = "";
    /// <summary>The unit test framework, e.g. "GoogleTest".</summary>
    public string TestFramework { get; set; } = "";
}

public sealed record Toolchain(string Name, string[] Languages, string[] Outputs, string[] RunsOn);

/// <summary>The choices offered in the software project wizard. Anything can still be typed in by hand.</summary>
public static class SoftwareCatalog
{
    private static readonly string[] DesktopOuts = ["Installable desktop app (WinForms)", "Installable desktop app (WPF)", "Installable desktop app (WinUI / MAUI)", "Console / command-line tool", "Windows service"];
    private static readonly string[] WebOuts = ["Hosted web app", "Web API / service", "Static website"];
    private static readonly string[] LibOuts = ["Library / package (NuGet, npm, pip…)"];
    private static readonly string[] FirmwareOuts = ["Firmware uploaded over USB cable", "Firmware uploaded with a programmer (JTAG/SWD/ISP)", "Firmware updated over the air"];
    private static readonly string[] Pcs = ["Windows 10/11", "Linux", "macOS"];
    private static readonly string[] Cloud = ["Azure App Service", "AWS", "On-premises server (IIS)", "Docker container"];

    public static readonly Toolchain[] Toolchains =
    [
        new("Visual Studio", ["C#", "C++", "VB.NET", "F#", "Python", "TypeScript"], [.. DesktopOuts, .. WebOuts, .. LibOuts], [.. Pcs, .. Cloud]),
        new("Visual Studio Code", ["TypeScript", "JavaScript", "Python", "C#", "C++", "C", "Rust", "Go", "Java"], [.. WebOuts, "Console / command-line tool", .. LibOuts, "Installable desktop app (Electron)", .. FirmwareOuts], [.. Pcs, .. Cloud, "Web browser"]),
        new("Arduino IDE", ["Arduino C++", "C"], FirmwareOuts, ["Arduino Uno", "Arduino Mega", "Arduino Nano", "ESP32", "ESP8266", "Raspberry Pi Pico", "Other board"]),
        new("PlatformIO", ["C++", "C", "Arduino C++"], FirmwareOuts, ["ESP32", "STM32", "Arduino AVR", "nRF52", "RP2040", "Other board"]),
        new("Eclipse IDE", ["C", "C++", "Java", "Python"], ["Installable desktop app (Java)", "Console / command-line tool", "Web API / service", .. LibOuts, .. FirmwareOuts], [.. Pcs, .. Cloud, "Embedded target"]),
        new("Code Composer Studio (TI)", ["C", "C++", "Assembly"], FirmwareOuts,
            ["TI Hercules TMS570 (LaunchPad LAUNCHXL2-570LC43)", "TI Hercules TMS570LS12x", "TI Hercules RM57 / RM46", "TI MSP430", "TI C2000", "TI Tiva C / TM4C", "TI AM2x Sitara MCU", "Other TI board"]),
        new("STM32CubeIDE", ["C", "C++"], FirmwareOuts, ["STM32", "Other board"]),
        new("MPLAB X", ["C", "Assembly"], FirmwareOuts, ["PIC", "AVR", "dsPIC", "Other board"]),
        new("Keil µVision", ["C", "C++", "Assembly"], FirmwareOuts, ["ARM Cortex-M", "ARM Cortex-R (TI Hercules)", "8051", "Other board"]),
        new("JetBrains Rider", ["C#", "F#", "VB.NET"], [.. DesktopOuts, .. WebOuts, .. LibOuts], [.. Pcs, .. Cloud]),
        new("CLion", ["C", "C++"], ["Console / command-line tool", "Installable desktop app (Qt)", .. LibOuts, .. FirmwareOuts], [.. Pcs, "Embedded target"]),
        new("IntelliJ IDEA", ["Java", "Kotlin", "Scala"], ["Installable desktop app (Java)", "Web API / service", "Hosted web app", .. LibOuts], [.. Pcs, .. Cloud]),
        new("PyCharm", ["Python"], ["Script / automation", "Web API / service", "Hosted web app", "Console / command-line tool", .. LibOuts], [.. Pcs, .. Cloud, "Raspberry Pi"]),
        new("Android Studio", ["Kotlin", "Java", "C++"], ["Mobile app (Android)"], ["Android phone / tablet"]),
        new("Xcode", ["Swift", "Objective-C", "C++"], ["Mobile app (iPhone / iPad)", "Installable desktop app (macOS)"], ["iPhone / iPad", "macOS"]),
        new("Qt Creator", ["C++", "QML", "Python"], ["Installable desktop app (Qt)", "Embedded GUI"], [.. Pcs, "Embedded Linux"]),
        new("MATLAB", ["MATLAB", "Simulink"], ["Script / automation", "Generated C code", "Standalone app (MATLAB Compiler)"], [.. Pcs]),
        new("LabVIEW", ["G (LabVIEW)"], ["Installable desktop app (LabVIEW)", "Test station program"], ["Windows 10/11", "NI real-time target"]),
        new("Other", [], [], []),
    ];

    public static Toolchain? Find(string name) => Toolchains.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>"owner/name" from a GitHub URL or "owner/name", or null if it isn't one.</summary>
    public static (string Owner, string Repo)? ParseRepo(string text) => ReadRepo(text).Repo;

    /// <summary>Reads a repo from what people paste: a repo page's address (with any ?tab=… or /tree/branch), a clone address, or owner/name.
    /// Says what's wrong when it can't.</summary>
    public static ((string Owner, string Repo)? Repo, string? Branch, string? Problem) ReadRepo(string text)
    {
        var t = (text ?? "").Trim().Trim('"', '\'', '<', '>');
        if (t.Length == 0) return (null, null, null);
        t = t.Replace("git@github.com:", "https://github.com/", StringComparison.OrdinalIgnoreCase);
        var cut = t.IndexOfAny(['?', '#']);
        if (cut >= 0) t = t[..cut];
        var i = t.IndexOf("github.com/", StringComparison.OrdinalIgnoreCase);
        if (i >= 0) t = t[(i + "github.com/".Length)..];
        else if (t.Contains("://")) return (null, null, "That address isn't on github.com.");
        var parts = t.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return (null, null, "Add the owner and the repo after github.com/, like rogersb-lavp/RPTS-Blazor.");
        if (parts.Length == 1) return (null, null, $"\"{parts[0]}\" is only one name. A repo needs the owner and the repo, like rogersb-lavp/{(parts[0].Equals("rogersb-lavp", StringComparison.OrdinalIgnoreCase) ? "RPTS-Blazor" : parts[0])}.");
        var repo = parts[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? parts[1][..^4] : parts[1];
        bool Ok(string s) => s.Length > 0 && s.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.');
        if (!Ok(parts[0]) || !Ok(repo)) return (null, null, "That doesn't look like a GitHub repo. Use owner/name or the repo's address.");
        string? branch = parts.Length >= 4 && parts[2] is "tree" or "blob" ? string.Join('/', parts.Skip(3).Take(parts[2] == "blob" ? 1 : 99)) : null;
        return ((parts[0], repo), branch, null);
    }

    /// <summary>The project's particulars as a Markdown file to keep in its repo (DTS-PROJECT.md).</summary>
    public static string ToMarkdown(Design d)
    {
        var s = d.Software;
        string Row(string k, string v) => $"| {k} | {(string.IsNullOrWhiteSpace(v) ? "—" : v.Replace("|", "\\|").Replace("\n", " "))} |";
        var lines = new List<string>
        {
            $"# {d.Number} {d.Name}", "",
            d.Summary, "",
            "| | |", "|---|---|",
            Row("Stage", d.Stage.Label(ProjectKind.Software)),
            Row("Revision", d.Revision),
            Row("Owner", d.Owner),
            Row("Toolchain", s.Toolchain),
            Row("Language", s.Language),
            Row("Framework / runtime", s.Framework),
            Row("Builds into", s.Output),
            Row("Runs on", s.RunsOn),
            Row("Built on", s.BuildsOn),
            Row("Build command", s.BuildCommand.Length > 0 ? $"`{s.BuildCommand}`" : ""),
            Row("Run command", s.RunCommand.Length > 0 ? $"`{s.RunCommand}`" : ""),
            "", "## What it does", "", s.Purpose.Length > 0 ? s.Purpose : "—",
            "", "## What it needs", "", s.Needs.Length > 0 ? s.Needs : "—",
        };
        if (d.Requirements.Count > 0)
        {
            lines.AddRange(["", "## Requirements", "", "| ID | Requirement | Target |", "|---|---|---|"]);
            lines.AddRange(d.Requirements.Select(r => $"| {r.Identifier} | {r.Text.Replace("|", "\\|").Replace("\n", " ")} | {r.Target.Replace("|", "\\|")} |"));
        }
        if (d.Tasks.Count > 0)
        {
            lines.AddRange(["", "## Tasks", ""]);
            lines.AddRange(d.Tasks.Select(t => $"- [{(t.Pct >= 100 ? "x" : " ")}] {t.Name}"));
        }
        lines.AddRange(["", $"_Written by the Design Tracker on {DateTime.Now:MMM d, yyyy}._", ""]);
        return string.Join("\n", lines);
    }
}
