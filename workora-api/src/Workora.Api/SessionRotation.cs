using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Workora.Organization.Domain;

// Explicit renewal requires both a current authenticated session and its single-use refresh cookie.
internal static class SessionRotation
{
    public const string Cookie = "__Host-WorkoraRefresh";
    private static readonly CookieOptions Options = new() { HttpOnly = true, Secure = true, Path = "/", SameSite = SameSiteMode.Strict };
    public static string Issue(Session session)
    {
        var token = RandomNumberGenerator.GetBytes(32);
        session.RefreshHash = Convert.ToHexString(SHA256.HashData(token));
        return Convert.ToHexString(token);
    }
    public static void Set(HttpContext c, string token) => c.Response.Cookies.Append(Cookie, token, Options);

    public static async Task<IResult> Renew(HttpContext c, PlatformDb db, SignInManager<Account> sign)
    {
        var row = (Session)c.Items["session"]!;
        var token = c.Request.Cookies[Cookie];
        if (token is not { Length: 64 } || row.RefreshHash is null || !token.All(char.IsAsciiHexDigit)) return Results.Unauthorized();
        if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(row.RefreshHash), SHA256.HashData(Convert.FromHexString(token))))
        {
            row.Revoked = true;
            db.Record(c, "session.replay", row.Id);
            await db.SaveChangesAsync();
            await c.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.Unauthorized();
        }
        var now = DateTime.UtcNow;
        var cap = row.Started.AddHours(1);
        if (now >= cap) return Results.Unauthorized();
        row.Expires = now.AddMinutes(10) < cap ? now.AddMinutes(10) : cap;
        var next = Issue(row);
        db.Record(c, "session.renewed", row.Id);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(); }
        var claims = c.User.Claims.Where(x => x.Type is "sid" or "workspace" or "tenant" or "company").ToArray();
        await sign.SignInWithClaimsAsync((Account)c.Items["account"]!, new AuthenticationProperties { ExpiresUtc = row.Expires }, claims);
        Set(c, next);
        return Results.NoContent();
    }
}
