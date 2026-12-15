using Workora.Organization.Domain;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Workora.Organization.Application;
using Workora.Organization.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var sit = builder.Environment.IsEnvironment("SIT");
var renderHost = sit ? builder.Configuration["RENDER_EXTERNAL_HOSTNAME"] : null;
if (sit)
{
    var connection = new Npgsql.NpgsqlConnectionStringBuilder(
        builder.Configuration.GetConnectionString("Workora") ?? throw new InvalidOperationException("Missing SIT database"));
    if (connection.SslMode != Npgsql.SslMode.VerifyFull || connection.IncludeErrorDetail || connection.LogParameters)
        throw new InvalidOperationException("SIT requires verified TLS and redacted database errors.");
}
builder.Logging.ClearProviders();
builder.Logging.AddConsole().AddFilter("Microsoft", LogLevel.None);
services.AddProblemDetails(o => o.CustomizeProblemDetails = p =>
{
    p.ProblemDetails.Extensions["traceId"] = p.HttpContext.TraceIdentifier;
    p.ProblemDetails.Extensions["code"] = $"HTTP_{p.ProblemDetails.Status}";
});
services.AddOpenApi();
services.Configure<DashboardOptions>(builder.Configuration.GetSection("Dashboard"));
services.AddDbContext<PlatformDb>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("Workora")));
services.AddScoped<IWorkspaceDirectory, WorkspaceDirectory>();
services.AddIdentityCore<Account>(o => o.Password.RequiredLength = 12)
    .AddEntityFrameworkStores<PlatformDb>().AddSignInManager().AddDefaultTokenProviders();
