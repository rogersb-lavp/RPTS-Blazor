using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using RPTS.Core.Domain;
using RPTS.Core.Entities;
using RPTS.Core.Services;

namespace RPTS.Web.Auth;

public enum LoginKind { LinkBlue, RptsAccount }

public sealed record SignInResult(ClaimsPrincipal? Principal, string? Error);

/// <summary>
/// Replaces the MVC AccountController (LinkBlue → AD) and rptsAccountController (RPTS-assigned accounts).
/// Both kinds end with the same AspNetUsers record, so roles come from AspNetUserRoles as before.
/// </summary>
public sealed class SignInService(
    IAccountStore accounts,
    IPeopleStore people,
    IPasswordVerifier passwords,
    IDirectoryAuthenticator directory,
    ILogger<SignInService> log)
{
    public async Task<SignInResult> SignInAsync(LoginKind kind, string login, string password, CancellationToken ct = default)
    {
        login = (login ?? "").Trim();
        if (login.Length == 0 || string.IsNullOrEmpty(password))
            return new(null, "Enter your user name and password.");

        LoginAccount? account;
        if (kind == LoginKind.LinkBlue)
        {
            // People often type their full address; LinkBlue wants just the ID.
            var at = login.IndexOf('@');
            if (at > 0) login = login[..at];

            if (directory.IsConfigured)
            {
                if (!await directory.ValidateAsync(login, password, ct))
                    return new(null, "That LinkBlue ID or password is not right. Use your LinkBlue ID (for example abc123), not your email address.");
                // The MVC app looked the account up by LinkBlue ID; accounts created on its
                // Manage Users page are keyed by email instead, so fall back to the person's email.
                account = await accounts.FindByUserNameAsync(login, ct);
                if (account is null && await people.FindByLoginAsync(login, ct) is { Email: { Length: > 0 } personEmail })
                    account = await accounts.FindByEmailAsync(personEmail, ct);
            }
            else
            {
                // Demo mode: no directory, check the demo password instead.
                account = await accounts.FindByUserNameAsync(login, ct);
                if (account?.PasswordHash is null || !passwords.Verify(account.PasswordHash, password))
                    return new(null, "That user name or password is not right.");
            }

            if (account is null)
                return new(null, "Your LinkBlue sign-in worked, but you don't have an RPTS account yet. Ask an RPTS administrator to add you.");
        }
        else
        {
            account = await accounts.FindByEmailAsync(login, ct);
            if (account is null || string.IsNullOrEmpty(account.PasswordHash) || !passwords.Verify(account.PasswordHash, password))
                return new(null, "That email or password is not right.");
        }

        if (account.LockoutEnabled && account.LockoutEndDateUtc is { } until && until > DateTime.UtcNow)
            return new(null, $"This account is locked until {until.ToLocalTime():g}. Ask an RPTS administrator to unlock it.");

        var person = await people.FindByLoginAsync(account.UserName, ct)
                     ?? (account.Email is { } email ? await people.FindByLoginAsync(email, ct) : null);
        log.LogInformation("RPTS sign-in for {User} ({Kind})", account.UserName, kind);
        return new(BuildPrincipal(account, person, CookieAuthenticationDefaults.AuthenticationScheme), null);
    }

    /// <summary>Maps a completed Microsoft (Entra ID) sign-in to the RPTS account for the same LinkBlue ID or email.</summary>
    public async Task<ClaimsPrincipal?> MapMicrosoftAsync(ClaimsPrincipal external, CancellationToken ct = default)
    {
        var upn = external.FindFirst("preferred_username")?.Value ?? external.FindFirst("upn")?.Value ?? external.FindFirst("email")?.Value;
        if (string.IsNullOrWhiteSpace(upn)) return null;
        var linkBlue = upn.Contains('@') ? upn[..upn.IndexOf('@')] : upn;

        var account = await accounts.FindByUserNameAsync(linkBlue, ct) ?? await accounts.FindByEmailAsync(upn, ct);
        if (account is null && await people.FindByLoginAsync(linkBlue, ct) is { Email: { Length: > 0 } personEmail })
            account = await accounts.FindByEmailAsync(personEmail, ct);
        if (account is null) return null;

        var person = await people.FindByLoginAsync(linkBlue, ct) ?? await people.FindByLoginAsync(account.UserName, ct);
        log.LogInformation("RPTS Microsoft sign-in for {User}", account.UserName);
        return BuildPrincipal(account, person, CookieAuthenticationDefaults.AuthenticationScheme);
    }

    public static ClaimsPrincipal BuildPrincipal(LoginAccount account, RptsUser? person, string scheme)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.Id),
            new(ClaimTypes.Name, account.UserName),
        };
        if (account.Email is { Length: > 0 } e) claims.Add(new(ClaimTypes.Email, e));
        foreach (var r in account.Roles) claims.Add(new(ClaimTypes.Role, r));
        if (person is not null)
        {
            if (!string.IsNullOrWhiteSpace(person.Name)) claims.Add(new(RptsRoles.PersonNameClaim, person.Name));
            if (!string.IsNullOrWhiteSpace(person.Roles)) claims.Add(new(ClaimTypes.Role, person.Roles.Trim()));
            if (!string.IsNullOrWhiteSpace(person.FirstName)) claims.Add(new(ClaimTypes.GivenName, person.FirstName));
        }
        return new ClaimsPrincipal(new ClaimsIdentity(claims, scheme, ClaimTypes.Name, ClaimTypes.Role));
    }
}

/// <summary>Verifies ASP.NET Identity password hashes. Identity 2 (MVC) hashes are the "v2" format, which this reads unchanged.</summary>
public sealed class IdentityPasswordVerifier : IPasswordVerifier
{
    private readonly PasswordHasher<object> _hasher = new();

    public bool Verify(string hashedPassword, string password)
    {
        try
        {
            return _hasher.VerifyHashedPassword(new object(), hashedPassword, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

/// <summary>Used in demo mode: no directory server.</summary>
public sealed class NoDirectory : IDirectoryAuthenticator
{
    public bool IsConfigured => false;
    public Task<bool> ValidateAsync(string userName, string password, CancellationToken ct = default) => Task.FromResult(false);
}
