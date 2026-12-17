# API specification (planning contract)
Base `/api/v1`; HTTPS JSON; ISO 8601 UTC timestamps/local dates explicit; authenticated tenant membership; no client-trusted tenant headers. Short-lived access token and rotating refresh token; browser secure HttpOnly cookie strategy with CSRF as applicable. OpenAPI generated from actual endpoints. Pagination `page=1&pageSize=20` bounded or cursor; filter/sort allowlists; consistent Problem Details errors with code and traceId. ETag/If-Match or a concurrency token on mutable updates. Idempotency-Key for punches, workflow commands, conversions, payroll and payments. All routes enforce object/field permissions. GET reads; POST creates/commands; PATCH edits permitted fields; DELETE only safe deletions. Listed resources are not blanket CRUD grants.

## Endpoint catalog

### Authentication
| Method | Relative route |
|---|---|
| POST | `/auth/login` |
| POST | `/auth/refresh` |
| POST | `/auth/logout` |
| POST | `/auth/forgot-password` |
| POST | `/auth/reset-password` |
| POST | `/auth/mfa/setup` |
| POST | `/auth/mfa/verify` |
| POST | `/auth/switch-tenant` |
| POST | `/auth/change-password` |
| GET | `/auth/me` |
| GET | `/auth/tenants` |

### Dashboard

WK-FE-003 implements only `GET /api/v1/dashboard/summary`. The member policy revalidates the cookie and current tenant and company membership. There are no scope parameters. Headers and query strings cannot select another workspace. Invalid or revoked sessions receive 401.

The response contains `company`, `workspace` (slug), `signedInAt`, `expiresAt` (nullable UTC ticket timestamps) and `announcements` (up to five current company-wide notices, newest first, each with `title`, `content` and `publishAt`). No employee totals or team data are returned. The remaining dashboard endpoints are planned.

| Method | Relative route |
|---|---|
| GET | `/dashboard/summary` |
| GET | `/dashboard/attendance` |
| GET | `/dashboard/department-analytics` |
| GET | `/dashboard/upcoming-events` |
| GET | `/dashboard/pending-approvals` |

### Employees
| Method | Relative route |
|---|---|
| GET/POST | `/employees` |
| GET/PATCH | `/employees/{id}` |
| POST | `/employees/{id}/status-changes` |
| POST | `/employees/import` |
| GET/POST | `/employees/{id}/employment-history` |
| GET/POST | `/employees/{id}/documents` |
| GET/POST | `/departments` |
| GET/POST | `/designations` |
| GET/PATCH | `/departments/{id}` |
| GET/PATCH | `/designations/{id}` |
| GET | `/organization/chart` |

### Attendance
| Method | Relative route |
|---|---|
| POST | `/attendance/clock-in` |
| POST | `/attendance/clock-out` |
| POST | `/attendance/break-start` |
| POST | `/attendance/break-end` |
| POST | `/integrations/biometric/events` |
| GET | `/attendance/me/today` |
| GET | `/attendance/me/history` |
| GET | `/attendance/daily` |
| GET | `/attendance/monthly` |
| GET/POST | `/attendance/regularizations` |
| GET/POST | `/attendance/overtime-requests` |
| GET/POST | `/attendance/wfh-requests` |
| GET/POST | `/attendance/shifts` |
| GET/POST | `/attendance/shift-assignments` |
| GET/POST | `/attendance/locations` |
| GET/POST | `/attendance/biometric-devices` |
| GET/PATCH | `/attendance/shifts/{id}` |

### Leave
| Method | Relative route |
|---|---|
| GET/POST | `/leave/requests` |
| GET/POST | `/leave/types` |
| GET/POST | `/leave/policies` |
| GET/POST | `/leave/comp-off` |
| GET/POST | `/holidays` |
| GET/PATCH | `/leave/requests/{id}` |
| GET/PATCH | `/leave/types/{id}` |
| POST | `/leave/requests/{id}/submit` |
| POST | `/leave/requests/{id}/cancel` |
| POST | `/leave/carry-forward-runs` |
| GET | `/leave/balances/me` |
| GET | `/leave/balances/{employeeId}` |
| GET | `/leave/team-calendar` |

