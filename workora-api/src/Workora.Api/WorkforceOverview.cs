using Microsoft.EntityFrameworkCore;
using Workora.Organization.Domain;
using Workora.Workforce.Application;
using Workora.Workforce.Domain;

internal sealed partial class Workforce
{
    private IQueryable<Publication> CurrentPublications() => Rows<Publication>().Where(p =>
        !db.Set<Publication>().Any(q => q.TenantId == p.TenantId && q.CompanyId == p.CompanyId &&
            q.Title == p.Title && q.Kind == p.Kind && q.Revision > p.Revision));

    private async Task<IResult> Publish(string action, Command input)
    {
        if (action == "acknowledge")
        {
            var policy = await CurrentPublications().SingleOrDefaultAsync(p => p.Kind == "Policy" && p.Id == input.Id);
            if (policy == null) return Results.NotFound();
            if (!await Rows<Acknowledgment>().AnyAsync(a => a.PublicationId == policy.Id && a.Reader == Actor))
                db.Add(new Acknowledgment { TenantId = T, CompanyId = C, PublicationId = policy.Id, Reader = Actor, ReadUtc = DateTime.UtcNow });
            return Results.NoContent();
        }
        if (!Can("publications.manage")) return Results.Forbid();
        if (input.Kind is not ("Policy" or "Notice") ||
            input.Name?.Trim() is not { Length: > 0 and <= 100 } title ||
            input.Reference?.Trim() is not { Length: > 0 and <= 4000 } body) return Results.BadRequest();
        var previous = await CurrentPublications().SingleOrDefaultAsync(p => p.Kind == input.Kind && p.Title == title);
        if (previous?.Id != input.Version) return Results.Conflict();
        db.Add(new Publication { TenantId = T, CompanyId = C, Kind = input.Kind, Author = Actor,
            PublishedUtc = DateTime.UtcNow, Title = title, Body = body, Revision = (previous?.Revision ?? 0) + 1 });
        return Results.NoContent();
    }

    internal async Task<IResult> Overview(DateOnly day, bool export)
    {
        if (day.Year is < 1900 or > 9900) return Results.BadRequest();
        Context.Response.Headers.CacheControl = "private, no-store";
        rights = await admin.Rights();
        var editor = Can("publications.manage");
        var acknowledgments = Rows<Acknowledgment>();
        var publications = await CurrentPublications().OrderByDescending(x => x.PublishedUtc)
            .Select(p => new { p.Id, p.Title, p.Body, p.Kind, p.Revision, p.PublishedUtc,
                read = acknowledgments.Any(a => a.PublicationId == p.Id && a.Reader == Actor),
                readers = editor ? (int?)acknowledgments.Count(a => a.PublicationId == p.Id) : null }).ToListAsync();
        var holidays = await Rows<Holiday>().Where(h => h.Day >= day).OrderBy(h => h.Day)
            .Take(5).Select(h => new { h.Day, h.Name }).ToListAsync();
        var metrics = new Dictionary<string, int>();
        var departments = new Dictionary<string, int>();
        var now = DateTime.UtcNow;
        var start = Month(day);
        var end = start.AddMonths(1);
        var requests = Rows<Request>().Where(r => r.Day >= start && r.Day < end);
        if (Can("employees.manage"))
        {
            var staff = await Rows<Employee>().Where(e => e.Active).Select(e => new { e.DepartmentId, e.Joined }).ToListAsync();
            var names = await Rows<OrgItem>().Where(d => d.Kind == "departments").ToDictionaryAsync(d => d.Id, d => d.Name);
            metrics["Active employees now"] = staff.Count;
            metrics["Work anniversaries on date"] = staff.Count(e => e.Joined.Year < day.Year && e.Joined.AddYears(day.Year - e.Joined.Year) == day);
            foreach (var group in staff.GroupBy(e => names.GetValueOrDefault(e.DepartmentId ?? Guid.Empty, "Unassigned")))
                departments[group.Key] = group.Count();
        }
        if (Can("leave.manage"))
        {
            metrics["Approved leave days this month"] = await requests.CountAsync(r => r.Kind == "Leave" && r.Status == "Approved");
            metrics["Pending leave this month"] = await requests.CountAsync(r => r.Kind == "Leave" && r.Status == "Pending");
        }
        if (Can("attendance.manage"))
        {
            var shifts = await Rows<WorkShift>().Where(s => s.Day >= start && s.Day < end).ToListAsync();
            var ids = shifts.Select(s => s.Id).ToArray();
            var punches = (await Rows<Punch>().Where(p => ids.Contains(p.ShiftId)).ToListAsync()).ToLookup(p => p.ShiftId);
            var approved = (await requests.Where(r => r.Status == "Approved").ToListAsync()).ToLookup(r => (r.EmployeeId, r.Day));
            var daysOff = (await Rows<Holiday>().Where(h => h.Day >= start && h.Day < end).Select(h => h.Day).ToListAsync()).ToHashSet();
            var hours = shifts.Select(s => {
                var records = approved[(s.EmployeeId, s.Day)];
                var h = Calculations.Summarize(s, punches[s.Id], Correction(records, s.Day));
                var present = h.Minutes > 0 || h.Open;
                return new { s.Day, present, h.Late, h.Open, h.Minutes,
                    absent = !present && s.EndUtc <= now && !daysOff.Contains(s.Day) && !records.Any(r => r.Kind == "Leave") };
            }).ToList();
            var daily = hours.Where(s => s.Day == day).ToList();
            metrics["Present on date"] = daily.Count(s => s.present);
            metrics["Absent on date"] = daily.Count(s => s.absent);
            metrics["Late arrivals on date"] = daily.Count(s => s.Late > 0);
            metrics["Open punches this month"] = hours.Count(s => s.Open);
            metrics["Worked minutes this month"] = hours.Sum(s => s.Minutes);
            metrics["Pending attendance this month"] = await requests.CountAsync(r => r.Kind != "Leave" && r.Status == "Pending");
        }
        var canExport = Can("reports.summary.export") && metrics.Count > 0;
        if (export)
        {
            if (!canExport) return Results.Forbid();
            db.Record(Context, "reports.summary.export", C);
            await db.SaveChangesAsync();
        }
        return Results.Ok(new { canExport, editor, publications, holidays, metrics, departments });
    }
}
