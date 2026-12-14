using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Workora.Organization.Domain;

public sealed class Account : IdentityUser<Guid>
{
    public bool Active { get; set; }
}

public sealed record LoginEvent(Guid Id, Guid? UserId, DateTime AtUtc, bool Successful);

public sealed class PlatformDb(DbContextOptions<PlatformDb> options)
    : IdentityUserContext<Account, Guid>(options)
{
    private Guid? tenantId;
    private Guid? actorId;

    internal void Bind(Guid tenant, Guid actor)
    {
        if (tenantId.HasValue && (tenant != tenantId || actor != actorId))
            throw new InvalidOperationException("Workspace cannot change during a request.");
        tenantId = tenant;
        actorId = actor;
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<LoginEvent>().ToTable("LoginHistory");
        b.Entity<Tenant>().ToTable("Tenants").HasIndex(x => x.Slug).IsUnique();
        var company = b.Entity<Company>().ToTable("Companies");
        company.HasQueryFilter(c => c.TenantId == tenantId);
        company.HasKey(c => new { c.TenantId, c.Id });
        company.HasOne<Tenant>().WithMany().HasForeignKey(c => c.TenantId).OnDelete(DeleteBehavior.Restrict);
        var member = b.Entity<Membership>().ToTable("TenantUsers");
        member.HasQueryFilter(m => m.TenantId == tenantId && m.UserId == actorId);
        member.HasKey(m => new { m.TenantId, m.UserId });
        member.HasOne(m => m.Company).WithMany().HasForeignKey(m => new { m.TenantId, m.CompanyId }).OnDelete(DeleteBehavior.Restrict);
        member.HasOne(m => m.Tenant).WithMany().HasForeignKey(m => m.TenantId).OnDelete(DeleteBehavior.Restrict);
        member.HasOne<Account>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
