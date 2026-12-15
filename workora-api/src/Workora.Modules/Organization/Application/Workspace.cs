namespace Workora.Organization.Application;

public record Workspace(Guid TenantId, Guid CompanyId, string Company, string? Theme = null);
public interface IWorkspaceDirectory
{
    Task<Workspace?> FindAsync(Guid userId, string slug);
}
