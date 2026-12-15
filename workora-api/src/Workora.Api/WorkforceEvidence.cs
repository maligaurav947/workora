using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Workora.Workforce.Domain;

internal sealed partial class Workforce
{
    internal async Task<IResult> EmploymentLetter(Guid employeeId)
    {
        Context.Response.Headers.CacheControl = "private, no-store";
        rights = await admin.Rights();
        if (!Can("employees.manage")) return Results.Forbid();
        var employee = await Rows<Employee>().SingleOrDefaultAsync(x => x.Id == employeeId);
        if (employee == null) return Results.NotFound();
        var history = await For<Employment>(employeeId).OrderByDescending(x => x.EffectiveUtc).FirstOrDefaultAsync();
        if (history == null || employee.UserId == Actor || history.Active != employee.Active) return Results.Forbid();
        db.Record(Context, "workforce.letter.preview", employeeId);
        await db.SaveChangesAsync();
        return Results.Ok(new {
            company = Scope.Company, employee.Name, employee.Code, employee.Joined, employee.Active,
            history.Designation, history.Department,
            issued = DateOnly.FromDateTime(DateTime.UtcNow)
        });
    }

    private IConfiguration Settings => Context.RequestServices.GetRequiredService<IConfiguration>().GetSection($"Workforce:{T:N}:{C:N}");
    private string? Vault => Settings["CleanVault"];
    private bool VaultReady => Vault is string folder && Path.IsPathFullyQualified(folder) && System.IO.Directory.Exists(folder);
    // The read-only vault is populated exclusively by the external scanner. No web upload path.
    private async Task<byte[]?> FileContent(Guid employee, Guid objectId)
    {
        if (!VaultReady) return null;
        var file = Path.Combine(Vault!, employee.ToString("N"), objectId.ToString("N") + ".pdf");
        var info = new FileInfo(file);
        if (!info.Exists || info.LinkTarget != null || info.Directory?.LinkTarget != null || info.Length is < 8 or > 5242880) return null;
        var bytes = await File.ReadAllBytesAsync(file, Context.RequestAborted);
        if (!bytes.AsSpan().StartsWith("%PDF-"u8)) return null;
        var digest = Convert.ToHexString(SHA256.HashData(bytes));
        return Settings[$"CleanHashes:{employee:N}:{objectId:N}"] == digest ? bytes : null;
    }
    internal async Task<IResult> Download(Guid id)
    {
        rights = await admin.Rights();
        var row = await Rows<EmployeeDocument>().SingleOrDefaultAsync(x => x.Id == id && !x.Archived);
        if (row == null || (!Can("employees.documents.manage") && !await Rows<Employee>().AnyAsync(x => x.Id == row.EmployeeId && x.UserId == Actor))) return Results.NotFound();
        var bytes = await FileContent(row.EmployeeId, row.ObjectId);
        if (bytes == null) return Results.NotFound();
        db.Record(Context, "employee.document.read", id);
        await db.SaveChangesAsync();
        return Results.File(bytes, "application/pdf", "workora-document.pdf");
    }
    private async Task<IResult> Document(Employee e, Command a, string action)
    {
        if (!Can("employees.documents.manage")) return Results.Forbid();
        if (action == "document")
        {
            if (a.Id is not Guid objectId || a.Name?.Trim() is not { Length: > 0 and <= 100 } title || await FileContent(e.Id, objectId) == null) return Invalid("Select a scanned PDF assigned to this employee.");
            db.Add(new EmployeeDocument { TenantId = T, CompanyId = C, EmployeeId = e.Id, Title = title, ObjectId = objectId });
        }
        else
        {
            var row = await For<EmployeeDocument>(e.Id).SingleOrDefaultAsync(x => x.Id == a.Id && !x.Archived);
            if (row == null) return Results.NotFound();
            row.Archived = true;
        }
        return Results.NoContent();
    }
    public record Location(double Latitude, double Longitude, double Accuracy);
    private record Site(double Latitude, double Longitude);
    private bool Geofence => Settings.GetValue<bool>("Geofence:Enabled");
    private bool Inside(Location? point)
    {
        var centre = Settings.GetSection("Geofence").Get<Site>();
        if (centre == null || point == null || point.Accuracy <= 0 || Math.Abs(point.Latitude) > 90 || Math.Abs(point.Longitude) > 180) return false;
        return Workora.Workforce.Application.Calculations.Distance(point.Latitude, point.Longitude, centre.Latitude, centre.Longitude) + point.Accuracy <= Settings.GetValue<double>("Geofence:RadiusMetres");
    }
    private bool VerifiedDevice(Employee e, Command a)
    {
        if (Settings["DeviceKey"] is not string secret || a.Reference is not { Length: 64 } mac || !mac.All(char.IsAsciiHexDigit) || a.Id == null || a.Id == Guid.Empty) return false;
        var key = Convert.FromBase64String(secret);
        if (key.Length < 32) return false;
        var payload = FormattableString.Invariant($"{T:N}|{C:N}|{e.Id:N}|{a.Id:N}|{a.Day:yyyy-MM-dd}|{a.Kind}|{a.Start.ToUnixTimeSeconds()}");
        return CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(payload)), Convert.FromHexString(mac));
    }
}
