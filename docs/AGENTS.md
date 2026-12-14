# Workora — repository instructions for Codex

Read README.md, PRD.md, ARCHITECTURE.md, DATABASE_SCHEMA.md, API_SPECIFICATION.md, UI_UX_GUIDELINES.md, ROADMAP.md, SECURITY.md and TASKS.md before changing code. PROMPT.md is the kickoff prompt. Treat PRD as scope, SECURITY as mandatory constraints, and TASKS as the living execution ledger. Resolve inconsistencies explicitly; document decisions and ask only when a material policy cannot safely be assumed.

## Operating rules
- Inspect repository and existing code first. Do not overwrite unrelated work. If empty, scaffold Phase 1 only; do not create all modules as empty placeholders.
- Use React + TypeScript + Vite, ASP.NET Core Web API, EF Core, SQL Server; modular monolith with domain/application/infrastructure boundaries. Choose mutually compatible supported versions, record exact versions and lock dependencies. Never silently change stack.
- Implement vertical slices: migration, domain rules, authorization, API contract, UI, tests and documentation. No fake success, production mock data or unimplemented buttons presented as complete.
- Every tenant-owned query, write, FK, cache key, job, export and file must be tenant-aware. Enforce authorization server-side including field-level privacy. No cross-tenant bypass for convenience.
- Do not hardcode statutory rates, invent company policies, store secrets, log tokens or sensitive personal data, or send live payroll/email/payment during development. Use synthetic fixtures and test adapters.
- Preserve attendance events, leave ledger, payroll snapshots, workflow versions and audit history. Financial amounts use decimal, timestamps UTC, local work dates explicit. Use transactional outbox and idempotency where required.
- Before a change, identify acceptance criteria and dependencies. After a change, run relevant lint/typecheck/build/unit/integration/E2E tests. Report exact commands, results and blockers honestly. Never mark unchecked tests complete.
- Require review before destructive migrations, production deployment, real employee imports, changing statutory rules or external financial actions. Do not expose credentials in docs or commits.
- Update TASKS.md with completed task IDs, evidence, remaining issues and next task; update affected design docs if architecture changes. Keep commits small, no unrelated refactors.

## Definition of done
Acceptance criteria satisfied; migrations reviewed and runnable; backend permissions tested; responsive accessible UI with loading/empty/error/denied states; automated tests pass; OpenAPI and docs updated; no secrets or unresolved critical security issues. Never claim production readiness solely from a successful build.
