using RPTS.Core.Entities;

namespace RPTS.Core.Services;

/// <summary>Project records (one row per project in the RPTS table).</summary>
public interface IProjectStore
{
    Task<List<ProjReport>> ListAsync(CancellationToken ct = default);
    Task<ProjReport?> GetAsync(int id, CancellationToken ct = default);
    Task<int> AddAsync(ProjReport project, CancellationToken ct = default);
    Task UpdateAsync(ProjReport project, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>People (rptsALLUSERS) and contact cards (NamesDatabase).</summary>
public interface IPeopleStore
{
    Task<List<RptsUser>> ListAsync(CancellationToken ct = default);
    Task<RptsUser?> GetAsync(int id, CancellationToken ct = default);
    Task<RptsUser?> FindByLoginAsync(string userNameOrEmail, CancellationToken ct = default);
    Task<int> AddAsync(RptsUser user, CancellationToken ct = default);
    Task UpdateAsync(RptsUser user, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<List<NamesEntry>> ListNamesAsync(CancellationToken ct = default);
}

/// <summary>Read-only access to ASP.NET Identity 2 accounts (AspNetUsers/AspNetUserRoles/AspNetRoles).</summary>
public interface IAccountStore
{
    Task<LoginAccount?> FindByUserNameAsync(string userName, CancellationToken ct = default);
    Task<LoginAccount?> FindByEmailAsync(string email, CancellationToken ct = default);
}

/// <summary>
/// Creates and updates sign-in accounts (AspNetUsers) and their application role, as the MVC
/// "Manage Users" page did. New passwords are hashed in the Identity 2 format so the MVC app can still read them.
/// </summary>
public interface IAccountAdmin
{
    Task<string?> GetRoleAsync(string email, CancellationToken ct = default);
    /// <summary>Ensures an account exists for <paramref name="email"/> with <paramref name="role"/> (Admin, User or SuperUser).
    /// A non-empty <paramref name="newPassword"/> sets the password for RPTS-account sign-in.</summary>
    Task SetAccessAsync(string email, string role, string? newPassword, CancellationToken ct = default);
}

/// <summary>Checks a LinkBlue user name and password against the UK directory.</summary>
public interface IDirectoryAuthenticator
{
    bool IsConfigured { get; }
    Task<bool> ValidateAsync(string userName, string password, CancellationToken ct = default);
}

/// <summary>Verifies a password against a stored ASP.NET Identity hash (v2 or v3 format).</summary>
public interface IPasswordVerifier
{
    bool Verify(string hashedPassword, string password);
}

public sealed record GeneratedFile(string FileName, string ContentType, byte[] Content);

/// <summary>Word and Excel outputs (ported from the MVC report controllers).</summary>
public interface IReportService
{
    bool IsAvailable { get; }
    /// <summary>Quarterly progress report from the 3901.docx template.</summary>
    Task<GeneratedFile> QuarterlyReportAsync(int projectId, CancellationToken ct = default);
    /// <summary>Work plan from the Generate4work.docx template.</summary>
    Task<GeneratedFile> WorkPlanAsync(int projectId, CancellationToken ct = default);
    /// <summary>Executive summary of QPRs for the quarter ending <paramref name="qprDate"/>.</summary>
    Task<GeneratedFile> ExecutiveSummaryAsync(DateTime qprDate, CancellationToken ct = default);
}

public sealed class RptsOptions
{
    public const string Section = "Rpts";

    /// <summary>"SqlServer" for the live database, or "Demo" for built-in sample data.</summary>
    public string DataMode { get; set; } = "Demo";
    /// <summary>Project table name. History of names is kept in the MVC repo's Models/ProjReport.cs.</summary>
    public string ProjectTable { get; set; } = "rptsnov8002022";
    public string UsersTable { get; set; } = "rptsALLUSERSbakjune2019";
    public string NamesTable { get; set; } = "NamesDatabase";
    /// <summary>Folder holding 3901.docx and Generate4work.docx (relative to the content root).</summary>
    public string TemplateFolder { get; set; } = "Templates";
    public string ContactEmail { get; set; } = "myers.andrew@uky.edu";
    public LdapOptions Ldap { get; set; } = new();
    public bool ShowDemoBanner => DataMode.Equals("Demo", StringComparison.OrdinalIgnoreCase);
}

public sealed class LdapOptions
{
    public bool Enabled { get; set; } = true;
    /// <summary>Directory host used for LinkBlue sign-in (the MVC app used LDAP://ad.uky.edu:389).</summary>
    public string Host { get; set; } = "ad.uky.edu";
    public int Port { get; set; } = 389;
    /// <summary>Use LDAPS (port 636). Required for sign-in when the server is not Windows.</summary>
    public bool UseSsl { get; set; }
    /// <summary>Domain for the LinkBlue account. On Windows the bind uses Negotiate (Kerberos/NTLM), so the password is not sent in clear text.</summary>
    public string Domain { get; set; } = "ad.uky.edu";
}