services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(15));
services.AddSingleton<Authenticator>();
services.AddHttpContextAccessor();
services.AddScoped<Administration>();
services.AddScoped<Workforce>();
services.AddSingleton<RecoveryMail>();
services.AddHostedService(sp => sp.GetRequiredService<RecoveryMail>());
services.AddAuthentication(IdentityConstants.ApplicationScheme).AddCookie(IdentityConstants.ApplicationScheme, o =>
{
    o.Cookie.Name = "__Host-Workora";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.ExpireTimeSpan = TimeSpan.FromMinutes(10);
    o.SlidingExpiration = false;
    o.Events.OnSigningOut = c => { c.Response.Cookies.Delete(SessionRotation.Cookie, new CookieOptions { Secure = true, Path = "/" }); return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnValidatePrincipal = async ctx =>
    {
        var sp = ctx.HttpContext.RequestServices;
        var user = await sp.GetRequiredService<SignInManager<Account>>().ValidateSecurityStampAsync(ctx.Principal);
        if (user is { Active: true } && !(user.LockoutEnd > DateTimeOffset.UtcNow)
            && ctx.Principal?.FindFirstValue("workspace") is string slug
            && await sp.GetRequiredService<IWorkspaceDirectory>().FindAsync(user.Id, slug) is Workspace current
            && current.TenantId.ToString() == ctx.Principal.FindFirstValue("tenant")
            && current.CompanyId.ToString() == ctx.Principal.FindFirstValue("company")
            && Guid.TryParse(ctx.Principal.FindFirstValue("sid"), out var sid)
            && await sp.GetRequiredService<PlatformDb>().Set<Session>().SingleOrDefaultAsync(s => s.Id == sid && s.TenantId == current.TenantId && s.CompanyId == current.CompanyId && s.UserId == user.Id && s.Stamp == user.SecurityStamp && !s.Revoked && s.Expires > DateTime.UtcNow) is Session session)
        {
            ctx.HttpContext.Items["account"] = user;
            ctx.HttpContext.Items["session"] = session;
            ctx.HttpContext.Items["current"] = current;
        }
        else ctx.RejectPrincipal();
    };
});
services.AddAuthorizationBuilder().AddPolicy("member", p => p.RequireAuthenticatedUser().RequireClaim("tenant"));
services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();
if (sit && args.Contains("--setup-sit"))
{
    await SitSetup.RunAsync(app.Services);
    return;
}
if (app.Environment.IsDevelopment() && args.Contains("--seed"))
{
    await Fixture.CreateAsync(app.Services);
    return;
}
app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use(async (ctx, next) =>
{
    var headers = ctx.Response.Headers;
    headers.ContentSecurityPolicy = "default-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'none'";
    headers["Referrer-Policy"] = "no-referrer";
    headers.XContentTypeOptions = "nosniff";
    headers.CacheControl = "no-store";
    // Render terminates public TLS. Never trust forwarding headers outside this SIT host.
    if (renderHost is { Length: > 0 } && ctx.Request.Host.Host.Equals(renderHost, StringComparison.OrdinalIgnoreCase)
        && ctx.Request.Headers["X-Forwarded-Proto"].ToString() == "https")
        ctx.Request.Scheme = "https";
    var liveness = HttpMethods.IsGet(ctx.Request.Method) && ctx.Request.Path == "/health";
    if ((!ctx.Request.IsHttps && !liveness) || (HttpMethods.IsPost(ctx.Request.Method) &&
        ctx.Request.Headers["X-Workora"].ToString() != "web"))
    {
        ctx.Response.StatusCode = 403;
        return;
    }
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapGet("/health", () => Results.Ok());
app.MapGet("/api/v1/dashboard/summary", Dashboard.Summary).RequireAuthorization("member");
var auth = app.MapGroup("/api/v1/auth");
auth.MapSecurity();
auth.MapPost("/refresh", SessionRotation.Renew).RequireAuthorization("member").RequireRateLimiting("login");
auth.MapRecovery();
app.MapAdministration();
app.MapWorkforce();
app.MapFallbackToFile("/app/workforce", "index.html");
app.MapEmployeeServices();
auth.MapPost("/login", async (Login input, SignInManager<Account> sign, IWorkspaceDirectory directory, PlatformDb db, Authenticator otp) =>
{
    if (sign.Context.User.Identity?.IsAuthenticated == true) return Results.Conflict();
    if (!input.IsValid()) return Results.BadRequest();
    var account = await sign.UserManager.FindByNameAsync(input.Email);
    Workspace? scope = null;
    if (account is { Active: true } &&
        (await sign.CheckPasswordSignInAsync(account, input.Password, true)).Succeeded)
    {
        if (!account.TwoFactorEnabled || otp.Accept(account, input.Code))
        {
            if (account.TwoFactorEnabled)
            {
                account.AccessFailedCount = 0;
                if (!(await sign.UserManager.UpdateAsync(account)).Succeeded) return Results.Unauthorized();
            }
            scope = await directory.FindAsync(account.Id, input.Workspace);
        }
        else await sign.UserManager.AccessFailedAsync(account);
    }
    var sid = Guid.NewGuid();
    string? refresh = null;
    if (scope != null && account != null)
    {
        var session = new Session { TenantId = scope.TenantId, CompanyId = scope.CompanyId, Id = sid, UserId = account.Id, Stamp = account.SecurityStamp! };
        refresh = SessionRotation.Issue(session);
        db.Add(session);
        db.Add(new AuditEntry { TenantId = scope.TenantId, CompanyId = scope.CompanyId, Actor = account.Id, Action = "login", Target = sid, Trace = sign.Context.TraceIdentifier });
    }
    db.Add(new LoginEvent(Guid.NewGuid(), account?.Id, DateTime.UtcNow, scope != null));
    await db.SaveChangesAsync();
    if (scope is null || account is null) return Results.Unauthorized();
    SessionRotation.Set(sign.Context, refresh!);
    await sign.SignInWithClaimsAsync(account, false, [
        new Claim("sid",sid.ToString()),new Claim("workspace", input.Workspace), new Claim("tenant", scope.TenantId.ToString()),
        new Claim("company", scope.CompanyId.ToString())]);
    return Results.NoContent();
}).RequireRateLimiting("login");
auth.MapGet("/me", (HttpContext ctx) => (Workspace)ctx.Items["current"]!).RequireAuthorization("member");
auth.MapPost("/change-password", async (ChangePassword input, HttpContext ctx, UserManager<Account> users, PlatformDb db) =>
{
    if (input.CurrentPassword is not { Length: > 0 and <= 256 } ||
        input.NewPassword is not { Length: >= 12 and <= 256 } ||
        input.CurrentPassword == input.NewPassword) return Results.BadRequest();

    var user = await users.GetUserAsync(ctx.User);
    if (user is null) return Results.Unauthorized();
    // Identity verifies the current password and rotates the security stamp atomically.
    db.Record(ctx, "password.changed", user.Id);
    var result = await users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
    if (!result.Succeeded) return Results.BadRequest();
    await ctx.SignOutAsync(IdentityConstants.ApplicationScheme);
    return Results.NoContent();
}).RequireAuthorization("member").RequireRateLimiting("login");
auth.MapPost("/logout", async (HttpContext ctx, UserManager<Account> users, PlatformDb db) =>
{
    var user = await users.GetUserAsync(ctx.User);
    db.Record(ctx, "logout.all", ((Session)ctx.Items["session"]!).Id);
    if (user == null || !(await users.UpdateSecurityStampAsync(user)).Succeeded) return Results.Conflict();
    await ctx.SignOutAsync(IdentityConstants.ApplicationScheme);
    return Results.NoContent();
}).RequireAuthorization("member");
app.MapFallbackToFile("/", "index.html");
app.MapFallbackToFile("/auth/login", "index.html");
app.MapFallbackToFile("/app/profile", "index.html");
app.MapFallbackToFile("/app/dashboard", "index.html");
app.MapFallbackToFile("/app/services", "index.html");
foreach (var page in new[] { "employees", "attendance", "leave", "payroll", "documents", "reports", "notifications", "settings" })
    app.MapFallbackToFile($"/app/{page}", "index.html");
app.Run();


public partial class Program;
