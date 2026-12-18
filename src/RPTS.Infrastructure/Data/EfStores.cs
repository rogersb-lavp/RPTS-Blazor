using Microsoft.EntityFrameworkCore;
using RPTS.Core.Entities;
using RPTS.Core.Services;

namespace RPTS.Infrastructure.Data;

public sealed class EfProjectStore(IDbContextFactory<RptsDbContext> factory) : IProjectStore
{
    public async Task<List<ProjReport>> ListAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Projects.AsNoTracking()
            .OrderBy(p => p.ProjType).ThenBy(p => p.ProjNumber)
            .ToListAsync(ct);
    }

    public async Task<ProjReport?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.ID == id, ct);
    }

    public async Task<int> AddAsync(ProjReport project, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        project.ID = 0;
        db.Projects.Add(project);
        await db.SaveChangesAsync(ct);
        return project.ID;
    }

    public async Task UpdateAsync(ProjReport project, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        db.Projects.Update(project);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Projects.Where(p => p.ID == id).ExecuteDeleteAsync(ct);
    }
}

public sealed class EfPeopleStore(IDbContextFactory<RptsDbContext> factory) : IPeopleStore
{
    public async Task<List<RptsUser>> ListAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.People.AsNoTracking().OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToListAsync(ct);
    }

    public async Task<RptsUser?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.People.AsNoTracking().FirstOrDefaultAsync(u => u.ID == id, ct);
    }

    public async Task<RptsUser?> FindByLoginAsync(string login, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        // Same match the MVC app used (GetPIname): LinkBlue ID or email.
        return await db.People.AsNoTracking()
            .Where(u => u.LinkBlueID == login || u.Email == login)
            .OrderBy(u => u.Roles == "PI" ? 0 : 1)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<int> AddAsync(RptsUser user, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        user.ID = 0;
        db.People.Add(user);
        await db.SaveChangesAsync(ct);
        return user.ID;
    }

    public async Task UpdateAsync(RptsUser user, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        // Keep the legacy password column as stored: the editor never loads or sends it.
        var existing = await db.People.AsTracking().FirstOrDefaultAsync(u => u.ID == user.ID, ct)
                       ?? throw new InvalidOperationException($"Person {user.ID} not found.");
        var keep = existing.rptsPassword;
        db.Entry(existing).CurrentValues.SetValues(user);
        existing.rptsPassword = keep;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.People.Where(u => u.ID == id).ExecuteDeleteAsync(ct);
    }

    public async Task<List<NamesEntry>> ListNamesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Names.AsNoTracking().ToListAsync(ct);
    }
}

public sealed class EfAccountStore(IDbContextFactory<RptsDbContext> factory) : IAccountStore
{
    public Task<LoginAccount?> FindByUserNameAsync(string userName, CancellationToken ct = default) =>
        FindAsync(u => u.UserName == userName, ct);

    public Task<LoginAccount?> FindByEmailAsync(string email, CancellationToken ct = default) =>
        FindAsync(u => u.Email == email || u.UserName == email, ct);

    private async Task<LoginAccount?> FindAsync(System.Linq.Expressions.Expression<Func<AspNetUser, bool>> where, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var u = await db.AspNetUsers.AsNoTracking().FirstOrDefaultAsync(where, ct);
        if (u is null) return null;
        var roles = await (from ur in db.AspNetUserRoles
                           join r in db.AspNetRoles on ur.RoleId equals r.Id
                           where ur.UserId == u.Id
                           select r.Name).ToListAsync(ct);
        return new LoginAccount
        {
            Id = u.Id,
            UserName = u.UserName ?? u.Email ?? u.Id,
            Email = u.Email,
            PasswordHash = u.PasswordHash,
            LockoutEnabled = u.LockoutEnabled,
            LockoutEndDateUtc = u.LockoutEndDateUtc,
            Roles = roles.Where(r => r is not null).Select(r => r!).ToList(),
        };
    }
}

/// <summary>Writes AspNetUsers/AspNetUserRoles the way the MVC Manage Users page did (UserName = email).</summary>
public sealed class EfAccountAdmin(IDbContextFactory<RptsDbContext> factory) : IAccountAdmin
{
    // Identity 2 format, so the MVC app (if still running) can verify passwords set here.
    private static readonly Microsoft.AspNetCore.Identity.PasswordHasher<AspNetUser> Hasher =
        new(Microsoft.Extensions.Options.Options.Create(new Microsoft.AspNetCore.Identity.PasswordHasherOptions
        {
            CompatibilityMode = Microsoft.AspNetCore.Identity.PasswordHasherCompatibilityMode.IdentityV2,
        }));

    public async Task<string?> GetRoleAsync(string email, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var u = await db.AspNetUsers.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email || x.UserName == email, ct);
        if (u is null) return null;
        return await (from ur in db.AspNetUserRoles
                      join r in db.AspNetRoles on ur.RoleId equals r.Id
                      where ur.UserId == u.Id
                      select r.Name).FirstOrDefaultAsync(ct);
    }

    public async Task SetAccessAsync(string email, string role, string? newPassword, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var roleRow = await db.AspNetRoles.FirstOrDefaultAsync(r => r.Name == role, ct)
                      ?? throw new InvalidOperationException($"The role '{role}' does not exist in AspNetRoles.");
        var u = await db.AspNetUsers.AsTracking().FirstOrDefaultAsync(x => x.Email == email || x.UserName == email, ct);
        if (u is null)
        {
            u = new AspNetUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = email,
                Email = email,
                SecurityStamp = Guid.NewGuid().ToString(),
                LockoutEnabled = false,
            };
            db.AspNetUsers.Add(u);
        }
        if (!string.IsNullOrEmpty(newPassword))
        {
            u.PasswordHash = Hasher.HashPassword(u, newPassword);
            u.SecurityStamp = Guid.NewGuid().ToString();
        }
        var existing = await db.AspNetUserRoles.Where(r => r.UserId == u.Id).ToListAsync(ct);
        db.AspNetUserRoles.RemoveRange(existing.Where(r => r.RoleId != roleRow.Id));
        if (existing.All(r => r.RoleId != roleRow.Id))
            db.AspNetUserRoles.Add(new AspNetUserRole { UserId = u.Id, RoleId = roleRow.Id });
        await db.SaveChangesAsync(ct);
    }
}
