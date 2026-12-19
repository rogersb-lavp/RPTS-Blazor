using Tracker.Kit.Auth;

namespace Designs.Web.Services;

/// <summary>Demo sign-in: "admin" / "demo". Replace with a real account store before using real data.</summary>
public sealed class DemoAccounts : IKitAccounts
{
    public Task<KitAccount?> ValidateAsync(string login, string password, CancellationToken ct = default) =>
        Task.FromResult(login.Equals("admin", StringComparison.OrdinalIgnoreCase) && password == "demo"
            ? new KitAccount("admin", "Demo admin", [KitSignIn.AdminRole])
            : null);
}