### Payroll
| Method | Relative route |
|---|---|
| GET/POST | `/payroll/components` |
| GET/POST | `/payroll/structures` |
| GET/POST | `/payroll/employee-salaries` |
| GET/POST | `/payroll/periods` |
| GET/POST | `/payroll/runs` |
| GET/POST | `/payroll/revisions` |
| GET/POST | `/payroll/adjustments` |
| GET/POST | `/payroll/bonuses` |
| GET/POST | `/payroll/statutory-rules` |
| GET/POST | `/payroll/settlements` |
| GET/POST | `/payroll/payments` |
| GET/PATCH | `/payroll/structures/{id}` |
| GET | `/payroll/runs/{id}` |
| GET | `/payroll/payslips/me` |
| GET | `/payroll/payslips/{id}/download` |
| POST | `/payroll/runs/{id}/calculate` |
| POST | `/payroll/runs/{id}/validate` |
| POST | `/payroll/runs/{id}/submit` |
| POST | `/payroll/runs/{id}/finalize` |
| POST | `/payroll/runs/{id}/publish-payslips` |

### Recruitment
| Method | Relative route |
|---|---|
| GET/POST | `/recruitment/jobs` |
| GET/POST | `/recruitment/candidates` |
| GET/POST | `/recruitment/applications` |
| GET/POST | `/recruitment/interviews` |
| GET/POST | `/recruitment/feedback` |
| GET/POST | `/recruitment/offers` |
| POST | `/recruitment/applications/{id}/transition` |
| POST | `/recruitment/applications/{id}/hire` |
| GET | `/public/companies/{slug}/jobs` |
| GET | `/public/jobs/{id}` |
| POST | `/public/jobs/{id}/apply` |

### Onboarding
| Method | Relative route |
|---|---|
| GET/POST | `/onboarding/templates` |
| GET/POST | `/onboarding/cases` |
| GET/POST | `/onboarding/tasks` |
| GET/POST | `/onboarding/verifications` |
| GET/POST | `/onboarding/induction` |
| GET/POST | `/onboarding/probation` |
| POST | `/onboarding/tasks/{id}/complete` |

### Performance
| Method | Relative route |
|---|---|
| GET/POST | `/performance/cycles` |
| GET/POST | `/performance/kpis` |
| GET/POST | `/performance/kras` |
| GET/POST | `/performance/goals` |
| GET/POST | `/performance/reviews` |
| GET/POST | `/performance/feedback` |
| GET/POST | `/performance/promotions` |
| POST | `/performance/reviews/{id}/submit` |
| POST | `/performance/cycles/{id}/close` |

### Timesheets
| Method | Relative route |
|---|---|
| GET/POST | `/timesheets` |
| GET/POST | `/timesheets/{id}/entries` |
| GET/POST | `/projects` |
| GET/POST | `/projects/{id}/tasks` |
| POST | `/timesheets/{id}/submit` |

### Expenses
| Method | Relative route |
|---|---|
| GET/POST | `/expenses/claims` |
| GET/POST | `/expenses/claims/{id}/items` |
| GET/POST | `/expenses/categories` |
| GET/POST | `/expenses/payments` |
| POST | `/expenses/claims/{id}/submit` |

### Assets
| Method | Relative route |
|---|---|
| GET/POST | `/assets` |
| GET/POST | `/assets/categories` |
| GET/POST | `/assets/{id}/allocations` |
| GET/POST | `/assets/{id}/maintenance` |
| POST | `/assets/{id}/return` |

### Helpdesk
| Method | Relative route |
|---|---|
| GET/POST | `/tickets` |
| GET/POST | `/tickets/{id}/comments` |
| GET/POST | `/tickets/categories` |
| GET/POST | `/grievances` |
| POST | `/tickets/{id}/assign` |
| POST | `/tickets/{id}/status` |

### Documents
| Method | Relative route |
|---|---|
| GET/POST | `/documents` |
| GET/POST | `/documents/{id}/versions` |
| GET/POST | `/documents/templates` |
| GET/POST | `/documents/letters` |
| GET/POST | `/policies` |
| GET | `/documents/{id}/download` |
| POST | `/policies/{id}/acknowledge` |

