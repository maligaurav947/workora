using Workora.Organization.Domain;
using Workora.Organization.Application;
using Xunit;

public class ServiceRequestTests
{
    [Theory]
    [InlineData(true, "Approved")]
    [InlineData(false, "Rejected")]
    public void DecisionsAreIndependentAndFinal(bool approve, string expected)
    {
        var employee = Guid.NewGuid();
        var reviewer = Guid.NewGuid();
        var row = new ServiceRequest { Requester = employee, Details = "Employment letter" };
        Assert.False(row.Decide(employee, approve));
        Assert.Null(row.DecidedUtc);
        Assert.True(row.Decide(reviewer, approve));
        Assert.False(row.Decide(Guid.NewGuid(), !approve));
        Assert.Equal(expected, row.Status);
        Assert.Equal(reviewer, row.Reviewer);
        Assert.NotNull(row.DecidedUtc);
        Assert.False(row.Read);
    }

    [Fact]
    public void ReportsAndReviewRequireSeparateSecureGrants()
    {
        Assert.Empty(Permissions.Resolve(false, true, "requests.report,requests.review"));
        Assert.Equal(new[] { "requests.report" }, Permissions.Resolve(true, false, "requests.report"));
        Assert.Equal(new[] { "requests.review" }, Permissions.Resolve(true, false, "requests.review"));
    }
}
