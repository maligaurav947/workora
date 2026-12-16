# UI/UX guidelines and screen inventory
Premium enterprise SaaS, responsive desktop/tablet/mobile, light/dark/system. Teal #006D68, light background #F3F6F8, dark #0C1822, success #16A34A, warning #D97706, error #DC2626, Inter or accessible fallback, 8–12px radii, 256px expanded/72px collapsed sidebar, 64px header, 12-column responsive grid. These are design proposals, not fixed branding. WCAG 2.2 AA target; verify contrast, keyboard navigation, focus, labels, screen-reader announcements, reduced motion, responsive tables, non-color status indicators. Do not include sensitive data in global search or notification previews.

## Screen inventory
| Module | Screens | Count |
|---|---|---:|
| Authentication | Login; Forgot Password; Reset Password; MFA; First Login; Company Selection | 6 |
| Dashboard | Employee Dashboard; Manager Dashboard; HR Dashboard; Company Admin Dashboard; Announcement List; Announcement Editor | 6 |
| Employee management | Directory; Add Employee; Edit Employee; Profile; Departments; Designations; Organization Chart; Employment History; Documents; Bulk Import | 10 |
| Attendance management | My Attendance; Daily Attendance; Monthly Attendance; Shift List; Shift Editor; Shift Roster; Regularization; Regularization Approvals; Overtime; GPS Locations; Biometric Configuration; WFH Requests | 12 |
| Leave management | My Leaves; Apply Leave; Leave Details; Approvals; Leave Balance; Leave Types; Leave Policies; Holiday Calendar; Team Calendar; Comp-off | 10 |
| Payroll management | Payroll Dashboard; Salary Components; Salary Structures; Employee Salary; Payroll Run; Payroll Review; Payroll Approval; Payslips; Salary Revision; Bonus; Statutory Configuration; Settlement; Salary Reports | 13 |
| Recruitment | Recruitment Dashboard; Job List; Create Job; Job Details; Candidates; Candidate Profile; Pipeline; Interview Schedule; Feedback; Offer Editor; Career Portal; Job Application | 12 |
| Employee onboarding | Onboarding Dashboard; New Joiners; Checklist Templates; Employee Checklist; Document Verification; Induction; Asset Allocation; Probation Review | 8 |
| Performance management | Dashboard; KPI/KRA Library; Goals; Review Cycles; Self Assessment; Manager Review; 360 Feedback; Appraisal Summary; Promotion Requests | 9 |
| Timesheet management | My Timesheet; Timesheet Editor; Projects; Tasks; Approvals; Timesheet History; Reports | 7 |
| Expense and reimbursement | My Claims; New Claim; Claim Details; Approvals; Finance Review; Payment History; Expense Policies | 7 |
| Asset management | Inventory; Add Asset; Asset Details; Allocation; Return; Maintenance; Asset Categories | 7 |
| Helpdesk | My Tickets; New Ticket; Ticket Details; Assigned Tickets; Ticket Dashboard; Categories; Grievances | 7 |
| Document management | Company Policies; Employee Documents; Document Viewer; Template Library; Letter Generation; Access Management | 6 |
| Offboarding | Resignation; Resignation Approval; Notice Period; Exit Interview; Clearance; Final Settlement; Exit History | 7 |
| Reports and analytics | Reports Dashboard; Attendance; Payroll; Headcount; Attrition; Leave; Department Analytics; Export History | 8 |
| System settings | Company; Branches; Users; Roles; Permissions; Approval Workflows; Notification Templates; Policies; Audit Logs; Backup; Integrations; Branding | 12 |
| Platform Admin | Tenant Directory; Tenant Details; Tenant Provisioning; Platform Audit; Feature Configuration; System Health | 6 |
| Shared | User Profile; Notification Center; Approval Inbox; Global Search | 4 |
| **Total** | Proposed views; reusable forms/tabs can reduce routes | **157** |

