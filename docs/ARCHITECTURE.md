# Architecture
## Stack and topology
React + TypeScript + Vite; Tailwind CSS and shadcn/ui; Redux Toolkit and RTK Query; React Hook Form + Zod; TanStack Table, Recharts, React Router; ASP.NET Core Web API, ASP.NET Core Identity, policy authorization, EF Core, PostgreSQL; SignalR; Hangfire; Redis only when justified; Azure Blob or S3-compatible storage; Serilog and OpenTelemetry; OpenAPI; xUnit, Vitest/React Testing Library and Playwright; Docker and GitHub Actions. Future React Native app consumes same API.

Web/mobile/careers → HTTPS reverse proxy → tenant resolution, auth, rate limit, validation → modular monolith → PostgreSQL + object storage + worker + email adapter. Use a shared database initially; database-per-tenant is an optional future deployment mode. One tenant is a security boundary; company and branch are organizational scopes inside it. Support single-company deployment via one tenant/company.

## Repository layout
```text
workora-api/
  Workora.sln
  src/{Workora.Api,Workora.Application,Workora.Domain,Workora.Infrastructure}
  src/Workora.Modules/Organization/{Domain,Application,Infrastructure}
  tests/{Workora.UnitTests,Workora.IntegrationTests,Workora.ArchitectureTests,sql}
workora-web/
  src/{app,assets,components,features,layouts,schemas,services}
  public/
  tests/
docs/
scripts/
infrastructure/
.github/workflows/
docker-compose.yml
```

The API composes the application and infrastructure projects. Infrastructure owns Identity, EF and migrations. Application can reference Domain. Domain has no project dependencies. Each layer compiles the matching subfolder under Workora.Modules, keeping organization code together without linking persistence code into the domain. Add other modules and frontend folders such as hooks, permissions, types and utils when they contain real functionality.

Use kebab-case for product directories, features and new route segments. Preserve existing API contracts. Use PascalCase for .NET projects, C# types, database tables and React components. Use camelCase for React hooks and utilities. Keep environment variables uppercase where the framework permits. Keep Markdown under docs.

Frontend feature folders mirror modules; shared components in ui/common/forms/tables/charts/feedback. `app/store.ts`, `app/router.tsx`, `services/baseApi.ts`; inject feature endpoints into shared RTK Query API. Avoid storing secrets or unnecessary PII in Redux/persisted cache. Invalidate tags after mutations and clear cache on tenant switch/logout. Route guards are UX only.

## Boundaries and transactions
Each module owns its tables and behavior; other modules use service contracts/events. Use synchronous application orchestration for atomic invariants, transactional outbox for asynchronous effects; at-least-once delivery, idempotent handlers, retry/backoff and dead-letter handling. Never assume exactly-once external delivery. Background jobs carry validated tenant context. Version policies and workflow definitions; snapshot active requests. Avoid distributed transactions and premature microservices.

## Shared services
Approval engine: versioned rules, dynamic approvers, conditional sequential/parallel steps, escalation, delegation, decision history; explicit commands and maker-checker. Notification service: per-event preferences, in-app/email, retry; send links not confidential payloads. Document service: scan, authorize, version, secure download. Audit service: append-only redacted event records. Reporting: scoped read projections, background exports. Integrations: biometric vendor adapters, signed/replay-protected ingestion, external ID mapping; do not store biometric templates unless separately approved.

## Domain event map
| Event | Effect |
|---|---|
| EmployeeCreated | Initialize applicable policies and onboarding |
| EmployeeActivated | Enable authorized access |
| AttendanceRecorded | Recalculate daily projection |
| LeaveApproved / LeaveCancelled | Ledger and attendance updates (atomic ledger invariant) |
| PayrollFinalized | Prepare payslips and payment records |
| PayslipPublished | Notify employee |
| CandidateHired | Idempotent employee conversion and onboarding |
| ProbationCompleted | Employment history update |
| ExpenseApproved | Reimbursement task |
| AssetAllocated | Inventory projection |
| TicketAssigned | Notify support |
| ResignationApproved | Offboarding case |
| EmployeeExited | Revoke access, finalize employment history |

## Infrastructure
Local, development, staging, UAT, production environments. CI lint/typecheck/test/build/security scans/package; reviewed migrations, deployment health checks, rollback and smoke tests. No production data in dev. Structured redacted logs, correlation IDs, metrics and traces; alerts for queue failure, error rates, backup failure and payroll discrepancies. Encrypted backups with tested restore, RPO 1h/RTO 4h targets. Feature flags tenant scoped. Pin dependencies and maintain upgrade notes.
