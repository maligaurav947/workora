using Microsoft.AspNetCore.Identity;
using Workora.Organization.Domain;

internal static class Fixture
{
    internal static async Task CreateAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<PlatformDb>();
        var users = sp.GetRequiredService<UserManager<Account>>();
        const string email = "member@example.test";
        if (await users.FindByNameAsync(email) != null) return;
        using var transaction = await db.Database.BeginTransactionAsync();
        var account = new Account { UserName = email, Email = email, Active = true };
        var password = Environment.GetEnvironmentVariable("WORKORA_FIXTURE_PASSWORD") ?? throw new InvalidOperationException("Missing fixture password");
        if (!(await users.CreateAsync(account, password)).Succeeded) throw new InvalidOperationException("Fixture creation failed");
        var tenant = new Tenant { Id = Guid.NewGuid(), Active = true, Slug = "demo" };
        var company = new Company { TenantId = tenant.Id, Id = Guid.NewGuid(), LegalName = "Example Studio" };
        db.AddRange(tenant, company, new Membership { TenantId = tenant.Id, CompanyId = company.Id, UserId = account.Id, Active = true });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
