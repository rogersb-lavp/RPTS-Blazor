using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using RPTS.Core.Domain;
using RPTS.Core.Entities;

namespace RPTS.Web.Services;

/// <summary>Permissions for the signed-in person, matching the MVC app's rules.</summary>
public sealed class CurrentUser(AuthenticationStateProvider auth)
{
    private ClaimsPrincipal? _user;

    public async Task<ClaimsPrincipal> GetAsync()
    {
        _user ??= (await auth.GetAuthenticationStateAsync()).User;
        return _user;
    }

    public static string DisplayName(ClaimsPrincipal u) =>
        u.FindFirst(RptsRoles.PersonNameClaim)?.Value ?? u.Identity?.Name ?? "";

    public static string? PersonName(ClaimsPrincipal u) => u.FindFirst(RptsRoles.PersonNameClaim)?.Value;

    public static bool IsAdmin(ClaimsPrincipal u) => u.IsInRole(RptsRoles.Admin);
    public static bool IsManager(ClaimsPrincipal u) => u.IsInRole(RptsRoles.Admin) || u.IsInRole(RptsRoles.SuperUser);

    /// <summary>
    /// MVC rule (ProjReportsController.Edit): Admin and SuperUser can edit any project;
    /// a "User" can edit a project only when their rptsALLUSERS name is its PI, Co-PI or 2nd Co-PI.
    /// </summary>
    public static bool CanEdit(ClaimsPrincipal u, ProjReport p)
    {
        if (IsManager(u)) return true;
        if (!u.IsInRole(RptsRoles.User)) return false;
        return IsOnProject(u, p);
    }

    public static bool IsOnProject(ClaimsPrincipal u, ProjReport p)
    {
        var me = PersonName(u);
        if (string.IsNullOrWhiteSpace(me)) return false;
        return Same(me, p.NamePI) || Same(me, p.CoPI) || Same(me, p.CoPI2);
    }

    public static bool CanCreate(ClaimsPrincipal u) => IsManager(u) || u.IsInRole(RptsRoles.User);

    /// <summary>Deleting a project is limited to administrators (the MVC app also let every "User" delete any project).</summary>
    public static bool CanDelete(ClaimsPrincipal u) => IsAdmin(u);

    /// <summary>Executive Summary: Admin only, as in ExecReportsController.</summary>
    public static bool CanRunExecutiveSummary(ClaimsPrincipal u) => IsAdmin(u);

    public static bool CanManagePeople(ClaimsPrincipal u) => IsAdmin(u);

    private static bool Same(string a, string? b) => b is not null && a.Trim().Equals(b.Trim(), StringComparison.OrdinalIgnoreCase);
}
