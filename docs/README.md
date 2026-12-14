# Workora HRMS
**Work smarter. Manage better.** Enterprise Workforce Management Platform.

Phase 1 development repository for a complete HRMS. Product name is provisional; trademark/domain availability not verified. Proposed names: `workora-hrms`, `workora-web`, `Workora.Api`, `workora database`, future Workora Mobile.

## Start in Codex
1. Extract this ZIP into a directory, open the Workora folder in Codex, optionally initialize Git (`git init`).
2. Read [AGENTS.md](AGENTS.md) and paste [PROMPT.md](PROMPT.md) into Codex. Begin Phase 1, not all modules simultaneously.
3. Follow TASKS.md and ROADMAP.md. Review generated code and test output before advancing.

## Document index
| File | Purpose |
|---|---|
| [AGENTS.md](AGENTS.md) | Project instructions to read before editing |
| [README.md](README.md) | Orientation and setup |
| [PRD.md](PRD.md) | All 16 modules, feature scope, business rules and acceptance |
| [ARCHITECTURE.md](ARCHITECTURE.md) | Stack, topology and implementation boundaries |
| [DATABASE_SCHEMA.md](DATABASE_SCHEMA.md) | Logical schema, integrity and SQL examples |
| [API_SPECIFICATION.md](API_SPECIFICATION.md) | Resource routes and contracts |
| [UI_UX_GUIDELINES.md](UI_UX_GUIDELINES.md) | Design system and screen inventory |
| [ROADMAP.md](ROADMAP.md) | Release plan, effort and dependencies |
| [SECURITY.md](SECURITY.md) | RBAC, tenant isolation, privacy and readiness |
| [SIT.md](SIT.md) | Render and Neon setup |
| [TASKS.md](TASKS.md) | Development backlog and verification evidence |
| [PROMPT.md](PROMPT.md) | Initial Codex prompt |

## Run locally

Use .NET SDK 10.0.405, Node 24.22.3, npm 11.19.1 and Docker Compose v2 on x86-64. Commands below use Bash from the repository root. The API serves the compiled React app from the same HTTPS origin. Rebuild and copy dist after frontend changes. Vite alone serves UI assets without the API.

```bash
./scripts/verify.sh
mkdir -p workora-api/src/Workora.Api/wwwroot
cp -R workora-web/dist/. workora-api/src/Workora.Api/wwwroot/
dotnet dev-certs https --trust
```

Use a disposable PostgreSQL 17 database with synthetic data. Set POSTGRES_PASSWORD through a local secret manager and supply ConnectionStrings__Workora in the environment. For the loopback-only Compose service use `Host=127.0.0.1;Port=54329;Database=workora;Username=workora_owner;Password=<secret>;SSL Mode=Disable`. Remote SIT connections require VerifyFull. See [SIT hosting](SIT.md).

```bash
docker compose up -d
# Wait for PostgreSQL readiness before running EF.
(cd workora-api && dotnet ef migrations script --idempotent --project src/Workora.Infrastructure --startup-project src/Workora.Api -o /tmp/workora.sql)
# Inspect the generated script against the empty development database.
(cd workora-api && dotnet ef database update --project src/Workora.Infrastructure --startup-project src/Workora.Api)
export ASPNETCORE_ENVIRONMENT=Development
# Set WORKORA_FIXTURE_PASSWORD to a random development password of at least
# 12 characters including upper and lower case, digits and punctuation.
dotnet run --no-build --project workora-api/src/Workora.Api -- --seed
```

Seed is explicit and idempotent. In a fresh disposable workora database, run the seed twice, then execute workora-api/tests/sql/verify-foundation.sql with a development migration login before starting the API. The script rolls back the attempted invalid membership. The workspace is `demo` and the account is `member@example.test`. Before serving requests, switch ConnectionStrings__Workora to a dedicated runtime principal with SELECT on Tenants, Companies, TenantUsers, AspNetUsers and AspNetUserClaims, UPDATE on AspNetUsers and INSERT only on LoginHistory. Never run the web service as the database owner. Keep fixture credentials in the test shell only.

```bash
unset WORKORA_FIXTURE_PASSWORD POSTGRES_PASSWORD
dotnet run --no-build --project workora-api/src/Workora.Api --urls https://localhost:7241
```

Open /auth/login on that origin. Development OpenAPI is at /openapi/v1.json. /health reports process liveness only. In a separate shell with the same fixture password, run `cd workora-web && npx playwright install chromium && npm run e2e` or set CHROMIUM_PATH to an installed Chromium executable. Without that password the two authenticated browser cases skip.

## Independent builds

Run `cd workora-api && dotnet restore --locked-mode && dotnet build --no-restore && dotnet test --no-build` for the backend and `cd workora-web && npm ci && npm run build` for the frontend. The verification script runs both plus frontend checks and the EF model check.

Use `docker compose -f infrastructure/compose.build.yml build api` with Compose 2.17+ and BuildKit for the combined image. The web Dockerfile exports static assets only. The standalone API target omits web assets. Supply a mounted HTTPS certificate, Kestrel configuration and runtime database credentials through deployment configuration. The root Compose file is for local PostgreSQL.

## Security boundary

Signed-in members land on `/app/dashboard` and can manage their account at `/app/profile`. Only self workspace lookup is enabled. Sign-in issues a fixed ten-minute Secure HttpOnly SameSite Strict cookie. POST requires a custom header and the server permits no cross-origin requests. Sign-out invalidates all sessions via the Identity security stamp. No persistent browser tokens or privileged flows. After expiry sign in again. See TASKS.md for outstanding controls. Do not deploy this milestone or apply the reverse migration to populated databases. Recovery requires a reviewed backup and restore procedure.

## Public SIT preview

Set GitHub Pages to use GitHub Actions as its source. Successful pushes to `sit` publish only the static preview from `workora-web/dist-pages`. To reproduce it, run `npm run build:pages` in workora-web and serve that directory at /workora/. Its entry point omits the authentication client, disables all inputs and blocks connections and form submissions through CSP. Keep all real data and credentials out of the preview. The separate API and UI artifacts retain normal sign-in behavior.

### WK-FE-003 dashboard notices

Until announcement authoring is available, the API reads optional company-wide notices from the ASP.NET Core configuration array `Dashboard:Announcements`. Each entry needs `TenantId` and `CompanyId` GUIDs, plain-text `Title` and `Content`, and ISO 8601 UTC `PublishAt` and `ExpiresAt`. Publication starts at the first timestamp and ends before the second. Only use content suitable for every member of the specified company. Missing configuration gives an empty list. The dashboard checks for updates every minute and on manual refresh. No database change is required.
