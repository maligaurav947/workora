-- Run only on an isolated WorkoraDB development database after two seed runs.
-- The invalid membership must fail on the composite FK. Always roll back.
SET NOCOUNT ON;
IF DB_NAME() <> N'WorkoraDB' OR @@TRANCOUNT <> 0
    THROW 51000, 'Use an isolated WorkoraDB connection outside a transaction.', 1;

IF (SELECT COUNT(*) FROM dbo.TenantUsers) <> 1
    OR (SELECT COUNT(*) FROM dbo.AspNetUsers) <> 1
    OR (SELECT COUNT(*) FROM dbo.Companies) <> 1
    OR (SELECT COUNT(*) FROM dbo.Tenants) <> 1
    OR NOT EXISTS (
        SELECT 1 FROM dbo.AspNetUsers AS u
        JOIN dbo.TenantUsers AS m ON m.UserId = u.Id
        JOIN dbo.Tenants AS t ON m.TenantId = t.Id
        WHERE u.UserName = N'member@example.test' AND t.Slug = N'demo'
    )
    THROW 51001, 'Expected exactly one synthetic workspace and membership.', 1;

BEGIN TRANSACTION;
BEGIN TRY
    DECLARE @tenant uniqueidentifier = NEWID();
    INSERT dbo.Tenants (Id, Slug, Active) VALUES (@tenant, N'fk-test', 1);
    INSERT dbo.TenantUsers (TenantId, CompanyId, UserId, Active)
        SELECT @tenant, CompanyId, UserId, 1 FROM dbo.TenantUsers;
    THROW 51002, 'Database accepted another tenant’s company.', 1;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK;
    IF ERROR_NUMBER() <> 547 OR CHARINDEX(N'FK_TenantUsers_Companies_TenantId_CompanyId', ERROR_MESSAGE()) = 0
        THROW;
END CATCH;
PRINT 'Synthetic seed and cross-tenant company constraint verified.';
