using System.Collections.Concurrent;
using System.Text.Json;
using RPTS.Core.Entities;
using RPTS.Core.Services;

namespace RPTS.Core.Demo;

/// <summary>
/// In-memory stores with fictional sample data, used when Rpts:DataMode is "Demo".
/// Lets the app run in Visual Studio with no database, and is never used against live data.
/// </summary>
public sealed class DemoProjectStore : IProjectStore
{
    private readonly ConcurrentDictionary<int, ProjReport> _rows;
    private int _nextId;

    public DemoProjectStore()
    {
        var seed = DemoData.Projects(DateTime.Today);
        _rows = new ConcurrentDictionary<int, ProjReport>(seed.ToDictionary(p => p.ID));
        _nextId = seed.Max(p => p.ID) + 1;
    }

    private static ProjReport Clone(ProjReport p) =>
        JsonSerializer.Deserialize<ProjReport>(JsonSerializer.Serialize(p))!;

    public Task<List<ProjReport>> ListAsync(CancellationToken ct = default) =>
        Task.FromResult(_rows.Values.Select(Clone).OrderBy(p => p.ProjType).ThenBy(p => p.ProjNumber).ToList());

    public Task<ProjReport?> GetAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(_rows.TryGetValue(id, out var p) ? Clone(p) : null);

    public Task<int> AddAsync(ProjReport project, CancellationToken ct = default)
    {
        project.ID = Interlocked.Increment(ref _nextId) - 1;
        _rows[project.ID] = Clone(project);
        return Task.FromResult(project.ID);
    }

    public Task UpdateAsync(ProjReport project, CancellationToken ct = default)
    {
        _rows[project.ID] = Clone(project);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id, CancellationToken ct = default)
    {
        _rows.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}

public sealed class DemoPeopleStore : IPeopleStore
{
    private readonly ConcurrentDictionary<int, RptsUser> _rows = new(DemoData.People().ToDictionary(p => p.ID));
    private int _nextId = 1000;

    private static RptsUser Clone(RptsUser u) => JsonSerializer.Deserialize<RptsUser>(JsonSerializer.Serialize(u))!;

    public Task<List<RptsUser>> ListAsync(CancellationToken ct = default) =>
        Task.FromResult(_rows.Values.Select(Clone).OrderBy(u => u.LastName).ToList());

    public Task<RptsUser?> GetAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(_rows.TryGetValue(id, out var u) ? Clone(u) : null);

    public Task<RptsUser?> FindByLoginAsync(string login, CancellationToken ct = default) =>
        Task.FromResult(_rows.Values.FirstOrDefault(u =>
            string.Equals(u.LinkBlueID, login, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(u.Email, login, StringComparison.OrdinalIgnoreCase)) is { } x ? Clone(x) : null);

    public Task<int> AddAsync(RptsUser user, CancellationToken ct = default)
    {
        user.ID = Interlocked.Increment(ref _nextId);
        _rows[user.ID] = Clone(user);
        return Task.FromResult(user.ID);
    }

    public Task UpdateAsync(RptsUser user, CancellationToken ct = default)
    {
        _rows[user.ID] = Clone(user);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(int id, CancellationToken ct = default)
    {
        _rows.TryRemove(id, out _);
        return Task.CompletedTask;
    }

    public Task<List<NamesEntry>> ListNamesAsync(CancellationToken ct = default) => Task.FromResult(new List<NamesEntry>());
}

/// <summary>Demo sign-in accounts. Passwords are plain here because the data is fictional and in memory only.</summary>
public sealed class DemoAccountStore : IAccountStore, IPasswordVerifier, IAccountAdmin
{
    public const string DemoPassword = "demo";

    private readonly List<LoginAccount> _accounts =
    [
        new() { Id = "a1", UserName = "admin", Email = "admin@demo.rpts", PasswordHash = DemoPassword, Roles = ["Admin"] },
        new() { Id = "a2", UserName = "pi", Email = "dana.whitfield@example.edu", PasswordHash = DemoPassword, Roles = ["User"] },
    ];

    public Task<LoginAccount?> FindByUserNameAsync(string userName, CancellationToken ct = default)
    {
        lock (_accounts) return Task.FromResult(_accounts.FirstOrDefault(a => a.UserName.Equals(userName, StringComparison.OrdinalIgnoreCase)));
    }

    public Task<LoginAccount?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        lock (_accounts) return Task.FromResult(_accounts.FirstOrDefault(a =>
            string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase) || string.Equals(a.UserName, email, StringComparison.OrdinalIgnoreCase)));
    }

    public bool Verify(string hashedPassword, string password) => hashedPassword == password;

    public async Task<string?> GetRoleAsync(string email, CancellationToken ct = default) =>
        (await FindByEmailAsync(email, ct))?.Roles.FirstOrDefault();

    public Task SetAccessAsync(string email, string role, string? newPassword, CancellationToken ct = default)
    {
        lock (_accounts)
        {
            var i = _accounts.FindIndex(a => string.Equals(a.Email, email, StringComparison.OrdinalIgnoreCase));
            var old = i >= 0 ? _accounts[i] : null;
            var acct = new LoginAccount
            {
                Id = old?.Id ?? Guid.NewGuid().ToString(),
                UserName = old?.UserName ?? email,
                Email = email,
                PasswordHash = string.IsNullOrEmpty(newPassword) ? old?.PasswordHash : newPassword,
                Roles = [role],
            };
            if (i >= 0) _accounts[i] = acct; else _accounts.Add(acct);
        }
        return Task.CompletedTask;
    }
}
