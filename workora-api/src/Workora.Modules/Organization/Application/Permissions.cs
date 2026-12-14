namespace Workora.Organization.Application;

public static class Permissions
{
    public static readonly string[] Delegable = ["company.edit", "branches.manage", "locations.manage", "departments.manage", "designations.manage", "audit.read", "requests.review", "requests.report"];
    public static readonly string[] Kinds = ["branches", "locations", "departments", "designations"];
    public static string[] Resolve(bool secure, bool owner, string? grants)
    {
        if (!secure) return [];
        return owner ? [.. Delegable, "users.manage", "settings.roles.manage"] :
            Delegable.Intersect((grants ?? "").Split(',')).ToArray();
    }
}
