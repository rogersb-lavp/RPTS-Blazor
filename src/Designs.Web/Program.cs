using System.Security.Claims;
using Designs.Core;
using Designs.Infrastructure;
using Designs.Web.Services;
using Tracker.Kit;
using Tracker.Kit.Auth;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddHttpContextAccessor();

// Sign-in: the kit's cookie session, with one owner account from settings (see /set-password).
builder.Services.AddKitSignIn("designs.auth");
var owner = new OwnerAccounts(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(owner);
builder.Services.AddSingleton<IKitAccounts>(owner);
// A reviewer who opens one of the owner's pages is taken to the review pages instead.
builder.Services.PostConfigure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, o => o.AccessDeniedPath = "/review");

// Azure App Service passes requests on through its own front end, which adds the visitor's address and https.
// Trust that only when really running there; elsewhere anyone could fake the headers.
var onAzure = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"));
if (onAzure)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.ForwardLimit = 1;   // only the entry Azure itself added
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

// Data: a SQLite file by default (or SQL Server), plus a folder for file-vault bytes. See "Designs" in appsettings.json.
var storage = builder.Configuration.GetSection("Designs").Get<DesignsStorageOptions>() ?? new DesignsStorageOptions();
if (owner.IsPublicSample)
{
    // Always a fresh, throwaway copy of the samples, never the real data folder: each restart puts everything back.
    storage = new DesignsStorageOptions { DataFolder = Path.Combine(Path.GetTempPath(), "dts-sample-" + Guid.NewGuid().ToString("N")), SeedDemo = true, LockFiles = true };
}
builder.Services.AddDesignsStorage(storage, builder.Environment.ContentRootPath);
builder.Services.AddScoped<ISearchProvider, DesignSearch>();
builder.Services.AddScoped<Who>();
builder.Services.AddScoped<DesignImporter>();
builder.Services.AddHttpClient("github");
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<GitHubService>();
builder.Services.AddHttpClient("printer");
builder.Services.AddSingleton<PrinterService>();
builder.Services.AddSingleton<KicadService>();

// The shared shell from the Tracker Kit.
builder.Services.AddTrackerKit(o =>
{
    o.AppName = "DTS";
    o.Subtitle = ["Design", "Tracking System"];
    o.Nav =
    [
        new("/", "dashboard", "Dashboard", ExactMatch: true),
        new("/designs", "folder", "Designs"),
        new("/circuits", "chip", "Circuits"),
        new("/software", "code", "Software"),
        new("/systems", "system", "Systems"),
        new("/mechanical", "cube", "Mechanical"),
        new("/requirements", "target", "Requirements", Group: "Design flow"),
        new("/design-cad", "file", "Design & CAD"),
        new("/bom-config", "list", "BOM & Config"),
        new("/eco", "branch", "The ECO"),
        new("/mfg", "beaker", "MFG Floor"),
        new("/release", "check", "Release"),
        new("/parts", "grid", "Parts library", Group: "Library"),
        new("/suppliers", "truck", "Suppliers"),
    ];
    // Those pages are the owner's. A reviewer gets the review pages only (see Components/Review).
    o.Nav = [.. o.Nav.Select(n => n with { Role = KitSignIn.AdminRole }), new("/review", "folder", "Review", Role: OwnerAccounts.ReviewerRole)];
    o.SearchRole = KitSignIn.AdminRole;
    o.ThemeInSidebar = true;
    o.SearchLabel = "Find a design or part";
    o.SearchPlaceholder = "Find a design, a part number or an MPN";
    o.ContactEmail = builder.Configuration["Designs:ContactEmail"];
    o.ContactSubject = "Design Tracker question";
    o.DemoBanner = builder.Configuration.GetValue("Designs:ShowDemoBanner", storage.SeedDemo)
        ? owner.IsPublicSample ? "Sample version — these designs, parts and suppliers are invented. Look around and try things; it all resets when the site restarts."
        : "Demo data — these designs, parts and suppliers are invented. Changes are saved to this site's database."
        : null;
});

var app = builder.Build();
if (onAzure) app.UseForwardedHeaders();

await DesignsStorage.InitializeAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();
KicadLibraryApi.Map(app);
app.MapKitSignIn();

// File downloads from the vault: any version of any file, for signed-in users.
app.MapGet("/files/{fileId:int}/v/{version:int}", async (int fileId, int version, IFileStore files, IBlobStore blobs) =>
{
    var f = await files.GetAsync(fileId);
    var v = f?.Versions.FirstOrDefault(x => x.Number == version);
    if (v is null) return Results.NotFound();
    var stream = blobs.OpenRead(v.BlobKey);
    return stream is null ? Results.NotFound() : Results.File(stream, v.ContentType, v.FileName, enableRangeProcessing: true);
});

// The same file shown in the page's viewer instead of downloaded. Drawings that can carry script (SVG)
// are sandboxed so they can't act as this site.
app.MapGet("/files/{fileId:int}/v/{version:int}/view", async (int fileId, int version, IFileStore files, IBlobStore blobs, HttpContext http) =>
{
    var f = await files.GetAsync(fileId);
    var v = f?.Versions.FirstOrDefault(x => x.Number == version);
    if (v is null) return Results.NotFound();
    var stream = blobs.OpenRead(v.BlobKey);
    if (stream is null) return Results.NotFound();
    var type = Designs.Web.Services.FileTypes.InlineType(v.FileName, v.ContentType);
    http.Response.Headers.XContentTypeOptions = "nosniff";
    if (Designs.Web.Services.FileTypes.NeedsSandbox(type))
        http.Response.Headers.ContentSecurityPolicy = "sandbox; default-src 'none'; style-src 'unsafe-inline'; img-src data:; font-src data:";
    return Results.File(stream, type, enableRangeProcessing: true);
});

app.MapRazorComponents<Designs.Web.Components.App>().AddInteractiveServerRenderMode();

app.Run();
