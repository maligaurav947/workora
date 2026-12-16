using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Workora.Organization.Application;
using Workora.Organization.Domain;
using Workora.Workforce.Domain;
using Workora.Workforce.Application;

internal record CommandBatch(Workforce.Command[] Rows);

internal static class WorkforceEndpoints
{
    public static void MapWorkforce(this WebApplication app)
    {
        var g = app.MapGroup("/api/v1/workforce").RequireAuthorization("member");
        g.MapGet("", (Workforce service, Guid? employeeId, DateOnly? month) => service.Read(employeeId, month));
        g.MapGet("/overview", (Workforce service, DateOnly day, bool? export) => service.Overview(day, export == true));
        g.MapGet("/summary.xlsx", (Workforce service, DateOnly day) => service.Overview(day, true, true));
        g.MapGet("/letters/{employeeId:guid}", (Workforce service, Guid employeeId) => service.EmploymentLetter(employeeId));
        g.MapGet("/documents/{id:guid}", (Workforce service, Guid id) => service.Download(id));
        g.MapPost("/uploads/{employeeId:guid}", (Workforce service, Guid employeeId) => service.Quarantine(employeeId))
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(5242880));
        g.MapPost("/batch/{action}", (Workforce service, string action, CommandBatch input) => service.Batch(action, input))
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(524288));
        g.MapPost("/{action}", (Workforce service, string action, Workforce.Command input) => service.Write(action, input));
    }
}

internal sealed partial class Workforce(PlatformDb db, IHttpContextAccessor accessor, Administration admin)
{
    private HttpContext Context => accessor.HttpContext!;
    private Workspace Scope => (Workspace)Context.Items["current"]!;
    private Guid Actor => ((Account)Context.Items["account"]!).Id;
    private Guid T => Scope.TenantId;
    private Guid C => Scope.CompanyId;
    private IQueryable<R> Rows<R>() where R : CompanyRow => db.Set<R>().Where(x => x.TenantId == T && x.CompanyId == C);
    private IQueryable<R> For<R>(Guid employee) where R : EmployeeRow => Rows<R>().Where(x => x.EmployeeId == employee);
    private static DateOnly Month(DateOnly day) => new(day.Year, day.Month, 1);
    private static IResult Invalid(string detail) => Results.Problem(statusCode: 400, detail: detail);
    private string[] rights = [];
    private bool Can(string grant) => rights.Contains(grant);
    private bool Payroll => rights.Any(g => g.StartsWith("payroll."));
    private bool Directory => Can("employees.documents.manage") || Payroll || Can("employees.manage") || Can("attendance.manage") || Can("leave.manage");

