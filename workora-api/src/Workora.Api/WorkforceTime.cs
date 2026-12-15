using Microsoft.EntityFrameworkCore;
using Workora.Workforce.Domain;
using Workora.Workforce.Application;

internal sealed partial class Workforce
{
    private static int? Correction(IEnumerable<Request> requests, DateOnly day) => requests.SingleOrDefault(x => x.Day == day && x.Kind == "Correction" && x.Status == "Approved")?.Minutes;

    private static int ApprovedLeave(IEnumerable<Request> requests, DateOnly day) =>
        requests.SingleOrDefault(x => x.Day == day && x.Kind == "Leave" && x.Status == "Approved")?.Minutes ?? 0;

    private async Task<IResult> Time(Employee e, Command a, string action)
    {
        var own = e.UserId == Actor;
        var shifts = For<WorkShift>(e.Id);
        var shift = await shifts.SingleOrDefaultAsync(x => x.Day == a.Day);
        if (action == "shift")
        {
            if (!Can("attendance.manage")) return Results.Forbid();
            if (a.Day != DateOnly.FromDateTime(a.Start.Date) || a.End <= a.Start || a.End - a.Start > TimeSpan.FromDays(1) || a.Minutes is < 0 or > 1440 ||
              await shifts.AnyAsync(x => x.StartUtc < a.End.UtcDateTime && x.EndUtc > a.Start.UtcDateTime)) return Invalid("Choose a non-overlapping shift up to 24 hours with a matching start date.");
            if (a.Units < 0 || a.Units > 12 || decimal.Truncate(a.Units) != a.Units)
                return Invalid("Choose up to 12 weekly occurrences.");
            for (var i = 1; i < (int)a.Units; i++)
            {
                var next = a with { Day = a.Day.AddDays(7 * i), Start = a.Start.AddDays(7 * i), End = a.End.AddDays(7 * i), Units = 1 };
                var result = await Apply(action, next, e);
                if (result is not IStatusCodeHttpResult { StatusCode: 204 }) return result;
            }
            db.Add(new WorkShift { TenantId = T, CompanyId = C, EmployeeId = e.Id, Day = a.Day, StartUtc = a.Start.UtcDateTime, EndUtc = a.End.UtcDateTime, GraceMinutes = a.Minutes, Remote = a.Remote });
            return Results.NoContent();
        }
        var credits = For<Credit>(e.Id);
        var balances = credits.Where(x => x.TypeId == a.TypeId);
        void Post(decimal units, string reason, Guid? source, DateOnly day) => db.Add(new Credit { TenantId = T, CompanyId = C, EmployeeId = e.Id, Day = day, TypeId = a.TypeId!.Value, Units = units, Reason = reason, SourceId = source });
        if (action is "accrue" or "expire")
        {
            if (!Can("leave.manage") || own) return Results.Forbid();
            if (a.Day > DateOnly.FromDateTime(DateTime.UtcNow) || a.Units is <= 0 or > 366 ||
                decimal.Round(a.Units, 6) != a.Units || !await Rows<LeaveType>().AnyAsync(t => t.Id == a.TypeId))
                return Invalid("Choose a leave type, a date through today and a positive day amount.");
            var period = Month(a.Day);
            if (await balances.AnyAsync(x => x.Day >= period && x.Day < period.AddMonths(1) && x.Reason == action))
                return Invalid("This monthly entry is already posted.");
            if (action == "expire" && await balances.Where(x => x.Day.Year == a.Day.Year).SumAsync(x => x.Units) < a.Units)
                return Invalid("Cannot expire reserved or unavailable leave.");
            Post(action == "expire" ? -a.Units : a.Units, action, null, a.Day);
            return Results.NoContent();
        }
        if (action is "grant" or "carry")
        {
            if (!Can("leave.manage") || own) return Results.Forbid();
            if (a.Units is <= 0 or > 366 || a.Units != decimal.Truncate(a.Units) || !await Rows<LeaveType>().AnyAsync(t => t.Id == a.TypeId)) return Results.BadRequest();
            if (action == "carry")
            {
                var from = a.Day.Year - 1;
                if (await balances.AnyAsync(x => x.Day.Year == a.Day.Year && x.Reason == "carry") || await balances.Where(x => x.Day.Year == from).SumAsync(x => x.Units) < a.Units) return Results.Conflict();
                Post(-a.Units, "transfer", null, new DateOnly(from, 12, 31));
            }
            Post(a.Units, action, null, a.Day);
            return Results.NoContent();
        }
        if (shift == null) return Invalid("Schedule a shift for this work date first.");
        var events = await For<Punch>(e.Id).Where(x => x.ShiftId == shift.Id).ToListAsync();
        var list = await For<Request>(e.Id).Where(x => x.Day == a.Day).ToListAsync();
        bool Has(string kind) => list.Any(x => x.Kind == kind && x.Status is "Pending" or "Approved");
        var work = Calculations.AfterLeave(shift, ApprovedLeave(list, a.Day));
        var hours = Calculations.Summarize(work, events, Correction(list, a.Day));
        if (action == "comp-off")
        {
            if (!Can("leave.manage") || own) return Results.Forbid();
            var approved = list.SingleOrDefault(x => x.Kind == "Overtime" && x.Status == "Approved");
            if (a.Units is <= 0 or > 366 || a.Units != decimal.Truncate(a.Units) || approved == null || await credits.AnyAsync(x => x.SourceId == approved.Id) || !await Rows<LeaveType>().AnyAsync(x => x.Id == a.TypeId)) return Invalid("Select approved overtime that has not been credited.");
            Post(a.Units, "comp-off", approved.Id, a.Day);
            return Results.NoContent();
        }
        if (action is "punch" or "device")
        {
            var device = action == "device";
            if (device)
            {
                if (!Can("attendance.manage") || own || shift.Remote || !VerifiedDevice(e, a)) return Results.Forbid();
                var existing = await Rows<Punch>().SingleOrDefaultAsync(x => x.DeviceEvent == a.Id);
                if (existing != null) return existing.EmployeeId == e.Id && existing.ShiftId == shift.Id && existing.Kind == a.Kind && existing.AtUtc == DateTimeOffset.FromUnixTimeSeconds(a.Start.ToUnixTimeSeconds()).UtcDateTime ? Results.NoContent() : Results.Conflict();
            }
            else if (!own) return Results.Forbid();
            else if (!shift.Remote && Geofence && !Inside(a.Position)) return Invalid("The location and its accuracy radius must fall within the authorized site.");
            var now = device ? DateTimeOffset.FromUnixTimeSeconds(a.Start.ToUnixTimeSeconds()).UtcDateTime : DateTime.UtcNow;
            if (now > shift.StartUtc.AddDays(1) || await shifts.AnyAsync(s => s.Id != shift.Id && s.StartUtc > shift.StartUtc && s.StartUtc < now)) return Invalid("Use a correction for a missed clock-out.");
            if (now > DateTime.UtcNow || events.Any(x => x.AtUtc >= now)) return Invalid("Punch events must be chronological.");
            if (a.Kind == null || !Calculations.CanPunch(hours.Last, a.Kind) || Has("Leave") && work == shift || Has("Correction") || now < work.StartUtc || now > shift.EndUtc && !hours.Open) return Invalid("Check the shift window and last clock event.");
            db.Add(new Punch { TenantId = T, CompanyId = C, EmployeeId = e.Id, ShiftId = shift.Id, Kind = a.Kind, AtUtc = now, DeviceEvent = device ? a.Id : null, Source = device ? "Device" : shift.Remote ? "Remote" : Geofence ? "Site verified" : "Web" });
            return Results.NoContent();
        }
        if (action == "request")
        {
            if (!own) return Results.Forbid();
            if (a.Kind is not ("Leave" or "Correction" or "Overtime") || Has(a.Kind)) return Results.Conflict();
            var item = new Request { TenantId = T, CompanyId = C, EmployeeId = e.Id, Day = a.Day, Kind = a.Kind, TypeId = a.Kind == "Leave" ? a.TypeId : null, Minutes = a.Minutes, CreatedBy = Actor };
            if (a.Kind == "Leave")
            {
                if (events.Count > 0 || Has("Correction") || await Rows<Holiday>().AnyAsync(x => x.Day == a.Day)) return Invalid("Leave conflicts with a holiday or attendance.");
                var type = await Rows<LeaveType>().SingleOrDefaultAsync(t => t.Id == a.TypeId);
                if (type == null || a.Minutes < 0 || a.Minutes >= (shift.EndUtc - shift.StartUtc).TotalMinutes ||
                    (a.Minutes > 0 && !type.PartialAllowed)) return Invalid("Select a permitted duration shorter than the shift.");
                var units = Calculations.LeaveUnits(shift, a.Minutes);
                if (await balances.Where(x => x.Day.Year == a.Day.Year).SumAsync(x => x.Units) < units) return Invalid("Insufficient leave balance.");
                Post(-units, "reserved", item.Id, a.Day);
            }
            else if (Has("Leave") || a.Minutes is < 1 or > 1440 || shift.EndUtc > DateTime.UtcNow ||
                a.Kind == "Overtime" && (hours.Open || a.Minutes > hours.Extra) || a.Kind == "Correction" && Has("Overtime")) return Invalid("Check the completed shift and eligible minutes.");
            db.Add(item); return Results.NoContent();
        }
        if (action != "review") return Results.NotFound();
        var req = list.Find(x => x.Id == a.Id);
        if (req == null || req.TypeId != a.TypeId) return Results.NotFound();
        if (a.Status == "Cancelled")
        {
            if (!own || req.Kind != "Leave" || req.Status is not ("Pending" or "Approved")) return Results.Forbid();
        }
        else
        {
            if (own || Actor == req.CreatedBy || !Can(req.Kind == "Leave" ? "leave.manage" : "attendance.manage")) return Results.Forbid();
            if (req.Status != "Pending" || a.Status is not ("Approved" or "Rejected")) return Results.Conflict();
            req.ReviewedBy = Actor;
        }
        if (req.Kind == "Leave")
        {
            if (a.Status == "Cancelled" && events.Count != 0) return Invalid("Attendance already exists for this shift.");
            var units = Calculations.LeaveUnits(shift, req.Minutes);
            if (a.Status == "Approved") { Post(units, "release", req.Id, a.Day); Post(-units, "debit", req.Id, a.Day); }
            else Post(units, "reversal", req.Id, a.Day);
        }
        req.Status = a.Status;
        return Results.NoContent();
    }
}
