#nullable enable
namespace RPTS.Core.Entities;

/// <summary>Row of the RPTS people table (rptsALLUSERS…; see RptsOptions.UsersTable).
/// Roles holds one of PI, SAC, FHWA (or other text used by the MVC app).</summary>
public class RptsUser
{
    public int ID { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    /// <summary>Display name, used as the value stored on projects (NamePI, NameSACchair…).</summary>
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? LinkBlueID { get; set; }
    public string? Roles { get; set; }
    public string? ImageLinks { get; set; }
    public string? Permissions { get; set; }
    public string? TextPhoto { get; set; }
    public string? ExtraInfo1 { get; set; }
    /// <summary>Legacy column. Never displayed by this app; RPTS-account passwords are hashed in AspNetUsers.</summary>
    public string? rptsPassword { get; set; }
}

/// <summary>Row of the NamesDatabase table (contact cards and photo links).</summary>
public class NamesEntry
{
    public int ID { get; set; }
    public string? NameSACchair { get; set; }
    public string? NameSACemail { get; set; }
    public string? NamePI { get; set; }
    public string? NamePIemail { get; set; }
    public string? FHWAName { get; set; }
    public string? NameFHWAemail { get; set; }
    public string? imgProjChair { get; set; }
    public string? imgProjChairDesc { get; set; }
    public string? imgPrincipalInvest { get; set; }
    public string? imgPrincipalInvestDesc { get; set; }
    public string? DepartmentName1 { get; set; }
    public string? DepartmentName2 { get; set; }
}

/// <summary>Minimal read model of an ASP.NET Identity 2 account (AspNetUsers + roles).</summary>
public sealed class LoginAccount
{
    public required string Id { get; init; }
    public required string UserName { get; init; }
    public string? Email { get; init; }
    public string? PasswordHash { get; init; }
    public DateTime? LockoutEndDateUtc { get; init; }
    public bool LockoutEnabled { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = [];
}
