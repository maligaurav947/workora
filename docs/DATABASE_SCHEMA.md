# Logical database schema
PostgreSQL 17 / EF Core with Npgsql. This is a planning data dictionary, not runnable DDL. Choose physical nullability, lengths, indexes, enums and migrations during each slice. Use `uuid` PK, `varchar` text, `decimal(19,4)` amounts, `decimal(9,4)` quantities/percentages, `date` business dates, `timestamptz` UTC timestamps, `time` local shift times, integer minutes, `boolean` flags and `xmin` optimistic concurrency. All tables have Id unless a composite key is appropriate; tenant-owned tables include TenantId and appropriate CompanyId scope, created/updated actor/time where appropriate. Global Tenants, Users and permission catalog have no tenant ownership; user security tables use appropriate global/tenant ownership. Never soft-delete immutable ledgers, snapshots or audits. Use ASP.NET Identity equivalent tables rather than duplicating credential storage.

## Conceptual ERD
```mermaid
erDiagram
 TENANTS ||--o{ COMPANIES : owns
 COMPANIES ||--o{ BRANCHES : contains
 COMPANIES ||--o{ DEPARTMENTS : contains
 COMPANIES ||--o{ EMPLOYEES : employs
 EMPLOYEES ||--o{ EMPLOYEE_EMPLOYMENT : history
 EMPLOYEES ||--o{ ATTENDANCE_EVENTS : punches
 EMPLOYEES ||--o{ LEAVE_REQUESTS : requests
 EMPLOYEES ||--o{ LEAVE_TRANSACTIONS : ledger
 PAYROLL_RUNS ||--o{ PAYROLL_EMPLOYEES : includes
 EMPLOYEES ||--o{ PAYROLL_EMPLOYEES : paid
 EMPLOYEES ||--o{ TIMESHEETS : submits
 EMPLOYEES ||--o{ ASSET_ALLOCATIONS : receives
 APPROVAL_WORKFLOWS ||--o{ APPROVAL_INSTANCES : versions
 APPROVAL_INSTANCES ||--o{ APPROVAL_ACTIONS : decisions
```

## Data dictionary

### Identity and authorization

| Table | Domain columns |
|---|---|
| Users | Email, PasswordHash, IsActive, LastLoginAt |
| TenantUsers | UserId, EmployeeId, Status |
| Roles | Name, Description, IsSystemRole |
| Permissions | Code, Module, Action |
| RolePermissions | RoleId, PermissionId |
| UserRoles | TenantUserId, RoleId, ScopeType |
| UserRoleScopes | UserRoleId, CompanyId, BranchId, DepartmentId |
| RefreshTokens | UserId, TokenHash, ExpiresAt, RevokedAt |
| LoginHistory | UserId, IPAddress, DeviceInfo, Status |
| MfaMethods | UserId, MethodType, EncryptedSecret, IsEnabled |

### Company and organization

| Table | Domain columns |
|---|---|
| Tenants | Name, Slug, Status |
| Companies | LegalName, RegistrationNo, TaxIdentifiers |
| Branches | CompanyId, Name, Address, TimeZone, HolidayCalendarId |
| Departments | CompanyId, Name, ParentDepartmentId, HeadEmployeeId |
| Designations | DepartmentId, Name, GradeId |
| EmploymentTypes | Name, Description |
| EmployeeGrades | Name, Level, Description |
| CompanySettings | CompanyId, SettingKey, SettingValue |
| CompanyPolicies | CompanyId, PolicyType, Version, EffectiveFrom, EffectiveTo, DocumentVersionId |
| FeatureFlags | FeatureCode, IsEnabled |
| NumberSequences | CompanyId, EntityType, Prefix, NextNumber, ResetPolicy |

### Employee management

| Table | Domain columns |
|---|---|
| Employees | CompanyId, EmployeeCode, FirstName, LastName, WorkEmail, JoinDate, Status |
| EmployeePersonalDetails | EmployeeId, DOB, Gender, ContactInfo |
| EmployeeAddresses | EmployeeId, AddressType, Address, City, PostalCode |
| EmployeeEmergencyContacts | EmployeeId, Name, Relationship, Phone |
| EmployeeBankAccounts | EmployeeId, BankName, EncryptedAccountNo, IFSC |
| EmployeeEmployment | EmployeeId, BranchId, DepartmentId, DesignationId, ManagerId, EmploymentTypeId, EffectiveFrom, EffectiveTo |
| EmployeeEducation | EmployeeId, Qualification, Institute, GraduationYear |
| EmployeeWorkExperience | EmployeeId, Employer, Position, FromDate, ToDate |
| EmployeeStatusHistory | EmployeeId, OldStatus, NewStatus, EffectiveDate |
| EmployeeDocuments | EmployeeId, DocumentId, DocumentType, VerificationStatus |
| EmployeeCustomFields | Name, FieldType, ValidationRules |
| EmployeeCustomValues | EmployeeId, CustomFieldId, Value |

