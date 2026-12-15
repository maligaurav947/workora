using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Workora.Organization.Application;

public sealed record CompanyNotice(Guid TenantId, Guid CompanyId, string Title, string Content,
    DateTimeOffset PublishAt, DateTimeOffset ExpiresAt);

public sealed record PublishedNotice(string Title, string Content, DateTimeOffset PublishAt);

public sealed record DashboardSummary(string Company, string Workspace, DateTimeOffset? SignedInAt,
    DateTimeOffset? ExpiresAt, PublishedNotice[] Announcements, string[] Rights, bool SetupRequired, string? Theme);

public sealed class DashboardOptions
{
    public CompanyNotice[] Announcements { get; set; } = [];

    public PublishedNotice[] ForCompany(Workspace current, DateTimeOffset now) =>
        Announcements.Where(n => n.TenantId == current.TenantId && n.CompanyId == current.CompanyId &&
            n.PublishAt <= now && now < n.ExpiresAt)
            .OrderByDescending(n => n.PublishAt).Take(5)
            .Select(n => new PublishedNotice(n.Title, n.Content, n.PublishAt.ToUniversalTime())).ToArray();
}

internal static class Dashboard
{
    internal static async Task<DashboardSummary> Summary(HttpContext context, IOptionsSnapshot<DashboardOptions> options, Administration administration)
    {
        var current = (Workspace)context.Items["current"]!;
        var ticket = (await context.AuthenticateAsync()).Properties!;
        var access = await administration.NavigationAccess();
        context.Response.Headers.CacheControl = "private, no-store";
        return new DashboardSummary(current.Company, context.User.FindFirst("workspace")!.Value,
            ticket.IssuedUtc, ticket.ExpiresUtc, options.Value.ForCompany(current, DateTimeOffset.UtcNow), access.Rights, access.SetupRequired, current.Theme);
    }
}
