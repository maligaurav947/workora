namespace Workora.Organization.Application;

public record Workspace(Guid TenantId, Guid CompanyId, string Company);
public interface IWorkspaceDirectory
{
    Task<Workspace?> FindAsync(Guid userId, string slug);
}
