-- Disposable PostgreSQL development or SIT database only, after two seed runs.
BEGIN;
DO $test$
DECLARE
    other_tenant uuid := gen_random_uuid();
    failed_constraint text;
BEGIN
    IF (SELECT count(*) FROM "TenantUsers") <> 1
        OR (SELECT count(*) FROM "AspNetUsers") <> 1
        OR (SELECT count(*) FROM "Companies") <> 1
        OR (SELECT count(*) FROM "Tenants") <> 1
        OR NOT EXISTS (SELECT 1 FROM "AspNetUsers" WHERE "UserName" = 'member@example.test')
    THEN RAISE EXCEPTION 'Expected one synthetic workspace and member';
    END IF;
    INSERT INTO "Tenants" ("Id","Slug","Active") VALUES (other_tenant,'fk-test',true);
    BEGIN
        INSERT INTO "TenantUsers" ("TenantId","CompanyId","UserId","Active","Version","Owner")
            SELECT other_tenant,"CompanyId","UserId",true,gen_random_uuid(),false FROM "TenantUsers";
        RAISE EXCEPTION 'Cross-tenant company accepted';
    EXCEPTION WHEN foreign_key_violation THEN
        GET STACKED DIAGNOSTICS failed_constraint = CONSTRAINT_NAME;
        IF failed_constraint <> 'FK_TenantUsers_Companies_TenantId_CompanyId' THEN RAISE; END IF;
    END;
END
$test$;
ROLLBACK;
