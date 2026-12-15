using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Security.Cryptography;
using Workora.Workforce.Domain;

internal sealed partial class Workforce
{
    internal async Task<IResult> Batch(string action, CommandBatch input)
    {
        var grant = action switch
        {
            "employee" => "employees.manage",
            "shift" => "attendance.manage",
            "run" => "payroll.prepare",
            "accrue" or "expire" => "leave.manage",
            _ => null
        };
        if (grant == null) return Results.NotFound();
        if (input.Rows is not { Length: > 0 and <= 100 } || input.Rows.Any(r => r == null || r.Position != null) ||
            !Guid.TryParse(Context.Request.Headers["Idempotency-Key"], out var key) || key == Guid.Empty)
            return Invalid("Provide a batch key and 1–100 rows.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({C.ToString()},0))");
        rights = await admin.Rights();
        if (!Can(grant)) return Results.Forbid();
        var digest = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { batch = action, input })));
        var prior = await Rows<CommandReceipt>().SingleOrDefaultAsync(x => x.Id == key);
        if (prior != null) return prior.Actor == Actor && prior.Digest == digest ? Results.NoContent() : Results.Conflict();
        for (var i = 0; i < input.Rows.Length; i++)
        {
            var row = input.Rows[i];
            if ((action == "employee") != (row.EmployeeId == null) || (action == "shift" && row.Units > 1))
                return Invalid($"Row {i+1} has an invalid employee or recurrence.");
            var person = row.EmployeeId == null ? null : await Rows<Employee>().SingleOrDefaultAsync(x => x.Id == row.EmployeeId);
            if (action != "employee" && person is not { Active: true }) return Invalid($"Row {i+1} needs an active employee.");
            var result = await Apply(action, row, person);
            if (result is not IStatusCodeHttpResult { StatusCode: 204 })
            {
                if (result is IStatusCodeHttpResult { StatusCode: 403 }) return Results.Forbid();
                var detail = (result as IValueHttpResult)?.Value as Microsoft.AspNetCore.Mvc.ProblemDetails;
                return Invalid($"Row {i+1}. {detail?.Detail ?? "Check the values and existing records."} No rows saved.");
            }
            var target = person?.Id ?? db.ChangeTracker.Entries<Employee>().Single(x => x.State == EntityState.Added).Entity.Id;
            db.Record(Context, "workforce.batch." + action, target);
            // Make codes, overlaps and balances visible to the next row within this transaction.
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException) { return Results.Problem(statusCode:409, detail:$"Conflict at row {i+1}. No rows saved."); }
        }
        db.Add(new CommandReceipt { Id = key, TenantId = T, CompanyId = C, Actor = Actor, Digest = digest });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.NoContent();
    }
}
