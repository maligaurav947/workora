using Microsoft.EntityFrameworkCore;

internal static class SitSetup
{
    // Only this explicit migration sequence may run unattended on a dedicated SIT database.
    private const string Foundation = "20261214092940_PostgreSqlFoundation";

    internal static async Task RunAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<PlatformDb>().Database;
        string[] allowed = [Foundation, "20261214144509_CoreAdministration", "20261214145406_SessionRotation", "20261214152138_EmployeeServices", "20261214154017_WorkforcePayroll", "20261214154643_WorkforceEvidence", "20261214155251_PreserveVoidedDrafts", "20261215065557_CompanyPublications", "20261215070148_RequestReviewRules", "20261215133943_WorkforcePreferences", "20261215134414_CompanyTheme", "20261215143850_HiringRequisitions"];
        if (!database.GetMigrations().SequenceEqual(allowed) ||
            (await database.GetAppliedMigrationsAsync()).Any(m => !allowed.Contains(m)))
            throw new InvalidOperationException("Database migration review required.");
        await database.MigrateAsync();
        await Fixture.CreateAsync(services);
        await database.ExecuteSqlRawAsync("""
            GRANT USAGE ON SCHEMA public TO workora_app;
            GRANT SELECT ON "Tenants", "Companies", "TenantUsers", "AspNetUserClaims" TO workora_app;
            GRANT SELECT ON "AspNetUserTokens" TO workora_app;
            GRANT INSERT ON "Tenants" TO workora_app;
            GRANT SELECT, INSERT, UPDATE ON "Companies", "TenantUsers", "AspNetUsers", "OrganizationItems", "AccessRoles", "Sessions", "ServiceRequests" TO workora_app;
            GRANT SELECT, INSERT ON "AuditEntries" TO workora_app;
            GRANT SELECT, INSERT ON "Publications", "Acknowledgments", "ReviewRules" TO workora_app;
            GRANT INSERT ON "LoginHistory" TO workora_app;
            GRANT SELECT,INSERT ON "EmploymentHistory","Shifts","PunchEvents","Holidays","LeaveTypes","LeaveLedger","SalaryVersions","CommandReceipts" TO workora_app;
            GRANT SELECT,INSERT,UPDATE ON "Employees" TO workora_app;
            GRANT SELECT,INSERT ON "EmployeeDocuments" TO workora_app;
            GRANT UPDATE ("Archived") ON "EmployeeDocuments" TO workora_app;
            GRANT SELECT,INSERT ON "WorkRequests","Payslips" TO workora_app;
            GRANT UPDATE ("Status","ReviewedBy") ON "WorkRequests" TO workora_app;
            GRANT UPDATE ("Status","Checker","Finalizer") ON "Payslips" TO workora_app;
            """);
    }
}