### Offboarding
| Method | Relative route |
|---|---|
| GET/POST | `/offboarding/resignations` |
| GET/POST | `/offboarding/cases` |
| GET/POST | `/offboarding/clearance` |
| GET/POST | `/offboarding/interviews` |
| GET/POST | `/offboarding/settlements` |
| POST | `/offboarding/cases/{id}/complete` |

### Reports
| Method | Relative route |
|---|---|
| GET | `/reports/attendance` |
| GET | `/reports/payroll` |
| GET | `/reports/headcount` |
| GET | `/reports/attrition` |
| GET | `/reports/leave` |
| GET | `/reports/departments` |
| GET | `/reports/exports/{id}` |
| POST | `/reports/exports` |

### Settings and shared
| Method | Relative route |
|---|---|
| GET/PATCH | `/settings/company` |
| GET/PATCH | `/settings/branches/{id}` |
| GET/POST | `/settings/branches` |
| GET/POST | `/settings/roles` |
| GET/POST | `/settings/policies` |
| GET/POST | `/settings/integrations` |
| GET/POST | `/platform/tenants` |
| GET/POST | `/platform/features` |
| GET/POST | `/announcements` |
| GET/POST | `/backups` |
| GET | `/settings/permissions` |
| GET | `/platform/health` |
| GET | `/audit-logs` |
| GET | `/backups/{id}` |
| GET | `/notifications` |
| PATCH | `/announcements/{id}` |
| PATCH | `/notifications/preferences` |
| POST | `/notifications/{id}/read` |

### Approval engine
| Method | Relative route |
|---|---|
| GET/POST | `/workflows` |
| GET/PATCH | `/workflows/{id}` |
| POST | `/workflows/{id}/publish` |
| POST | `/approvals/{id}/approve` |
| POST | `/approvals/{id}/reject` |
| POST | `/approvals/{id}/return` |
| POST | `/approvals/{id}/delegate` |
| GET | `/approvals/inbox` |
| GET | `/approvals/{id}` |
| GET | `/approvals/{id}/history` |

## Example contracts (synthetic)
POST `/employees`:
```json
{"firstName":"Aarav","lastName":"Sharma","workEmail":"aarav@example.com","joiningDate":"2027-01-04","branchId":"f1c8f08e-7aa0-4a24-a63c-1da2fb6c1f11","departmentId":"e3e535a6-120f-4fd2-a9a3-6c495ca7fa19","designationId":"5d559d98-345e-4968-b5a2-593c748b1d7f","employmentType":"FullTime"}
```
201 with Location header and `{ "data": {"id":"a8383c36-810c-4fdb-8f3b-c233744bc258","employeeCode":"EMP-000124","status":"Active"} }`. Validate all referenced records belong to tenant/company; status follows onboarding policy.

POST `/attendance/clock-in`: body `{ "source":"Web", "location":{"latitude":0,"longitude":0,"accuracyMeters":25} }` (synthetic coordinates; optional if policy permits). Actor derived from authentication; server time authoritative unless authorized offline/vendor flow. Idempotency-Key required; 201 with event ID, work date and current attendance state; replay same response, conflicting payload 409. No raw location in ordinary read responses.

POST `/leave/requests`: `{ "leaveTypeId":"<uuid>","fromDate":"2027-01-04","toDate":"2027-01-05","reason":"Personal","days":[{"date":"2027-01-04","units":1},{"date":"2027-01-05","units":1}] }`. Server derives/validates units; submit reserves balance atomically; 422 for policy failures; approve validates assigned current step.

POST `/payroll/runs/{id}/calculate`: Idempotency-Key and If-Match; 202 with jobId and status URL; calculation stores versioned inputs and per-component results. Finalize requires approved status and separate authorized actor; publish only finalized payslips. No live payment action implied.

POST `/approvals/{id}/approve`: `{ "comments":"Reviewed" }`, If-Match and Idempotency-Key; actor and step resolved server-side; 409 stale state, 403 unauthorized, 200 updated status. Never accept approver identity from body.

GET list: `{ "data": [], "pagination": {"page":1,"pageSize":20,"totalRecords":0,"totalPages":0,"hasNextPage":false} }`.

