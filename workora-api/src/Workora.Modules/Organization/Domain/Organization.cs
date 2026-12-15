using System.ComponentModel.DataAnnotations;

namespace Workora.Organization.Domain;

public sealed class Tenant
{
    public Guid Id { get; init; }
    [MaxLength(100)] public required string Slug { get; init; }
    public bool Active { get; set; }
}

public sealed class Company
{
    [MaxLength(20)] public string? Theme { get; set; }
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid Id { get; init; }
    [MaxLength(200)] public required string LegalName { get; set; }
}

public sealed class Membership
{
    public bool Owner { get; init; }
    public Guid? RoleId { get; set; }
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public Guid UserId { get; init; }
    public Guid CompanyId { get; init; }
    public bool Active { get; set; }
    public Company Company { get; init; } = null!;
    public Tenant Tenant { get; init; } = null!;
}

public abstract class CompanyRow
{
    public Guid TenantId { get; init; }
    public Guid CompanyId { get; init; }
    public Guid Id { get; init; } = Guid.NewGuid();
}
public sealed class OrgItem : CompanyRow
{
    public required string Kind { get; init; }
    [MaxLength(120)] public required string Name { get; set; }
    public bool Active { get; set; } = true;
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
}
public sealed class AccessRole : CompanyRow
{
    [MaxLength(120)] public required string Name { get; set; }
    public string Grants { get; set; } = "";
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
}
public sealed class AuditEntry : CompanyRow
{
    public Guid Actor { get; init; }
    public required string Action { get; init; }
    public Guid Target { get; init; }
    public required string Trace { get; init; }
    public DateTime AtUtc { get; init; } = DateTime.UtcNow;
}
public sealed class Session : CompanyRow
{
    public Guid UserId { get; init; }
    public required string Stamp { get; init; }
    [ConcurrencyCheck] public string? RefreshHash { get; set; }
    public DateTime Started { get; init; } = DateTime.UtcNow;
    public DateTime Expires { get; set; } = DateTime.UtcNow.AddMinutes(10);
    public bool Revoked { get; set; }
}

public sealed class ServiceRequest : CompanyRow
{
    [MaxLength(120)] public string? JobTitle { get; init; }
    public int? Headcount { get; init; }
    public Guid Requester { get; init; }
    [MaxLength(500)] public required string Details { get; init; }
    public DateTime SubmittedUtc { get; init; } = DateTime.UtcNow;
    [ConcurrencyCheck] public string Status { get; private set; } = "Pending";
    public int RuleVersion { get; init; }
    public bool DualReview { get; init; }
    [ConcurrencyCheck] public Guid? FirstReviewer { get; private set; }
    public Guid? Reviewer { get; private set; }
    public DateTime? DecidedUtc { get; private set; }
    public bool Read { get; set; }

    public bool Decide(Guid actor, bool approve)
    {
        if (actor == Requester || Status != "Pending" || actor == FirstReviewer) return false;
        if (approve && DualReview && FirstReviewer == null)
        {
            FirstReviewer = actor;
            return true;
        }
        Reviewer = actor;
        Status = approve ? "Approved" : "Rejected";
        DecidedUtc = DateTime.UtcNow;
        return true;
    }
}

public sealed class ReviewRule : CompanyRow
{
    public int Revision { get; init; }
    public bool DualReview { get; init; }
}
