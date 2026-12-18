using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RPTS.Core.Domain;
using RPTS.Core.Services;
using RPTS.Infrastructure.Reports.Legacy.Qpr;
using RPTS.Infrastructure.Reports.Legacy.WorkPlan;

namespace RPTS.Infrastructure.Reports;

public sealed class ReportService(IProjectStore projects, IOptions<RptsOptions> options, RptsContentRoot root, ILogger<ReportService> log)
    : IReportService
{
    private const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public bool IsAvailable => true;

    private byte[] Template(string name)
    {
        var path = Path.Combine(root.Path, options.Value.TemplateFolder, name);
        if (!File.Exists(path)) throw new FileNotFoundException($"The Word template {name} was not found in {options.Value.TemplateFolder}.", path);
        return File.ReadAllBytes(path);
    }

    public async Task<GeneratedFile> QuarterlyReportAsync(int projectId, CancellationToken ct = default)
    {
        var p = await projects.GetAsync(projectId, ct) ?? throw new KeyNotFoundException($"Project {projectId} not found.");
        var g = new QprGenerator();
        var bytes = DocxCleanup.UnwrapNestedBodies(g.Generate(p, Template("3901.docx")));
        log.LogInformation("Generated QPR for project {Id}", projectId);
        return new(Name(g.outputfileName, $"QPR {p.ProjType} {p.ProjNumber}.docx"), Docx, bytes);
    }

    public async Task<GeneratedFile> WorkPlanAsync(int projectId, CancellationToken ct = default)
    {
        var p = await projects.GetAsync(projectId, ct) ?? throw new KeyNotFoundException($"Project {projectId} not found.");
        var g = new WorkPlanGenerator();
        var bytes = DocxCleanup.UnwrapNestedBodies(g.Generate(p, Template("Generate4work.docx")));
        log.LogInformation("Generated work plan for project {Id}", projectId);
        return new(Name(g.outputfileName, $"Work plan {p.ProjType} {p.ProjNumber}.docx"), Docx, bytes);
    }

    public async Task<GeneratedFile> ExecutiveSummaryAsync(DateTime qprDate, CancellationToken ct = default)
    {
        var all = await projects.ListAsync(ct);
        var rows = ExecutiveSummary.Compute(all, qprDate);
        var bytes = ExecutiveSummaryWorkbook.Build(rows, qprDate);
        return new($"Executive_Summary_RPTS_{DateTime.Now:yyyy-MM-dd}.xlsx", Xlsx, bytes);
    }

    private static string Name(string? generated, string fallback)
    {
        var n = string.IsNullOrWhiteSpace(generated) ? fallback : generated;
        foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '-');
        return n;
    }
}

/// <summary>Where the app's files (Templates folder) live.</summary>
public sealed record RptsContentRoot(string Path);
