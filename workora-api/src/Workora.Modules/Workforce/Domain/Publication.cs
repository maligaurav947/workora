using Workora.Organization.Domain;
namespace Workora.Workforce.Domain;

public sealed class Publication : CompanyRow
{
    public Guid? DepartmentId { get; init; }
    public required string Title { get; init; }
    public required string Body { get; init; }
    public required string Kind { get; init; }
    public int Revision { get; init; }
    public DateTime PublishedUtc { get; init; }
    public Guid Author { get; init; }
}

public sealed class Acknowledgment : CompanyRow
{
    public Guid PublicationId { get; init; }
    public Guid Reader { get; init; }
    public DateTime ReadUtc { get; init; }
}
