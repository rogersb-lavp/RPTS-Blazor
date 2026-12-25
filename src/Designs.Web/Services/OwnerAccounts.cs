using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Tracker.Kit.Auth;

namespace Designs.Web.Services;

/// <summary>Settings under "Designs:SignIn" (the owner) and "Designs:Reviewer" (someone who may only look and comment). On a server, set them as environment settings, never in the repo.</summary>
public sealed class OwnerSignInOptions
{
    public string Login { get; set; } = "";
    /// <summary>The name shown in the left panel and on history entries; the login if empty.</summary>
    public string Name { get; set; } = "";
    /// <summary>Made on the /set-password page. The password itself is never stored.</summary>
    public string PasswordHash { get; set; } = "";
}

/// <summary>
/// One owner account from settings, and optionally one reviewer who can look, download and comment but not change anything. With no password set, a developer's own PC gets the demo sign-in
/// (admin / demo). A server shows the public sample (boop / goop, invented data only) when
/// Designs:PublicSample is on, and otherwise lets nobody in.
/// </summary>
public sealed class OwnerAccounts : IKitAccounts
{
    public const int MinLength = 14;
    public const string ReviewerRole = "Reviewer";
    private static readonly PasswordHasher<string> Hasher = new(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));
    private static readonly string Decoy = Hash("a password nobody has");

    public const string SampleLogin = "boop", SamplePassword = "goop";

    private readonly OwnerSignInOptions _o, _r;

    public OwnerAccounts(IConfiguration cfg, IWebHostEnvironment env)
    {
        _o = cfg.GetSection("Designs:SignIn").Get<OwnerSignInOptions>() ?? new();
        _r = cfg.GetSection("Designs:Reviewer").Get<OwnerSignInOptions>() ?? new();
        foreach (var x in new[] { _o, _r })
        {
            x.Login = x.Login.Trim();
            x.PasswordHash = x.PasswordHash.Trim();
        }
        IsSet = _o.Login.Length > 0 && _o.PasswordHash.Length > 0;
        HasReviewer = IsSet && _r.Login.Length > 0 && _r.PasswordHash.Length > 0 && !IsOwner(_r.Login);
        IsDemo = !IsSet && env.IsDevelopment();
        // any sign-in setting at all means the owner wants a private site, so a half-finished setup stays locked
        IsPublicSample = !env.IsDevelopment() && cfg.GetValue<bool>("Designs:PublicSample")
            && _o.Login.Length == 0 && _o.PasswordHash.Length == 0 && _r.Login.Length == 0 && _r.PasswordHash.Length == 0;
    }

    /// <summary>A real login and password are in the settings.</summary>
    public bool IsSet { get; }
    /// <summary>A reviewer's login is in the settings too. It is ignored until the owner's is complete, or if both use the same login.</summary>
    public bool HasReviewer { get; }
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
            var who = IsOwner(login) ? _o : IsReviewer(login) ? _r : null;
            // always do the slow check, so a wrong login takes as long as a wrong password
            var ok = Check(who?.PasswordHash ?? Decoy, password);
            if (who is not null && ok) account = new KitAccount(who.Login, who.Name.Length > 0 ? who.Name : who.Login, [who == _o ? KitSignIn.AdminRole : ReviewerRole]);
        }
        else if (IsDemo && login.Equals("admin", StringComparison.OrdinalIgnoreCase) && password == "demo")
        {
            account = new KitAccount("admin", "Demo admin", [KitSignIn.AdminRole]);
        }
        else if (IsDemo && login.Equals("reviewer", StringComparison.OrdinalIgnoreCase) && password == "demo")
        {
            account = new KitAccount("reviewer", "Demo reviewer", [ReviewerRole]);
        }
        else if (IsPublicSample && login.Equals(SampleLogin, StringComparison.OrdinalIgnoreCase) && password.Equals(SamplePassword, StringComparison.OrdinalIgnoreCase))
        {
            account = new KitAccount(SampleLogin, "Sample visitor", [KitSignIn.AdminRole]);
        }
        return Task.FromResult(account);
    }

    /// <summary>Changes whenever the login or password changes, which signs out every older session.</summary>
    public string Stamp(string login) => IsSet
        ? IsReviewer(login) ? StampOf(_r) : StampOf(_o)
        : IsDemo ? "demo" : IsPublicSample ? "sample" : "none";

    private bool IsOwner(string login) => login.Equals(_o.Login, StringComparison.OrdinalIgnoreCase);
    private bool IsReviewer(string login) => HasReviewer && login.Equals(_r.Login, StringComparison.OrdinalIgnoreCase);
    private static string StampOf(OwnerSignInOptions x) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(x.Login.ToLowerInvariant() + "\n" + x.PasswordHash)))[..16];

    private static bool Check(string hash, string password)
    {
        try { return Hasher.VerifyHashedPassword("", hash, password) != PasswordVerificationResult.Failed; }
        catch (FormatException) { return false; }   // the setting was pasted incompletely
    }
}
