using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Workora.Organization.Domain;
using Workora.Organization.Application;

internal sealed partial class Administration(PlatformDb db, IHttpContextAccessor accessor, IConfiguration config)
{
    private HttpContext Context => accessor.HttpContext!;
    private Workspace Scope => (Workspace)Context.Items["current"]!;
    private Account Actor => (Account)Context.Items["account"]!;
    private IQueryable<T> Rows<T>() where T : CompanyRow => db.Set<T>().Where(x => x.TenantId == Scope.TenantId && x.CompanyId == Scope.CompanyId);
    // Override the self-only filter solely inside owner-authorized member operations.
    private IQueryable<Membership> Members() => db.Set<Membership>().IgnoreQueryFilters().Where(x => x.TenantId == Scope.TenantId && x.CompanyId == Scope.CompanyId);
    private bool MayRegister => Secure && config.GetSection("Provisioning:Accounts").Get<string[]>()?.Contains(Actor.Email, StringComparer.OrdinalIgnoreCase) == true;
    private bool Secure => Actor.EmailConfirmed && Actor.TwoFactorEnabled;
    internal async Task<string[]> Rights() => (await NavigationAccess()).Rights;
    internal async Task<(string[] Rights, bool SetupRequired)> NavigationAccess()
    {
        var self = await db.Set<Membership>().SingleAsync(x => x.TenantId == Scope.TenantId && x.CompanyId == Scope.CompanyId && x.UserId == Actor.Id && x.Active);
        var role = await Rows<AccessRole>().SingleOrDefaultAsync(x => x.Id == self.RoleId);
        return (Permissions.Resolve(Secure, self.Owner, role?.Grants), !Secure && (self.Owner || !string.IsNullOrWhiteSpace(role?.Grants)));
    }
    private async Task<bool> Can(string grant) => (await Rights()).Contains(grant);
    private async Task<IResult> Save(string action, Guid target)
    {
        db.Record(Context, action, target);
        try { await db.SaveChangesAsync(); return Results.NoContent(); }
        catch (DbUpdateException) { return Results.Conflict(); }
    }
    public record Registration(string Slug, string Name);
    public record Edit(Guid? Id, string Name, Guid? Version, bool Active = true, string[]? Grants = null, string? Theme = null);
    public record Access(Guid Id, Guid? RoleId, bool Active, Guid Version);
    public record Invite(string Email);

