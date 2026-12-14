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
- Re-run all jobs of the latest Workora SIT build or push to sit. Verify the setup-sit job passed. It applies only the approved initial migration, seeds demo once, and grants restricted runtime permissions. Further migrations require review. Changing the fixture secret does not reset an existing account.
- Keep GitHub Pages source set to GitHub Actions. Pages remains a separate disabled-login UI preview.

## 3. Connect Render

In Render, create a Blueprint from maligaurav947/workora. Select **sit** as the Blueprint branch and render.yaml at the repository root. Supply **ConnectionStrings__Workora** with the **workora_app** connection only. Check the plan is Free. If Blueprint provisioning is unavailable, create a Free Docker web service from sit, set the Dockerfile to ./infrastructure/Render.Dockerfile and context to the repository root. Use port 10000, /health, ASPNETCORE_ENVIRONMENT=SIT and auto-deploy after CI checks pass.

Render supplies RENDER_EXTERNAL_HOSTNAME and terminates HTTPS. Use the generated onrender.com address. The container serves the React app and the API together. Test /auth/login with workspace demo, email member@example.test and your SIT fixture password. Check reload and logout. Never enter these credentials into Pages. Health checks report process availability only. Free service restarts may invalidate sessions. Keep credentials outside Git, build artifacts and chat.
