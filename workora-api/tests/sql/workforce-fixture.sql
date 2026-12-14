-- For the synthetic development browser fixture only.
DO $test$
BEGIN
IF current_database() NOT LIKE 'wk004ui%' THEN RAISE EXCEPTION 'Require disposable wk004ui database'; END IF;
INSERT INTO "Employees" ("TenantId","CompanyId","Id","UserId","Code","Name","Joined","Active","Version")
SELECT m."TenantId",m."CompanyId",gen_random_uuid(),m."UserId",'EMP-TEST-00001','Synthetic Member',CURRENT_DATE-60,true,gen_random_uuid()
FROM "TenantUsers" m JOIN "AspNetUsers" u ON u."Id"=m."UserId" WHERE u."UserName"='member@example.test'
ON CONFLICT DO NOTHING;
INSERT INTO "Shifts" ("TenantId","CompanyId","Id","EmployeeId","Day","StartUtc","EndUtc","GraceMinutes","Remote")
SELECT "TenantId","CompanyId",gen_random_uuid(),"Id",CURRENT_DATE,now()-interval '1 hour',now()+interval '6 hours',0,true
FROM "Employees" WHERE "Code"='EMP-TEST-00001' ON CONFLICT DO NOTHING;
END
$test$;
