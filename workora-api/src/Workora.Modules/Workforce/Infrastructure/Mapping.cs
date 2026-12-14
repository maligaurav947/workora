using Microsoft.EntityFrameworkCore;
using Workora.Workforce.Domain;
using Workora.Organization.Domain;
namespace Workora.Workforce.Infrastructure;

public static class Mapping
{
    public static void ConfigureWorkforce(this ModelBuilder b)
    {
        var employee = b.Entity<Employee>();
        employee.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        employee.HasIndex(x => new { x.TenantId, x.CompanyId, x.UserId }).IsUnique();
        employee.Property(x => x.Version).IsConcurrencyToken();
        employee.HasOne<Membership>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.UserId }).HasPrincipalKey(x => new { x.TenantId, x.CompanyId, x.UserId }).OnDelete(DeleteBehavior.Restrict);
        employee.HasOne<Employee>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.ManagerId }).OnDelete(DeleteBehavior.Restrict);
        employee.HasOne<OrgItem>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.DepartmentId }).OnDelete(DeleteBehavior.Restrict);
        employee.HasOne<OrgItem>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.DesignationId }).OnDelete(DeleteBehavior.Restrict);
        void Owned<T>() where T : EmployeeRow => b.Entity<T>().HasOne<Employee>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.EmployeeId }).OnDelete(DeleteBehavior.Restrict);
        Owned<Employment>(); Owned<WorkShift>(); Owned<Punch>(); Owned<Credit>(); Owned<Request>(); Owned<Salary>(); Owned<Payslip>();
        Owned<EmployeeDocument>();
        b.Entity<EmployeeDocument>().HasIndex(x => new { x.TenantId, x.CompanyId, x.ObjectId }).IsUnique();
        b.Entity<Punch>().HasIndex(x => new { x.TenantId, x.CompanyId, x.DeviceEvent }).IsUnique();
        b.Entity<WorkShift>().HasIndex(x => new { x.TenantId, x.CompanyId, x.EmployeeId, x.Day }).IsUnique();
        b.Entity<Punch>().HasOne<WorkShift>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.EmployeeId, x.ShiftId }).HasPrincipalKey(x => new { x.TenantId, x.CompanyId, x.EmployeeId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Holiday>().HasIndex(x => new { x.TenantId, x.CompanyId, x.Day }).IsUnique();
        b.Entity<LeaveType>().HasIndex(x => new { x.TenantId, x.CompanyId, x.Name }).IsUnique();
        b.Entity<Credit>().HasOne<LeaveType>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.TypeId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Request>().HasOne<LeaveType>().WithMany().HasForeignKey(x => new { x.TenantId, x.CompanyId, x.TypeId }).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Request>().Property(x => x.Status).IsConcurrencyToken();
        b.Entity<Payslip>().Property(x => x.Status).IsConcurrencyToken();
        b.Entity<Payslip>().HasIndex(x => new { x.TenantId, x.CompanyId, x.EmployeeId, x.Month }).IsUnique().HasFilter("\"Status\" <> 'Voided'");
        b.Entity<Salary>().HasIndex(x => new { x.TenantId, x.CompanyId, x.EmployeeId, x.Month }).IsUnique();
    }
}
