using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace RPTS.Web.Auth;

public static class AuthEndpoints
{
    public static void MapRptsAuth(this IEndpointRouteBuilder app)
    {
        app.MapPost("/account/login", async (
            HttpContext http,
            [FromForm] string? login,
            [FromForm] string? password,
            [FromForm] string? kind,
            [FromForm] string? returnUrl,
            [FromForm] bool? remember,
            SignInService signIn) =>
        {
            var k = kind == "rpts" ? LoginKind.RptsAccount : LoginKind.LinkBlue;
            var result = await signIn.SignInAsync(k, login ?? "", password ?? "", http.RequestAborted);
            var safeReturn = IsLocal(returnUrl) ? returnUrl! : "/";
            if (result.Principal is null)
            {
                var q = $"?error={Uri.EscapeDataString(result.Error ?? "Sign-in failed.")}&kind={(k == LoginKind.RptsAccount ? "rpts" : "linkblue")}" +
                        $"&login={Uri.EscapeDataString(login ?? "")}&returnUrl={Uri.EscapeDataString(safeReturn)}";
                return Results.Redirect("/login" + q);
            }
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, result.Principal,
                new AuthenticationProperties { IsPersistent = remember == true, AllowRefresh = true });
            return Results.Redirect(safeReturn);
        }).AllowAnonymous();

        app.MapGet("/account/microsoft", (string? returnUrl) =>
            Results.Challenge(new AuthenticationProperties { RedirectUri = IsLocal(returnUrl) ? returnUrl : "/" }, ["OpenIdConnect"]))
            .AllowAnonymous();

        app.MapPost("/account/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/login?signedOut=1");
        }).AllowAnonymous();
    }

    public static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url) && url[0] == '/' && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
}
