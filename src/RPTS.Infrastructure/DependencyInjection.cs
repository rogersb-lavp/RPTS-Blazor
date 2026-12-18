using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RPTS.Core.Services;
using RPTS.Infrastructure.Data;
using RPTS.Infrastructure.Directory;
using RPTS.Infrastructure.Reports;

namespace RPTS.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers SQL Server stores (unless demo mode), LinkBlue sign-in and the report generators.</summary>
    public static IServiceCollection AddRptsInfrastructure(this IServiceCollection services, IConfiguration config, string contentRoot, bool useDatabase)
    {
        services.AddSingleton(new RptsContentRoot(contentRoot));
        services.AddScoped<IReportService, ReportService>();

        if (!useDatabase) return services;

        var cs = config.GetConnectionString("Rpts");
        if (string.IsNullOrWhiteSpace(cs) || cs.Contains("SET_IN_USER_SECRETS_OR_SERVER"))
            throw new InvalidOperationException(
                "ConnectionStrings:Rpts is not set. Put the real connection string in user secrets (development) or in appsettings.Production.json / an environment variable on the server.");

        services.AddDbContextFactory<RptsDbContext>(o => o
            .UseSqlServer(cs, sql => sql.EnableRetryOnFailure(3))
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
        services.AddSingleton<IProjectStore, EfProjectStore>();
        services.AddSingleton<IPeopleStore, EfPeopleStore>();
        services.AddSingleton<IAccountStore, EfAccountStore>();
        services.AddSingleton<IAccountAdmin, EfAccountAdmin>();
        services.AddSingleton<IDirectoryAuthenticator, LdapDirectoryAuthenticator>();
        return services;
    }

    /// <summary>
    /// Optional "Sign in with your UK Microsoft account" (Entra ID / OpenID Connect).
    /// Enabled when MicrosoftSignIn:Enabled is true and a ClientId is configured.
    /// <paramref name="map"/> turns the Microsoft sign-in into an RPTS user, or returns null to refuse it.
    /// </summary>
    public static AuthenticationBuilder AddRptsMicrosoftSignIn(this AuthenticationBuilder auth, IConfiguration config,
        Func<HttpContext, ClaimsPrincipal, Task<ClaimsPrincipal?>> map)
    {
        var s = config.GetSection("MicrosoftSignIn");
        if (!s.GetValue<bool>("Enabled") || string.IsNullOrWhiteSpace(s["ClientId"])) return auth;

        return auth.AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, "UK Microsoft account", o =>
        {
            o.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            o.Authority = $"{s["Instance"]?.TrimEnd('/')}/{s["TenantId"]}/v2.0";
            o.ClientId = s["ClientId"];
            o.ClientSecret = s["ClientSecret"];
            o.CallbackPath = s["CallbackPath"] ?? "/signin-oidc";
            o.ResponseType = "code";
            o.Scope.Clear();
            o.Scope.Add("openid");
            o.Scope.Add("profile");
            o.Scope.Add("email");
            o.MapInboundClaims = false;
            o.Events.OnTokenValidated = async ctx =>
            {
                var mapped = await map(ctx.HttpContext, ctx.Principal!);
                if (mapped is null)
                {
                    ctx.Fail("This Microsoft account is not registered in RPTS.");
                    return;
                }
                ctx.Principal = mapped;
            };
            o.Events.OnRemoteFailure = ctx =>
            {
                ctx.Response.Redirect("/login?error=" + Uri.EscapeDataString("Microsoft sign-in did not finish: " + (ctx.Failure?.Message ?? "unknown error")));
                ctx.HandleResponse();
                return Task.CompletedTask;
            };
        });
    }
}
