using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Workora.Organization.Application;
using Workora.Organization.Domain;

internal sealed class Authenticator(IDataProtectionProvider provider, IConfiguration config, IHostEnvironment env)
{
    private readonly IDataProtector protector = provider.CreateProtector("Workora.TOTP.v1");

    // Container filesystems are ephemeral. Hosted MFA requires an independent durable wrapping key.
    private readonly byte[]? wrappingKey = config["Mfa:WrappingKey"] is string key ? Convert.FromBase64String(key) : null;
    public bool Available => wrappingKey is { Length: 32 } || (env.IsDevelopment() && wrappingKey == null);

    private string Protect(Guid user, byte[] secret)
    {
        if (wrappingKey == null) return protector.CreateProtector(user.ToString()).Protect(Convert.ToBase64String(secret));
        using var aes = new AesGcm(wrappingKey, 16);
        var buffer = new byte[12 + 16 + secret.Length];
        RandomNumberGenerator.Fill(buffer.AsSpan(0, 12));
        aes.Encrypt(buffer.AsSpan(0, 12), secret, buffer.AsSpan(28), buffer.AsSpan(12, 16), user.ToByteArray());
        return Convert.ToBase64String(buffer);
    }

    private byte[] Unprotect(Guid user, string encoded)
    {
        if (wrappingKey == null) return Convert.FromBase64String(protector.CreateProtector(user.ToString()).Unprotect(encoded));
        using var aes = new AesGcm(wrappingKey, 16);
        var buffer = Convert.FromBase64String(encoded);
        if (buffer.Length != 48) throw new CryptographicException();
        var secret = new byte[20];
        aes.Decrypt(buffer.AsSpan(0, 12), buffer.AsSpan(28), buffer.AsSpan(12, 16), secret, user.ToByteArray());
        return secret;
    }

    public string Generate(Account user)
    {
        var bytes = RandomNumberGenerator.GetBytes(20);
        user.ProtectedKey = Protect(user.Id, bytes);
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = string.Concat(bytes.Select(b => Convert.ToString(b, 2).PadLeft(8, '0')));
        return string.Concat(Enumerable.Range(0, 32).Select(i => alphabet[Convert.ToInt32(bits.Substring(i * 5, 5), 2)]));
    }

    public bool Accept(Account user, string? code)
    {
        if (code is not { Length: 6 } || user.ProtectedKey is null) return false;
        if (!Available) return false;
        byte[] key;
        try { key = Unprotect(user.Id, user.ProtectedKey); }
        catch (CryptographicException) { return false; }
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        for (long step = now - 1; step <= now + 1; step++)
        {
            if (step <= user.LastStep) continue;
            var counter = new byte[8];
            BinaryPrimitives.WriteInt64BigEndian(counter, step);
            var mac = HMACSHA1.HashData(key, counter);
            var value = (BinaryPrimitives.ReadUInt32BigEndian(mac.AsSpan(mac[^1] & 15)) & 0x7fffffff) % 1000000;
            if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(code), Encoding.ASCII.GetBytes(value.ToString("D6", System.Globalization.CultureInfo.InvariantCulture)))) continue;
            user.LastStep = step;
            return true;
        }
        return false;
    }
}

internal static class AccountSecurity
{
    public record Profile(string Name, string Version);
    public record Proof(string Password, string? Code);
    public static void MapSecurity(this RouteGroupBuilder auth)
    {
        var group = auth.MapGroup("").RequireAuthorization("member");
        group.MapGet("/profile", (HttpContext c) =>
        {
            var u = (Account)c.Items["account"]!;
            return Results.Ok(new { u.DisplayName, u.Email, u.EmailConfirmed, u.TwoFactorEnabled, version = u.ConcurrencyStamp });
        });
        group.MapPost("/profile", async (Profile input, HttpContext c, UserManager<Account> users, PlatformDb db) =>
        {
            var u = (Account)c.Items["account"]!;
            if (input.Name?.Trim() is not { Length: > 0 and <= 100 } name) return Results.BadRequest();
            if (input.Version != u.ConcurrencyStamp) return Results.Conflict();
            u.DisplayName = name;
            db.Record(c, "profile.updated", u.Id);
            return (await users.UpdateAsync(u)).Succeeded ? Results.NoContent() : Results.Conflict();
        });
        group.MapPost("/mfa/setup", async (Proof input, HttpContext c, UserManager<Account> users, Authenticator otp, PlatformDb db) =>
        {
            var u = (Account)c.Items["account"]!;
            if (u.TwoFactorEnabled || !u.EmailConfirmed || input.Password is not { Length: > 0 and <= 256 } || !await users.CheckPasswordAsync(u, input.Password)) return Results.BadRequest();
            if (!otp.Available) return Results.Problem(statusCode: 503, title: "Authenticator service unavailable");
            var secret = otp.Generate(u);
            db.Record(c, "mfa.started", u.Id);
            return (await users.UpdateAsync(u)).Succeeded ? Results.Ok(new { secret }) : Results.Conflict();
        }).RequireRateLimiting("login");
        group.MapPost("/mfa/verify", async (Proof input, HttpContext c, UserManager<Account> users, Authenticator otp, PlatformDb db) =>
        {
            var u = (Account)c.Items["account"]!;
            if (u.TwoFactorEnabled || !u.EmailConfirmed || !otp.Accept(u, input.Code)) return Results.BadRequest();
            u.TwoFactorEnabled = true;
            db.Record(c, "mfa.enabled", u.Id);
            if (!(await users.UpdateSecurityStampAsync(u)).Succeeded) return Results.Conflict();
            await c.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.NoContent();
        }).RequireRateLimiting("login");
        group.MapGet("/sessions", async (HttpContext c, PlatformDb db) =>
        {
            var current = (Session)c.Items["session"]!;
            return await db.Set<Session>().Where(s => s.TenantId == current.TenantId && s.CompanyId == current.CompanyId && s.UserId == current.UserId && s.Stamp == current.Stamp && !s.Revoked && s.Expires > DateTime.UtcNow)
                .OrderByDescending(s => s.Started).Take(50).Select(s => new { s.Id, s.Started, s.Expires, current = s.Id == current.Id }).ToListAsync();
        });
        group.MapPost("/sessions/{id:guid}/revoke", async (Guid id, HttpContext c, PlatformDb db) =>
        {
            var current = (Session)c.Items["session"]!;
            var row = await db.Set<Session>().SingleOrDefaultAsync(s => s.TenantId == current.TenantId && s.CompanyId == current.CompanyId && s.UserId == current.UserId && s.Id == id);
            if (row is null) return Results.NotFound();
            row.Revoked = true;
            db.Record(c, "session.revoked", id);
            await db.SaveChangesAsync();
            if (id == current.Id) await c.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.NoContent();
        });
    }

    public static void Record(this PlatformDb db, HttpContext c, string action, Guid target)
    {
        var w = (Workspace)c.Items["current"]!;
        db.Add(new AuditEntry { TenantId = w.TenantId, CompanyId = w.CompanyId, Actor = ((Account)c.Items["account"]!).Id, Action = action, Target = target, Trace = c.TraceIdentifier });
    }
}
