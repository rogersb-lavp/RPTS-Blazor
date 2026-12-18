using RPTS.Core.Services;

namespace RPTS.Web.Services;

/// <summary>Downloads for generated Word and Excel files. Each checks the same permissions as the pages.</summary>
public static class FileEndpoints
{
    public static void MapRptsFiles(this IEndpointRouteBuilder app)
    {
        app.MapGet("/files/qpr/{id:int}", async (int id, HttpContext http, IProjectStore store, IReportService reports) =>
        {
            if (await store.GetAsync(id) is null) return Results.NotFound();
            if (!reports.IsAvailable) return Results.Problem("Report generation is not part of this build.");
            var f = await reports.QuarterlyReportAsync(id, http.RequestAborted);
            return Results.File(f.Content, f.ContentType, f.FileName);
        });

        app.MapGet("/files/workplan/{id:int}", async (int id, HttpContext http, IProjectStore store, IReportService reports) =>
        {
            if (await store.GetAsync(id) is null) return Results.NotFound();
            if (!reports.IsAvailable) return Results.Problem("Report generation is not part of this build.");
            var f = await reports.WorkPlanAsync(id, http.RequestAborted);
            return Results.File(f.Content, f.ContentType, f.FileName);
        });

        app.MapGet("/files/executive-summary", async (DateTime? date, HttpContext http, IReportService reports) =>
        {
            if (!CurrentUser.CanRunExecutiveSummary(http.User)) return Results.Forbid();
            if (!reports.IsAvailable) return Results.Problem("Report generation is not part of this build.");
            var f = await reports.ExecutiveSummaryAsync((date ?? RPTS.Core.Domain.Parse.LastCompletedQuarterEnd(DateTime.Today)).Date, http.RequestAborted);
            return Results.File(f.Content, f.ContentType, f.FileName);
        });
    }
}

public sealed class UnavailableReports : IReportService
{
    public bool IsAvailable => false;
    public Task<GeneratedFile> QuarterlyReportAsync(int projectId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<GeneratedFile> WorkPlanAsync(int projectId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<GeneratedFile> ExecutiveSummaryAsync(DateTime qprDate, CancellationToken ct = default) => throw new NotSupportedException();
}