Error example:
```json
{"type":"https://example.com/problems/insufficient-leave","title":"Leave request validation failed","status":422,"detail":"Requested leave exceeds available balance.","code":"LEAVE_BALANCE_INSUFFICIENT","traceId":"00-a82bfa"}
```
Codes: 200 success; 201 created; 202 queued; 204 no content; 400 malformed; 401 unauthenticated; 403 forbidden; 404 absent/not visible; 409 conflict; 412 stale precondition; 422 domain validation; 429 rate limited; 500 unexpected redacted error. Background jobs expose authorized status endpoints; uploads use multipart or authorized upload sessions with scan state. Implement detailed DTOs, error catalog, state machines, OpenAPI schemas and contract tests per slice; not a complete machine-readable OpenAPI file.

## Implemented foundation subset

The browser posts JSON with X-Workora set to web. No CORS grants. POST /api/v1/auth/login takes workspace (tenant slug), email and password. A valid password and active membership yield 204 and a ten-minute session cookie. Invalid sign-in returns 401, signed-in retry 409, throttling 429 and missing custom header 403. GET /api/v1/auth/me returns tenantId, companyId and company after revalidating membership and security stamp. POST /api/v1/auth/logout rotates the stamp for all sessions and returns 204. See WK-FE-002 below for account security extensions. Development schema available at /openapi/v1.json.

### WK-FE-001 Change password

POST `/api/v1/auth/change-password` requires an active workspace session, HTTPS and the X-Workora web header. Send JSON fields `currentPassword` and `newPassword` only. The new password must differ, meet Identity complexity rules and contain 12–256 characters. Success returns 204 and invalidates all account sessions across workspaces. Sign in again. Errors include 400 for invalid credentials or password policy, 401 for an invalid session, 403 for missing request protection and 429 for the shared login rate limit.

### WK-FE-002 Core Platform & Administration

All paths below are relative to `/api/v1`. Use HTTPS, same-origin cookies and `X-Workora: web` on POST. Validation errors return 400, invalid sessions 401, insufficient rights 403, inaccessible IDs 404, stale versions or duplicates 409, throttling 429 and unavailable services 503.

| Method and route | Contract |
| --- | --- |
| POST auth/forgot-password | email. Generic 202 queues processing even for unknown addresses. |
| POST auth/reset-password | email, token, password. A valid 15-minute Identity code confirms ownership, resets lockout and invalidates all sessions. MFA remains required. |
| POST auth/send-verification and auth/verify-email | Signed-in account. Send an empty object to request, then submit token once. |
| POST auth/mfa/setup and auth/mfa/verify | Verified email and password required for setup. Enter the returned private Base32 key into a TOTP app. Submit code with an empty password for verification. Sign in again with a fresh six-digit code. |
| POST auth/login | workspace, email, password and code when enrolled. Five failures trigger Identity lockout. |
| GET and POST auth/profile | Own account only. Update display name with name and version. |
| GET auth/sessions | Latest 50 active sessions for this user and company. |
| POST auth/refresh and auth/sessions/{id}/revoke | Explicit renewal requires both cookies before expiry. Ten-minute windows, one-hour absolute limit. Rotation stores a SHA-256 digest. A stale refresh token revokes that session. |
| GET administration | Company, caller permissions and permitted records only. Owner-only user and role lists. |
| POST administration/register | Provisioning allowlist, verified email and MFA required. Submit slug and name. Creates an isolated tenant and owner membership. Sign in under the new slug. |
| POST administration/company | name and version. |
| POST administration/items/{kind} | branches, locations, departments or designations. Submit name to create. Include id, version and active to edit. |
| POST administration/roles | name and grants from the server catalog. Include id and version to change a role. Empty grants remove access. |
| POST administration/users | New work email only. Creates a passwordless account and queues initial password setup. Share workspace ID separately. |
| POST administration/access | id, roleId or null, active and version. Changes revoke affected workspace sessions. Owner membership is immutable here. |
| GET administration/audit?page=1 | Company-scoped audit timeline, 20 entries per page, newest first. |

### WK-FE-004 implemented MVP routes

The dashboard links to `/app/workforce`. The current API groups commands under `/api/v1/workforce`. The separate employee, attendance, leave and payroll resources above remain the longer-term catalog.

