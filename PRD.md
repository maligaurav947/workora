# Workora HRMS — Product requirements v1.0

## Product vision
Centralize the employee lifecycle from hiring through exit, replace spreadsheets and manual approvals, and offer employee self-service. Web-first internal deployment with optional multi-tenant commercial SaaS and future React Native app. Indian company context; English first, localization-ready. All 16 modules are in scope, not just MVP.

## Users and objectives
Roles: Platform Super Admin; Company Admin; HR Admin; Payroll & Finance Admin; Reporting Manager; Recruiter; IT & Support Admin; Employee; External Candidate. Roles are configurable; scope actions by self, team, department, branch, company or tenant. Platform operators have no automatic salary, bank or grievance access.
Proposed targets (not measured): 70% less manual HR work, 100% digitized records, 90% routine approvals automated, 80% less payroll processing time and attendance discrepancies, 90% routine self-service adoption. Availability 99.9%, standard API p95 <500ms, dashboard <2s, 10,000 employee records and 500 concurrent users as initial test targets. RPO 1h, RTO 4h. WCAG 2.2 AA target.

## Functional scope and acceptance criteria
P0 = core release; P1 = enterprise completion; P2 = advanced integration. Each feature must include authorized UI/API, persisted data, validation, error states, audit and tests.

### Dashboard (P0)
- Total employee count
- Present, absent and late employees
- Upcoming holidays
- Birthdays and work anniversaries
- Pending approvals
- Department-wise analytics
- Company announcements

Business rules: Scope every metric to authorized population and date; late is a subset of present; exclude non-working days from absence; protect birthday visibility.

Acceptance: Dashboard totals reconcile with source records; unauthorized teams cannot be queried.

### Employee management (P0)
- Employee directory
- Employee profiles
- Employee ID generation
- Departments and designations
- Reporting hierarchy
- Employment history
- Document management
- Employee status management

Business rules: Unique tenant employee code allocated atomically; prevent hierarchy cycles; effective-date transfers and salary-independent employment history; restrict personal/bank fields; retain historical records.

Acceptance: Concurrent creation cannot duplicate codes; transfer preserves prior department; manager cannot see bank data without permission.

### Attendance management (P0–P2)
- Clock in and clock out
- Working hours calculation
- Attendance history
- Late arrival and early departure
- Attendance regularization
- Overtime management
- Shift management
- GPS-based attendance
- Work from home tracking
- Biometric integration

Business rules: Immutable punch events; pair sessions and breaks; assign overnight punches to shift work date; derive late/early from policy and grace periods; approved corrections append history; overtime eligibility separate from extra hours; GPS only at punch, accuracy-aware geofence; vendor adapter deduplicates biometric events; WFH is approved location mode, not automatic presence.

Acceptance: Retry creates one event; overnight shift and missing punches handled; approved correction recalculates without deleting raw events; device replay is safe.

### Leave management (P0–P1)
- Apply for leave
- Leave balance
- Leave approval workflow
- Custom leave types
- Holiday calendar
- Compensatory leave
- Leave carry forward
- Team leave calendar

Business rules: Use ledger with reservations, accrual, debit, reversal, expiry and carry-forward; prevent overlaps; policy decides workdays/holidays and half-days/hourly units; approval updates attendance projection; comp-off needs eligible approved work.

Acceptance: Concurrent requests cannot overspend balance; cancellation reverses once; carry-forward rerun is idempotent.

### Payroll management (P1)
- Salary structure
- Monthly payroll processing
- Allowances and deductions
- PF, ESIC, PT and TDS configuration
- Payslip generation
- Salary revisions
- Bonus and incentives
- Full and final settlement
- Salary reports

Business rules: Version salary structures and statutory rules; snapshot attendance, leave, salary, tax and calculation inputs; separate earnings, employee deductions and employer contributions; draft → calculated → validated → submitted → approved → finalized → published; separate payment reconciliation; lock finalized amounts; adjustments/reversals only; maker-checker; no statutory defaults without expert review.

Acceptance: Independent sample reconciliation, rounding and proration checks; no duplicate employee in run; employee sees only own published payslip; finalized run cannot be edited.

### Recruitment (P1)
- Job openings
- Career portal
- Candidate management
- Resume uploads
- Interview scheduling
- Interview feedback
- Offer letter generation
- Applicant tracking system

Business rules: Requisition approval then publish; pipeline Applied → Screening → Shortlisted → Interviewing → Selected → Offer Released → Offer Accepted → Hired; rejected/withdrawn terminal; candidate conversion atomic and authorized; secure resume retention and public application rate limiting.

Acceptance: One employee conversion per accepted application; unpublished jobs hidden; only assigned interviewers access feedback.

### Employee onboarding (P1)
- Joining checklist
- Document verification
- Offer and appointment letters
- Asset allocation
- Induction tasks
- Probation tracking

Business rules: Instantiate versioned checklist on hire; tasks have assignee, due date, evidence and status; verification separate from upload; asset assignment uses inventory module; confirmation is authorized employment change.

Acceptance: Checklist does not change retroactively; completion requires mandatory tasks; probation review updates history.

### Performance management (P1)
- KPI and KRA management
- Employee goal setting
- Self-assessment
- Manager reviews
- 360-degree feedback
- Appraisal cycles
- Promotion management

