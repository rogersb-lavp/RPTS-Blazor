using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Designs.Core;

namespace Designs.Web.Services;

/// <summary>One file a sync made, ready to go into the vault.</summary>
public sealed record KicadOutput(string Key, string FileName, FileKind Kind, byte[] Bytes);

public sealed record KicadSyncResult(List<KicadOutput> Files, List<string> Log, string? Problem, string? BomCsv);

/// <summary>
/// Runs KiCad's command-line tool (kicad-cli, KiCad 7 or newer) on a design's KiCad project to make the
/// schematic PDF, BOM, Gerbers and drill files, pick-and-place and a STEP model, so they land in the vault
/// without leaving the tracker. The project must be on the machine the tracker runs on.
/// </summary>
public sealed class KicadService(IConfiguration config, OwnerAccounts accounts, ILogger<KicadService> log)
{
    public static readonly (string Key, string Label)[] OutputChoices =
    [
        ("pdf", "Schematic PDF"), ("bom", "BOM"), ("gerbers", "Gerbers + drill (zip)"), ("pos", "Pick and place"), ("step", "3D STEP model"), ("project", "KiCad project (zip)"),
    ];

    /// <summary>The kicad-cli to run: the setting, else on the PATH, else the newest KiCad under Program Files.</summary>
    public string? FindCli()
    {
        var set = config["Designs:KicadCli"];
        if (!string.IsNullOrWhiteSpace(set)) return File.Exists(set) ? set : null;
        var exe = OperatingSystem.IsWindows() ? "kicad-cli.exe" : "kicad-cli";
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try { var p = Path.Combine(dir.Trim('"'), exe); if (File.Exists(p)) return p; } catch (ArgumentException) { }
        }
        if (OperatingSystem.IsWindows())
        {
            foreach (var root in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"C:\Program Files" }.Distinct())
            {
                var k = Path.Combine(root, "KiCad");
                if (!Directory.Exists(k)) continue;
                var best = Directory.GetDirectories(k).Select(d => Path.Combine(d, "bin", exe)).Where(File.Exists)
                    .OrderByDescending(p => Version.TryParse(Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(p))), out var v) ? v : new Version(0, 0)).FirstOrDefault();
                if (best is not null) return best;
            }
        }
        if (OperatingSystem.IsMacOS() && File.Exists("/Applications/KiCad/KiCad.app/Contents/MacOS/kicad-cli")) return "/Applications/KiCad/KiCad.app/Contents/MacOS/kicad-cli";
        return null;
    }

    /// <summary>The project's .kicad_pro, root schematic and board, from a folder or a .kicad_pro path.</summary>
    public static (string? Pro, string? Sch, string? Pcb, string? Problem) Locate(string path)
    {
        path = (path ?? "").Trim().Trim('"');
        if (path.Length == 0) return (null, null, null, "Give the KiCad project folder, or its .kicad_pro file.");
        string? pro = null;
        if (File.Exists(path) && path.EndsWith(".kicad_pro", StringComparison.OrdinalIgnoreCase)) pro = path;
        else if (Directory.Exists(path))
        {
            var pros = Directory.GetFiles(path, "*.kicad_pro");
            if (pros.Length == 0) return (null, null, null, $"There's no .kicad_pro file in {path}.");
            if (pros.Length > 1) return (null, null, null, $"{path} holds {pros.Length} KiCad projects. Give the .kicad_pro file you mean.");
            pro = pros[0];
        }
        else return (null, null, null, $"The tracker can't find {path} on the machine it runs on.");
        var stem = Path.Combine(Path.GetDirectoryName(pro)!, Path.GetFileNameWithoutExtension(pro));
        var sch = File.Exists(stem + ".kicad_sch") ? stem + ".kicad_sch" : null;
        var pcb = File.Exists(stem + ".kicad_pcb") ? stem + ".kicad_pcb" : null;
        if (sch is null && pcb is null) return (pro, null, null, "The project has no schematic or board file next to it.");
        return (pro, sch, pcb, null);
    }

    public async Task<KicadSyncResult> SyncAsync(KicadLink link, string designNumber, string revision, CancellationToken ct = default)
    {
        // visitors to the public sample must not reach folders on the server
        if (accounts.IsPublicSample) return new([], [], "KiCad sync is turned off in this sample version.", null);
        var logLines = new List<string>();
        var files = new List<KicadOutput>();
        var cli = FindCli();
        if (cli is null) return new(files, logLines, "KiCad's command-line tool (kicad-cli) wasn't found. Install KiCad 7 or newer, or set Designs:KicadCli to the path of kicad-cli.exe.", null);
        var (pro, sch, pcb, problem) = Locate(link.ProjectPath);
        if (problem is not null) return new(files, logLines, problem, null);
        var name = Path.GetFileNameWithoutExtension(pro!);
        var stem = $"{designNumber} Rev {revision} {name}";
        var tmp = Path.Combine(Path.GetTempPath(), "dts-kicad-" + Guid.NewGuid().ToString("N")[..10]);
        Directory.CreateDirectory(tmp);
        string? bomCsv = null;
        try
        {
            var want = link.Outputs.ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (sch is not null && want.Contains("pdf"))
            {
                var o = Path.Combine(tmp, "sch.pdf");
                if (await Run(cli, ["sch", "export", "pdf", "-o", o, sch], logLines, ct) && File.Exists(o))
                    files.Add(new("pdf", $"{stem} schematic.pdf", FileKind.Schematic, await File.ReadAllBytesAsync(o, ct)));
            }
            if (sch is not null && want.Contains("bom"))
            {
                var o = Path.Combine(tmp, "bom.xml");
                if (await Run(cli, ["sch", "export", "python-bom", "-o", o, sch], logLines, ct) && File.Exists(o))
                {
                    bomCsv = KicadBom.FromNetlist(XDocument.Load(o));
                    files.Add(new("bom", $"{stem} BOM.csv", FileKind.BomExport, Encoding.UTF8.GetBytes(bomCsv)));
                }
            }
            if (pcb is not null && want.Contains("gerbers"))
            {
                var g = Path.Combine(tmp, "gerbers") + Path.DirectorySeparatorChar;
                Directory.CreateDirectory(g);
                var ok = await Run(cli, ["pcb", "export", "gerbers", "-o", g, pcb], logLines, ct);
                ok &= await Run(cli, ["pcb", "export", "drill", "-o", g, pcb], logLines, ct);
                if (Directory.EnumerateFiles(g).Any())
                {
                    using var ms = new MemoryStream();
                    using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                        foreach (var f in Directory.GetFiles(g)) zip.CreateEntryFromFile(f, Path.GetFileName(f), CompressionLevel.Optimal);
                    files.Add(new("gerbers", $"{stem} gerbers.zip", FileKind.Gerber, ms.ToArray()));
                }
            }
            if (pcb is not null && want.Contains("pos"))
            {
                var o = Path.Combine(tmp, "pos.csv");
                if (await Run(cli, ["pcb", "export", "pos", "--format", "csv", "--units", "mm", "--side", "both", "-o", o, pcb], logLines, ct) && File.Exists(o))
                    files.Add(new("pos", $"{stem} pick and place.csv", FileKind.PickAndPlace, await File.ReadAllBytesAsync(o, ct)));
            }
            if (pcb is not null && want.Contains("step"))
            {
                var o = Path.Combine(tmp, "board.step");
                if (await Run(cli, ["pcb", "export", "step", "--subst-models", "-f", "-o", o, pcb], logLines, ct, TimeSpan.FromMinutes(5)) && File.Exists(o))
                    files.Add(new("step", $"{stem}.step", FileKind.Cad3D, await File.ReadAllBytesAsync(o, ct)));
            }
            if (want.Contains("project"))
            {
                var dir = Path.GetDirectoryName(pro)!;
                using var ms = new MemoryStream();
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                    foreach (var f in Directory.GetFiles(dir).Where(f => IsProjectFile(f)))
                        zip.CreateEntryFromFile(f, Path.GetFileName(f), CompressionLevel.Optimal);
                files.Add(new("project", $"{stem} KiCad project.zip", FileKind.Schematic, ms.ToArray()));
                logLines.Add($"Packed the KiCad project files from {dir}.");
            }
            return new(files, logLines, files.Count == 0 ? "KiCad made nothing. See the log below." : null, bomCsv);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            log.LogWarning(ex, "KiCad sync failed");
            return new(files, logLines, $"The sync stopped: {ex.Message}", bomCsv);
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static bool IsProjectFile(string f)
    {
        var e = Path.GetExtension(f).ToLowerInvariant();
        return e is ".kicad_pro" or ".kicad_sch" or ".kicad_pcb" or ".kicad_prl" or ".kicad_sym" or ".kicad_dru" or ".kicad_mod" || Path.GetFileName(f) is "sym-lib-table" or "fp-lib-table";
    }

    private async Task<bool> Run(string cli, string[] args, List<string> logLines, CancellationToken ct, TimeSpan? limit = null)
    {
        var psi = new ProcessStartInfo(cli) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        var what = string.Join(" ", args.Take(3));
        try
        {
            using var p = Process.Start(psi)!;
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(limit ?? TimeSpan.FromMinutes(2));
            var outTask = p.StandardOutput.ReadToEndAsync(cts.Token);
            var errTask = p.StandardError.ReadToEndAsync(cts.Token);
            try { await p.WaitForExitAsync(cts.Token); }
            catch (OperationCanceledException) { try { p.Kill(true); } catch (InvalidOperationException) { } logLines.Add($"✗ {what}: took too long and was stopped."); return false; }
            var err = (await errTask).Trim();
            var output = (await outTask).Trim();
            var last = string.Join(" ", (err.Length > 0 ? err : output).Split('\n').TakeLast(2)).Trim();
            logLines.Add(p.ExitCode == 0 ? $"✓ {what}" : $"✗ {what}: {(last.Length > 0 ? last : $"exit code {p.ExitCode}")}");
            return p.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            logLines.Add($"✗ Couldn't start kicad-cli: {ex.Message}");
            return false;
        }
    }
}