- GET the base route with optional employeeId and month (first day, ISO). Returns server-filtered roster, current employee, recent history, month-specific shifts, requests, holidays and accessible payroll details. Leave balances cover the selected calendar year. A missing or foreign employee ID returns 404. Unprivileged accounts see only their own profile and the relevant team calendar.
- GET documents/{id} rechecks tenant, company, access and the approved file digest on each download. It records an audit event before serving the attachment.
- POST {action} takes HTTPS JSON with X-Workora set to web and an Idempotency-Key UUID. Reuse the key only for an identical retry. Success returns 204. Validation failures return 400, authentication and authorization failures return 401 or 403, missing resources return 404, and conflicting state returns 409. Reread after mutations.

| Command | Required inputs and scope |
| --- | --- |
| employee | employees.manage. Create with active member email, name and joining day. Update with employeeId, version, name, active and optional departmentId, designationId, managerId. |
| document, archive | employees.documents.manage. Supply employeeId, id and title in name for registration. Archive takes document id. |
| shift | attendance.manage. Supply employeeId, local day, offset start/end, grace minutes and remote flag. |
| punch, device | Self web punch or manager importing a signed device event. Supply employeeId, day and kind (in, break, resume, out). See SIT configuration for optional evidence. |
| leave-type, holiday | leave.manage. Supply name and paid flag. Holidays also require day. |
| grant, carry, comp-off | leave.manage. Supply employeeId, typeId, day and whole units. Comp-off requires approved overtime on that day. |
| request, review | Request with employeeId, day, kind (Leave, Correction, Overtime) and typeId or minutes. Review with id, day, employeeId, typeId if applicable and status Approved or Rejected. The requester can cancel leave with Cancelled. |
| salary | payroll.prepare. Supply employeeId, effective month in day, basic, allowance and three-letter currency. |
| run | payroll.prepare. Supply employeeId, day, minimumMinutes, divisor, reference and adjustments (bonus, otherDeduction, pf, esic, pt, tds, employer, settlement). All amounts are synthetic inputs. |
| advance, void | Supply employeeId, payslip id and expected status. The server determines the next permitted stage. Makers may withdraw early drafts. An independent approver may void a submitted calculation. |

### Employee services · WK-FE-008 / WK-FE-009 / WK-FE-010

All paths below use the authenticated v1 API and the current session's company. POST requires the Workora header. The UI is at `/app/services`.

- GET `/employee-services?from=YYYY-MM-DD&to=YYYY-MM-DD` returns the member's latest 50 requests, up to 50 unread decisions and the oldest 50 pending requests from others for verified MFA reviewers with `requests.review`. Other members receive a null inbox. The report counts all requests by current status for the inclusive UTC submission dates (default last 30 days, maximum 366). Scope is personal unless the secure member holds `requests.report`, which enables company totals. Filters affect only the report.
- POST `/requests` accepts a client-generated UUID `id` and plain-text `details` (1–500 trimmed characters). Retrying an identical submission returns 204. Reusing the ID for a different submission returns 409.
- POST `/requests/{id}/approve` or `/requests/{id}/reject` requires review rights. No self-review. One final decision, with 409 on conflicting updates. Repeating the same decision by the same reviewer returns 204.
- POST `/notifications/{id}/read` marks the member's decision as read. The ID is the request ID. Other users receive 404.

### WK-FE-011 through WK-FE-016 · shared review