## Layout and navigation
`/auth/login`, `/auth/forgot-password`, `/auth/reset-password`, `/auth/mfa`; `/careers`, `/careers/:jobId`, `/careers/:jobId/apply`; `/app/dashboard`, `/app/employees`, `/app/employees/new`, `/app/employees/:id`, `/app/employees/:id/edit`, `/app/employees/organization`; `/app/{attendance,leaves,payroll,recruitment,onboarding,performance,timesheets,expenses,assets,helpdesk,documents,offboarding,reports,settings}/*`; `/app/profile`, `/app/notifications`, `/app/approvals`; `/platform/tenants/*`, `/platform/settings/*`. Separate public career layout and authenticated app layout. Sidebar permission-filtered; header tenant switch, global search, notifications and avatar; breadcrumbs and mobile drawer; no inaccessible controls.

## Dashboard and UX patterns
Role-aware dashboard: employee personal attendance, leave and payslip; manager team attendance and approvals; HR headcount, anniversaries, holidays, announcements and department charts; finance restricted payroll summary. Synthetic visual example: 248 employees, 212 present including 12 late, 8 absent, 16 on leave; remaining 12 are off/non-working/unknown and need explicit category; 23 pending approvals. Department breakdown 96 engineering, 64 operations, 42 sales, 26 finance, 20 HR. Never use fixtures as live metrics.
Employee profile tabs: personal, contact, employment, reporting, emergency contacts, banking (restricted), education, work history, documents, compensation (restricted), assets, attendance, leaves. Directory search/filter/sort/page; bulk import preview, validation and error report. Attendance clock controls show current state, shift, hours and location decision; calendar and correction forms. Leave balance cards, team calendar and request timeline. Payroll stepper with validation, reconciliation, approval, finalization and publish; hide amounts for unauthorized users. Recruitment pipeline kanban with accessible list alternative. Onboarding/clearance checklists with owners and due dates. Performance goals/reviews, timesheet weekly grid, expense item editor, asset history, ticket conversation with confidentiality, reports filter/export job status.

## Reusable components
DataTable, PageHeader, EmployeeSelector, DepartmentSelector, StatusBadge, ApprovalTimeline, FileUploader, PermissionGuard, ConfirmDialog, FilterPanel, DateRangePicker, FormField, EmptyState, ErrorState, SkeletonLoader, accessible modal/drawer, toast, pagination, charts and calendar. Every screen handles loading, empty, error, success, denied, offline/network failure and stale/concurrent update. Forms use RHF/Zod plus authoritative server validation; map field errors, preserve safe input, prevent accidental duplicate submits. Confirm destructive or irreversible actions; never claim success until server confirms. Test responsive layouts and keyboard interactions with Playwright.

### WK-FE-017 · Workspace navigation

The signed-in shell uses a 256px sidebar with a 72px collapsed option. At 920px and below a modal navigation menu replaces the rail. Theme choice follows the system unless light or dark is selected. Only the theme preference is persisted by the shell. Employee filtering and paging run in memory on the authorized directory response. No employee record or search term is stored in the URL. Verify search by ID, department and active status, paging, tab switching, direct reload, keyboard dismissal, theme persistence and permission-specific links before promotion.

### WK-FE-023 · Portal appearance and page navigation

Use the shared theme provider for authentication and signed-in routes. System follows device changes. Explicit light and dark selections override the device and sync between tabs when storage is available. Teal is the default action color. Retain saved indigo and plum company choices. Keep controls distinguishable in both modes and pair colored status indicators with labels.

The page finder uses only the existing permission-filtered navigation. Ctrl+K or Command+K opens it, Escape closes it, and Enter navigates to the first match. Do not send search text to a server or put employee details in these results.

Design references include [IBM Carbon color layers](https://carbondesignsystem.com/elements/color/overview/), [Carbon data tables](https://carbondesignsystem.com/components/data-table/usage/) and [Fluent UI theme construction](https://github.com/microsoft/fluentui/blob/master/packages/tokens/src/utils/createDarkTheme.ts).
