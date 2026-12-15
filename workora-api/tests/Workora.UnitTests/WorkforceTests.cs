using Workora.Workforce.Application;
using Workora.Workforce.Domain;
using Xunit;

public class WorkforceRules
{
    [Fact]
    public void OvernightBreaksAndCorrectionsPreserveEvents()
    {
        var start = new DateTime(2026, 3, 31, 22, 0, 0, DateTimeKind.Utc);
        var shift = new WorkShift { StartUtc = start, EndUtc = start.AddHours(8), GraceMinutes = 5 };
        Punch At(int minutes, string kind) => new() { AtUtc = start.AddMinutes(minutes), Kind = kind };
        Punch[] events = [At(6, "in"), At(120, "break"), At(140, "resume"), At(540, "out")];
        var hours = Calculations.Summarize(shift, events);
        Assert.Equal(514, hours.Minutes);
        Assert.Equal(6, hours.Late);
        Assert.Equal(34, hours.Extra);
        Assert.True(Calculations.Summarize(shift, events[..3]).Open);
        Assert.Equal(480, Calculations.Summarize(shift, events, 480).Minutes);
        Assert.Equal(514, Calculations.Summarize(shift, events).Minutes);
        Assert.False(Calculations.CanPunch("break", "out"));
        Assert.False(Calculations.CanPunch("in", "in"));
    }

    [Fact]
    public void MoneyRoundsComponentsAndSeparatesEmployerCost()
    {
        var salary = new Salary { Basic = 199.99m, Allowance = 10m, Currency = "INR" };
        var amounts = new Inputs(5, 2, 1, 0, 0, 0, 200, 10);
        var totals = Calculations.Prorate(salary, amounts, 1, 2);
        Assert.Equal(100, totals.Basic);
        Assert.Equal(120, totals.Gross);
        Assert.Equal(117, totals.Net);
        Assert.Throws<ArgumentOutOfRangeException>(() => Calculations.Prorate(salary, amounts, 2, 1));
    }

    [Fact]
    public void PayrollStagesRequireDistinctPeople()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid();
        var row = new Payslip { Maker = a, Checker = b, Currency = "INR", Snapshot = "{}" };
        Assert.Null(Calculations.Next("Submitted", a, row));
        Assert.Null(Calculations.Next("Approved", a, row));
        Assert.Null(Calculations.Next("Approved", b, row));
        Assert.Equal("Finalized", Calculations.Next("Approved", c, row));
        Assert.Null(Calculations.Next("Published", c, row));
    }
    [Fact]
    public void GeofenceDistanceIsInMetres()
    {
        Assert.Equal(0, Calculations.Distance(0, 0, 0, 0));
        Assert.InRange(Calculations.Distance(0, 0, 0, 0.001), 111, 112);
    }
    [Fact]
    public void ExplicitRatesRoundIndividuallyAndRejectDoubleCounting()
    {
        var input = new Inputs(0, 0, 0, 0, 0, 0, 0, 0)
        {
            Rates = new() { ["pf"] = new(10.05m, 10), ["tds"] = new(400, 2.5m) }
        };
        var result = Calculations.ApplyRates(input)!;
        Assert.Equal(1.01m, result.Pf);
        Assert.Equal(10m, result.Tds);
        Assert.Null(Calculations.ApplyRates(input with { Pf = 1 }));
        Assert.Null(Calculations.ApplyRates(input with { Rates = new() { ["pt"] = new(5, -1) } }));
        Assert.Null(Calculations.ApplyRates(input with { Rates = new() { ["other"] = new(5, 1) } }));
    }
}
