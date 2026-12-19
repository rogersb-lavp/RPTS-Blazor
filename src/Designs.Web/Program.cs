using Designs.Core;
using Designs.Web.Services;
using Tracker.Kit;
using Tracker.Kit.Auth;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddHttpContextAccessor();

// Sign-in: the kit's cookie session; demo accounts until a real account store is added.
builder.Services.AddKitSignIn("designs.auth");
builder.Services.AddSingleton<IKitAccounts, DemoAccounts>();

// Data: in-memory demo stores. A database store can replace these two lines later.
var demo = builder.Configuration.GetValue("Designs:DataMode", "Demo").Equals("Demo", StringComparison.OrdinalIgnoreCase);
if (!demo) throw new InvalidOperationException("Only Designs:DataMode = Demo is available so far; the database store comes next.");
builder.Services.AddSingleton<IDesignStore, DemoDesignStore>();
builder.Services.AddSingleton<ISupplierStore, DemoSupplierStore>();
builder.Services.AddScoped<ISearchProvider, DesignSearch>();

// The shared shell from the Tracker Kit.
builder.Services.AddTrackerKit(o =>
{
    o.AppName = "DTS";
    o.Subtitle = ["Design", "Tracking System"];
    o.Nav =
    [
        new("/", "dashboard", "Dashboard", ExactMatch: true),
        new("/designs", "chip", "Designs"),
        new("/suppliers", "truck", "Suppliers"),
    ];
    o.SearchLabel = "Find a design or part";
    o.SearchPlaceholder = "Find a design by number or name, or a part by MPN";
    o.ContactEmail = builder.Configuration["Designs:ContactEmail"];
    o.ContactSubject = "Design Tracker question";
    o.DemoBanner = demo ? "Demo data — these designs, parts and suppliers are invented. Changes last until the site restarts." : null;
});

var app = builder.Build();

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
app.MapKitSignIn();
app.MapRazorComponents<Designs.Web.Components.App>().AddInteractiveServerRenderMode();

app.Run();
