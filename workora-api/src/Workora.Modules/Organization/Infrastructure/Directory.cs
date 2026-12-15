using Microsoft.EntityFrameworkCore;
using Workora.Organization.Application;
using Workora.Organization.Domain;

namespace Workora.Organization.Infrastructure;

public sealed class WorkspaceDirectory(PlatformDb db) : IWorkspaceDirectory
{
    public async Task<Workspace?> FindAsync(Guid userId, string slug)
    {
        var tenant = await db.Set<Tenant>().Where(t => t.Active && t.Slug == slug)
            .Select(t => (Guid?)t.Id).SingleOrDefaultAsync();
        if (!tenant.HasValue) return null;
        db.Bind(tenant.Value, userId);
        return await db.Set<Membership>().Where(m => m.TenantId == tenant && m.UserId == userId && m.Active &&
            m.Tenant.Active && m.Tenant.Slug == slug && m.Company.TenantId == m.TenantId)
            .Select(m => new Workspace(m.TenantId, m.CompanyId, m.Company.LegalName, m.Company.Theme))
            .SingleOrDefaultAsync();
    }
}