    public async Task<IResult> Register(Registration input)
    {
        if (!MayRegister) return Results.Forbid();
        if (input.Name?.Trim() is not { Length: > 0 and <= 200 } name || input.Slug is not { Length: >= 3 and <= 60 } ||
            !System.Text.RegularExpressions.Regex.IsMatch(input.Slug, @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z")) return Results.BadRequest();
        var tid = Guid.NewGuid();
        var cid = Guid.NewGuid();
        db.AddRange(new Tenant { Id = tid, Slug = input.Slug, Active = true }, new Company { TenantId = tid, Id = cid, LegalName = name },
            new Membership { TenantId = tid, CompanyId = cid, UserId = Actor.Id, Active = true, Owner = true },
            new AuditEntry { TenantId = tid, CompanyId = cid, Actor = Actor.Id, Action = "company.registered", Target = cid, Trace = Context.TraceIdentifier });
        try { await db.SaveChangesAsync(); return Results.Created("/api/v1/administration", new { input.Slug }); }
        catch (DbUpdateException) { return Results.Conflict(); }
    }

    public async Task<IResult> Overview()
    {
        var rights = await Rights();
        var company = await db.Set<Company>().SingleAsync(x => x.TenantId == Scope.TenantId && x.Id == Scope.CompanyId);
        var kinds = Permissions.Kinds.Where(k => rights.Contains(k + ".manage")).ToArray();
        var items = await Rows<OrgItem>().Where(x => kinds.Contains(x.Kind)).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Kind, x.Active, x.Version }).ToListAsync();
        var owner = rights.Contains("settings.roles.manage");
        var roles = owner ? await Rows<AccessRole>().OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Grants, x.Version }).ToListAsync() : null;
        var users = owner ? await (from m in Members()
                                   join u in db.Users on m.UserId equals u.Id
                                   orderby u.UserName
                                   select new { id = m.UserId, u.Email, m.Owner, m.Active, m.RoleId, m.Version }).ToListAsync() : null;
        return Results.Ok(new { rights, company.LegalName, company.Theme, company.Version, items, roles, users, permissions = owner ? Permissions.Delegable : [], secure = MayRegister });
    }

    public async Task<IResult> EditCompany(Edit input)
    {
        if (!await Can("company.edit")) return Results.Forbid();
        if (input.Name?.Trim() is not { Length: > 0 and <= 200 } name) return Results.BadRequest();
        var row = await db.Set<Company>().SingleAsync(x => x.TenantId == Scope.TenantId && x.Id == Scope.CompanyId);
        if (row.Version != input.Version) return Results.Conflict();
        if (input.Theme is not (null or "indigo" or "teal" or "plum")) return Results.BadRequest();
        if (input.Theme != null) row.Theme = input.Theme;
        row.LegalName = name;
        row.Version = Guid.NewGuid();
        return await Save("company.updated", row.Id);
    }

    public async Task<IResult> EditItem(string kind, Edit input)
    {
        if (!Permissions.Kinds.Contains(kind) || !await Can(kind + ".manage")) return Results.Forbid();
        if (input.Name?.Trim() is not { Length: > 0 and <= 120 } name) return Results.BadRequest();
        var row = new OrgItem { TenantId = Scope.TenantId, CompanyId = Scope.CompanyId, Kind = kind, Name = name };
        if (input.Id is null) db.Add(row);
        else
        {
            row = await Rows<OrgItem>().SingleOrDefaultAsync(x => x.Kind == kind && x.Id == input.Id);
            if (row == null) return Results.NotFound();
            if (row.Version != input.Version) return Results.Conflict();
            row.Name = name;
            row.Active = input.Active;
            row.Version = Guid.NewGuid();
        }
        return await Save(kind + (input.Id == null ? ".created" : ".updated"), row.Id);
    }

    public async Task<IResult> Role(Edit input)
    {
        if (!await Can("settings.roles.manage")) return Results.Forbid();
        if (input.Name?.Trim() is not { Length: > 0 and <= 120 } name || input.Grants is null || input.Grants.Except(Permissions.Delegable).Any()) return Results.BadRequest();
        var row = new AccessRole { TenantId = Scope.TenantId, CompanyId = Scope.CompanyId, Name = name };
        if (input.Id == null) db.Add(row);
        else
        {
            row = await Rows<AccessRole>().SingleOrDefaultAsync(x => x.Id == input.Id);
            if (row == null) return Results.NotFound();
            if (row.Version != input.Version) return Results.Conflict();
            row.Name = name;
            row.Version = Guid.NewGuid();
        }
        row.Grants = string.Join(",", input.Grants.Distinct().Order());
        return await Save(input.Id == null ? "role.created" : "role.updated", row.Id);
    }

    public async Task<IResult> Assign(Access input)
    {
        if (!await Can("users.manage") || input.Id == Actor.Id) return Results.Forbid();
        var m = await Members().SingleOrDefaultAsync(x => x.UserId == input.Id && !x.Owner);
        if (m == null || (input.RoleId != null && !await Rows<AccessRole>().AnyAsync(x => x.Id == input.RoleId))) return Results.NotFound();
        if (m.Version != input.Version) return Results.Conflict();
        m.RoleId = input.RoleId;
        m.Active = input.Active;
        m.Version = Guid.NewGuid();
        foreach (var s in await Rows<Session>().Where(x => x.UserId == input.Id && !x.Revoked).ToListAsync()) s.Revoked = true;
        return await Save("membership.updated", m.UserId);
    }

    public async Task<IResult> AddUser(Invite input, UserManager<Account> users, RecoveryMail mail)
    {
        if (!await Can("users.manage")) return Results.Forbid();
        if (!mail.Available) return Results.StatusCode(503);
        if (input.Email is not { Length: > 0 and <= 254 } || !System.Net.Mail.MailAddress.TryCreate(input.Email, out var addr) || addr.Address != input.Email) return Results.BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync();
        var user = new Account { UserName = input.Email, Email = input.Email, Active = true };
        if (!(await users.CreateAsync(user)).Succeeded) return Results.Conflict();
        db.Add(new Membership { TenantId = Scope.TenantId, CompanyId = Scope.CompanyId, UserId = user.Id, Active = true });
        var result = await Save("user.created", user.Id);
        if (result is not IStatusCodeHttpResult { StatusCode: 204 }) return result;
        await tx.CommitAsync();
        return mail.Send(input.Email) ? Results.Accepted() : Results.StatusCode(503);
    }

    public async Task<IResult> Audit(int? page)
    {
        if (!await Can("audit.read")) return Results.Forbid();
        if (page is < 1 or > 100000) return Results.BadRequest();
        return Results.Ok(await Rows<AuditEntry>().OrderByDescending(x => x.AtUtc).ThenBy(x => x.Id).Skip(((page ?? 1) - 1) * 20).Take(20)
            .Select(x => new { x.AtUtc, x.Actor, x.Action, x.Target, x.Trace }).ToListAsync());
    }
}
internal static class AdminRoutes
{
    public static void MapAdministration(this WebApplication app)
    {
        var g = app.MapGroup("/api/v1/administration").RequireAuthorization("member");
        g.MapGet("", (Administration a) => a.Overview());
        g.MapPost("/register", (Administration a, Administration.Registration body) => a.Register(body)).RequireRateLimiting("login");
        g.MapPost("/company", (Administration a, Administration.Edit body) => a.EditCompany(body));
        g.MapPost("/items/{kind}", (Administration a, string kind, Administration.Edit body) => a.EditItem(kind, body));
        g.MapPost("/roles", (Administration a, Administration.Edit body) => a.Role(body));
        g.MapPost("/users", (Administration a, Administration.Invite body, UserManager<Account> users, RecoveryMail mail) => a.AddUser(body, users, mail)).RequireRateLimiting("login");
        g.MapPost("/access", (Administration a, Administration.Access body) => a.Assign(body));
        g.MapGet("/audit", (Administration a, int? page) => a.Audit(page));
    }
}