### Attendance and shifts

| Table | Domain columns |
|---|---|
| AttendanceEvents | EmployeeId, EventType, EventTimeUtc, Source, DeviceId, ExternalEventId, IdempotencyKey |
| AttendanceDaily | EmployeeId, WorkDate, ShiftId, WorkedMinutes, LateMinutes, EarlyMinutes, Status |
| AttendanceSessions | EmployeeId, WorkDate, ClockInUtc, ClockOutUtc, BreakMinutes |
| Shifts | Name, StartTime, EndTime, TimeZone, GraceMinutes |
| ShiftBreaks | ShiftId, StartTime, EndTime, IsPaid |
| ShiftAssignments | EmployeeId, ShiftId, EffectiveFrom, EffectiveTo |
| AttendancePolicies | CompanyId, GraceMinutes, MinimumWorkMinutes, OvertimeRules, EffectiveFrom, EffectiveTo |
| RegularizationRequests | EmployeeId, AttendanceDailyId, RequestedChanges, Reason, Status |
| OvertimeRequests | EmployeeId, WorkDate, RequestedMinutes, ApprovedMinutes, Status |
| GeoLocations | BranchId, Latitude, Longitude, RadiusMeters |
| AttendanceLocationChecks | AttendanceEventId, LocationId, Result, Accuracy |
| WfhRequests | EmployeeId, FromDate, ToDate, Reason, Status |
| BiometricDevices | BranchId, DeviceCode, Vendor, Status |
| BiometricImportLogs | DeviceId, ImportTime, ImportedCount, FailedCount |
| BiometricEmployeeMappings | DeviceId, ExternalEmployeeCode, EmployeeId |

### Leave

| Table | Domain columns |
|---|---|
| LeaveTypes | Name, Code, IsPaid, Unit |
| LeavePolicies | LeaveTypeId, AnnualAllowance, AccrualRule, CarryForwardRule, EffectiveFrom, EffectiveTo |
| EmployeeLeavePolicies | EmployeeId, LeavePolicyId, EffectiveFrom, EffectiveTo |
| LeaveBalances | EmployeeId, LeaveTypeId, LeaveYear, AvailableUnits, ReservedUnits |
| LeaveTransactions | EmployeeId, LeaveTypeId, LeaveYear, TransactionType, Units, ReferenceId, IdempotencyKey |
| LeaveRequests | EmployeeId, LeaveTypeId, FromDate, ToDate, TotalUnits, Status, Reason |
| LeaveRequestDays | LeaveRequestId, LeaveDate, LeaveUnits |
| HolidayCalendars | Name, Location, CalendarYear |
| Holidays | HolidayCalendarId, HolidayDate, Name, IsOptional |
| CompOffRequests | EmployeeId, WorkDate, EarnedUnits, ExpiryDate, Status |
| LeaveCarryForwardRuns | CompanyId, LeaveYear, ExecutedAt, Status |

### Payroll

| Table | Domain columns |
|---|---|
| SalaryComponents | Code, Name, ComponentType, CalculationType |
| SalaryStructures | Name, EffectiveFrom, EffectiveTo |
| SalaryStructureComponents | SalaryStructureId, ComponentId, Formula, Amount |
| EmployeeSalaries | EmployeeId, SalaryStructureId, AnnualCTC, EffectiveFrom, EffectiveTo |
| EmployeeSalaryComponents | EmployeeSalaryId, ComponentId, Amount |
| PayrollPeriods | CompanyId, Month, Year, CutoffDate, Status |
| PayrollRuns | PayrollPeriodId, RunNumber, Status, ApprovedBy, LockedAt |
| PayrollEmployees | PayrollRunId, EmployeeId, GrossPay, Deductions, NetPay, EmployerContributions |
| PayrollEmployeeComponents | PayrollEmployeeId, ComponentId, Amount, CalculationSnapshot |
| PayrollInputSnapshots | PayrollEmployeeId, AttendanceSnapshot, SalarySnapshot, PolicySnapshot, TaxSnapshot |
| PayrollAdjustments | EmployeeId, PayrollPeriodId, ComponentId, Amount, Reason |
| StatutoryRules | RuleType, Jurisdiction, EffectiveFrom, EffectiveTo, RuleVersion, RuleDefinition, ApprovalStatus |
| EmployeeTaxDeclarations | EmployeeId, FinancialYear, DeclarationType, Amount |
| Payslips | PayrollEmployeeId, DocumentId, PublishedAt |
| SalaryRevisions | EmployeeId, OldSalaryId, NewSalaryId, EffectiveDate, Status |
| Bonuses | EmployeeId, Amount, PayrollPeriodId, Status |
| PayrollPayments | PayrollEmployeeId, Amount, PaymentDate, ReferenceNo, Status |
| FinalSettlements | EmployeeId, OffboardingId, GrossAmount, Deductions, NetAmount, Status |
| SettlementComponents | SettlementId, ComponentType, Amount |
| PayrollReconciliation | PayrollRunId, PaymentTotal, Difference, Status |

