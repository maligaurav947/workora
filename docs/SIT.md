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

### Employee services rollout

Review the additive EmployeeServices migration and runtime grants before SIT integration. The application role needs SELECT, INSERT and UPDATE on ServiceRequests. Identity also queries AspNetUserTokens on failed MFA checks, which returned HTTP 500 under the earlier role. The setup adds SELECT only on this Identity table. Review that access before running setup. Test with a disposable database and mail pickup. Assign requests.review only to authorized reviewers and requests.report separately to company reporting staff. Ensure a second secure reviewer is available for the first reviewer's own requests.
