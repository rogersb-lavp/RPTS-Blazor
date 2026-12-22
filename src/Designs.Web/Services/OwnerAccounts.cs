using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Tracker.Kit.Auth;

namespace Designs.Web.Services;

/// <summary>Settings under "Designs:SignIn". On a server, set them as environment settings, never in the repo.</summary>
public sealed class OwnerSignInOptions
{
    public string Login { get; set; } = "";
    /// <summary>The name shown in the left panel and on history entries; the login if empty.</summary>
    public string Name { get; set; } = "";
    /// <summary>Made on the /set-password page. The password itself is never stored.</summary>
    public string PasswordHash { get; set; } = "";
}

/// <summary>
/// One owner account from settings. With no password set, a developer's own PC gets the demo sign-in
/// (admin / demo). A server shows the public sample (boop / goop, invented data only) when
/// Designs:PublicSample is on, and otherwise lets nobody in.
/// </summary>
public sealed class OwnerAccounts : IKitAccounts
{
    public const int MinLength = 14;
    private static readonly PasswordHasher<string> Hasher = new(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));
    private static readonly string Decoy = Hash("a password nobody has");

    public const string SampleLogin = "boop", SamplePassword = "goop";

    private readonly OwnerSignInOptions _o;

    public OwnerAccounts(IConfiguration cfg, IWebHostEnvironment env)
    {
        _o = cfg.GetSection("Designs:SignIn").Get<OwnerSignInOptions>() ?? new();
        _o.Login = _o.Login.Trim();
        _o.PasswordHash = _o.PasswordHash.Trim();
        IsSet = _o.Login.Length > 0 && _o.PasswordHash.Length > 0;
        IsDemo = !IsSet && env.IsDevelopment();
        // any sign-in setting at all means the owner wants a private site, so a half-finished setup stays locked
        IsPublicSample = !env.IsDevelopment() && cfg.GetValue<bool>("Designs:PublicSample")
            && _o.Login.Length == 0 && _o.PasswordHash.Length == 0;
    }

    /// <summary>A real login and password are in the settings.</summary>
    public bool IsSet { get; }
    /// <summary>The demo sign-in is on (only ever on a developer's PC).</summary>
    public bool IsDemo { get; }

    /// <summary>An online copy that anyone may look around, on throwaway sample data.</summary>
    public bool IsPublicSample { get; }

    public static string Hash(string password) => Hasher.HashPassword("", password);

    public Task<KitAccount?> ValidateAsync(string login, string password, CancellationToken ct = default)
    {
        KitAccount? account = null;
        if (IsSet)
        {
            var right = login.Equals(_o.Login, StringComparison.OrdinalIgnoreCase);
            // always do the slow check, so a wrong login takes as long as a wrong password
            var ok = Check(right ? _o.PasswordHash : Decoy, password);
            if (right && ok) account = new KitAccount(_o.Login, _o.Name.Length > 0 ? _o.Name : _o.Login, [KitSignIn.AdminRole]);
        }
        else if (IsDemo && login.Equals("admin", StringComparison.OrdinalIgnoreCase) && password == "demo")
        {
            account = new KitAccount("admin", "Demo admin", [KitSignIn.AdminRole]);
        }
        else if (IsPublicSample && login.Equals(SampleLogin, StringComparison.OrdinalIgnoreCase) && password.Equals(SamplePassword, StringComparison.OrdinalIgnoreCase))
        {
            account = new KitAccount(SampleLogin, "Sample visitor", [KitSignIn.AdminRole]);
        }
        return Task.FromResult(account);
    }

    /// <summary>Changes whenever the login or password changes, which signs out every older session.</summary>
    public string Stamp(string login) => IsSet
        ? Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(_o.Login.ToLowerInvariant() + "\n" + _o.PasswordHash)))[..16]
        : IsDemo ? "demo" : IsPublicSample ? "sample" : "none";

    private static bool Check(string hash, string password)
    {
        try { return Hasher.VerifyHashedPassword("", hash, password) != PasswordVerificationResult.Failed; }
        catch (FormatException) { return false; }   // the setting was pasted incompletely
    }
}
