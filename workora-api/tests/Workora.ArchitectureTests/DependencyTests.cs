using Workora.Organization.Domain;
using Workora.Organization.Application;
using Workora.Organization.Infrastructure;
using Xunit;

public class DependencyTests
{
    [Fact]
    public void OrganizationUsesInwardDependencies()
    {
        var domain = typeof(Membership).Assembly;
        var application = typeof(IWorkspaceDirectory).Assembly;
        Assert.Equal("Workora.Domain", domain.GetName().Name);
        Assert.Equal("Workora.Application", application.GetName().Name);
        Assert.Equal("Workora.Infrastructure", typeof(WorkspaceDirectory).Assembly.GetName().Name);
        foreach (var layer in new[] { domain, application })
        {
            Assert.DoesNotContain(layer.GetReferencedAssemblies(), reference =>
                reference.Name is "Workora.Api" or "Workora.Infrastructure"
                || reference.Name!.StartsWith("Microsoft.EntityFrameworkCore")
                || reference.Name.StartsWith("Microsoft.AspNetCore"));
        }
        Assert.DoesNotContain(domain.GetReferencedAssemblies(), r => r.Name == "Workora.Application");
    }
}