Business rules: Cycle draft → active → assessment → manager review → calibration → approved → acknowledged/closed; validate weights total 100%; confidentiality controls for feedback; promotions require approved employment and salary changes.

Acceptance: Weighted rating calculation correct; unrelated employees cannot read reviews; closed cycle immutable except authorized correction.

### Timesheet management (P1)
- Daily timesheets
- Project-wise working hours
- Task tracking
- Billable and non-billable hours
- Manager approvals

Business rules: Separate attendance from project allocation; validate assignment, date and duration; use start/end where overlap checking required; draft → submitted → approved/rejected/returned; approved entries locked.

Acceptance: Overlapping intervals rejected; project totals reconcile; only authorized manager approves.

### Expense and reimbursement (P1)
- Expense claims
- Receipt attachments
- Travel reimbursement
- Approval workflow
- Payment status

Business rules: Category/grade limits; duplicate receipt hash warning with review; travel distance and rates policy; item-level approved amounts; manager then finance as configured; payment separate from approval.

Acceptance: Partial approval and partial payment reconcile; payment retries do not double pay; restricted receipts.

### Asset management (P1)
- Company asset inventory
- Laptop and device allocation
- Asset return
- Maintenance history

Business rules: Unique asset code; Available → Reserved → Assigned → Returned → Available/Maintenance/Retired; transactionally prevent simultaneous active allocation; record condition and return evidence.

Acceptance: Concurrent allocations yield one active assignment; return updates availability and clearance.

### Helpdesk (P1)
- Raise HR tickets
- IT support requests
- Ticket assignment
- Ticket status
- Employee grievances

Business rules: Priority, comments, attachments, SLA, escalation; Open → Assigned → InProgress → Resolved → Closed, reopen allowed; confidential grievance scope separate from ordinary managers.

Acceptance: Unauthorized manager cannot retrieve grievance via direct ID, search, export or notification.

### Document management (P0–P1)
- Company policies
- Employee documents
- Experience letters
- Relieving letters
- Salary certificates
- Document access permissions

Business rules: Versioned templates and policies; malware scan and quarantine uploads; authorized temporary download; acknowledgment history; immutable issued letter versions and access log.

Acceptance: Denied access cannot obtain signed URL; policy acknowledgment tied to exact version.

### Offboarding (P1)
- Resignation requests
- Notice period tracking
- Exit interviews
- Clearance checklist
- Asset return
- Final settlement

Business rules: Resignation approval records last working date; versioned clearance tasks for HR/IT/finance/manager; return assets through asset service; settlement through payroll; revoke access at approved time; preserve history.

Acceptance: Access revoked on effective exit; mandatory clearance exceptions audited; settlement reconciles once.

### Reports and analytics (P0–P1)
- Attendance reports
- Payroll reports
- Employee attrition
- Headcount reports
- Leave reports
- Department analytics
- Excel and PDF export

Business rules: Filter by date/branch/department with scope; headcount as-of date; attrition = exits / average headcount with zero-denominator handling; export via background jobs and reauthorize download; mitigate spreadsheet formula injection.

Acceptance: Reports reconcile with transactional data; unauthorized rows absent; large exports complete asynchronously.

### System settings (P0)
- Role-based access control
- Company and branch management
- Approval configuration
- Email notifications
- Audit logs
- Data backup
- Custom company policies

Business rules: Tenant membership and scope; version policies/workflows; notify via outbox; append-only audit; encrypted scheduled backups and restore drills; configurable branding/features.

Acceptance: Role changes take effect safely; in-flight workflow retains version; restore tested in isolated environment.

## Shared workflows
Draft → Submitted → InReview → Approved/Rejected/Returned; cancellation according to domain rules. Resolve dynamic managers and role scopes; sequential/parallel steps, conditional routing, delegation, escalation, comments and immutable action history. Snapshot workflow version for active requests. Maker-checker for payroll, finance and high-risk settings. Never permit direct status mutation bypassing commands.

## Business calculations
- Net work minutes = sum(valid session durations) minus unpaid breaks; avoid double subtraction. Extra time = max(0, eligible work minus required work); approved overtime depends on policy. Example 09:00–18:30 less 60 minutes = 510 minutes, 30 extra if required 480.
- Leave available = ledger credits minus debits and active reservations; pending reservation released or converted atomically, not double counted.
- Gross earnings = basic + eligible allowances + bonuses and adjustments; net = gross minus employee deductions. Employer contributions separate from net; no double-counting loss of pay. CTC is not gross. Use explicit rounding, effective dates, proration and validated statutory rules.
- Performance weighted score = sum(weight × rating)/100; example 30%×4.5 +25%×4 +15%×4 +20%×4.5 +10%×5 = 4.35/5.
- Attrition and headcount report definitions documented with date range, denominator, exclusions and zero handling.

## Decisions pending company sign-off
Employment categories, payroll jurisdiction and statutory rates, leave year and accrual, shift grace and overtime, reporting chains, salary components, biometric vendor/protocol, GPS retention and employee notice, document retention, grievance handlers, approval thresholds, hosting/data residency, target scale and actual team capacity. No compliance or production certification implied.

## Out of scope for initial release
Native mobile application, automated bank disbursement, subscription billing, AI HR assistant, advanced QR attendance, surveys and white-label extras unless explicitly approved. Design extension points without building speculative features.