### Recruitment

| Table | Domain columns |
|---|---|
| JobOpenings | DepartmentId, DesignationId, Title, VacancyCount, Status |
| JobRequisitions | RequestedBy, DepartmentId, PositionId, Headcount, Status |
| Candidates | Name, Email, Phone, Source |
| CandidateDocuments | CandidateId, DocumentId, DocumentType |
| JobApplications | CandidateId, JobOpeningId, StageId, Status, HiredEmployeeId |
| RecruitmentStages | Name, Sequence, IsTerminal |
| ApplicationStageHistory | ApplicationId, OldStageId, NewStageId, ChangedAt |
| Interviews | ApplicationId, Round, ScheduledAt, DurationMinutes, Status |
| InterviewPanelMembers | InterviewId, EmployeeId |
| InterviewFeedback | InterviewId, ReviewerId, Rating, Comments |
| OfferLetters | ApplicationId, SalaryStructureId, DocumentId, Status |
| OfferApprovals | OfferLetterId, ApproverId, Decision |

### Onboarding

| Table | Domain columns |
|---|---|
| OnboardingTemplates | Name, EmploymentTypeId, Version |
| OnboardingTemplateTasks | TemplateId, TaskName, OwnerRoleId, DueDayOffset |
| EmployeeOnboarding | EmployeeId, TemplateId, StartDate, Status |
| OnboardingTasks | OnboardingId, TaskName, AssignedTo, DueDate, Status, EvidenceDocumentId |
| DocumentVerifications | EmployeeDocumentId, VerifiedBy, VerifiedAt, Status |
| InductionSessions | Title, ScheduledAt, TrainerId |
| InductionParticipants | SessionId, EmployeeId, CompletionStatus |
| ProbationReviews | EmployeeId, ReviewDate, ReviewerId, Decision |

### Performance

| Table | Domain columns |
|---|---|
| PerformanceCycles | Name, StartDate, EndDate, Status |
| KpiDefinitions | Name, Description, MeasurementType |
| KraDefinitions | Name, DepartmentId, DesignationId |
| KraKpis | KraId, KpiId, Weight |
| EmployeeGoals | EmployeeId, CycleId, Target, Progress, Weight |
| PerformanceReviews | EmployeeId, CycleId, OverallScore, Status |
| ReviewItems | ReviewId, GoalId, SelfRating, ManagerRating |
| ReviewAssignments | ReviewId, ReviewerId, ReviewerType |
| Feedback360 | ReviewId, ReviewerId, Rating, Comments |
| Appraisals | EmployeeId, ReviewId, FinalRating, Status |
| PromotionRequests | EmployeeId, NewDesignationId, EffectiveDate, Status |

### Timesheets

| Table | Domain columns |
|---|---|
| Projects | Code, Name, ClientName, StartDate, EndDate |
| ProjectMembers | ProjectId, EmployeeId, ProjectRole |
| ProjectTasks | ProjectId, Name, EstimatedMinutes, Status |
| Timesheets | EmployeeId, PeriodStart, PeriodEnd, Status |
| TimesheetEntries | TimesheetId, ProjectId, TaskId, WorkDate, StartUtc, EndUtc, Minutes, IsBillable |
| TimesheetApprovalHistory | TimesheetId, ApproverId, Decision, Comments |

### Expenses

| Table | Domain columns |
|---|---|
| ExpenseCategories | Name, MaximumAmount, ReceiptRequired |
| ExpensePolicies | CategoryId, GradeId, LimitAmount, EffectiveFrom, EffectiveTo |
| ExpenseClaims | EmployeeId, ClaimCode, TotalAmount, ApprovedAmount, Status |
| ExpenseItems | ClaimId, CategoryId, ExpenseDate, Amount, ApprovedAmount, Description |
| ExpenseReceipts | ExpenseItemId, DocumentId, ReceiptHash |
| TravelDetails | ExpenseItemId, Origin, Destination, Distance |
| ReimbursementPayments | ClaimId, Amount, PaymentDate, ReferenceNo, Status |

