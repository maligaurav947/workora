using Workora.Workforce.Domain;

namespace Workora.Workforce.Application;

public record Hours(int Minutes, int Late, int Early, int Extra, bool Open, string? Last);
public record Inputs(decimal Bonus, decimal OtherDeduction, decimal Pf, decimal Esic, decimal Pt, decimal Tds, decimal Employer, decimal Settlement);
public record Totals(decimal Basic, decimal Allowance, decimal Gross, decimal Deductions, decimal Net);
public record PaidDay(DateOnly Day, string Basis, bool Paid, int Minutes, int ApprovedOvertime);
public record PayEvidence(Guid SalaryId, decimal MonthlyBasic, decimal MonthlyAllowance, int Divisor, int MinimumMinutes, Inputs Adjustments, PaidDay[] Days, Totals Totals, string Reference);
public static class Calculations
{
    public static double Distance(double lat, double lon, double centreLat, double centreLon)
    {
        const double rad = Math.PI / 180;
        var a = Math.Pow(Math.Sin((lat - centreLat) * rad / 2), 2) + Math.Cos(lat * rad) * Math.Cos(centreLat * rad) * Math.Pow(Math.Sin((lon - centreLon) * rad / 2), 2);
        return 12742000 * Math.Asin(Math.Sqrt(Math.Clamp(a, 0, 1)));
    }
    public static bool CanPunch(string? last, string next) => (last, next) switch
    {
        (null, "in") or ("in" or "resume", "break" or "out") or ("break", "resume") => true,
        _ => false
    };
    public static Hours Summarize(WorkShift shift, IEnumerable<Punch> events, int? corrected = null)
    {
        var punches = events.OrderBy(x => x.AtUtc).ToArray();
        var duration = TimeSpan.Zero;
        DateTime? start = null;
        foreach (var punch in punches)
        {
            if (punch.Kind is "in" or "resume") start = punch.AtUtc;
            else if (start != null) { duration += punch.AtUtc - start.Value; start = null; }
        }
        var last = punches.LastOrDefault()?.Kind;
        var minutes = corrected ?? (int)duration.TotalMinutes;
        int OutsideGrace(TimeSpan difference) => difference.TotalMinutes > shift.GraceMinutes ? (int)difference.TotalMinutes : 0;
        return new(minutes, punches.Length == 0 ? 0 : OutsideGrace(punches[0].AtUtc - shift.StartUtc),
            last == "out" ? OutsideGrace(shift.EndUtc - punches[^1].AtUtc) : 0,
            Math.Max(0, minutes - (int)(shift.EndUtc - shift.StartUtc).TotalMinutes), corrected == null && last is not (null or "out"), last);
    }
    public static Totals Prorate(Salary salary, Inputs a, int paid, int divisor)
    {
        if (divisor <= 0 || paid < 0 || paid > divisor) throw new ArgumentOutOfRangeException(nameof(divisor));
        decimal Part(decimal amount) => decimal.Round(amount * paid / divisor, 2, MidpointRounding.AwayFromZero);
        var basic = Part(salary.Basic);
        var allowance = Part(salary.Allowance);
        var gross = basic + allowance + a.Bonus + a.Settlement;
        var deductions = a.OtherDeduction + a.Pf + a.Esic + a.Pt + a.Tds;
        return new(basic, allowance, gross, deductions, gross - deductions);
    }
    public static string? Next(string stage, Guid actor, Payslip slip) => stage switch
    {
        "Draft" when actor == slip.Maker => "Calculated",
        "Calculated" when actor == slip.Maker => "Validated",
        "Validated" when actor == slip.Maker => "Submitted",
        "Submitted" when actor != slip.Maker => "Approved",
        "Approved" when actor != slip.Checker && actor != slip.Maker => "Finalized",
        "Finalized" when actor == slip.Finalizer => "Published",
        _ => null
    };
}
