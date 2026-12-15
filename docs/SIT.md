# Workora SIT on Render and Neon

Use new, isolated accounts and synthetic data only. Select free plans only. Stop if either service asks for a card, a paid upgrade or automatic overages. Provider verification, quotas and sleep limits can change. This setup never copies or deletes SQL Server data.

## 1. Provision PostgreSQL

Create a Neon Free project with PostgreSQL 17 and a dedicated database. In the Neon SQL editor create a restricted login using a new random password from your password manager. Replace the placeholder before executing. Do not use an administrative Neon console role as the app login.

```sql
CREATE ROLE workora_app LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT PASSWORD '<unique-runtime-password>';
```

Use the direct Neon hostname and separate Npgsql connection strings for the migration owner and workora_app. Use the actual database name. Avoid URI syntax, pooled migration connections and logging sensitive parameters.

```text
Host=<direct-host>;Port=5432;Database=<database>;Username=<role>;Password=<password>;SSL Mode=VerifyFull;Channel Binding=Require;Maximum Pool Size=5
```

## 2. Configure GitHub once

- In repository Settings → Environments create **sit**, restricted to branch **sit**. Set environment secrets **SIT_MIGRATION_CONNECTION** (owner connection) and **SIT_FIXTURE_PASSWORD** (a new random password of at least 16 characters with upper and lower case, digits and punctuation).
- Under Settings → Secrets and variables → Actions → Variables create repository variable **WORKORA_SIT_ENABLED** with value **true**. Keep it off until the dedicated database and secrets are ready.
- Re-run all jobs of the latest Workora SIT build or push to sit. Verify the setup-sit job passed. It applies only the migrations listed in SitSetup.cs, seeds demo once, and grants restricted runtime permissions. Further migrations require review. Changing the fixture secret does not reset an existing account.
- Keep GitHub Pages source set to GitHub Actions. Pages remains a separate disabled-login UI preview.

## 3. Connect Render

In Render, create a Blueprint from maligaurav947/workora. Select **sit** as the Blueprint branch and render.yaml at the repository root. Supply **ConnectionStrings__Workora** with the **workora_app** connection only. Check the plan is Free. If Blueprint provisioning is unavailable, create a Free Docker web service from sit, set the Dockerfile to ./infrastructure/Render.Dockerfile and context to the repository root. Use port 10000, /health, ASPNETCORE_ENVIRONMENT=SIT and auto-deploy after CI checks pass.

Render supplies RENDER_EXTERNAL_HOSTNAME and terminates HTTPS. Use the generated onrender.com address. The container serves the React app and the API together. Test /auth/login with workspace demo, email member@example.test and your SIT fixture password. Check reload and logout. Never enter these credentials into Pages. Health checks report process availability only. Free service restarts may invalidate sessions. Keep credentials outside Git, build artifacts and chat.

## WK-FE-002 rollout checklist

Review CoreAdministration and SessionRotation migrations before SIT approval. The first replaces a membership index with a longer one, adds owner, version, role and account fields and creates scoped tables. The second adds the refresh digest. Older cookies require a fresh sign-in. No existing member becomes an owner. Apply migrations with the schema owner before releasing the new API. Use the grants in SitSetup.cs. The runtime account must have only SELECT and INSERT on AuditEntries. Never run Down on a populated system. Retain expanded schema for application rollback.

Configure only through environment secrets. Each environment needs independent values.

- Set Provisioning__Accounts__0 to the approved provisioner's verified work email. Increment the array index for additional operators. Empty disables registration. A new company grants ownership only to its creator.
- Set Mfa__WrappingKey to a persistent, randomly generated 32-byte key encoded as Base64. Protect and back up the key. Do not replace it without rewrapping enrolled keys. Hosted enrollment fails closed without it.
- Configure Mail__Host, Mail__Port, Mail__From, Mail__User and Mail__Password for a TLS SMTP sandbox. The example.test fixture cannot receive public email. Development can use Mail__Pickup instead with a private directory outside the repository and web root. Never publish that directory or log codes. A 202 means queued, not delivered. The bounded in-memory queue can lose pending requests on restart. Retry via Forgot password. No live delivery was tested.
- Keep ASP.NET Data Protection keys protected and durable before real use. Restarting ephemeral containers can invalidate session cookies and unused verification codes. Confirm mail connectivity, enrollment, account recovery and key recovery in each environment.

### Local acceptance

Use a new disposable PostgreSQL database, Development, a private empty Mail__Pickup directory, a random WORKORA_FIXTURE_PASSWORD and Provisioning__Accounts__0 set to member@example.test. Build the UI and copy dist contents to the API's ignored wwwroot. Run EF database update, then run the API with --seed once. Serve HTTPS on localhost with TEST_PORT set to the same port for the tests. Run npm run e2e in workora-web for desktop and mobile. Use a separate fresh database and mailbox for DISPOSABLE_WORKORA=yes node tests/administration.mjs. This last test changes the synthetic password, enables MFA and creates a second workspace. It waits for the authentication rate limit window between scenarios.

