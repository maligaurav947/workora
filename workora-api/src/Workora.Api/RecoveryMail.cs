using System.Net.Mail;
using System.Threading.Channels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;

// Keep account lookup and token generation off the anonymous request path.
internal sealed class RecoveryMail(IServiceScopeFactory scopes, IConfiguration config, IHostEnvironment env, ILogger<RecoveryMail> log) : BackgroundService
{
    private readonly Channel<(string Email, bool Verify)> queue = Channel.CreateBounded<(string, bool)>(128);
    private string? Pickup => env.IsDevelopment() ? config["Mail:Pickup"] : null;
    public bool Available => Pickup != null || (config["Mail:Host"] != null && config["Mail:From"] != null);
    public bool Send(string email, bool verify = false) => queue.Writer.TryWrite((email, verify));
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        await foreach (var job in queue.Reader.ReadAllAsync(token))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var users = scope.ServiceProvider.GetRequiredService<UserManager<Account>>();
                var u = await users.FindByNameAsync(job.Email);
                if (u is not { Active: true, Email: not null } || u.UserName != u.Email || (job.Verify && u.EmailConfirmed)) continue;
                var code = job.Verify ? await users.GenerateEmailConfirmationTokenAsync(u) : await users.GeneratePasswordResetTokenAsync(u);
                var subject = job.Verify ? "Verify email" : "Reset password";
                var body = $"In Workora, select {subject} and enter this code within 15 minutes. Never share it.\n{code}";
                if (Pickup is string folder)
                {
                    var path = Path.Combine(folder, Guid.NewGuid() + ".txt");
                    await File.WriteAllTextAsync(path, u.Email + "\n" + subject + "\n" + body, token);
                    continue;
                }
                using var client = new SmtpClient(config["Mail:Host"]!, config.GetValue("Mail:Port", 587))
                {
                    EnableSsl = true,
                    Credentials = new System.Net.NetworkCredential(config["Mail:User"], config["Mail:Password"])
                };
                using var msg = new MailMessage(config["Mail:From"]!, u.Email, subject, body);
                await client.SendMailAsync(msg, token);
            }
            catch (Exception) when (!token.IsCancellationRequested) { log.LogWarning("Account email delivery failed"); }
        }
    }
}

internal static class Recovery
{
    public record Request(string Email);
    public record Reset(string Email, string Token, string Password);
    public record Confirmation(string Token);
    public static void MapRecovery(this RouteGroupBuilder auth)
    {
        var group = auth.MapGroup("").RequireRateLimiting("login");
        group.MapPost("/forgot-password", (Request body, RecoveryMail mail) =>
        {
            if (body.Email is not { Length: > 0 and <= 254 } || !MailAddress.TryCreate(body.Email, out var addr) || addr.Address != body.Email) return Results.BadRequest();
            return mail.Available && mail.Send(body.Email) ? Results.Accepted() : Results.StatusCode(503);
        });
        group.MapPost("/reset-password", async (Reset body, UserManager<Account> users, HttpContext c) =>
        {
            if (body.Email is not { Length: > 0 and <= 254 } || body.Token is not { Length: > 0 and < 4096 } || body.Password is not { Length: >= 12 and <= 256 }) return Results.BadRequest();
            var account = await users.FindByNameAsync(body.Email);
            if (account is not { Active: true } || account.Email == null || account.Email != account.UserName) return Results.BadRequest();
            account.EmailConfirmed = true;
            account.LockoutEnd = null;
            account.AccessFailedCount = 0;
            if (!(await users.ResetPasswordAsync(account, body.Token, body.Password)).Succeeded) return Results.BadRequest();
            await c.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.NoContent();
        });
        group.MapPost("/send-verification", (HttpContext c, RecoveryMail mail) =>
        {
            var u = (Account)c.Items["account"]!;
            if (u.EmailConfirmed || u.Email == null) return Results.BadRequest();
            return mail.Available && mail.Send(u.Email, true) ? Results.Accepted() : Results.StatusCode(503);
        }).RequireAuthorization("member");
        group.MapPost("/verify-email", async (Confirmation input, HttpContext c, UserManager<Account> users, PlatformDb db) =>
        {
            var u = (Account)c.Items["account"]!;
            if (u.EmailConfirmed || input.Token is not { Length: > 0 and < 4096 }) return Results.BadRequest();
            db.Record(c, "email.verified", u.Id);
            return (await users.ConfirmEmailAsync(u, input.Token)).Succeeded ? Results.NoContent() : Results.BadRequest();
        }).RequireAuthorization("member");
    }
}
