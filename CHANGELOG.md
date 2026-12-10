# Changelog

## [3.0.0] - 2026-12-10 (`feat/enterprise-suite-specs-03-09`)
### Added
- **Spec 03 — Bulk Data Import (`/import`, `/api/imports`):** Downloadable UTF-8 CSV template, row-by-row validation with `CreateEmployeeRequestValidator`, persisted `ImportBatch` history, and per-row outcome CSV report download.
- **Spec 04 — Leave & Public Holidays (`/leaves`, `/api/holidays`, `/api/leaves`):** Holiday calendar management, employee leave requests (`Annual`, `Sick`, `Unpaid`), `HR`/`DepartmentManager` approval workflow, and automatic `UnpaidLeave` payroll deduction sync (`(BaseMonthlySalary / 30) * DaysCount`).
- **Spec 05 — Organization Master & Org Chart (`/organization`, `/api/organization`):** Managed `Branches`, `Departments`, and `JobTitles` master tables, optional employee hierarchy links (`BranchId`, `DepartmentId`, `JobTitleId`, `ManagerId`), and reporting org chart.
- **Spec 06 — Employee Loans & Advances (`/loans`, `/api/loans`):** Loan lifecycle (`Active`, `PaidOff`, `Cancelled`), automatic installment deduction in `PayrollCalculator` (`min(MonthlyInstallment, RemainingBalance)`), and atomic balance decrement on `PayrollRun` finalization.
- **Spec 07 — Bank IBAN, WPS Export & Notifications (`/api/payroll-runs/{id}/export-wps`, `/api/notifications`):** Optional `BankName`, `Iban`, and `BankAccountNumber` fields on employees, bank disbursement file export, and `NotificationLog` outbox entries on finalization/payment.
- **Spec 08 — Documents & Company Assets (`/assets-docs`, `/api/employees/{id}/documents`, `/api/assets`):** Employee document metadata/expiry tracking and company asset inventory with assign/return tracking (automatically releasing assigned assets upon employee archive).
- **Spec 09 — Granular Roles, Two-Step Run Review & EOSB (`/api/payroll-runs/{id}/review`, `/api/employees/{id}/eosb`):** Added `PayrollClerk`, `FinanceApprover`, and `DepartmentManager` roles with seeded demo accounts, two-step `Draft -> Reviewed -> Finalized -> Paid` workflow, and progressive End-of-Service Benefit (EOSB) gratuity calculation.
- **Tests:** Expanded test suites to 38 backend unit tests, 17 backend integration tests, and 27 frontend Jasmine/Karma specs (`AddEnterpriseSuiteModules` EF Core migration).

## [2.0.0] - 2026-12-10
### Added
- Squad-Kit `.squad/` workflow harness, role charters, persistent decisions, specs, and handover docs.
- Monthly Batch Payroll Runs (`Draft`, `Finalized`, `Paid`) with immutable `PayslipSnapshot` archive.
- Mid-month hire proration and per-period `PayrollAdjustments` (Overtime, Bonus, Unpaid Leave).
- HR Compensation Analytics dashboard + CSV payroll export endpoint.
- Dynamic SQL-backed `PayrollConfiguration` management UI and `AuditLog` compliance history.
- HR Employee login provisioning and authenticated user password change endpoint/modal.
- Bilingual English (default) & Arabic (`RTL`) localization + interactive Spotlight Guided Tour & Page Help Banner.

## [1.0.0] - 2026-12-09
### Added
- Initial .NET 9 Clean Architecture backend + SQL Server EF Core migrations + JWT RBAC.
- Angular 19 standalone zoneless frontend + unit & integration test suites + Docker Compose.
