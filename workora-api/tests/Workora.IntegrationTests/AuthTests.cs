using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Workora.Organization.Domain;
using Xunit;

public class AuthTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false, true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task MembershipIsRecheckedAndSessionRevoked(bool? changePassword, bool lockout = false)
    {
        var id = Guid.NewGuid();
        var company = Guid.NewGuid();
        var name = Guid.NewGuid().ToString();
        using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureServices(s =>
        {
            var now = DateTimeOffset.UtcNow;
            s.Configure<DashboardOptions>(o => o.Announcements = [
                new(id, company, "News", "Visible", now.AddHours(-1), now.AddHours(1)),
                new(id, Guid.NewGuid(), "Private", "Other company", now.AddHours(-1), now.AddHours(1)),
                new(Guid.NewGuid(), company, "Private", "Other tenant", now.AddHours(-1), now.AddHours(1)),
                new(id, company, "Expired", "Old", now.AddDays(-2), now.AddDays(-1)),
                new(id, company, "Future", "Later", now.AddDays(1), now.AddDays(2))
            ]);
            s.RemoveAll<IDbContextOptionsConfiguration<PlatformDb>>();
            s.AddDbContext<PlatformDb>(o => o.UseInMemoryDatabase(name));
        }));
        using var client = app.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false, AllowAutoRedirect = false });
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDb>();
        var user = new Account { UserName = "test@example.test", Active = true };
        var password = Guid.NewGuid() + "!Aa7";
        Assert.True((await scope.ServiceProvider.GetRequiredService<UserManager<Account>>().CreateAsync(user, password)).Succeeded);
        var member = new Membership { TenantId = id, CompanyId = company, UserId = user.Id, Active = true };
        db.AddRange(member, new Tenant { Id = id, Slug = "mine", Active = true },
            new Tenant { Id = Guid.NewGuid(), Slug = "other", Active = true },
            new Company { TenantId = id, Id = member.CompanyId, LegalName = "Synthetic" });
        await db.SaveChangesAsync();
        Assert.Empty(await db.Set<Company>().ToListAsync());
        Assert.Empty(await db.Set<Membership>().ToListAsync());
        const string path = "/api/v1/auth/";
        Task<HttpResponseMessage> LoginAs(string slug) => client.PostAsJsonAsync(path + "login", new Login(slug, user.UserName, password));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path + "me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await LoginAs("mine")).StatusCode);
        client.DefaultRequestHeaders.Add("X-Workora", "web");
        if (lockout)
        {
            var correct = password;
            password = Guid.NewGuid().ToString();
            for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAs("mine")).StatusCode);
            password = correct;
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAs("mine")).StatusCode);
            await db.Entry(user).ReloadAsync();
            Assert.True(user.LockoutEnd > DateTimeOffset.UtcNow);
            return;
        }
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAs("other")).StatusCode);
        var result = await LoginAs("mine");
        Assert.Equal(HttpStatusCode.NoContent, result.StatusCode);
        var cookie = result.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith("__Host-Workora="));
        Assert.Contains("httponly", cookie.ToLowerInvariant());
        Assert.Contains("secure", cookie.ToLowerInvariant());
        client.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0]);
        client.DefaultRequestHeaders.Add("X-Tenant-Id", "other");
        var body = await client.GetStringAsync(path + "me");
        Assert.Contains("Synthetic", body);
        Assert.DoesNotContain(user.UserName, body);
        const string dashboard = "/api/v1/dashboard/summary";
        var summary = await client.GetFromJsonAsync<DashboardSummary>(dashboard + "?team=other");
        Assert.Equal("mine", summary!.Workspace);
        Assert.Equal("Synthetic", summary.Company);
        Assert.True(summary.ExpiresAt > summary.SignedInAt);
        Assert.Equal("Visible", Assert.Single(summary.Announcements).Content);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/administration/audit")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/administration/roles", new { name = "Test", grants = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync(path + "sessions/" + Guid.NewGuid() + "/revoke", null)).StatusCode);
        member.Active = false;
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path + "me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(dashboard)).StatusCode);
        member.Active = true;
        await db.SaveChangesAsync();
        if (changePassword is null)
        {
            var refresh = result.Headers.GetValues("Set-Cookie").Single(x => x.StartsWith("__Host-WorkoraRefresh="));
            client.DefaultRequestHeaders.Remove("Cookie");
            client.DefaultRequestHeaders.Add("Cookie", cookie.Split(';')[0] + "; " + refresh.Split(';')[0]);
            Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync(path + "refresh", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync(path + "refresh", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path + "me")).StatusCode);
            return;
        }
        if (changePassword == true)
        {
            Task<HttpResponseMessage> Change(string current, string next) =>
                client.PostAsJsonAsync(path + "change-password", new ChangePassword(current, next));
            var replacement = Guid.NewGuid() + "!Aa7";
            Assert.Equal(HttpStatusCode.BadRequest, (await Change("wrong", replacement)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await Change(password, password)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await Change(password, "onlylowercase")).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await Change(password, replacement)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path + "me")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await Change(replacement, password)).StatusCode);
            client.DefaultRequestHeaders.Remove("Cookie");
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAs("mine")).StatusCode);
            password = replacement;
            Assert.Equal(HttpStatusCode.NoContent, (await LoginAs("mine")).StatusCode);
            return;
        }
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync(path + "logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path + "me")).StatusCode);
        Assert.Equal(2, await db.Set<LoginEvent>().CountAsync());
    }

    [Fact]
    public void MigrationUsesCompositeCompanyKey()
    {
        using var db = new PlatformDb(new DbContextOptionsBuilder<PlatformDb>().UseNpgsql().Options);
        var script = db.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>().GenerateScript();
        Assert.Contains("""FOREIGN KEY ("TenantId", "CompanyId") REFERENCES "Companies" ("TenantId", "Id")""", script);
    }
}
