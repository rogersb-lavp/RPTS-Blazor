using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RPTS.Core.Entities;
using RPTS.Core.Services;

namespace RPTS.Infrastructure.Data;

/// <summary>
/// EF Core context over the existing RPTS SQL Server database.
/// It maps the tables exactly as they are; there are no migrations and nothing here creates or alters tables.
/// </summary>
public sealed class RptsDbContext(DbContextOptions<RptsDbContext> options, IOptions<RptsOptions> rpts) : DbContext(options)
{
    private readonly RptsOptions _rpts = rpts.Value;

    public DbSet<ProjReport> Projects => Set<ProjReport>();
    public DbSet<RptsUser> People => Set<RptsUser>();
    public DbSet<NamesEntry> Names => Set<NamesEntry>();
    public DbSet<AspNetUser> AspNetUsers => Set<AspNetUser>();
    public DbSet<AspNetRole> AspNetRoles => Set<AspNetRole>();
    public DbSet<AspNetUserRole> AspNetUserRoles => Set<AspNetUserRole>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ProjReport>(e =>
        {
            e.ToTable(_rpts.ProjectTable);
            e.HasKey(x => x.ID);
        });
        b.Entity<RptsUser>(e =>
        {
            e.ToTable(_rpts.UsersTable);
            e.HasKey(x => x.ID);
        });
        b.Entity<NamesEntry>(e =>
        {
            e.ToTable(_rpts.NamesTable);
            e.HasKey(x => x.ID);
        });

        // ASP.NET Identity 2 tables (read-only use).
        b.Entity<AspNetUser>(e => { e.ToTable("AspNetUsers"); e.HasKey(x => x.Id); });
        b.Entity<AspNetRole>(e => { e.ToTable("AspNetRoles"); e.HasKey(x => x.Id); });
        b.Entity<AspNetUserRole>(e => { e.ToTable("AspNetUserRoles"); e.HasKey(x => new { x.UserId, x.RoleId }); });
    }
}

/// <summary>ASP.NET Identity 2 user row (the MVC app's schema).</summary>
public sealed class AspNetUser
{
    public string Id { get; set; } = "";
    public string? Email { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? PasswordHash { get; set; }
    public string? SecurityStamp { get; set; }
    public string? PhoneNumber { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public DateTime? LockoutEndDateUtc { get; set; }
    public bool LockoutEnabled { get; set; }
    public int AccessFailedCount { get; set; }
    public string? UserName { get; set; }
}

public sealed class AspNetRole
{
    public string Id { get; set; } = "";
    public string? Name { get; set; }
}

public sealed class AspNetUserRole
{
    public string UserId { get; set; } = "";
    public string RoleId { get; set; } = "";
}
