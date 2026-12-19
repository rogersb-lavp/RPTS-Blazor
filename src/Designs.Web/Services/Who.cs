using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;
using Tracker.Kit;

namespace Designs.Web.Services;

/// <summary>The signed-in person's display name, for "checked out by" and "released by".</summary>
public sealed class Who(AuthenticationStateProvider auth, IOptions<KitOptions> kit)
{
    public async Task<string> NameAsync()
    {
        var user = (await auth.GetAuthenticationStateAsync()).User;
        return user.FindFirst(kit.Value.DisplayNameClaim)?.Value ?? user.Identity?.Name ?? "Unknown";
    }
}
