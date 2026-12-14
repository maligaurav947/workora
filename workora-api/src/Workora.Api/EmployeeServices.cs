using Microsoft.EntityFrameworkCore;
using Workora.Organization.Domain;

internal sealed partial class Administration
{
    public record Submission(Guid Id, string Details);

    public async Task<IResult> Services(DateOnly? from, DateOnly? to)
    {
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (end.Year < 2 || end == DateOnly.MaxValue) return Results.BadRequest();
        var start = from ?? end.AddDays(-29);
        if (start > end || end.DayNumber - start.DayNumber > 365) return Results.BadRequest();
        var first = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var until = end.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var rights = await Rights();
        var all = Rows<ServiceRequest>().AsNoTracking();
        var own = all.Where(x => x.Requester == Actor.Id);
        var requests = await own.OrderByDescending(x => x.SubmittedUtc).Take(50)
            .Select(x => new { x.Id, x.Details, x.SubmittedUtc, x.Status }).ToListAsync();
        var notifications = await own.Where(x => !x.Read && x.DecidedUtc != null)
            .OrderByDescending(x => x.DecidedUtc).Take(50)
            .Select(x => new { x.Id, x.Details, x.Status, x.DecidedUtc }).ToListAsync();
        var inbox = rights.Contains("requests.review") ?
            await all.Where(x => x.Status == "Pending" && x.Requester != Actor.Id)
                .OrderBy(x => x.SubmittedUtc).Take(50)
                .Join(db.Users, x => x.Requester, u => u.Id,
                    (x, u) => new { x.Id, x.Details, x.SubmittedUtc, requester = u.UserName }).ToListAsync() : null;
        var company = rights.Contains("requests.report");
        var report = await (company ? all : own).Where(x => x.SubmittedUtc >= first && x.SubmittedUtc < until)
            .GroupBy(x => x.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync();
        return Results.Ok(new { requests, notifications, inbox, report, company, from = start, to = end });
    }

    public async Task<IResult> Submit(Submission input)
    {
        if (input.Id == Guid.Empty || input.Details?.Trim() is not { Length: > 0 and <= 500 } details)
            return Results.BadRequest();
        var existing = await Rows<ServiceRequest>().SingleOrDefaultAsync(x => x.Id == input.Id);
        if (existing != null)
            return existing.Requester == Actor.Id && existing.Details == details ? Results.NoContent() : Results.Conflict();
        db.Add(new ServiceRequest { Id = input.Id, TenantId = Scope.TenantId, CompanyId = Scope.CompanyId,
            Requester = Actor.Id, Details = details });
        return await Save("request.submitted", input.Id);
    }

    public async Task<IResult> Decide(Guid id, bool approve)
    {
        if (!await Can("requests.review")) return Results.Forbid();
        var row = await Rows<ServiceRequest>().SingleOrDefaultAsync(x => x.Id == id);
        if (row == null) return Results.NotFound();
        if (row.Requester == Actor.Id) return Results.Forbid();
        if (!row.Decide(Actor.Id, approve))
            return row.Reviewer == Actor.Id && row.Status == (approve ? "Approved" : "Rejected")
                ? Results.NoContent() : Results.Conflict();
        return await Save(approve ? "request.approved" : "request.rejected", id);
    }

    public async Task<IResult> MarkRead(Guid id)
    {
        var row = await Rows<ServiceRequest>().SingleOrDefaultAsync(x =>
            x.Id == id && x.Requester == Actor.Id && x.DecidedUtc != null);
        if (row == null) return Results.NotFound();
        if (row.Read) return Results.NoContent();
        row.Read = true;
        return await Save("request.read", id);
    }
}

internal static class EmployeeServices
{
    internal static void MapEmployeeServices(this WebApplication app)
    {
        var group = app.MapGroup("/api/v1").RequireAuthorization("member");
        group.MapGet("/employee-services", (Administration a, DateOnly? from, DateOnly? to) => a.Services(from, to));
        group.MapPost("/requests", (Administration a, Administration.Submission input) => a.Submit(input));
        group.MapPost("/requests/{id:guid}/approve", (Administration a, Guid id) => a.Decide(id, true));
        group.MapPost("/requests/{id:guid}/reject", (Administration a, Guid id) => a.Decide(id, false));
        group.MapPost("/notifications/{id:guid}/read", (Administration a, Guid id) => a.MarkRead(id));
    }
}
