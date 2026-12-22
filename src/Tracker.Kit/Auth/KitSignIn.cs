using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Tracker.Kit.Auth;

/// <summary>A person who may sign in, as an app's account store returns them.</summary>
public sealed record KitAccount(string Login, string DisplayName, IReadOnlyList<string> Roles);

/// <summary>Each app checks a login and password its own way (demo list, database, directory).</summary>
public interface IKitAccounts
{
    /// <summary>The account if the password is right; null otherwise.</summary>
    Task<KitAccount?> ValidateAsync(string login, string password, CancellationToken ct = default);

    /// <summary>A value that changes when the person's password does. Sessions made with an older value are signed out.</summary>
    string Stamp(string login) => "";
}

/// <summary>
/// Simple sign-in for trackers that don't need RPTS's LinkBlue rules: a cookie session,
/// every page locked unless marked [AllowAnonymous], and /account/login + /account/logout.
/// The app supplies an <see cref="IKitAccounts"/> and a /login page that shows &lt;KitSignInForm&gt;.
/// </summary>
public static class KitSignIn
{
    public const string AdminRole = "Admin";
    private const string StampClaim = "kit:stamp";

    public static IServiceCollection AddKitSignIn(this IServiceCollection services, string cookieName = "kit.auth")
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.LoginPath = "/login";
                o.LogoutPath = "/account/logout";
                o.Cookie.Name = cookieName;
                o.Cookie.HttpOnly = true;
                o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.ExpireTimeSpan = TimeSpan.FromHours(10);
                o.SlidingExpiration = true;
                o.Events.OnValidatePrincipal = async c =>
                {
                    var now = c.HttpContext.RequestServices.GetRequiredService<IKitAccounts>().Stamp(c.Principal?.Identity?.Name ?? "");
                    if ((c.Principal?.FindFirst(StampClaim)?.Value ?? "") == now) return;
                    c.RejectPrincipal();
                    await c.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                };
            });
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy("Admin", p => p.RequireRole(AdminRole));
        services.AddCascadingAuthenticationState();
        services.AddSingleton(new SignInGuard(TimeProvider.System));
        return services;
    }

    public static IEndpointRouteBuilder MapKitSignIn(this IEndpointRouteBuilder app)
    {
        app.MapPost("/account/login", async (
            HttpContext http,
            [FromForm] string? login,
            [FromForm] string? password,
            [FromForm] string? returnUrl,
            [FromForm] bool? remember,
            IKitAccounts accounts,
            SignInGuard guard,
            IOptions<KitOptions> options) =>
        {
            var safe = IsLocal(returnUrl) ? returnUrl! : "/";
            var address = http.Connection.RemoteIpAddress;
            if (!guard.TryBegin(address))
                return Results.Redirect($"/login?error={Uri.EscapeDataString($"Too many wrong tries. Wait {SignInGuard.Wait.TotalMinutes:0} minutes, then try again.")}&returnUrl={Uri.EscapeDataString(safe)}");
            var account = await accounts.ValidateAsync(login?.Trim() ?? "", password ?? "", http.RequestAborted);
            if (account is null)
            {
                return Results.Redirect($"/login?error={Uri.EscapeDataString("That login and password don't match.")}" +
                                        $"&login={Uri.EscapeDataString(login ?? "")}&returnUrl={Uri.EscapeDataString(safe)}");
            }
            guard.Succeeded(address);
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, account.Login),
                new(options.Value.DisplayNameClaim, account.DisplayName),
                new(StampClaim, accounts.Stamp(account.Login)),
            };
            claims.AddRange(account.Roles.Select(r => new Claim(ClaimTypes.Role, r)));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
                new AuthenticationProperties { IsPersistent = remember == true, AllowRefresh = true });
            return Results.Redirect(safe);
        }).AllowAnonymous();

        app.MapPost("/account/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/login?signedOut=1");
        });

        return app;
    }

    /// <summary>Only allow returning to an address on this site.</summary>
    public static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url) && url.StartsWith('/') && !url.StartsWith("//") && !url.StartsWith("/\\");
}
