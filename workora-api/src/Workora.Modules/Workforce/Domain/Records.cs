using Workora.Organization.Domain;
namespace Workora.Workforce.Domain;

public sealed class Employee : CompanyRow
{
    public int? SharedBirthday { get; set; }
    public Guid UserId { get; init; }
    public required string Code { get; init; }
    public required string Name { get; set; }
    public DateOnly Joined { get; init; }
    public Guid? ManagerId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? DesignationId { get; set; }
    public bool Active { get; set; } = true;
    public Guid Version { get; set; } = Guid.NewGuid();
}

public abstract class EmployeeRow : CompanyRow
{
    public Guid EmployeeId { get; init; }
}

public sealed class Employment : EmployeeRow
{
    public DateTime EffectiveUtc { get; init; } = DateTime.UtcNow;
    public required string Name { get; init; }
    public string? Department { get; init; }
    public string? Designation { get; init; }
    public string? Manager { get; init; }
    public bool Active { get; init; }
}

public sealed class WorkShift : EmployeeRow
{
    public DateOnly Day { get; init; }
    public DateTime StartUtc { get; init; }
    public DateTime EndUtc { get; init; }
    public int GraceMinutes { get; init; }
    public bool Remote { get; init; }
}

public sealed class Punch : EmployeeRow
{
    public Guid ShiftId { get; init; }
    public required string Kind { get; init; }
    public DateTime AtUtc { get; init; }
    public Guid? DeviceEvent { get; init; }
    public string Source { get; init; } = "Web";
}

public sealed class Holiday : CompanyRow
{
    public DateOnly Day { get; init; }
    public required string Name { get; init; }
    public bool Paid { get; init; }
}

public sealed class LeaveType : CompanyRow
{
    public bool PartialAllowed { get; init; }
    public required string Name { get; init; }
    public bool Paid { get; init; }
}

public sealed class Credit : EmployeeRow
{
    public Guid TypeId { get; init; }
    public DateOnly Day { get; init; }
    public decimal Units { get; init; }
    public required string Reason { get; init; }
    public Guid? SourceId { get; init; }
}

public sealed class Request : EmployeeRow
{
    public required string Kind { get; init; }
    public DateOnly Day { get; init; }
    public Guid? TypeId { get; init; }
    public int Minutes { get; init; }
    public Guid CreatedBy { get; init; }
    public string Status { get; set; } = "Pending";
    public Guid? ReviewedBy { get; set; }
}

public sealed class Salary : EmployeeRow
{
    public DateOnly Month { get; init; }
    public decimal Basic { get; init; }
    public decimal Allowance { get; init; }
    public required string Currency { get; init; }
}

public sealed class Payslip : EmployeeRow
{
    public DateOnly Month { get; init; }
    public string Status { get; set; } = "Draft";
    public Guid Maker { get; init; }
    public Guid? Checker { get; set; }
    public Guid? Finalizer { get; set; }
    public required string Snapshot { get; init; }
    public decimal Gross { get; init; }
    public decimal Deductions { get; init; }
    public decimal Net { get; init; }
    public required string Currency { get; init; }
}

public sealed class CommandReceipt : CompanyRow
{
    public Guid Actor { get; init; }
    public required string Digest { get; init; }
}

public sealed class EmployeeDocument : EmployeeRow
{
    public required string Title { get; init; }
    public Guid ObjectId { get; init; }
    public DateTime RegisteredUtc { get; init; } = DateTime.UtcNow;
    public bool Archived { get; set; }
}
