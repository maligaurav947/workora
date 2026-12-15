using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Workora.Workforce.Domain;
using Workora.Workforce.Application;

internal sealed partial class Workforce
{
    private string? Next(Payslip row)
    {
        var required = row.Status switch { "Submitted" => "payroll.approve", "Approved" or "Finalized" => "payroll.finalize", _ => "payroll.prepare" };
        return Can(required) ? Calculations.Next(row.Status, Actor, row) : null;
    }
    private bool CanVoid(Payslip slip) => slip.Status switch
    {
        "Draft" or "Calculated" or "Validated" => slip.Maker == Actor && Can("payroll.prepare"),
        "Submitted" => slip.Maker != Actor && Can("payroll.approve"),
        _ => false
    };

    private async Task<IResult> Advance(Employee employee, Command a, bool cancel)
    {
        if (!Payroll || employee.UserId == Actor) return Results.Forbid();
        var slip = await For<Payslip>(employee.Id).SingleOrDefaultAsync(x => x.Id == a.Id);
        if (slip == null) return Results.NotFound();
        if (slip.Status != a.Status) return Results.Conflict();
        if (cancel && !CanVoid(slip)) return Results.Forbid();
        var next = cancel ? "Voided" : Next(slip);
        if (next == null) return Results.Forbid();
        if (next == "Approved") slip.Checker = Actor;
        if (next == "Finalized") slip.Finalizer = Actor;
        slip.Status = next;
        db.Record(Context, "payroll." + next, slip.Id);
        return Results.NoContent();
    }
    private async Task<IResult> Pay(Employee e, Command a, string action)
    {
        if (!Can("payroll.prepare") || e.UserId == Actor) return Results.Forbid();
        var start = Month(a.Day);
        var end = start.AddMonths(1);
        bool Valid(decimal amount) => amount is >= 0 and <= 999999999 && decimal.Round(amount, 2) == amount;
        if (action == "salary")
        {
            if (!Valid(a.Basic) || a.Basic == 0 || !Valid(a.Allowance) || a.Currency is not { Length: 3 } || !a.Currency.All(char.IsAsciiLetterUpper)) return Results.BadRequest();
            db.Add(new Salary { TenantId = T, CompanyId = C, EmployeeId = e.Id, Month = start, Basic = a.Basic, Allowance = a.Allowance, Currency = a.Currency });
            return Results.NoContent();
        }
        if (a.Adjustments is not Inputs adjustments || a.Reference?.Trim() is not { Length: > 0 and <= 120 } reference || a.Divisor is < 1 or > 31 || a.MinimumMinutes is < 1 or > 1440 ||
            !new[] { adjustments.Bonus, adjustments.OtherDeduction, adjustments.Pf, adjustments.Esic, adjustments.Pt, adjustments.Tds, adjustments.Employer, adjustments.Settlement }.All(Valid)) return Invalid("Review the divisor, input reference and monetary amounts.");
        if (Calculations.ApplyRates(adjustments) is not { } resolved)
            return Invalid("Use either a fixed amount or a reviewed rate and basis per deduction.");
        adjustments = resolved;
        var salary = await For<Salary>(e.Id).Where(x => x.Month <= start).OrderByDescending(x => x.Month).FirstOrDefaultAsync();
        if (salary == null) return Invalid("Set an effective salary first.");
        var shifts = await For<WorkShift>(e.Id).Where(x => x.Day >= start && x.Day < end).OrderBy(x => x.Day).ToListAsync();
        if (shifts.Count == 0 || shifts.Count > a.Divisor || shifts.Any(x => x.EndUtc > DateTime.UtcNow)) return Invalid("Check scheduled days, completed shifts and proration divisor.");
        var list = await For<Request>(e.Id).Where(x => x.Day >= start && x.Day < end).ToListAsync();
        if (list.Any(x => x.Status == "Pending")) return Invalid("Resolve pending requests first.");
        var holidays = await Rows<Holiday>().Where(x => x.Day >= start && x.Day < end).ToDictionaryAsync(x => x.Day);
        var types = await Rows<LeaveType>().ToDictionaryAsync(x => x.Id);
        var ids = shifts.Select(x => x.Id).ToArray();
        var events = await For<Punch>(e.Id).Where(x => ids.Contains(x.ShiftId)).ToListAsync();
        var days = new List<PaidDay>();
        foreach (var shift in shifts)
        {
            var day = shift.Day;
            var hours = Calculations.Summarize(Calculations.AfterLeave(shift, ApprovedLeave(list, day)), events.Where(x => x.ShiftId == shift.Id), Correction(list, day));
            if (hours.Open) return Invalid("Resolve incomplete punches first.");
            var approved = list.Where(x => x.Day == day && x.Status == "Approved").ToList();
            var leave = approved.SingleOrDefault(x => x.Kind == "Leave");
            var worked = hours.Minutes >= a.MinimumMinutes;
            var basis = worked ? "Worked" : hours.Minutes == 0 ? "Absent" : "Below minimum";
            var paid = worked;
            if (holidays.TryGetValue(day, out var holiday)) { basis = "Holiday: " + holiday.Name; paid = worked || holiday.Paid; }
            else if (leave != null) { var type = types[leave.TypeId!.Value]; basis = "Leave: " + type.Name; paid = type.Paid; }
            decimal paidUnits = paid ? 1 : 0;
            if (leave is { Minutes: > 0 })
            {
                var fraction = Calculations.LeaveUnits(shift, leave.Minutes);
                var remaining = 1 - fraction;
                paidUnits = (paid ? fraction : 0) + (hours.Minutes >= decimal.Ceiling(a.MinimumMinutes * remaining) ? remaining : 0);
                paid = paidUnits > 0;
                basis += $" ({leave.Minutes} min)";
            }
            days.Add(new PaidDay(day, basis, paid, hours.Minutes, approved.Where(x => x.Kind == "Overtime").Sum(x => x.Minutes), paidUnits));
        }
        var totals = Calculations.Prorate(salary, adjustments, days.Sum(x => x.PaidUnits), a.Divisor);
        if (totals.Net < 0) return Invalid("Deductions exceed gross pay.");
        var evidence = new PayEvidence(salary.Id, salary.Basic, salary.Allowance, a.Divisor, a.MinimumMinutes, adjustments, days.ToArray(), totals, reference);
        db.Add(new Payslip { TenantId = T, CompanyId = C, EmployeeId = e.Id, Month = start, Maker = Actor, Snapshot = JsonSerializer.Serialize(evidence, JsonSerializerOptions.Web), Gross = totals.Gross, Deductions = totals.Deductions, Net = totals.Net, Currency = salary.Currency });
        return Results.NoContent();
    }
}