- GET /api/v1/workforce/overview?day=YYYY-MM-DD uses the selected work date and its calendar month. Authenticated company members receive upcoming holidays and latest company publications. Current headcount, department counts and work anniversaries require employees.manage. Attendance metrics require attendance.manage and leave totals require leave.manage. Absence excludes unfinished shifts, holidays and approved leave. Worked minutes exclude time still accruing on an open punch. Adding export=true requires reports.summary.export plus at least one metric permission and records an audit entry. The UI exports aggregate metrics and department counts only.
- POST /api/v1/workforce/publish takes kind Policy or Notice, name, reference containing plain text and version containing the previous publication ID on revision. Requires publications.manage. POST /api/v1/workforce/acknowledge takes id for the current policy. A new revision requires a fresh acknowledgment. Both commands require the normal idempotency key. Use synthetic, company-wide content only.
- Workforce shift commands accept units for 1–12 weekly occurrences at fixed UTC intervals. Missing or zero units retains the existing single shift behavior. Conflicts abort the batch. Split schedules across daylight-saving changes when necessary.
- Payroll run adjustments optionally include rates keyed by pf, esic, pt or tds. Each value contains basis and percent. A nonzero fixed amount conflicts with a rate for the same item. Each result rounds to cents, midpoint away from zero. Frozen evidence includes bases and rates. The read response groups visible payroll by currency and status for arithmetic checks. This simulation does not determine eligibility, thresholds or legally applicable rates.
- GET /api/v1/employee-services includes settings for requests.configure holders. POST /api/v1/request-settings accepts revision and dualReview. A stale revision returns 409. Two-review requests stay pending after the first approval. A different eligible reviewer must decide. Rejection is terminal. A requester cannot review their own request.

### WK-FE-017 · Signed-in portal

GET /api/v1/dashboard/summary now includes rights (effective permission names for this membership) and setupRequired (true when an owner or member with assigned grants lacks verified email or MFA). The response uses private, no-store caching. Navigation uses these fields for display only. Each protected operation continues to authorize independently. No database changes.

Authenticated pages under /app include dashboard, employees, attendance, leave, payroll, documents, reports, services, notifications, settings and profile. The existing workforce URL opens Employees. Direct navigation still requires a valid session. Company documents are published policies and notices. Private employee documents remain under the authorized employee profile.

## WK-FE-018 workforce extensions

Under `/api/v1/workforce`, use the existing session, workspace and request protections.

- POST `batch/{action}` accepts `{"rows":[...]}` with 1–100 commands and a UUID Idempotency-Key. Supported actions are employee, shift, run, accrue and expire. The corresponding single-operation grant is required. A failed row rolls back the batch. Retry an identical request with the same key. Reusing the key for different input returns 409.
- POST `uploads/{employeeId}` requires employees.documents.manage and a raw application/pdf body with Content-Length up to 5 MiB. A 202 response with objectId confirms quarantine only.
- GET `letters/{employeeId}` returns an employment letter draft for authorized HR staff reviewing another employee. GET `summary.xlsx?day=YYYY-MM-DD` exports an authorized aggregate workbook. Both operations are audited.
- Leave types can permit minutes of leave at the start of a shift. Post monthly accruals and expiries explicitly. Payroll remains a simulation.

### WK-FE-020 · Internal hiring requisitions

POST `/api/v1/requests` with a new UUID id, details (business justification), jobTitle (1–120 trimmed characters) and headcount (positive integer). Both hiring fields are required together. Omit both for a general request. Identical retries return 204 and conflicting reuse returns 409. The company permission recruitment.request permits hiring submissions.

GET `/api/v1/employee-services` returns canRequestHiring and distinguishes requisitions in requests, inbox and notifications. Only recruitment.review allows reviewing hiring requests via the existing approve and reject routes. The company review rule is captured at submission. A requester cannot decide their own request and dual approval requires distinct reviewers. Approval creates no public listing.

### WK-FE-022 · Monthly workforce reviews

GET `/api/v1/workforce` includes reviewQueue for the selected month across the current company. The list is null without review access. Each group contains employeeId, kind, count and oldest work date. Only active employees other than the reviewer are included. Requests created by the reviewer are excluded. Attendance managers see corrections and overtime. Leave managers see leave. Selecting a group loads the employee for the existing individual decision process. No bulk decisions are made.

payrollBlockedByRequests flags outstanding requests for the selected employee and month only for authorized payroll preparers working on another employee. It does not reveal the request type or reason. The payroll command still validates the current state.

### WK-FE-026 · Personal hiring plan

GET /api/v1/employee-services adds hiringPlan for recruitment.request holders. Each row contains title, approved and pending position totals. The company and requester scope is fixed to the authenticated member, including for reviewers and company reporters. Other users receive null. The existing inclusive UTC submission date range applies before grouping by exact title, independent of the recent request list limit. Only final approval counts as approved. Rejections and general requests are excluded. Empty results return an empty array. This report does not track filled vacancies or publish jobs.
