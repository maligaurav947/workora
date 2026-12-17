# Development tasks — living backlog
Status: Phase 1 in progress. Check an item only after acceptance evidence and test results are recorded. Update IDs and blockers as implementation progresses.
Follow the [release cycle](RELEASES.md) before starting work or promoting changes.

## Work register

Cycle 1 begins December 14, 2026. UAT review is December 18 and PROD review is December 23, subject to testing and separate approvals.

| ID | Summary | Branch or PR | Stage | Test evidence | Release |
| --- | --- | --- | --- | --- | --- |
| WK-FE-026 | Recruitment · personal hiring plan | feature/WK-FE-026-hiring-plan | Awaiting SIT approval | 59 tests passed | — |
| WK-FE-025 | Portal usability and visual polish | feature/WK-FE-025-portal-polish | Live on SIT | Browser and build checks below | — |
| WK-FE-024 | Skeleton loading | feature/WK-FE-024-skeleton-loading | Live on SIT | 23 backend, 20 frontend and 16 browser tests | — |
| WK-FE-023 | Enterprise theme and navigation | feature/WK-FE-023-enterprise-ui | Live on SIT, signed-in review pending | 23 backend, 20 frontend and 12 browser tests | — |
| WK-FE-022 | Core HRMS · monthly attendance and leave reviews, payroll warning | feature/WK-FE-022-core-hrms | SIT f1443d7, signed-in checks pending | 23 backend, 20 frontend, 6 browser tests | — |
| WK-FE-021 | DesignMotion portal and authentication screens | feature/WK-FE-021-dashboard | SIT 885e838, public checks passed | Lint, typecheck, build, 16 frontend and 16 browser tests. 15 screen states at 320, 390 and 1360px | — |
| WK-FE-019 | Phase C attendance reporting | feature/WK-FE-019-phase-c | SIT 10a8878 · live | UI build, lint, 16 frontend and 14 browser tests | — |
| WK-BG-002 | Retire Pages publishing | bugfix/WK-BG-002-retire-pages | SIT 9ce5e05, Pages did not run | actionlint and workflow checks | — |
| WK-BG-001 | SIT build and database setup visibility | bugfix/WK-BG-001-sit-workflow | SIT 82ca699, build passed | actionlint, 7 summary cases, scripts/verify.sh (14 UI + 23 API tests), EF drift check | — |
| WK-FE-018 | Phase B existing module improvements | PR #6 | SIT 0b84745, signed-in verification pending | 23 backend, 14 frontend and 14 browser checks | — |
| WK-FE-020 | Phase D internal hiring requisitions | feature/WK-FE-020-phase-d | SIT 10a8878 · migration applied, live signed-in verification pending | 23 backend, 14 UI, 16 browser tests, EF drift check | — |
| WK-FE-017 | HRMS workspace and module navigation | PR #5 | Merged into SIT at dc34ac1 | 23 backend, 10 frontend and 14 browser checks | — |
| WK-FE-011 | Dashboard | feature/WK-FE-011-016-core-modules | Partial, awaiting SIT approval | See shared verification | — |
| WK-FE-012 | Attendance and shifts | feature/WK-FE-011-016-core-modules | Partial, awaiting SIT approval | See shared verification | — |
| WK-FE-013 | Payroll | feature/WK-FE-011-016-core-modules | Partial, awaiting SIT approval | See shared verification | — |
| WK-FE-014 | Document management | feature/WK-FE-011-016-core-modules | Partial, awaiting SIT approval | See shared verification | — |
| WK-FE-015 | Reports and analytics | feature/WK-FE-011-016-core-modules | Partial, awaiting SIT approval | See shared verification | — |
| WK-FE-016 | System settings | feature/WK-FE-011-016-core-modules | Partial, awaiting SIT approval | See shared verification | — |
| WK-FE-003 | M01 Application Dashboard | feature/WK-FE-003-application-dashboard | Owner approved SIT for b9e8c86 on 2026-12-14 ([PR #1](https://github.com/maligaurav947/workora/pull/1)). Live verification pending | 14 API, 4 UI and 8 browser tests passed locally with SIT 2efdfb0. Both builds and EF model check passed. | — |
| WK-FE-001 | F04 Change password | feature/WK-FE-001-change-password | Owner approved SIT on 2026-12-14. SIT passed, awaiting UAT review | Local builds, lint, 11 API and 4 UI tests passed. EF model unchanged. [SIT CI](https://github.com/maligaurav947/workora/actions/runs/49311209865) passed for c2b284d. Live Chromium verified two sessions revoked, old password rejected, new password accepted, demo password restored and logout. | — |
| WK-FE-002 | Core Platform & Administration | feature/WK-FE-002-core-platform-administration | In SIT at 2efdfb0, hosted verification pending | See below | — |
| WK-FE-004 | Workforce & Payroll Management | feature/WK-FE-004-workforce-payroll | Merged to SIT in PR #3, payroll review pending | M02–M05 and integrated acceptance below | 2026-12-14 |
| WK-FE-008 / WK-FE-009 / WK-FE-010 | Employee self-service, request analytics and notifications | feature/WK-FE-008-employee-services | Owner approved SIT including migration and grants for 9cac486 on 2026-12-14 ([PR #2](https://github.com/maligaurav947/workora/pull/2)). Live verification pending | Local 17 API, 4 UI, 8 browser tests and multi-user PostgreSQL scenario passed | — |

### WK-FE-011 through WK-FE-016 · shared verification

One branch from f1e9e66 per owner instruction. Each check below covers the listed increment only. Review both migrations and new permissions before SIT. No release branch changes.

- [x] WK-FE-011 Company-scoped dashboard metrics, work anniversaries, holidays and pending workforce counts. Birthday data and audience targeting remain open.
- [x] WK-FE-012 Weekly shifts at fixed UTC intervals with atomic conflict handling. Rotating rosters, daylight-saving adjustments and hardware validation remain open.
- [x] WK-FE-013 Test deduction rates on explicit bases, frozen evidence and visible totals by currency and stage. Full settlement, bulk processing and statutory review remain open.
- [x] WK-FE-014 Versioned company-wide text policies, notices and per-version acknowledgments. Scanned uploads and letter generation remain open.
- [x] WK-FE-015 Permission-gated aggregate CSV and export audit. Historical attrition, full Excel and PDF reporting remain open.
- [x] WK-FE-016 Single or dual review for general employee requests with rule snapshots. Broader workflow configuration, email delivery and restore rehearsal remain open.

Local evidence from disposable PostgreSQL and synthetic fixtures. API dotnet build --no-restore -m:1 succeeded. dotnet test --no-build passed 16 unit, 1 architecture and 6 integration tests. dotnet ef migrations has-pending-model-changes found no drift. Web npm run lint, npm test (7), npm run build, npm run build:pages and npm run e2e (10 desktop/mobile checks) passed. Browser coverage includes ordinary member visibility. Privileged actions were verified at API level. Next test privileged screens and review open acceptance criteria before release.

### WK-FE-004 — Workforce & Payroll Management

Track all four modules on this branch. Use one SIT approval and one release entry for the parent. Obtain separate UAT and PROD approvals under the [release cycle](RELEASES.md).

- [x] WK-FE-004-01 Employee Management (M02)
- [x] WK-FE-004-02 Attendance & Shift Management (M03)
- [x] WK-FE-004-03 Leave & Holiday Management (M04)
- [ ] WK-FE-004-04 Payroll Management (M05)

Integrated acceptance requires a synthetic employee, an assigned shift, recorded attendance, an approved leave request and a holiday in the same payroll period. Reconcile payable days and the resulting payslip against an independent calculation using approved policies. Verify that retries cannot double-count inputs and that other tenants cannot access the records.


#### Local MVP verification · 2026-12-14

Checked items cover the local simulation. The API and UI built successfully. After integrating SIT commit 6b46eba on the feature branch, all 22 backend tests including PostgreSQL integration, 6 UI tests and 10 desktop/mobile browser checks passed. EF reported no pending model changes.

The synthetic four-day schedule included one corrected workday, one paid holiday, one paid leave day and one absence. Expected net pay was (4000 + 400) × 3/4 + 100 − 75 − 25 = 3300. The test also exercised draft voiding, separate payroll approvals and restricted payslip access.

Scope includes one shift per work date and whole-day leave with manual grants. Device events, location checks and private document references used synthetic inputs. Live hardware and scanning services remain unverified. Statutory and settlement amounts are manual inputs. Reviewed statutory rules, full settlement processing and independent reconciliation against approved policies remain open. No payments or deployments occurred.

### WK-FE-002 acceptance checklist
One feature branch, one SIT approval and one release entry. Test isolation, denial, revocation and successful workflows before promotion.

- [x] WK-FE-002-01 Forgot and reset password
- [x] WK-FE-002-02 Email verification
- [x] WK-FE-002-03 MFA
- [x] WK-FE-002-04 Session management
- [x] WK-FE-002-05 Account lockout
- [x] WK-FE-002-06 User profile
- [x] WK-FE-002-07 Company registration
- [x] WK-FE-002-08 Company profile
- [x] WK-FE-002-09 Branches and locations
- [x] WK-FE-002-10 Departments
- [x] WK-FE-002-11 Designations
- [x] WK-FE-002-12 Users
- [x] WK-FE-002-13 Roles
- [x] WK-FE-002-14 Permissions
- [x] WK-FE-002-15 RBAC
- [x] WK-FE-002-16 Audit log

### WK-FE-002 local verification · 2026-12-14

Checks above reflect the local MVP only. Hosted acceptance remains open.

- 01–03. Private Development pickup, verification, TOTP enrollment, replay denial, password setup and reset, used-code denial and session invalidation. Codes expire after 15 minutes. Public SMTP delivery and time-based expiration were not exercised.
- 04–06. Two cookie rotation and replay denial, individual revocation, all-session logout, Identity lockout and profile persistence. User unlock via password recovery. No administrator override.
- 07–11. Allowlisted registration, workspace isolation, company updates, stale version rejection and create/update/deactivate for each organization type.
- 12–16. Passwordless invitation, role assignment, MFA gate, effective permissions, denied branch and audit access, immediate grant removal, owner audit timeline.
- API build passed. dotnet test --no-build passed 8 unit, 5 integration and 1 architecture tests. PostgreSQL 17 migrations applied locally, EF pending model check clean, verify-foundation.sql rollback test passed. OpenAPI generated 23 paths.
- npm run lint, npm run typecheck, npm test (4), npm run build and npm run e2e (6 desktop/mobile Chromium) passed. DISPOSABLE_WORKORA=yes node tests/administration.mjs verified 52 HTTP responses across separate workspaces using local PostgreSQL.
- Next gate is a single owner approval for SIT. Review migrations, use a test mail sink, configure the provisioning allowlist and a durable MFA wrapping key, then run live checks. Keep UAT and PROD separate.

## Phase 1 — foundation (start here)
- [x] F01 Inspect repo; confirm stack versions and architecture decisions; record assumptions.
- [x] F02 Scaffold solution, module boundaries, frontend, lint/typecheck/test/build scripts.
- [ ] F03 Local PostgreSQL and Docker, environment config and secret handling; synthetic seed fixtures.
- [ ] F04 Identity, login/logout/reset, MFA, refresh rotation and session revocation.
- [ ] F05 Tenant membership, tenant context and composite FK pattern; isolation integration tests.
- [ ] F06 Roles, permissions, scopes, policies and backend field authorization.
- [ ] F07 Company, branch, department, designation and employment type setup.
- [ ] F08 Design tokens, layouts, router, RTK Query, shared forms/tables/error states.
- [ ] F09 Audit logs, outbox, background jobs, notification/email adapter, private document storage and scan flow.
- [ ] F10 CI/CD, OpenAPI, integration test DB, health checks, redacted logging and local setup guide.
- [ ] F11 Shared versioned approval engine: conditional steps, assignment, delegation, escalation, actions, inbox.

## Module backlog

### M01 — Dashboard (P0)
- [ ] M01.01 Total employee count — schema/domain/API/UI/authorization/audit/tests.
- [ ] M01.02 Present, absent and late employees — schema/domain/API/UI/authorization/audit/tests.
- [ ] M01.03 Upcoming holidays — schema/domain/API/UI/authorization/audit/tests.
- [ ] M01.04 Birthdays and work anniversaries — schema/domain/API/UI/authorization/audit/tests.
- [ ] M01.05 Pending approvals — schema/domain/API/UI/authorization/audit/tests.
- [ ] M01.06 Department-wise analytics — schema/domain/API/UI/authorization/audit/tests.
- [ ] M01.07 Company announcements — schema/domain/API/UI/authorization/audit/tests.
- [ ] M01.QA Verify: Dashboard totals reconcile with source records; unauthorized teams cannot be queried.

### M02 — WK-FE-004-01 — Employee management (P0)
- [x] M02.01 Employee directory — schema/domain/API/UI/authorization/audit/tests.
- [x] M02.02 Employee profiles — schema/domain/API/UI/authorization/audit/tests.
- [x] M02.03 Employee ID generation — schema/domain/API/UI/authorization/audit/tests.
- [x] M02.04 Departments and designations — schema/domain/API/UI/authorization/audit/tests.
- [x] M02.05 Reporting hierarchy — schema/domain/API/UI/authorization/audit/tests.
- [x] M02.06 Employment history — schema/domain/API/UI/authorization/audit/tests.
- [x] M02.07 Document management — schema/domain/API/UI/authorization/audit/tests.
- [x] M02.08 Employee status management — schema/domain/API/UI/authorization/audit/tests.
- [x] M02.QA Verify: Concurrent creation cannot duplicate codes; transfer preserves prior department; manager cannot see bank data without permission.

### M03 — WK-FE-004-02 — Attendance management (P0–P2)
- [x] M03.01 Clock in and clock out — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.02 Working hours calculation — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.03 Attendance history — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.04 Late arrival and early departure — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.05 Attendance regularization — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.06 Overtime management — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.07 Shift management — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.08 GPS-based attendance — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.09 Work from home tracking — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.10 Biometric integration — schema/domain/API/UI/authorization/audit/tests.
- [x] M03.QA Verify: Retry creates one event; overnight shift and missing punches handled; approved correction recalculates without deleting raw events; device replay is safe.

### M04 — WK-FE-004-03 — Leave management (P0–P1)
- [x] M04.01 Apply for leave — schema/domain/API/UI/authorization/audit/tests.
- [x] M04.02 Leave balance — schema/domain/API/UI/authorization/audit/tests.
- [x] M04.03 Leave approval workflow — schema/domain/API/UI/authorization/audit/tests.
- [x] M04.04 Custom leave types — schema/domain/API/UI/authorization/audit/tests.
- [x] M04.05 Holiday calendar — schema/domain/API/UI/authorization/audit/tests.
- [x] M04.06 Compensatory leave — schema/domain/API/UI/authorization/audit/tests.
- [x] M04.07 Leave carry forward — schema/domain/API/UI/authorization/audit/tests.
- [x] M04.08 Team leave calendar — schema/domain/API/UI/authorization/audit/tests.
- [x] M04.QA Verify: Concurrent requests cannot overspend balance; cancellation reverses once; carry-forward rerun is idempotent.

### M05 — WK-FE-004-04 — Payroll management (P1)
- [x] M05.01 Salary structure — schema/domain/API/UI/authorization/audit/tests.
- [x] M05.02 Monthly payroll processing — schema/domain/API/UI/authorization/audit/tests.
- [x] M05.03 Allowances and deductions — schema/domain/API/UI/authorization/audit/tests.
- [ ] M05.04 PF, ESIC, PT and TDS configuration — schema/domain/API/UI/authorization/audit/tests.
- [x] M05.05 Payslip generation — schema/domain/API/UI/authorization/audit/tests.
- [x] M05.06 Salary revisions — schema/domain/API/UI/authorization/audit/tests.
- [x] M05.07 Bonus and incentives — schema/domain/API/UI/authorization/audit/tests.
- [ ] M05.08 Full and final settlement — schema/domain/API/UI/authorization/audit/tests.
- [x] M05.09 Salary reports — schema/domain/API/UI/authorization/audit/tests.
- [ ] M05.QA Verify: Independent sample reconciliation, rounding and proration checks; no duplicate employee in run; employee sees only own published payslip; finalized run cannot be edited.

### M06 — Recruitment (P1)
- [ ] M06.01 Job openings — schema/domain/API/UI/authorization/audit/tests.
- [ ] M06.02 Career portal — schema/domain/API/UI/authorization/audit/tests.
- [ ] M06.03 Candidate management — schema/domain/API/UI/authorization/audit/tests.
- [ ] M06.04 Resume uploads — schema/domain/API/UI/authorization/audit/tests.
- [ ] M06.05 Interview scheduling — schema/domain/API/UI/authorization/audit/tests.
- [ ] M06.06 Interview feedback — schema/domain/API/UI/authorization/audit/tests.
- [ ] M06.07 Offer letter generation — schema/domain/API/UI/authorization/audit/tests.
- [ ] M06.08 Applicant tracking system — schema/domain/API/UI/authorization/audit/tests.
- [ ] M06.QA Verify: One employee conversion per accepted application; unpublished jobs hidden; only assigned interviewers access feedback.

### M07 — Employee onboarding (P1)
- [ ] M07.01 Joining checklist — schema/domain/API/UI/authorization/audit/tests.
- [ ] M07.02 Document verification — schema/domain/API/UI/authorization/audit/tests.
- [ ] M07.03 Offer and appointment letters — schema/domain/API/UI/authorization/audit/tests.
- [ ] M07.04 Asset allocation — schema/domain/API/UI/authorization/audit/tests.
- [ ] M07.05 Induction tasks — schema/domain/API/UI/authorization/audit/tests.
- [ ] M07.06 Probation tracking — schema/domain/API/UI/authorization/audit/tests.
- [ ] M07.QA Verify: Checklist does not change retroactively; completion requires mandatory tasks; probation review updates history.

### M08 — Performance management (P1)
- [ ] M08.01 KPI and KRA management — schema/domain/API/UI/authorization/audit/tests.
- [ ] M08.02 Employee goal setting — schema/domain/API/UI/authorization/audit/tests.
- [ ] M08.03 Self-assessment — schema/domain/API/UI/authorization/audit/tests.
- [ ] M08.04 Manager reviews — schema/domain/API/UI/authorization/audit/tests.
- [ ] M08.05 360-degree feedback — schema/domain/API/UI/authorization/audit/tests.
- [ ] M08.06 Appraisal cycles — schema/domain/API/UI/authorization/audit/tests.
- [ ] M08.07 Promotion management — schema/domain/API/UI/authorization/audit/tests.
- [ ] M08.QA Verify: Weighted rating calculation correct; unrelated employees cannot read reviews; closed cycle immutable except authorized correction.

### M09 — Timesheet management (P1)
- [ ] M09.01 Daily timesheets — schema/domain/API/UI/authorization/audit/tests.
- [ ] M09.02 Project-wise working hours — schema/domain/API/UI/authorization/audit/tests.
- [ ] M09.03 Task tracking — schema/domain/API/UI/authorization/audit/tests.
- [ ] M09.04 Billable and non-billable hours — schema/domain/API/UI/authorization/audit/tests.
- [ ] M09.05 Manager approvals — schema/domain/API/UI/authorization/audit/tests.
- [ ] M09.QA Verify: Overlapping intervals rejected; project totals reconcile; only authorized manager approves.

### M10 — Expense and reimbursement (P1)
- [ ] M10.01 Expense claims — schema/domain/API/UI/authorization/audit/tests.
- [ ] M10.02 Receipt attachments — schema/domain/API/UI/authorization/audit/tests.
- [ ] M10.03 Travel reimbursement — schema/domain/API/UI/authorization/audit/tests.
- [ ] M10.04 Approval workflow — schema/domain/API/UI/authorization/audit/tests.
- [ ] M10.05 Payment status — schema/domain/API/UI/authorization/audit/tests.
- [ ] M10.QA Verify: Partial approval and partial payment reconcile; payment retries do not double pay; restricted receipts.

### M11 — Asset management (P1)
- [ ] M11.01 Company asset inventory — schema/domain/API/UI/authorization/audit/tests.
- [ ] M11.02 Laptop and device allocation — schema/domain/API/UI/authorization/audit/tests.
- [ ] M11.03 Asset return — schema/domain/API/UI/authorization/audit/tests.
- [ ] M11.04 Maintenance history — schema/domain/API/UI/authorization/audit/tests.
- [ ] M11.QA Verify: Concurrent allocations yield one active assignment; return updates availability and clearance.

### M12 — Helpdesk (P1)
- [ ] M12.01 Raise HR tickets — schema/domain/API/UI/authorization/audit/tests.
- [ ] M12.02 IT support requests — schema/domain/API/UI/authorization/audit/tests.
- [ ] M12.03 Ticket assignment — schema/domain/API/UI/authorization/audit/tests.
- [ ] M12.04 Ticket status — schema/domain/API/UI/authorization/audit/tests.
- [ ] M12.05 Employee grievances — schema/domain/API/UI/authorization/audit/tests.
- [ ] M12.QA Verify: Unauthorized manager cannot retrieve grievance via direct ID, search, export or notification.

### M13 — Document management (P0–P1)
- [ ] M13.01 Company policies — schema/domain/API/UI/authorization/audit/tests.
- [ ] M13.02 Employee documents — schema/domain/API/UI/authorization/audit/tests.
- [ ] M13.03 Experience letters — schema/domain/API/UI/authorization/audit/tests.
- [ ] M13.04 Relieving letters — schema/domain/API/UI/authorization/audit/tests.
- [ ] M13.05 Salary certificates — schema/domain/API/UI/authorization/audit/tests.
- [ ] M13.06 Document access permissions — schema/domain/API/UI/authorization/audit/tests.
- [ ] M13.QA Verify: Denied access cannot obtain signed URL; policy acknowledgment tied to exact version.

### M14 — Offboarding (P1)
- [ ] M14.01 Resignation requests — schema/domain/API/UI/authorization/audit/tests.
- [ ] M14.02 Notice period tracking — schema/domain/API/UI/authorization/audit/tests.
- [ ] M14.03 Exit interviews — schema/domain/API/UI/authorization/audit/tests.
- [ ] M14.04 Clearance checklist — schema/domain/API/UI/authorization/audit/tests.
- [ ] M14.05 Asset return — schema/domain/API/UI/authorization/audit/tests.
- [ ] M14.06 Final settlement — schema/domain/API/UI/authorization/audit/tests.
- [ ] M14.QA Verify: Access revoked on effective exit; mandatory clearance exceptions audited; settlement reconciles once.

### M15 — Reports and analytics (P0–P1)
- [ ] M15.01 Attendance reports — schema/domain/API/UI/authorization/audit/tests.
- [ ] M15.02 Payroll reports — schema/domain/API/UI/authorization/audit/tests.
- [ ] M15.03 Employee attrition — schema/domain/API/UI/authorization/audit/tests.
- [ ] M15.04 Headcount reports — schema/domain/API/UI/authorization/audit/tests.
- [ ] M15.05 Leave reports — schema/domain/API/UI/authorization/audit/tests.
- [ ] M15.06 Department analytics — schema/domain/API/UI/authorization/audit/tests.
- [ ] M15.07 Excel and PDF export — schema/domain/API/UI/authorization/audit/tests.
- [ ] M15.QA Verify: Reports reconcile with transactional data; unauthorized rows absent; large exports complete asynchronously.

### M16 — System settings (P0)
- [ ] M16.01 Role-based access control — schema/domain/API/UI/authorization/audit/tests.
- [ ] M16.02 Company and branch management — schema/domain/API/UI/authorization/audit/tests.
- [ ] M16.03 Approval configuration — schema/domain/API/UI/authorization/audit/tests.
- [ ] M16.04 Email notifications — schema/domain/API/UI/authorization/audit/tests.
- [ ] M16.05 Audit logs — schema/domain/API/UI/authorization/audit/tests.
- [ ] M16.06 Data backup — schema/domain/API/UI/authorization/audit/tests.
- [ ] M16.07 Custom company policies — schema/domain/API/UI/authorization/audit/tests.
- [ ] M16.QA Verify: Role changes take effect safely; in-flight workflow retains version; restore tested in isolated environment.

## Release tasks
- [ ] R01 MVP UAT and core cross-tenant regression.
- [ ] R02 Payroll specialist sign-off and parallel reconciliation.
- [ ] R03 Vendor biometric contract and privacy assessment.
- [ ] R04 All module acceptance, integrated workflows, export and notification checks.
- [ ] R05 Performance, accessibility, security review and penetration testing.
- [ ] R06 Trial data migration, restore drill, rollback and production readiness checklist.
- [ ] R07 Authorized deployment, training, monitoring, support handoff.

## Evidence log
| Task ID | Change / files | Tests and result | Reviewer / date | Blocker or follow-up |
|---|---|---|---|---|
| F01 | Read all 11 files. GitHub prod contained LICENSE only. | SDK and dependency versions confirmed, locked restore succeeded | Codex 2026-12-14 | F02 |
| F02 | Workora.sln, Organization layers, workora-web and lockfiles | dotnet build --no-restore -m:1 -p:UseSharedCompilation=false (zero warnings), dotnet test --no-build (2 passed), npm run lint, npm run typecheck, npm run build, npm test (1 passed), npm run e2e -- -g keyboard (2 passed) | Codex 2026-12-14 | F03 |
| F02 follow-up | Backend folder renamed to workora-api. Updated solution, tests, ignore rules and docs. | dotnet restore --locked-mode, dotnet build --no-restore -m:1 -p:UseSharedCompilation=false (zero warnings), dotnet test --no-build (2 passed) | Codex 2026-12-14 | Continue F03 |
| F02 documentation | Moved all 11 Markdown files into docs and linked the README index | Verified tracked paths and link targets with Python and git ls-files | Codex 2026-12-14 | Continue F03 |
| F02 layout | Layered backend, project-local tests, React layout, build scripts | ./scripts/verify.sh passed (10 .NET, 1 Vitest, lint, types, builds, EF model). npm run e2e -- -g keyboard passed desktop and mobile. SQL script identical. docker compose -f infrastructure/compose.build.yml config --quiet passed. | Codex 2026-12-14 | F03 container builds and persistence pending. Authenticated E2E not rerun for move. |
| F10 partial | Public SIT preview via GitHub Pages after verification | npm run lint, npm run typecheck, npm test (2 passed), npm run build:pages. Preview bundle contains no API routes. | Codex 2026-12-14 | Requires Pages source GitHub Actions. Full hosting remains separate. |
| F03, F04, F10 partial | PostgreSQL baseline, TLS, restricted role, opt-in SIT setup, Render blueprint | dotnet restore --locked-mode, dotnet build, dotnet test --no-build (10 passed), EF model check, Release publish, repeated --setup-sit, verify-foundation.sql, npm run e2e (4 passed), login and logout via preview proxy | Codex 2026-12-14 | Verify managed hosting and Docker build. MFA, recovery and refresh rotation still pending. |
| F03 partial | SQL Server 2022 CU22, EF Foundation migration, local Compose config, development-only seed | dotnet ef migrations has-pending-model-changes (none), dotnet ef migrations script --idempotent, dotnet ef database update, dotnet run --no-build --project workora-api/src/Workora.Api -- --seed twice, workora-api/tests/sql/verify-foundation.sql passed against isolated SQL Server. One membership, cross-tenant FK rejected. | Codex 2026-12-14 | Next verify docker compose up -d and persistence on a larger Docker host. VFS ran out of space. SQL ran directly from the verified Microsoft image layers. Recovery drill pending. |
| F04–F05 partial | Login, self workspace, logout, membership filters, login history | npm run e2e (4 passed, Chromium desktop and mobile against SQL using restricted runtime grants). xUnit covered header spoofing, no scope, disabled membership and copied-cookie revocation. | Codex 2026-12-14 | Reset, MFA, rotating refresh, replay and expiry tests outstanding. Expand isolation coverage before adding privileged routes. |
| F08, F10 partial | Login UI, RTK Query, HTTPS hosting, development OpenAPI, setup | Clean npm ci and locked .NET build passed. HTTPS /openapi/v1.json exposed health, login, me and logout. | Codex 2026-12-14 | Full shell, CI, observability and production controls pending. |

## Decision log
- D01: React/.NET modular monolith with PostgreSQL, web-first and multi-tenant ready (proposal).
- D02: All selected modules in scope, incremental releases (proposal).
- D03: No statutory rates until qualified review; no live payments/email in development.
- D04: Exact versions, hosting, biometric vendor, company policies and actual team capacity pending.
- D05: .NET SDK 10.0.405, ASP.NET Core and EF 10.0.16, PostgreSQL 17, Npgsql EF 10.0.4, Node 24.22.3, npm 11.19.1, React 19.3.1, TypeScript 7.0.2, Vite 8.4.2. Exact packages in lockfiles.
- D06: Separate API, Application, Domain and Infrastructure assemblies with module folders and an application interface for organization lookup. One company per tenant membership initially. Only self workspace access. No privileged permissions until MFA and RBAC are verified.
- D07: PostgreSQL replaces SQL Server for all environments starting on sit. Prior SQL Server verification is historical. No live database conversion or deployment to uat or prod.

### WK-FE-003 local evidence

Signed-in dashboard, session details, company-wide configured notices and profile navigation tested on desktop and mobile. No schema changes. M01 remains open. Next implement F06 scope policies and source records for headcount, attendance, holidays, milestones, approvals and departments. Persistent announcement authoring, audience rules and reconciliation tests remain outstanding.

- workora-web — `npm run lint`, `npm run typecheck`, `npm test`, `npm run build`, `npm run build:pages`, `npm run e2e` with Chromium and the disposable PostgreSQL fixture.
- workora-api — `dotnet build --no-restore`, `dotnet test --no-build`, `dotnet ef migrations has-pending-model-changes --no-build --project src/Workora.Infrastructure --startup-project src/Workora.Api`.

### WK-FE-008 / WK-FE-009 / WK-FE-010 · Employee services

One branch and review cover the request lifecycle. Members submit and track general requests. Authorized reviewers approve or reject them. Employees receive in-app updates and can mark them read. Reports aggregate by submission date and current status with separate company rights.

Local checks included npm run lint, npm run typecheck, npm test, npm run build, dotnet build, dotnet test, EF migration consistency, npm run e2e and node tests/administration.mjs against disposable PostgreSQL. Confirmed duplicate handling, scoped reporting, conflicting decisions, notification ownership and permission denial.

Remaining scope includes HR-specific self-service transactions, M15 source reports and exports, configurable multi-step workflows and external notifications. Next review migration and permissions before SIT. No production rollout.

### WK-FE-017 · Phase A local verification

- [x] Responsive navigation, role-specific links, security setup prompt, theme control, dedicated module routes and backward-compatible Workforce URL.
- [x] Search and filter the directory, page through employee records, and switch profile, history and authorized document views.
- [x] Dashboard metrics and charts, company publication page, reports, notification center and confirmation prompts for sensitive changes.

API checks passed using dotnet build --no-restore -m:1 and dotnet test --no-build with a disposable local PostgreSQL database (16 unit, 1 architecture, 6 integration). EF reported no pending changes. Web checks passed using npm run lint, npm run typecheck, npm test (10), npm run build, npm run build:pages and npm run e2e (14 across desktop and mobile Chromium). Browser coverage used mocked 100-person HR data and pending-owner responses plus a live local synthetic employee fixture. Privileged grants were tested separately at the API level. Next step after owner approval is SIT deployment and testing the signed-in role views with the hosted demo dataset.

### WK-FE-018 · Phase B local verification

- [x] Support spreadsheet batches of up to 100 rows for employee setup, shifts, leave postings and draft payroll. Verify rollback, permissions and retry handling.
- [x] Show reporting hierarchy and filters with a synthetic 100-person directory on desktop and mobile.
- [x] Support partial shift leave and reflect it in simulated payroll. Keep monthly accrual and expiry postings manual.
- [x] Add department publications, opt-in birthday sharing, workforce metrics, company colors, employment letter drafts and Excel summary export with browser printing.
- [x] Accept PDF files into private quarantine only when configured. Verify that unapproved content is unavailable.
- [x] SIT promotion approved and both Phase B migrations verified at 0b84745.
- [ ] Verify role restrictions and signed-in workflows against the SIT demo workspace.
- [ ] Configure external scanning and verify the clean document release process before enabling intake.
- [ ] Confirm leave scheduling and statutory payroll rules before automating postings or calculating live payroll.

Local verification uses an isolated PostgreSQL database and browser fixtures. The 100-person directory is simulated. These tests do not import or update hosted employees.

### WK-FE-022 · Monthly reviews (M03–M05)

- [x] Verify role-specific queues, monthly filtering, removal after decisions and tenant isolation.
- [x] Verify the payroll preparation warning clears after outstanding requests are decided.
- [x] Test the employee shortcut and focus on desktop and mobile before promotion.
- [ ] Confirm leave automation, overtime and statutory policies before implementing automatic financial changes.

[Branch verification](https://github.com/maligaurav947/workora/actions/runs/49838770757) passed at daba56c. The verification script ran frontend lint, type checks, unit and component tests, production build, desktop and mobile portal checks with mocked responses, API build and tests with disposable PostgreSQL, and EF model drift validation. No migration is required.

Next step after approval is a direct SIT merge and signed-in testing with separate attendance, leave and payroll roles. Employee lifecycle, automated leave processing and statutory payroll remain open.

### WK-FE-023 · Enterprise theme and navigation

- [x] Apply shared System, Light and Dark modes across authentication and portal pages. Use teal by default and honor saved company branding.
- [x] Add keyboard page search restricted to role-visible destinations, dashboard shortcuts and a directory filter reset.
- [x] Verify responsive page widths, appearance changes, persistence, keyboard dismissal, company accents and role filtering with synthetic browser fixtures.
- [x] Merge to SIT and verify the deployed revision and public theme assets ([SIT build](https://github.com/maligaurav947/workora/actions/runs/49842883821)).
- [ ] Review signed-in workflows on SIT.

[GitHub Actions](https://github.com/maligaurav947/workora/actions/runs/49841250300) passed frontend lint with a selector-order warning, type checking, production build, 20 frontend tests, 12 browser tests and 23 backend tests including disposable PostgreSQL. Nine sampled color pairs exceeded 4.5:1. Visual inspection and a comprehensive accessibility review remain pending. No migration is needed.

### WK-FE-024 · Skeleton loading

- [x] Show logo, text and box placeholders before startup, then render session, form, list, report, dashboard and profile skeletons while data is pending.
- [x] Load decorative artwork independently, support reduced motion and keep current overview data visible during polling.
- [x] Exercise delayed loading, failed artwork, report failure and empty retry on desktop and mobile using synthetic responses.
- [x] Deploy to SIT and verify public loading markup ([SIT build](https://github.com/maligaurav947/workora/actions/runs/49846314489)).
- [ ] Verify signed-in loading on SIT with throttled requests.

[Branch verification](https://github.com/maligaurav947/workora/actions/runs/49845046312) passed lint, type checking, production build, 20 frontend tests, 16 browser tests and 23 backend tests. No migration required.

### WK-FE-025 · Portal usability and visual polish

- [x] Add arrow-key page navigation, a skip link and a persistent sidebar preference.
- [x] Refine dashboard metrics, directory filters, form focus, motion and login copy.
- [x] Check synthetic desktop and mobile layouts, including the employee directory at 320px. All 16 portal browser tests passed locally after the narrow layout fix. [Initial branch checks](https://github.com/maligaurav947/workora/actions/runs/49984846008) passed 59 tests.
- [x] Deploy WK-FE-025 to SIT ([verification](https://github.com/maligaurav947/workora/actions/runs/49988989982)).
- [ ] Review signed-in workflows on SIT.

Used Leonxlnx/taste-skill design guidance within the existing React components. The marketing website gate was not run.

### WK-FE-026 · Recruitment foundation · M06.01 in progress

- [x] Show personal pending and approved position totals by title under Requests for recruitment.request holders. Apply UTC submission dates, search and empty states.
- [x] Verify reviewer restrictions, separation between recruiters, dates and dual approval in PostgreSQL. Check search and request submission on desktop and mobile.
- [ ] After approval deploy to SIT and test with a recruiter account.
- [ ] Implement job opening drafts linked to approved requisitions and publication controls. Keep M06.01 open until verified.

[Verification](https://github.com/maligaurav947/workora/actions/runs/49994119273) passed frontend lint, type checking, build, 20 frontend tests, 16 browser tests and 23 backend tests. No database migration required.
