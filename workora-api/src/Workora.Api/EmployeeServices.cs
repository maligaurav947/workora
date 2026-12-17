using Microsoft.EntityFrameworkCore;
using Workora.Organization.Domain;

internal sealed partial class Administration
{
    public record ConfigureReview(int Revision, bool DualReview);
    private Task<ReviewRule?> CurrentRule() => Rows<ReviewRule>().OrderByDescending(r => r.Revision).FirstOrDefaultAsync();

    public async Task<IResult> Configure(ConfigureReview input)
    {
        if (!await Can("requests.configure")) return Results.Forbid();
        var current = await CurrentRule();
        if ((current?.Revision ?? 0) != input.Revision) return Results.Conflict();
        var rule = new ReviewRule { TenantId = Scope.TenantId, CompanyId = Scope.CompanyId,
            Revision = input.Revision + 1, DualReview = input.DualReview };
        db.Add(rule);
        return await Save("request.rule.changed", rule.Id);
    }

    public record Submission(Guid Id, string Details, string? JobTitle = null, int? Headcount = null);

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
            .Select(x => new { x.Id, x.Details, x.JobTitle, x.Headcount, x.SubmittedUtc, x.Status }).ToListAsync();
        var notifications = await own.Where(x => !x.Read && x.DecidedUtc != null)
            .OrderByDescending(x => x.DecidedUtc).Take(50)
            .Select(x => new { x.Id, x.Details, x.JobTitle, x.Headcount, x.Status, x.DecidedUtc }).ToListAsync();
        var general = rights.Contains("requests.review");
        var hiring = rights.Contains("recruitment.review");
        var inbox = general || hiring ?
            await all.Where(x => x.JobTitle == null ? general : hiring).Where(x => x.Status == "Pending" && x.Requester != Actor.Id && x.FirstReviewer != Actor.Id)
                .OrderBy(x => x.SubmittedUtc).Take(50)
                .Join(db.Users, x => x.Requester, u => u.Id,
                    (x, u) => new { x.Id, x.Details, x.JobTitle, x.Headcount, x.SubmittedUtc, firstStep = x.DualReview && x.FirstReviewer == null, requester = u.UserName }).ToListAsync() : null;
        var company = rights.Contains("requests.report");
        var report = await (company ? all.Where(x => x.JobTitle == null || hiring || x.Requester == Actor.Id) : own).Where(x => x.SubmittedUtc >= first && x.SubmittedUtc < until)
            .GroupBy(x => x.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync();
        var rule = await CurrentRule();
        var settings = rights.Contains("requests.configure") ? new { revision = rule?.Revision ?? 0, dualReview = rule?.DualReview ?? false } : null;
        var canRequestHiring = rights.Contains("recruitment.request");
        // Reporting rights do not widen the requester's hiring scope.
        var hiringPlan = canRequestHiring ? await own
            .Where(x => x.JobTitle != null && x.Headcount > 0 && x.SubmittedUtc >= first && x.SubmittedUtc < until
                && (x.Status == "Pending" || x.Status == "Approved"))
            .GroupBy(x => x.JobTitle)
            .Select(g => new {
                title = g.Key,
                pending = g.Sum(x => x.Status == "Pending" ? (long)(x.Headcount ?? 0) : 0L),
                approved = g.Sum(x => x.Status == "Approved" ? (long)(x.Headcount ?? 0) : 0L)
            })
            .OrderBy(x => x.title).ToListAsync() : null;
        return Results.Ok(new { canRequestHiring, hiringPlan, settings, requests, notifications, inbox, report, company, from = start, to = end });
    }

    public async Task<IResult> Submit(Submission input)
    {
        if (input.Id == Guid.Empty || input.Details?.Trim() is not { Length: > 0 and <= 500 } details)
            return Results.BadRequest();
        var title = input.JobTitle?.Trim();
        if (title != null || input.Headcount != null)
        {
            if (!await Can("recruitment.request")) return Results.Forbid();
            if (title is not { Length: > 0 and <= 120 } || input.Headcount is not > 0) return Results.BadRequest();
        }
        var existing = await Rows<ServiceRequest>().SingleOrDefaultAsync(x => x.Id == input.Id);
        if (existing != null)
            return existing.Requester == Actor.Id && existing.Details == details && existing.JobTitle == title && existing.Headcount == input.Headcount ? Results.NoContent() : Results.Conflict();
        var rule = await CurrentRule();
        db.Add(new ServiceRequest { RuleVersion = rule?.Revision ?? 0, DualReview = rule?.DualReview ?? false, Id = input.Id, TenantId = Scope.TenantId, CompanyId = Scope.CompanyId,
            Requester = Actor.Id, Details = details, JobTitle = title, Headcount = input.Headcount });
        return await Save(title == null ? "request.submitted" : "requisition.submitted", input.Id);
    }

    public async Task<IResult> Decide(Guid id, bool approve)
    {
        var rights = await Rights();
        if (!rights.Contains("requests.review") && !rights.Contains("recruitment.review")) return Results.Forbid();
        var row = await Rows<ServiceRequest>().SingleOrDefaultAsync(x => x.Id == id);
        if (row == null) return Results.NotFound();
        if (!rights.Contains(row.JobTitle == null ? "requests.review" : "recruitment.review")) return Results.Forbid();
        if (row.Requester == Actor.Id) return Results.Forbid();
        if (row.FirstReviewer == Actor.Id) return Results.Forbid();
        if (!row.Decide(Actor.Id, approve))
            return row.Reviewer == Actor.Id && row.Status == (approve ? "Approved" : "Rejected")
                ? Results.NoContent() : Results.Conflict();
        if (row.Status == "Pending") return await Save("request.firstApproval", id);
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
        group.MapPost("/request-settings", (Administration a, Administration.ConfigureReview input) => a.Configure(input));
        group.MapPost("/requests", (Administration a, Administration.Submission input) => a.Submit(input));
        group.MapPost("/requests/{id:guid}/approve", (Administration a, Guid id) => a.Decide(id, true));
        group.MapPost("/requests/{id:guid}/reject", (Administration a, Guid id) => a.Decide(id, false));
        group.MapPost("/notifications/{id:guid}/read", (Administration a, Guid id) => a.MarkRead(id));
    }
}
