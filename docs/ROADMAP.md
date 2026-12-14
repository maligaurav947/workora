# Development roadmap
## WK-FE-004 — Workforce & Payroll Management

Employee Management, Attendance & Shift Management, Leave & Holiday Management and Payroll Management form one parent feature. The [work register](TASKS.md#work-register) maps each subtask to its module checklist. Sprint milestones describe implementation order within the feature. Payroll reconciliation and qualified review remain required before release.

## Delivery strategy
Build incremental vertical slices. The earlier 24-week schedule is an aggressive overlapping milestone scenario, not a committed delivery date. Begin with the shared platform, employee master and approvals. Gate each release on demonstrated acceptance and security tests. Start payroll policy discovery early; do not release it before parallel reconciliation and qualified review.

| Sprint | Weeks | Deliverables |
|---|---|---|
| 1 | 1–2 | Requirements sign-off, wireframes, design system, database planning |
| 2 | 3–4 | Auth, tenant isolation, RBAC, CI/CD, storage/worker foundation |
| 3 | 5–6 | Companies, branches, departments, employee master, document storage |
| 4 | 7–8 | Attendance, shifts, clock events, shared approval engine |
| 5 | 9–10 | Leave, regularization, holidays, core dashboard and MVP stabilization |
| 6 | 11–12 | Salary components, structures, payroll calculation, recruitment foundation |
| 7 | 13–14 | Payroll processing, statutory configuration, payslips, ATS |
| 8 | 15–16 | Recruitment completion, onboarding, performance and timesheet foundation |
| 9 | 17–18 | Reviews, timesheets, expenses, assets |
| 10 | 19–20 | Helpdesk, offboarding, settlements, operations completion |
| 11 | 21–22 | Reports, GPS/biometric adapters, optimization |
| 12 | 23–24 | Security, load tests, UAT, migration rehearsal, release readiness |

Release 1: MVP (target week 10). Release 2: HR/payroll (week 16, contingent on specialist review). Release 3: enterprise modules (week 22). Release 4: production readiness (week 24, subject to gates).

## Baseline engineering effort
| Workstream | Person-days |
|---|---:|
| Core platform & security | 50 |
| Dashboard | 12 |
| Employee management | 24 |
| Attendance | 38 |
| Leave management | 25 |
| Payroll | 50 |
| Recruitment | 30 |
| Onboarding | 16 |
| Performance | 25 |
| Timesheets | 16 |
| Expenses | 18 |
| Assets | 13 |
| Helpdesk | 15 |
| Documents | 15 |
| Offboarding | 16 |
| Reports | 22 |
| QA, integration & release | 45 |
| **Total** | **430** |

Earlier discussion rounded the estimate to 450 days; the listed workstreams actually sum to 430. With 20% contingency, planned effort is 516 person-days. Capacity estimate = ceil(planned effort / (team members × 5 days/week × effective capacity)). At 80% capacity, one developer needs approximately 129 weeks, four need 33 weeks, six need 22 weeks. Dependencies and specialist availability can extend these estimates. A 24-week plan assumes roughly six effective full-time contributors under these assumptions; actual estimates require backlog refinement.

## Dependencies and gates
- Organization, identity and tenant filtering precede employee master; employee master precedes attendance/leave/payroll and most operations.
- Shared document and workflow services precede dependent submissions; approved attendance/leave and salary snapshots precede payroll; assets and payroll precede completed offboarding.
- Public recruitment must be rate limited and document scanning ready before launch; vendor biometric integration requires actual hardware/protocol.
- MVP gate: tenant isolation, employee directory, attendance, leave, approvals, documents, core reports and backup smoke test.
- Payroll gate: qualified review of effective statutory configuration, sample reconciliation, maker-checker, payslip access tests, parallel run; no live payments in test.
- Final gate: security review, performance/load tests, UAT signed off, migration reconciled, restore/rollback drill, monitoring, training and support owners.

## Risks
Critical: payroll error, tenant leakage, statutory misconfiguration. High: attendance inconsistencies, leave balance races, privacy exposure, vendor incompatibility, policy ambiguity, migration errors and scope creep. Medium: adoption and notification delivery. Mitigate with immutable ledgers, scoped authorization, transaction tests, adapters, signed-off policies, trial imports, onboarding/training and reliable queues. Re-estimate every sprint; flag risks and blockers in TASKS.md.
