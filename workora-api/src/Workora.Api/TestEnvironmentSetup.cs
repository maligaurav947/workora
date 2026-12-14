using Microsoft.EntityFrameworkCore;

internal static class TestEnvironmentSetup
{
    // Only this reviewed, additive migration may run unattended on a dedicated SIT or UAT database.
    private const string Foundation = "20261214092940_PostgreSqlFoundation";

    internal static async Task RunAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<PlatformDb>().Database;
        if (!database.GetMigrations().SequenceEqual([Foundation]) ||
            (await database.GetAppliedMigrationsAsync()).Any(m => m != Foundation))
            throw new InvalidOperationException("Database migration review required.");
        await database.MigrateAsync();
        await Fixture.CreateAsync(services);
        await database.ExecuteSqlRawAsync("""
            GRANT USAGE ON SCHEMA public TO workora_app;
            GRANT SELECT ON "Tenants", "Companies", "TenantUsers", "AspNetUserClaims" TO workora_app;
            GRANT SELECT, UPDATE ON "AspNetUsers" TO workora_app;
            GRANT INSERT ON "LoginHistory" TO workora_app;
            """);
    }
}
