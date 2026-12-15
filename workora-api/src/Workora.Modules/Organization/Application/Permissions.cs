namespace Workora.Organization.Application;

public static class Permissions
{
    public static readonly string[] Delegable = ["company.edit", "branches.manage", "locations.manage", "departments.manage", "designations.manage", "audit.read", "employees.manage", "employees.documents.manage", "attendance.manage", "leave.manage", "payroll.prepare", "payroll.approve", "payroll.finalize", "requests.review", "requests.report", "publications.manage", "reports.summary.export", "requests.configure", "recruitment.request", "recruitment.review"];
    public static readonly string[] Kinds = ["branches", "locations", "departments", "designations"];
    public static string[] Resolve(bool secure, bool owner, string? grants)
    {
        if (!secure) return [];
        return owner ? [.. Delegable.Where(g => !g.StartsWith("payroll.") && g != "employees.documents.manage"), "users.manage", "settings.roles.manage"] :
            Delegable.Intersect((grants ?? "").Split(',')).ToArray();
    }
}
