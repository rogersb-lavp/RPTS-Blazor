using System.DirectoryServices.Protocols;
using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RPTS.Core.Services;

namespace RPTS.Infrastructure.Directory;

/// <summary>
/// LinkBlue sign-in: binds to UK Active Directory with the user's own credentials.
/// Replaces the MVC app's ActiveDirectoryMembershipProvider (Membership.ValidateUser).
/// </summary>
public sealed class LdapDirectoryAuthenticator(IOptions<RptsOptions> options, ILogger<LdapDirectoryAuthenticator> log)
    : IDirectoryAuthenticator
{
    private readonly LdapOptions _o = options.Value.Ldap;

    public bool IsConfigured => _o.Enabled && !string.IsNullOrWhiteSpace(_o.Host);

    public Task<bool> ValidateAsync(string userName, string password, CancellationToken ct = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password))
            return Task.FromResult(false);

        return Task.Run(() =>
        {
            try
            {
                using var conn = new LdapConnection(new LdapDirectoryIdentifier(_o.Host, _o.Port));
                conn.SessionOptions.ProtocolVersion = 3;
                conn.Timeout = TimeSpan.FromSeconds(15);
                if (_o.UseSsl) conn.SessionOptions.SecureSocketLayer = true;

                if (OperatingSystem.IsWindows())
                {
                    // Kerberos/NTLM: the password never travels in clear text.
                    conn.AuthType = AuthType.Negotiate;
                    conn.Credential = new NetworkCredential(userName, password, _o.Domain);
                }
                else
                {
                    if (!_o.UseSsl)
                    {
                        log.LogError("LinkBlue sign-in on a non-Windows server requires Rpts:Ldap:UseSsl=true (LDAPS).");
                        return false;
                    }
                    conn.AuthType = AuthType.Basic;
                    conn.Credential = new NetworkCredential($"{userName}@{_o.Domain}", password);
                }
                conn.Bind();
                return true;
            }
            catch (LdapException ex) when (ex.ErrorCode == 49) // invalid credentials
            {
                return false;
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, "LinkBlue directory check failed for {User}", userName);
                return false;
            }
        }, ct);
    }
}