    internal async Task<IResult> Read(Guid? employeeId, DateOnly? month)
    {
        rights = await admin.Rights();
        var start = Month(month ?? DateOnly.FromDateTime(DateTime.UtcNow));
        if (start.Year is < 1900 or > 9900) return Results.BadRequest();
        var end = start.AddMonths(1);
        var employees = await Rows<Employee>().Where(e => Directory || e.UserId == Actor).OrderBy(x => x.Code).ToListAsync();
        var person = employeeId == null ? employees.FirstOrDefault(x => x.UserId == Actor) ?? employees.FirstOrDefault() : employees.Find(x => x.Id == employeeId);
        if (employeeId != null && person == null) return Results.NotFound();
        var own = person?.UserId == Actor;
        var id = person?.Id ?? Guid.Empty;
        var hr = Can("employees.manage");
        var org = hr ? await Rows<OrgItem>().Where(x => x.Active && (x.Kind == "departments" || x.Kind == "designations")).OrderBy(x => x.Name).Select(x => new { x.Id, x.Kind, x.Name }).ToListAsync() : null;
        var types = await Rows<LeaveType>().OrderBy(x => x.Name).ToListAsync();
        var holidays = await Rows<Holiday>().Where(x => x.Day >= start && x.Day < end).OrderBy(x => x.Day).ToListAsync();
        var requests = await For<Request>(id).Where(x => x.Day >= start && x.Day < end).OrderBy(x => x.Day).ToListAsync();
        // Return only the counts and dates a reviewer needs to find the next profile.
        var attendanceReview = Can("attendance.manage");
        var leaveReview = Can("leave.manage");
        var reviewQueue = attendanceReview || leaveReview
            ? await (from pending in Rows<Request>()
                     join worker in Rows<Employee>() on pending.EmployeeId equals worker.Id
                     where worker.Active && worker.UserId != Actor && pending.CreatedBy != Actor
                         && pending.Day >= start && pending.Day < end && pending.Status == "Pending"
                         && ((leaveReview && pending.Kind == "Leave") ||
                             (attendanceReview && (pending.Kind == "Correction" || pending.Kind == "Overtime")))
                     group pending by new { pending.EmployeeId, pending.Kind } into items
                     select new { items.Key.EmployeeId, items.Key.Kind, count = items.Count(), oldest = items.Min(x => x.Day) })
                .OrderBy(x => x.oldest).ThenBy(x => x.EmployeeId).ThenBy(x => x.Kind).ToListAsync()
            : null;
        var shifts = await For<WorkShift>(id).Where(x => x.Day >= start && x.Day < end).OrderBy(x => x.Day).ToListAsync();
        var ids = shifts.Select(x => x.Id).ToArray();
        var punches = await For<Punch>(id).Where(x => ids.Contains(x.ShiftId)).OrderBy(x => x.AtUtc).ToListAsync();
        var ledger = own || Can("leave.manage") ? await For<Credit>(id).Where(x => x.Day.Year == start.Year).ToListAsync() : [];
        var salary = Payroll && !own ? await For<Salary>(id).Where(x => x.Month <= start).OrderByDescending(x => x.Month).FirstOrDefaultAsync() : null;
        var slip = await For<Payslip>(id).Where(x => x.Month == start && x.Status != "Voided" && (Payroll && !own || (own && x.Status == "Published"))).SingleOrDefaultAsync();
        var history = own || hr ? await For<Employment>(id).OrderByDescending(x => x.EffectiveUtc).Take(50).ToListAsync() : [];
        var team = Can("leave.manage"); var calendar = await Rows<Request>().Where(x => x.Day >= start && x.Day < end && x.Status == "Approved" && x.Kind == "Leave").Join(Rows<Employee>().Where(e => e.ManagerId == id && own || team), x => x.EmployeeId, e => e.Id, (x, e) => new { x.Day, e.Name }).ToListAsync();
        var docs = own || Can("employees.documents.manage") ? await For<EmployeeDocument>(id).Where(x => !x.Archived).Select(x => new { x.Id, x.Title, x.RegisteredUtc }).ToListAsync() : [];
        var report = Payroll ? await (from p in Rows<Payslip>() join emp in Rows<Employee>() on p.EmployeeId equals emp.Id where p.Month == start && p.Status != "Voided" && (emp.UserId != Actor || p.Status == "Published") orderby emp.Code select new { emp.Name, p.Currency, p.Status, p.Gross, p.Deductions, p.Net }).ToListAsync() : null;
        if (report != null || slip != null || salary != null) { db.Record(Context, "payroll.view", id); await db.SaveChangesAsync(); }
        return Results.Ok(new
        {
            rights,
            own,
            reviewQueue,
            payrollBlockedByRequests = Can("payroll.prepare") && !own && person != null &&
                requests.Any(x => x.Status == "Pending"),
            sharedBirthday = own ? person?.SharedBirthday : null,
            org,
            docs,
            report,
            reconciliation = report?.GroupBy(r => new { r.Currency, r.Status }).Select(g => new {
                g.Key.Currency, g.Key.Status, count = g.Count(), gross = g.Sum(r => r.Gross),
                deductions = g.Sum(r => r.Deductions), net = g.Sum(r => r.Net),
                balanced = g.All(r => r.Gross - r.Deductions == r.Net)
            }),
            geofence = Geofence,
            vault = VaultReady,
            uploads = Can("employees.documents.manage") && Intake != null,
            device = Settings["DeviceKey"] != null,
            employeeId = person?.Id,
            history,
            calendar,
            employees = employees.Select(e => new { e.Id, e.Code, e.Name, e.Active, e.Joined, details = hr ? new { e.UserId, e.ManagerId, e.DepartmentId, e.DesignationId, e.Version } : null }),
            holidays,
            types = types.Select(t => new { t.Id, t.Name, t.Paid, t.PartialAllowed, balance = ledger.Where(x => x.TypeId == t.Id).Sum(x => x.Units) }),
            requests = requests.Where(x => own || (x.Kind == "Leave" ? Can("leave.manage") : Can("attendance.manage"))).Select(x => new { x.Id, x.Kind, x.Status, x.Day, x.Minutes, x.TypeId, canReview = x.CreatedBy != Actor && !own }),
            shifts = shifts.Where(_ => own || Can("attendance.manage")).Select(x => new
            {
                x.Id,
                x.Day,
                x.StartUtc,
                x.EndUtc,
                x.Remote,
                events = punches.Where(p => p.ShiftId == x.Id).Select(p => new { p.Kind, p.AtUtc, p.Source }),
                hours = Calculations.Summarize(Calculations.AfterLeave(x, ApprovedLeave(requests, x.Day)), punches.Where(p => p.ShiftId == x.Id), Correction(requests, x.Day))
            }),
            salary,
            slip = slip == null ? null : new { slip.Id, slip.Status, slip.Gross, slip.Net, slip.Deductions, slip.Currency, slip.Snapshot, next = Next(slip), canVoid = CanVoid(slip) }
        });
    }
    public sealed record Command(Guid? EmployeeId, Guid? Id, Guid? Version, string? Name, string? Email, Guid? ManagerId, Guid? DepartmentId, Guid? DesignationId, bool? Active,
    DateOnly Day, DateTimeOffset Start, DateTimeOffset End, int Minutes, bool Remote, bool Paid, Guid? TypeId, string? Kind, decimal Units, decimal Basic, decimal Allowance, string? Currency, Inputs? Adjustments, int Divisor, int MinimumMinutes, string? Reference, string? Status, Location? Position);