## WK-FE-004 developer verification and rollout

Use only synthetic data. Work in a separate local PostgreSQL 17 database. Run dotnet build and dotnet test --no-build in workora-api. To include WorkforceTests, set WORKORA_TEST_DATABASE=local-workforce and ConnectionStrings__Workora to a disposable database on 127.0.0.1 with a name beginning wk004test. That test applies migrations and creates isolated synthetic users. It skips when the opt-in is absent. Never use hosted credentials for local tests.

For Chromium tests, seed a second disposable database named wk004ui, apply tests/sql/workforce-fixture.sql after the Development seed, build the web app and place dist contents in the API wwwroot. Set WORKORA_WORKFORCE_UI=yes, WORKORA_FIXTURE_PASSWORD and TEST_PORT matching the HTTPS test server. Run npm run e2e in workora-web.

Company settings use the prefix Workforce__TENANT__COMPANY__ where each ID is a lowercase GUID without dashes. Leave integrations unconfigured until policy review.

- Geofence__Enabled requires approved purpose, accuracy and retention rules plus Geofence__Latitude, Geofence__Longitude and Geofence__RadiusMetres. An on-site web punch then checks distance plus reported accuracy. Coordinates are discarded. A remote shift is manager-approved and still needs punches.
- DeviceKey accepts an independent random Base64 key of at least 32 bytes. A trusted adapter signs UTF-8 tenant|company|employee|event|day|kind|unixSeconds with HMAC-SHA256. IDs use lowercase GUIDs without dashes. An attendance manager imports eventId, day, kind, timestamp and hexadecimal signature. No biometric templates are accepted. Hardware certification remains external.
- CleanVault is a read-only absolute path outside the web root. The scanner must quarantine unverified objects externally. It releases only verified PDFs under employeeId/objectId.pdf using undashed GUIDs. CleanHashes__EMPLOYEE__OBJECT must match the uppercase SHA-256 digest. The application accepts references only and serves up to 5 MiB after a fresh access check.
- Grant payroll.prepare, payroll.approve and payroll.finalize to different verified MFA users. The subject cannot process their own payslip. The company owner has no implicit payroll or private document permissions. Use the separate employees.documents.manage grant for custodians.

Payroll simulation uses scheduled days only. The preparer enters a minimum number of worked minutes for a full day, proration divisor and reviewed manual inputs. Paid holidays and approved paid leave count once. Basic and allowance round separately to two decimals, midpoint away from zero. Employer contributions remain separate. The adjustment reference must contain no sensitive data. One employee is processed at a time. No real payments, automatic statutory calculations, tax filing or settlement clearance. Require independent payroll review before actual use.

### Employee services rollout

Review the additive EmployeeServices migration and runtime grants before SIT integration. The application role needs SELECT, INSERT and UPDATE on ServiceRequests. Identity also queries AspNetUserTokens on failed MFA checks, which returned HTTP 500 under the earlier role. The setup adds SELECT only on this Identity table. Review that access before running setup. Test with a disposable database and mail pickup. Assign requests.review only to authorized reviewers and requests.report separately to company reporting staff. Ensure a second secure reviewer is available for the first reviewer's own requests.

## WK-FE-018 optional document intake

Leave quarantine unset until private storage and a scanner are available. For each company configure `Workforce__{tenant:N}__{company:N}__Quarantine` using 32-digit GUIDs without hyphens. Use an existing private absolute directory outside the application and separate from CleanVault. Never serve this directory over HTTP.

The external scanner must ignore .part files and inspect completed `{tenant:N}-{company:N}-{employeeId:N}-{objectId:N}.pending` objects. Release only verified clean content through the existing CleanVault and CleanHashes process before registering the document. Set retention and cleanup for rejected and incomplete files. A PDF signature check does not establish safety.

## WK-BG-001 · Build and migration checks

Push a feature/* or bugfix/* branch to run verification with a temporary PostgreSQL 17 service. The workforce test uses the loopback database wk004test_ci. Only a push to sit publishes artifacts, runs the optional database job and deploys the isolated Pages preview. Use the direct merge approval process in RELEASES.md.

Check the SIT summary for the exact commit, build, database and preview results. A missing or false repository variable WORKORA_SIT_ENABLED leaves migrations off and emits a warning. An unexpected skip after a successful build fails the summary. Missing credentials fail the enabled setup job. Never put database secrets in the workflow file.

Render deploys independently. Check the live revision, migration history and signed-in workflows before promotion. A green build alone does not establish schema readiness.
