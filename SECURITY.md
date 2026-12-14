# Security, privacy, RBAC and production gates
## Access model
Nine roles: Platform Super Admin, Company Admin, HR Admin, Payroll & Finance Admin, Reporting Manager, Recruiter, IT & Support Admin, Employee, External Candidate. Custom permissions and explicit scopes override illustrative role defaults; deny by default. F=authorized full management, T=assigned team, S=self, L=limited permissions, -=none.

| Module | Company admin | HR | Finance | Manager | Employee |
|---|---|---|---|---|---|
| Dashboard | F | F | L | T | S |
| Employees | F | F | L | T | S |
| Attendance | F | F | L | T | S |
| Leave | F | F | L | T | S |
| Payroll | L | L | F | - | S |
| Recruitment | F | F | - | L | - |
| Onboarding | F | F | L | T | S |
| Performance | L | F | - | T | S |
| Timesheets | F | L | L | T | S |
| Expenses | L | L | F | T | S |
| Assets | F | L | L | T | S |
| Helpdesk | L | L | - | L | S |
| Documents | L | F | L | L | S |
| Offboarding | L | F | L | T | S |
| Reports | L | F | F | T | S |
| Settings | F | L | L | - | - |

Recruiters limited to assigned hiring; IT/support limited to asset and ticket queues; candidate only own public application via secure access if enabled. Platform operator manages tenant provisioning, health and feature flags, not tenant employee PII. Exceptional support access time-bound, approved, logged. Confidential grievances and payroll/bank/medical records require special permissions even for HR/company admin.

Permission examples: `employees.read.self`, `employees.read.team`, `employees.read.department`, `employees.read.company`, `employees.create`, `employees.update`, `employees.documents.read`, `employees.bankdetails.read`, `attendance.clockin.self`, `attendance.read.team`, `attendance.regularization.approve`, `leave.request.create`, `leave.request.approve`, `leave.policy.manage`, `payroll.run.create`, `payroll.run.calculate`, `payroll.run.approve`, `payroll.run.finalize`, `payroll.payslip.read.self`, `reports.payroll.export`, `settings.roles.manage`, `audit.read`. Resolve action + resource scope + current membership on backend; prevent self-approval where separation of duties applies.

## Mandatory controls
- ASP.NET Identity password hashing, MFA for privileged roles, secure password reset, rate limiting and session revocation. Short-lived access tokens, hashed rotating refresh tokens, replay detection; prefer secure HttpOnly cookies for web where appropriate, CSRF protection, strict CORS. No secrets in browser storage or repo.
- Tenant resolution from authenticated membership; enforce tenant and company ownership on object reads/writes, queries, composite foreign keys, cache keys, search, background jobs, reports, files, SignalR groups. Global query filters are defense in depth, not sole authorization. Test bypass paths, raw SQL and ID guessing.
- TLS, encryption at rest, key management, additional encryption and masking for sensitive identifiers and bank data; least-privilege service/database accounts; parameterized queries; CSP, safe rendering, security headers.
- Upload size/type/signature validation, malware quarantine, private object storage, short-lived download links after permission check; prevent path traversal and public bucket exposure. Reauthorize export retrieval; sanitize CSV/Excel formula-like values.
- Append-only audit records for login, role changes, sensitive document access, payroll actions, policy changes, exports and exceptional access; redact sensitive payloads and tokens. Correlation IDs; protect audit storage and retention.
- GPS collection only at authorized attendance events with stated purpose, accuracy and retention policy; no continuous tracking. Device adapter auth/signatures/replay prevention. Prefer punch events over raw biometric templates. Candidate and employee privacy, retention/deletion requests and legal holds require approved policies.
- Secure email templates with minimal data; in-app notices scoped; no salary amounts or grievance content in emails. Use sandbox adapters during development. Backup encryption, restricted restore privileges, RPO 1h/RTO 4h targets and periodic isolated restore drill.
- Separate payroll preparation, approval and finalization; immutable locked runs; reconcile payments and adjustments, never issue real funds without explicit production authorization. Effective-dated PF, ESIC, PT and TDS configuration requires qualified Indian payroll/legal review. No hardcoded rates or claim of compliance.

## Required tests and release checklist
- [ ] Auth/MFA/session expiry, refresh replay, reset and revocation tested.
- [ ] Cross-tenant and cross-company ID, file, search, export, cache, worker and SignalR isolation tested.
- [ ] Field-level permissions and confidential grievance visibility tested.
- [ ] Clock retries, overnight shifts, missing punches, geofence accuracy and device replay tested.
- [ ] Leave overlap, accrual, cancellation, carry-forward and balance races tested.
- [ ] Payroll rounding, revisions, LOP, bonuses, reconciliation, statutory review and locked-run protection tested.
- [ ] Recruitment conversion, timesheet overlap, review weights, duplicate claims, asset allocation and offboarding revocation tested.
- [ ] Dependency/security scans, file scanning and independent security review complete.
- [ ] Load tests, index review, worker retry tests, monitoring and alerts complete.
- [ ] Responsive accessibility/browser checks, error states and UAT signed off.
- [ ] Migrations reviewed, data import reconciled, backup restore/rollback tested, training and support owners assigned.

No items are marked complete because this package has no application code. Company-specific legal requirements and current statutory rules are deliberately not verified in this planning document.