    internal async Task<IResult> Write(string action, Command input)
    {
        if (!Guid.TryParse(Context.Request.Headers["Idempotency-Key"], out var key) || key == Guid.Empty) return Invalid("Supply a unique Idempotency-Key.");
        var digest = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { action, input = input with { Position = null } })));
        await using var tx = await db.Database.BeginTransactionAsync();
        // Serialize balance, hierarchy, punch and payroll checks per company, including concurrent retries.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({C.ToString()},0))");
        rights = await admin.Rights();
        var receipt = await Rows<CommandReceipt>().SingleOrDefaultAsync(x => x.Id == key);
        if (receipt != null) return receipt.Actor == Actor && receipt.Digest == digest ? Results.NoContent() : Results.Conflict();
        var e = await Rows<Employee>().SingleOrDefaultAsync(x => x.Id == input.EmployeeId);
        var result = await Apply(action, input, e);
        if (result is not IStatusCodeHttpResult { StatusCode: 204 }) return result;
        db.Add(new CommandReceipt { Id = key, TenantId = T, CompanyId = C, Actor = Actor, Digest = digest });
        db.Record(Context, "workforce." + action, input.Id ?? e?.Id ?? key);
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); return result; }
        catch (DbUpdateException) { return Results.Conflict(); }
    }
    private async Task<IResult> Apply(string action, Command a, Employee? e)
    {
        if (action is "publish" or "acknowledge") return await Publish(action, a);
        if (action == "birthday")
        {
            if (e == null || e.UserId != Actor || !e.Active) return Results.Forbid();
            if (a.Active == true && a.Day.Year != 2000) return Invalid("Use the birthday month and day without a birth year.");
            e.SharedBirthday = a.Active == true ? a.Day.Month * 100 + a.Day.Day : null;
            e.Version = Guid.NewGuid();
            return Results.NoContent();
        }
        if (action == "employee") return await EmployeeEdit(a, e);
        if (action is "holiday" or "leave-type")
        {
            if (!Can("leave.manage")) return Results.Forbid();
            if (a.Name?.Trim() is not { Length: > 0 and <= 100 } name) return Results.BadRequest();
            if (action == "holiday")
            {
                if (a.Day.Year < 1900 || await Rows<Payslip>().AnyAsync(x => x.Month == Month(a.Day) && x.Status != "Voided") || await Rows<Request>().AnyAsync(x => x.Kind == "Leave" && x.Day == a.Day && (x.Status == "Approved" || x.Status == "Pending"))) return Results.Conflict();
                db.Add(new Holiday { TenantId = T, CompanyId = C, Name = name, Day = a.Day, Paid = a.Paid });
            }
            else db.Add(new LeaveType { TenantId = T, CompanyId = C, Name = name, Paid = a.Paid, PartialAllowed = a.Active == true });
            return Results.NoContent();
        }
        if (e == null || (!Directory && e.UserId != Actor)) return Results.NotFound();
        if (action is "document" or "archive") return await Document(e, a, action);
        if (action is "advance" or "void") return await Advance(e, a, action == "void");
        if (action is "run" or "salary" && !Can("payroll.prepare")) return Results.Forbid();
        if (action is "shift" or "device" && !Can("attendance.manage")) return Results.Forbid();
        if (action is "carry" or "grant" or "comp-off" or "accrue" or "expire" && !Can("leave.manage")) return Results.Forbid();
        if (action is "request" or "punch" && e.UserId != Actor) return Results.Forbid();
        if (a.Day.Year is < 1900 or > 9900 || a.Day < e.Joined && Month(a.Day) != Month(e.Joined)) return Invalid("Use a date within employment.");
        if (await For<Payslip>(e.Id).AnyAsync(x => x.Month == Month(a.Day) && x.Status != "Voided")) return Invalid("This payroll period has a snapshot.");
        if (action is "salary" or "run") return await Pay(e, a, action);
        if (!e.Active || a.Day < e.Joined) return Invalid("Select an active employee and valid work date.");
        return await Time(e, a, action);
    }
    private async Task<IResult> EmployeeEdit(Command a, Employee? employee)
    {
        if (!Can("employees.manage")) return Results.Forbid();
        if (a.Name?.Trim() is not { Length: > 0 and <= 120 } name) return Results.BadRequest();
        if (a.EmployeeId is null)
        {
            if (a.Email is not { Length: > 0 and <= 254 } || a.Day.Year is < 1900 or > 9900) return Results.BadRequest();
            var user = await (from m in db.Set<Membership>().IgnoreQueryFilters()
                              join u in db.Users on m.UserId equals u.Id
                              where m.TenantId == T && m.CompanyId == C && m.Active && u.Active && u.NormalizedUserName == a.Email.Trim().ToUpperInvariant()
                              select (Guid?)u.Id).SingleOrDefaultAsync();
            if (user == null) return Invalid("Use an active workspace member email.");
            var number = await Rows<Employee>().CountAsync() + 1;
            employee = new Employee { TenantId = T, CompanyId = C, UserId = user.Value, Code = $"EMP-{C.ToString("N")[..6].ToUpperInvariant()}-{number:D5}", Name = name, Joined = a.Day };
            db.Add(employee);
        }
        else if (employee == null) return Results.NotFound();
        else if (a.Version != employee.Version) return Results.Conflict();
        var org = await Rows<OrgItem>().Where(x => x.Active).ToListAsync();
        var department = org.Find(x => x.Id == a.DepartmentId && x.Kind == "departments");
        var title = org.Find(x => x.Id == a.DesignationId && x.Kind == "designations");
        if (a.DepartmentId != null && department == null || a.DesignationId != null && title == null) return Results.BadRequest();
        var managers = await Rows<Employee>().ToDictionaryAsync(x => x.Id);
        var visited = new HashSet<Guid> { employee.Id };
        var parent = a.ManagerId;
        while (parent is Guid manager)
        {
            if (!visited.Add(manager) || !managers.TryGetValue(manager, out var row) || !row.Active) return Invalid("Choose an active manager without a reporting cycle.");
            parent = row.ManagerId;
        }
        if (a.Active == false && managers.Values.Any(x => x.Active && x.ManagerId == employee.Id)) return Invalid("Reassign direct reports first.");
        employee.Name = name; employee.Active = a.Active ?? true; employee.ManagerId = a.ManagerId; employee.DepartmentId = a.DepartmentId; employee.DesignationId = a.DesignationId; employee.Version = Guid.NewGuid();
        db.Add(new Employment { TenantId = T, CompanyId = C, EmployeeId = employee.Id, Name = name, Active = employee.Active, Manager = a.ManagerId is Guid id ? managers[id].Name : null, Department = department?.Name, Designation = title?.Name });
        return Results.NoContent();
    }
}
