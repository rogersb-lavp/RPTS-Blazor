using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using RPTS.Core.Demo;
using RPTS.Core.Domain;
using RPTS.Core.Services;
using RPTS.Web.Auth;
using RPTS.Web.Components;
using RPTS.Web.Services;
using Tracker.Kit;
#if RPTS_FULL
using RPTS.Infrastructure;
#endif

// Dates and dollar amounts are stored as US-formatted text (MM/dd/yyyy, $1,234.00), as the MVC app wrote them.
var us = System.Globalization.CultureInfo.GetCultureInfo("en-US");
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = us;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = us;

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.Configure<RptsOptions>(builder.Configuration.GetSection(RptsOptions.Section));
    var rpts = builder.Configuration.GetSection(RptsOptions.Section).Get<RptsOptions>() ?? new RptsOptions();
    var demo = rpts.ShowDemoBanner;

    builder.Services.AddRazorComponents().AddInteractiveServerComponents();
    builder.Services.AddCascadingAuthenticationState();
    builder.Services.AddHttpContextAccessor();

    // Sign-in: cookie session; LinkBlue (UK AD) and RPTS-assigned accounts, optional Microsoft sign-in.
    var auth = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(o =>
        {
            o.LoginPath = "/login";
            o.LogoutPath = "/account/logout";
            o.AccessDeniedPath = "/denied";
            o.Cookie.Name = "rpts.auth";
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            o.Cookie.SameSite = SameSiteMode.Lax;
            o.ExpireTimeSpan = TimeSpan.FromHours(10);
            o.SlidingExpiration = true;
        });
    builder.Services.AddAuthorizationBuilder()
        .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
        .AddPolicy("Admin", p => p.RequireRole(RptsRoles.Admin));

    builder.Services.AddScoped<SignInService>();
    builder.Services.AddScoped<CurrentUser>();
    builder.Services.AddScoped<Portfolio>();
    builder.Services.AddScoped<ISearchProvider, ProjectSearch>();

    // The shared shell from the Tracker Kit: name, menu, search words, contact and demo banner.
    builder.Services.AddTrackerKit(o =>
    {
        o.AppName = "RPTS";
        o.Subtitle = ["Research Project", "Tracking System"];
        o.Nav =
        [
            new("/home", "home", "Home"),
            new("/", "dashboard", "Dashboard", ExactMatch: true),
            new("/projects", "projects", "Projects"),
            new("/reports", "reports", "Reports"),
            new("/people", "people", "People", Role: RptsRoles.Admin),
            new("/about", "info", "About RPTS", Group: "Help"),
        ];
        o.SearchLabel = "Find a project";
        o.SearchPlaceholder = "Find a project by number, name, PI or SAC chair";
        o.ContactEmail = rpts.ContactEmail;
        o.ContactSubject = "RPTS question";
        o.DisplayNameClaim = RptsRoles.PersonNameClaim;
        o.DemoBanner = demo ? "Demo data — these projects and people are invented. Set Rpts:DataMode to SqlServer to use the live database." : null;
    });

    if (demo)
    {
        builder.Services.AddSingleton<IProjectStore, DemoProjectStore>();
        builder.Services.AddSingleton<IPeopleStore, DemoPeopleStore>();
        builder.Services.AddSingleton<DemoAccountStore>();
        builder.Services.AddSingleton<IAccountStore>(sp => sp.GetRequiredService<DemoAccountStore>());
        builder.Services.AddSingleton<IPasswordVerifier>(sp => sp.GetRequiredService<DemoAccountStore>());
        builder.Services.AddSingleton<IAccountAdmin>(sp => sp.GetRequiredService<DemoAccountStore>());
        builder.Services.AddSingleton<IDirectoryAuthenticator, NoDirectory>();
    }
    else
    {
        builder.Services.AddSingleton<IPasswordVerifier, IdentityPasswordVerifier>();
    }

    #if RPTS_FULL
    // SQL Server stores, LinkBlue directory and the Word/Excel report generators.
    builder.Services.AddRptsInfrastructure(builder.Configuration, builder.Environment.ContentRootPath, useDatabase: !demo);
    auth.AddRptsMicrosoftSignIn(builder.Configuration,
        (http, principal) => http.RequestServices.GetRequiredService<SignInService>().MapMicrosoftAsync(principal, http.RequestAborted));
    #else
    if (!demo) throw new InvalidOperationException("This build has no database support. Build without -p:RptsOffline=true.");
    builder.Services.AddSingleton<IReportService, UnavailableReports>();
    #endif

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
    app.MapRptsAuth();
    app.MapRptsFiles();
    app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    // Make a failed start visible: print the reason, and pause in the debugger so the console stays open.
    Console.Error.WriteLine("RPTS could not start:");
    Console.Error.WriteLine(ex);
    if (System.Diagnostics.Debugger.IsAttached) System.Diagnostics.Debugger.Break();
    throw;
}
