using Workora.Workforce.Domain;
using Workora.Workforce.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Workora.Organization.Domain;

public sealed class Account : IdentityUser<Guid>
{
    public string? DisplayName { get; set; }
    public string? ProtectedKey { get; set; }
    public long LastStep { get; set; }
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
        void Scoped<T>(string table) where T : CompanyRow
        {
            var row = b.Entity<T>().ToTable(table);
            row.HasKey(x => new { x.TenantId, x.CompanyId, x.Id });
            row.HasOne<Company>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId }).OnDelete(DeleteBehavior.Restrict);
            row.HasQueryFilter(x => x.TenantId == tenantId);
        }
        Scoped<OrgItem>("OrganizationItems");
        Scoped<AccessRole>("AccessRoles");
        Scoped<AuditEntry>("AuditEntries");
        Scoped<Session>("Sessions");
        Scoped<Employee>("Employees"); Scoped<Employment>("EmploymentHistory");
        Scoped<EmployeeDocument>("EmployeeDocuments");
        Scoped<Publication>("Publications");
        b.Entity<Publication>().HasOne<OrgItem>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.DepartmentId }).OnDelete(DeleteBehavior.Restrict);
        Scoped<Acknowledgment>("Acknowledgments");
        b.Entity<Publication>().HasIndex(x => new { x.TenantId, x.CompanyId, x.Kind, x.Title, x.Revision }).IsUnique();
        b.Entity<Acknowledgment>().HasIndex(x => new { x.TenantId, x.CompanyId, x.PublicationId, x.Reader }).IsUnique();
        b.Entity<Acknowledgment>().HasOne<Publication>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.PublicationId }).OnDelete(DeleteBehavior.Restrict);
        Scoped<WorkShift>("Shifts"); Scoped<Punch>("PunchEvents");
        Scoped<Holiday>("Holidays"); Scoped<LeaveType>("LeaveTypes");
        Scoped<Credit>("LeaveLedger"); Scoped<Request>("WorkRequests");
        Scoped<Salary>("SalaryVersions"); Scoped<Payslip>("Payslips");
        Scoped<CommandReceipt>("CommandReceipts"); b.ConfigureWorkforce();
        Scoped<ReviewRule>("ReviewRules");
        b.Entity<ReviewRule>().HasIndex(x => new { x.TenantId, x.CompanyId, x.Revision }).IsUnique();
        b.Entity<ServiceRequest>().HasOne<Account>().WithMany().HasForeignKey(x => x.FirstReviewer).OnDelete(DeleteBehavior.Restrict);
        Scoped<ServiceRequest>("ServiceRequests");
        b.Entity<ServiceRequest>().HasIndex(x => new { x.TenantId, x.CompanyId, x.Requester, x.SubmittedUtc });
        b.Entity<ServiceRequest>().HasOne<Account>().WithMany().HasForeignKey(x => x.Requester).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ServiceRequest>().HasOne<Account>().WithMany().HasForeignKey(x => x.Reviewer).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AccessRole>().HasIndex(x => new { x.TenantId, x.CompanyId, x.Name }).IsUnique();
        b.Entity<OrgItem>().HasIndex(x => new { x.TenantId, x.CompanyId, x.Kind, x.Name }).IsUnique();
        b.Entity<AuditEntry>().HasIndex(x => new { x.TenantId, x.CompanyId, x.AtUtc });
        b.Entity<Session>().HasIndex(x => new { x.TenantId, x.CompanyId, x.UserId });
        var member = b.Entity<Membership>().ToTable("TenantUsers");
        member.HasOne<AccessRole>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.RoleId }).OnDelete(DeleteBehavior.Restrict);
        member.HasQueryFilter(m => m.TenantId == tenantId && m.UserId == actorId);
        member.HasKey(m => new { m.TenantId, m.UserId });
        member.HasOne(m => m.Company).WithMany().HasForeignKey(m => new { m.TenantId, m.CompanyId }).OnDelete(DeleteBehavior.Restrict);
        member.HasOne(m => m.Tenant).WithMany().HasForeignKey(m => m.TenantId).OnDelete(DeleteBehavior.Restrict);
        member.HasOne<Account>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