### Assets

| Table | Domain columns |
|---|---|
| AssetCategories | Name, Description |
| Assets | AssetCode, CategoryId, SerialNo, PurchaseDate, Status |
| AssetAllocations | AssetId, EmployeeId, AllocatedAt, ReturnedAt |
| AssetConditionHistory | AssetId, Condition, InspectedBy, RecordedAt |
| AssetMaintenance | AssetId, ServiceDate, Cost, Vendor, NextServiceDate |

### Helpdesk

| Table | Domain columns |
|---|---|
| TicketCategories | Name, AssignedTeamId, IsConfidential |
| SupportTeams | Name, DepartmentId |
| SupportTeamMembers | TeamId, EmployeeId |
| Tickets | EmployeeId, CategoryId, Subject, Priority, Status, DueAt |
| TicketAssignments | TicketId, AssignedTo, AssignedAt |
| TicketComments | TicketId, AuthorId, Message, Visibility |
| TicketAttachments | TicketId, DocumentId |
| TicketStatusHistory | TicketId, OldStatus, NewStatus |
| GrievanceDetails | TicketId, ConfidentialityLevel, AuthorizedHandlerId |

### Documents

| Table | Domain columns |
|---|---|
| Documents | FileName, StorageKey, MimeType, FileSize, Hash, ScanStatus |
| DocumentVersions | DocumentId, VersionNumber, StorageKey |
| DocumentTemplates | Name, TemplateType, Content, Version |
| DocumentPermissions | DocumentId, RoleId, UserId, AccessType |
| GeneratedLetters | EmployeeId, TemplateId, DocumentId, Status |
| PolicyAcknowledgments | PolicyId, EmployeeId, AcknowledgedAt |
| DocumentAccessLogs | DocumentId, UserId, AccessType, AccessedAt |

### Offboarding

| Table | Domain columns |
|---|---|
| Resignations | EmployeeId, SubmittedAt, Reason, ProposedLastDay, Status |
| OffboardingCases | EmployeeId, ResignationId, LastWorkingDate, Status |
| OffboardingTemplates | Name, Description, Version |
| OffboardingTemplateTasks | TemplateId, TaskName, OwnerRoleId |
| ClearanceTasks | OffboardingId, AssignedTo, DueDate, Status |
| ExitInterviews | OffboardingId, InterviewerId, InterviewDate, Feedback |
| OffboardingAssetReturns | OffboardingId, AssetAllocationId, Status |

### Shared services

| Table | Domain columns |
|---|---|
| ApprovalWorkflows | ModuleCode, Name, Version, EffectiveFrom |
| ApprovalWorkflowSteps | WorkflowId, Sequence, ApproverType, Conditions |
| ApprovalInstances | WorkflowId, EntityType, EntityId, RequesterId, Status |
| ApprovalActions | InstanceId, StepId, ApproverId, Decision, Comments |
| ApprovalDelegations | DelegatorId, DelegateId, FromDate, ToDate |
| ApprovalStepAssignments | InstanceId, StepId, ApproverId, Status, DueAt |
| Notifications | UserId, Title, Message, IsRead, CreatedAt |
| NotificationTemplates | EventType, Channel, Subject, Content |
| NotificationPreferences | UserId, EventType, Channel, IsEnabled |
| EmailQueue | Recipient, Subject, Payload, Status, RetryCount |
| Announcements | Title, Content, PublishAt, ExpiresAt, Status |
| AnnouncementAudiences | AnnouncementId, BranchId, DepartmentId, RoleId |
| AuditLogs | UserId, Action, EntityType, EntityId, ChangeSummary |
| ReportDefinitions | Name, ReportType, Configuration |
| ExportJobs | RequestedBy, ReportType, Filters, Status, DocumentId |
| IntegrationConfigurations | IntegrationType, SecretReference, Status |
| OutboxMessages | EventType, Payload, ProcessedAt, RetryCount |
| IdempotencyRecords | Operation, RequestKey, RequestHash, ResponseReference |
| BackupHistory | BackupType, StorageReference, StartedAt, CompletedAt, Status |

