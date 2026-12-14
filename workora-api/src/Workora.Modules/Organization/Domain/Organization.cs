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
    public Guid TenantId { get; init; }
    public Guid Id { get; init; }
    [MaxLength(200)] public required string LegalName { get; init; }
}

public sealed class Membership
{
    public Guid TenantId { get; init; }
    public Guid UserId { get; init; }
    public Guid CompanyId { get; init; }
    public bool Active { get; set; }
    public Company Company { get; init; } = null!;
    public Tenant Tenant { get; init; } = null!;
}
