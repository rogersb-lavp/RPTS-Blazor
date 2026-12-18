namespace RPTS.Core.Domain;

public static class RptsRoles
{
    // Application roles (AspNetRoles) — same names as the MVC app.
    public const string Admin = "Admin";
    public const string User = "User";
    public const string SuperUser = "SuperUser";

    // People roles (rptsALLUSERS.Roles).
    public const string PI = "PI";
    public const string SAC = "SAC";
    public const string FHWA = "FHWA";

    public const string CanManage = Admin + "," + SuperUser;
    public const string CanDelete = Admin + "," + User;

    /// <summary>Claim type carrying the signed-in person's display name from rptsALLUSERS.Name.</summary>
    public const string PersonNameClaim = "rpts:person";
}
