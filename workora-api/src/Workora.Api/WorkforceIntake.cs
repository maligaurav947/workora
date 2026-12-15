using Microsoft.EntityFrameworkCore;
using Workora.Workforce.Domain;

internal sealed partial class Workforce
{
    private string? Intake
    {
        get
        {
            var value = Settings["Quarantine"];
            if (value == null || !Path.IsPathFullyQualified(value) || !System.IO.Directory.Exists(value)) return null;
            var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
            var environment = Context.RequestServices.GetRequiredService<IWebHostEnvironment>();
            foreach (var forbidden in new[] { environment.ContentRootPath, environment.WebRootPath, Vault })
            {
                if (string.IsNullOrEmpty(forbidden)) continue;
                var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(forbidden));
                if (string.Equals(root, path, StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                    root.StartsWith(path + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return null;
            }
            for (var dir = new DirectoryInfo(path); dir != null; dir = dir.Parent)
                if (dir.LinkTarget != null || dir.FullName == path && dir.Parent == null) return null;
            return path;
        }
    }

    internal async Task<IResult> Quarantine(Guid employeeId)
    {
        rights = await admin.Rights();
        if (!Can("employees.documents.manage")) return Results.Forbid();
        if (!await Rows<Employee>().AnyAsync(x => x.Id == employeeId && x.Active)) return Results.NotFound();
        if (Intake is not string folder) return Results.StatusCode(503);
        var request = Context.Request;
        if (request.ContentType != "application/pdf" || request.ContentLength is not (>= 8 and <= 5242880))
            return Invalid("Use a PDF up to 5 MiB.");
        var bytes = new byte[(int)request.ContentLength.Value];
        await request.Body.ReadExactlyAsync(bytes, Context.RequestAborted);
        if (!bytes.AsSpan().StartsWith("%PDF-"u8)) return Invalid("Invalid PDF signature.");
        var id = Guid.NewGuid();
        var path = Path.Combine(folder, $"{T:N}-{C:N}-{employeeId:N}-{id:N}");
        // The external scanner consumes only complete .pending objects, never .part files.
        await using (var file = new FileStream(path + ".part", FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await file.WriteAsync(bytes, Context.RequestAborted);
        db.Record(Context, "employee.document.quarantine", id);
        await db.SaveChangesAsync();
        File.Move(path + ".part", path + ".pending");
        return Results.Accepted(value: new { objectId = id });
    }
}