## Referential integrity and indexing
- Every tenant-owned parent has unique (TenantId, Id); every tenant-owned reference uses composite FK (TenantId, ParentId). Enforce company consistency where required, including employee and payroll company. Resolve polymorphic workflow references through validated module contracts, not arbitrary client IDs. No cascading deletes for historical financial or employee records.
- Unique tenant employee code; filtered unique work email if company policy requires; atomic number sequence. Unique employee/day projection; event idempotency per operation/actor and vendor device/external event; one active asset allocation via filtered unique index. Unique employee/payroll run and prevent multiple finalized regular runs per company/period unless defined correction run. Unique balance employee/type/year and unique ledger reference/action. Prevent overlapping effective periods with transaction/locking plus validation. Index tenant+employee+date for attendance/leave/payroll, tenant+status for approval inbox, tenant+department for directory. Check positive durations, date ordering, permitted state, currency and amount precision; signed adjustment amounts allowed by domain.
- Balance projections and ledgers reconciled; raw attendance immutable; correction history separate; finalized payroll immutable; versioned policies with immutable snapshots; workflow steps reference published version. Idempotency hash rejects key reuse with changed payload. Database migrations reviewed, tested forward and recovery path; no auto destructive prod migrations.

## Physical schema

The executable PostgreSQL baseline is in workora-api/src/Workora.Infrastructure/Migrations. Use the EF script command in README.md for review. Verify company isolation with workora-api/tests/sql/verify-foundation.sql. No SQL Server data conversion is included. Attendance and payroll constraints remain planned until the corresponding module migrations.

## WK-FE-002 physical PostgreSQL schema

CoreAdministration adds versioned Companies and TenantUsers, ownership and nullable role assignment. A composite tenant/company/role foreign key prevents foreign role assignment. OrganizationItems stores independently managed branches, locations, departments and designations. AccessRoles holds company-specific named permission sets. Both support optimistic updates. All new scoped tables use tenant/company/id composite keys referencing Companies. Sessions records subject, security stamp, start, expiry and revocation. SessionRotation adds a concurrency-checked digest. AuditEntries records actor, action, target, UTC timestamp and trace without credentials. Runtime grants permit reads and inserts only on audit history. Identity adds display name, encrypted authenticator material and last accepted TOTP step.

## WK-FE-004 physical implementation

After EmployeeServices, run WorkforcePayroll, WorkforceEvidence and PreserveVoidedDrafts in order. Review the membership alternate key and the payslip index replacement. Employee association includes tenant, company and user. Employee codes are unique per tenant. EmployeeRow references the company-scoped employee key. Employee profile changes retain EmploymentHistory. The read-only vault supplies already-scanned objects, and EmployeeDocuments stores scoped references.

Shifts use the local start date and UTC instants. PunchEvents remain append-only, with a unique device event key per company. WorkRequests holds approval state. LeaveLedger holds signed annual movements. Reservation debits available leave immediately. Approval releases the reservation and posts the debit atomically. Rejection or cancellation returns the reserved or consumed amount once.

SalaryVersions use a month start. Payslips store calculation evidence, actor separation and immutable amounts. The partial unique index allows one non-voided payslip per employee and month. Do not downgrade after replacing a voided draft without reviewing data and index compatibility. Preserve the expanded schema during application rollback.

The command transaction takes a company advisory lock before checking state and commits the receipt, change and audit together. Request coordinates are excluded from the digest. In SIT apply the grants in SitSetup.cs using the migration account. Runtime grants prevent edits to history, raw events, salary versions, ledger and frozen amounts.

### ServiceRequests

The company-scoped request row stores the requester, details, UTC submission time, status, optional reviewer and UTC decision time, and a read flag. Status is an optimistic concurrency token. An unread decision supplies the in-app notification. Changes and audit entries commit together. No external delivery is scheduled.

### WK-FE-011 through WK-FE-016

After PreserveVoidedDrafts apply CompanyPublications and RequestReviewRules in order. Both add company-scoped tables with SELECT and INSERT grants for workora_app. Publications are immutable versions per company, kind and title. Acknowledgments reference the composite publication key with a uniqueness constraint per reader and revision. ReviewRules are versioned per company. ServiceRequests snapshot RuleVersion and DualReview at submission. Existing rows retain single review at version zero. FirstReviewer and Status guard concurrent decisions. No existing payroll snapshots are rewritten.

## WK-FE-018 migrations

Apply WorkforcePreferences then CompanyTheme through EF Core. Existing full-day leave and company-wide notices retain their meaning. Partial leave uses shift minutes and fractional days. Birthday sharing is optional and stores month and day only. A department target restricts notice readership. Company theme selection is independent per company.

### WK-FE-020 · HiringRequisitions

ServiceRequests gains nullable JobTitle and Headcount. Existing rows remain general requests. The API requires both values together for recruitment. The existing tenant, company, decision, review version and notification fields are shared. Apply the migration before deploying this version of the API.
