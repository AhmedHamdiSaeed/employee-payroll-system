# PayrollPro — Employee Management & Payroll Calculation System

A full-stack, production-ready **Employee Management and Payroll Calculation** platform built with **ASP.NET Core 9** (Clean Architecture), **Entity Framework Core + SQL Server**, and **Angular 19** (100% standalone, zoneless-ready, Signals-first).

---

## One-Command Run (Docker Compose — Backend + Frontend + SQL Server)

Start **SQL Server 2022**, the **.NET 9 Web API**, and the **Angular + Nginx Frontend** with a single command from the repository root:

```bash
docker compose up --build
```

> **What happens automatically:**
> 1. **SQL Server 2022** starts on port `1433` and passes its readiness health check.
> 2. **ASP.NET Core 9 API** starts on port `5050`, automatically applies EF Core Code-First migrations (`InitialCreate`), and idempotently seeds 12 sample employees and 3 demo user accounts.
> 3. **Angular 19 Frontend** starts on port `8080` behind Nginx, serving the SPA and proxying `/api/*` and `/health` requests directly to the API container.

*(Optional)* Copy `.env.example` to `.env` if you want to customize ports, SQL passwords, or the JWT signing key before running `docker compose up --build`.

### Service URLs (Docker)
| Service | URL |
| :--- | :--- |
| **Web Application (Angular)** | `http://localhost:8080` |
| **Swagger / OpenAPI** | `http://localhost:5050/swagger` (root `http://localhost:5050` redirects here) |
| **Health Check (SQL Server)** | `http://localhost:5050/health` |

To stop all containers:
```bash
docker compose down
```
To stop and reset the SQL Server volume:
```bash
docker compose down -v
```

---

## Features

### 1. Authentication & Role-Based Access Control (JWT RBAC)
- Stateless JWT Bearer authentication via `POST /api/auth/login` and `GET /api/auth/me`.
- PBKDF2-HMAC-SHA256 salted password hashing (`100,000` iterations, constant-time comparison).
- Five roles enforced across API endpoints, Application services, and Angular route guards:
  - **`HR`:** Full administrative access across Employees, Organization, Holidays/Leaves, Loans, Assets/Documents, Payroll Runs, Settings, Analytics, and Audit Logs.
  - **`PayrollClerk`:** Payroll operations (`Draft` & `Reviewed` runs, Bulk Import, Loan creation, Analytics).
  - **`FinanceApprover`:** Payroll review, finalization, payment confirmation, WPS/CSV bank exports, and Analytics.
  - **`DepartmentManager`:** Leave request review/approval and department oversight.
  - **`Employee`:** Self-service access restricted strictly to own profile, own payslips, own leaves, and own loan/document records (`403 Forbidden` + Angular route guard redirect on cross-employee access).

### 2. Employee Management & Persistence (EF Core + SQL Server)
- Full CRUD (`GET`, `GET /{id}`, `POST`, `PUT`, `DELETE`, `GET /departments`) with pagination (`pageNumber`, `pageSize`), search (`searchTerm` across name/email/job title), and filters (`department`, `status`).
- Extensible compensation line items stored in dedicated child tables (`Allowances` with `IsTaxable` flag, `OtherDeductions`) mapped to `decimal(18,2)`.
- Soft-delete (`DELETE /api/employees/{id}`) setting `IsDeleted = true`, `Status = Inactive`, and `DeletedAtUtc` with an EF Core global query filter and filtered unique SQL email index (`[IsDeleted] = 0`).
- Server-side **FluentValidation** mirrored on Angular strongly-typed Reactive Forms (`FormGroup` + `FormArray`): required fields, max length `100`, valid email, non-future `HireDate`, and positive `BaseMonthlySalary`.

### 3. Progressive Payroll Calculation Engine (`IPayrollCalculator`)
- Decoupled from HTTP and EF Core; configured via `IOptions<PayrollSettings>` in `appsettings.json` (zero hard-coded rates):
  - **Gross Salary:** $\text{Base Monthly Salary} + \sum \text{Allowances}$
  - **Income Tax:** Progressive bracket slices applied to $\text{Taxable Income} = \text{Base Monthly Salary} + \sum \text{Taxable Allowances}$ (default: `0%` up to `1,500`, `10%` from `1,500` to `4,000`, `20%` above `4,000`)
  - **Social Insurance:** $\min(\text{Base Monthly Salary} \times \text{Rate}, \text{Cap})$ (default: `8%` capped at `400.00`)
  - **Net Salary:** $\text{Gross Salary} - \text{Income Tax} - \text{Social Insurance} - \sum \text{Other Deductions}$
- Explicit domain handling (`422 Unprocessable Entity` via RFC 7807 Problem Details):
  - Inactive/archived employees (`employee_inactive`)
  - Pay period prior to employee's `HireDate` (`month_before_hire_date`)
  - Exact bracket boundary values, zero allowances/deductions, and insurance cap indicator (`SocialInsuranceCapApplied`).

### 4. Modern Angular 19 Frontend
- 100% standalone components with `ChangeDetectionStrategy.OnPush` and `provideExperimentalZonelessChangeDetection()`.
- Signals-first state management (`signal()`, `computed()`, `effect()`, `rxResource`), `input()` / `output()`, and modern `@if` / `@for` / `@switch` / `@defer` control flow.
- Functional route guards (`authGuard`, `guestGuard`, `hrGuard`, `employeeResourceGuard`) and functional HTTP interceptors (`authInterceptor`, `problemDetailsInterceptor`) parsing RFC 7807 `ProblemDetails` / `ValidationProblemDetails` into toast & form alerts.
- Print-ready (`@media print`) **Monthly Payslip Breakdown View** with itemized earnings, progressive tax bracket table, insurance cap badge, and gross pay allocation bar.

### 5. Production Readiness, CI & Observability
- Global `IExceptionHandler` returning RFC 7807 `ProblemDetails` (zero scattered `try/catch` blocks).
- Structured request & application logging via **Serilog**.
- `/health` endpoint verifying SQL Server connectivity.
- Swagger/OpenAPI with JWT Bearer authorization support.
- GitHub Actions CI pipeline ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) running .NET 9 tests, Angular build + Karma tests, and Docker Compose validation.

### 6. Bilingual EN/AR (RTL) & Interactive Guided Tour
- **English (default, `ltr`) & Arabic (`rtl`):** Instant toggle (`EN | العربية`) persisted in `localStorage` and synced to `<html lang dir>`.
- **Page Guide Banner & Spotlight Tour:** Every main page includes a dismissible guide banner (**"Explain this page"** / **"اشرح هذه الصفحة"** + **"Help"** / **"مساعدة"**) launching a spotlight tour overlay highlighting key UI controls step-by-step.
- **Custom Brand Icon:** Custom SVG favicon (`frontend/public/favicon.svg`).

### 7. Enterprise HR & Payroll Suite (Specs 03–09)
- **Bulk CSV/Excel Import (`/import`, `/api/imports`):** Downloadable UTF-8 employee import template, per-row FluentValidation checks, `ImportBatch` history, and per-row CSV outcome reports.
- **Leave & Public Holidays (`/leaves`, `/api/holidays`, `/api/leaves`):** Holiday calendar plus `Annual` / `Sick` / `Unpaid` leave workflow; approving `Unpaid` leave auto-creates an `UnpaidLeave` payroll deduction (`(BaseMonthlySalary / 30) * DaysCount`).
- **Organization Master & Hierarchy (`/organization`, `/api/organization`):** Managed `Branches`, `Departments`, and `JobTitles` plus reporting org chart (`ManagerId`).
- **Employee Loans & Advances (`/loans`, `/api/loans`):** Active installment tracking (`min(MonthlyInstallment, RemainingBalance)`) deducted on monthly payslips and decremented atomically on run finalization.
- **Bank IBAN, WPS Export & Notifications (`/api/payroll-runs/{id}/export-wps`, `/api/notifications`):** Optional `BankName`, `Iban`, and `BankAccountNumber` on employees, bank transfer file download, and `NotificationLog` outbox records.
- **Documents & Company Assets (`/assets-docs`, `/api/employees/{id}/documents`, `/api/assets`):** Document expiry tracking and asset assign/return lifecycle (auto-releasing assets when archiving an employee).
- **Two-Step Payroll Review & EOSB Calculator (`/api/payroll-runs/{id}/review`, `/api/employees/{id}/eosb`):** `Draft -> Reviewed -> Finalized -> Paid` workflow plus progressive End-of-Service Benefit (EOSB) gratuity calculation.

---

## API Endpoints Reference

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/login` | Public | Authenticate user and issue JWT + refresh token |
| `POST` | `/api/auth/refresh` | Public | Rotate refresh token and issue fresh JWT |
| `POST` | `/api/auth/change-password` | Authenticated | Change current user password |
| `GET` | `/api/auth/me` | Authenticated | Return current user claims |
| `GET` | `/api/employees` | `HR` | Paginated, searchable, filterable employee directory |
| `GET` | `/api/employees/departments` | `HR` | Distinct department list for directory filters |
| `GET` | `/api/employees/{id}` | `HR` or Owner | Get employee profile with allowances & deductions |
| `POST` | `/api/employees` | `HR` | Create employee (with optional login provisioning) |
| `PUT` | `/api/employees/{id}` | `HR` | Update employee & compensation items |
| `DELETE` | `/api/employees/{id}` | `HR` | Soft-delete / archive employee (`204 No Content`) |
| `GET` | `/api/employees/{id}/payslip?month=YYYY-MM` | `HR`, `PayrollClerk`, `FinanceApprover` or Owner | Calculate itemized monthly payslip or serve frozen snapshot |
| `GET` | `/api/employees/{id}/eosb?terminationDate=YYYY-MM-DD&reason=...` | `HR`, `PayrollClerk`, `FinanceApprover` or Owner | Calculate progressive End-of-Service Benefit (EOSB) gratuity |
| `GET` | `/api/employees/{employeeId}/adjustments?month=YYYY-MM` | `HR` or Owner | List monthly Overtime / Bonus / Unpaid Leave adjustments |
| `POST` | `/api/adjustments` | `HR` | Add monthly adjustment (`201 Created`) |
| `DELETE` | `/api/adjustments/{id}` | `HR` | Delete monthly adjustment |
| `GET` | `/api/payroll-runs` | `HR`, `PayrollClerk`, `FinanceApprover` | List monthly batch payroll runs |
| `GET` | `/api/payroll-runs/{id}` | `HR`, `PayrollClerk`, `FinanceApprover` | Get payroll run detail & snapshots |
| `POST` | `/api/payroll-runs` | `HR`, `PayrollClerk` | Create or recalculate Draft payroll run |
| `POST` | `/api/payroll-runs/{id}/review` | `HR`, `PayrollClerk`, `FinanceApprover` | Transition payroll run from Draft to Reviewed |
| `POST` | `/api/payroll-runs/{id}/finalize` | `HR`, `FinanceApprover` | Freeze immutable payslip snapshots & decrement loan balances |
| `POST` | `/api/payroll-runs/{id}/mark-paid` | `HR`, `FinanceApprover` | Mark finalized payroll run as Paid & queue notifications |
| `GET` | `/api/payroll-runs/{id}/export-csv` | `HR`, `PayrollClerk`, `FinanceApprover` | Download payroll run CSV disbursement file |
| `GET` | `/api/payroll-runs/{id}/export-wps` | `HR`, `PayrollClerk`, `FinanceApprover` | Download bank-ready WPS disbursement file |
| `GET` | `/api/analytics?month=YYYY-MM` | `HR`, `PayrollClerk`, `FinanceApprover` | Executive payroll summary & department breakdown |
| `GET` / `PUT` | `/api/settings/payroll` | `HR` | View / update active tax brackets & social insurance rules |
| `GET` | `/api/audit-logs` | `HR` | Paginated compliance audit trail |
| `GET` / `POST` | `/api/imports/template`, `/api/imports/employees`, `/api/imports/{id}/report` | `HR`, `PayrollClerk` | Bulk CSV employee import, batch history & row report download |
| `GET` / `POST` / `DELETE` | `/api/holidays` | All / `HR` | Public holiday calendar management |
| `GET` / `POST` | `/api/leaves`, `/api/leaves/{id}/approve`, `/api/leaves/{id}/reject` | Authenticated / `HR`, `DepartmentManager` | Leave requests & approval workflow (syncs Unpaid Leave adjustments) |
| `GET` / `POST` / `DELETE` | `/api/organization/branches`, `departments`, `job-titles`, `chart` | Authenticated / `HR` | Organization master data & reporting org chart |
| `GET` / `POST` | `/api/loans`, `/api/loans/{id}/cancel` | Authenticated / `HR`, `PayrollClerk` | Employee loans & salary advances tracking |
| `GET` | `/api/notifications` | Authenticated | Recent payroll notification outbox logs |
| `GET` / `POST` / `DELETE` | `/api/employees/{employeeId}/documents`, `/api/documents`, `/api/assets` | Authenticated / `HR` | Employee documents and company asset assign/return lifecycle |
| `GET` | `/health` | Public | API & SQL Server health check |

---

## Seeded Test Credentials

| Role | Email | Password | Scope |
| :--- | :--- | :--- | :--- |
| **HR Admin** | `hr@payrollpro.local` | `HrAdmin@2026!` | Full access across all HR, Organization, Payroll, Settings & Audit modules |
| **Payroll Clerk** | `clerk@payrollpro.local` | `DemoRole@2026!` | Draft & Reviewed payroll runs, Bulk Import, Loans creation & Analytics |
| **Finance Approver** | `finance@payrollpro.local` | `DemoRole@2026!` | Review, Finalize, Mark Paid, CSV/WPS bank exports & Analytics |
| **Dept Manager** | `manager@payrollpro.local` | `DemoRole@2026!` | Leave approvals & department oversight |
| **Employee** | `maya.lin@payrollpro.local` | `Employee@2026!` | Self-service profile, payslip, leaves, loans & documents |
| **Employee** | `alex.rivera@payrollpro.local` | `Employee@2026!` | Self-service profile, payslip, leaves, loans & documents |

> **Seeded Edge-Case Employees:**
> - *Daniel Brooks* & *Victor Rossi* (`Inactive`) -> payslip returns `422` (`employee_inactive`).
> - *Marcus Sterling* (hired `2026-06-01`) -> requesting `2026-03` returns `422` (`month_before_hire_date`).
> - *Maya Lin* (`$6,200` base) & *Amira Hassan* (`$7,500` base) -> trigger the `$400.00` social insurance cap.
> - *Liam O'Connor* (`$1,400` base) -> falls completely in the `0%` tax-free bracket.

---

## Local CLI Development (Without Docker)

> **Note:** Both the backend (`http://localhost:5050`) and frontend (`http://localhost:4200`) must be running when using `ng serve`; otherwise Angular's dev proxy (`/api/*` -> `http://localhost:5050`) cannot reach the API.

### 1. Backend Setup & Run
Ensure SQL Server LocalDB (or SQL Server) is available, then configure `appsettings.Development.json` (from `appsettings.Development.json.template`) or .NET User Secrets:

```bash
cd backend/src/EmployeePayroll.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\mssqllocaldb;Database=EmployeePayrollDb;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "JwtSettings:SecretKey" "ReplaceWithYourOwn32PlusCharSecretKey2026!"
```

Run the API:
```bash
cd backend
dotnet run --project src/EmployeePayroll.API
```
API runs at `http://localhost:5050` (Swagger at `http://localhost:5050/swagger`).

### 2. Frontend Setup & Run
```bash
cd frontend
npm install
npm start
```
Frontend runs at `http://localhost:4200` and proxies `/api` & `/health` to `http://localhost:5050` via `frontend/proxy.conf.json`.

---

## Automated Tests (Unit & Integration)

### Backend (`xUnit` + `FluentAssertions` + `NSubstitute` + `WebApplicationFactory`)
```bash
cd backend
dotnet test
```
- **`EmployeePayroll.UnitTests` (38 tests):** Isolated tests for `Money`, `PayrollCalculator` (including loan installments & proration), `EosbCalculator`, FluentValidation rules, `EmployeeService`, and `AuthService`.
- **`EmployeePayroll.IntegrationTests` (17 tests):** Full ASP.NET Core HTTP pipeline + SQLite EF Core + JWT RBAC + RFC 7807 `ProblemDetails` + Swagger/OpenAPI + employee CRUD, payslips, enterprise workflow (bulk import, leaves, org, loans, WPS/notifications, documents/assets, two-step review, EOSB) tests.

### Frontend (`Jasmine` + `Karma` + `RouterTestingHarness`)
```bash
cd frontend
npx ng test --watch=false --browsers=ChromeHeadless
```
- **27 tests total:** Unit tests for validators, `ToastService`, `AuthService`, route guards, HTTP interceptors, `EnterpriseApiService`, `LoginComponent`, `EmployeeFormModalComponent`, and `PayslipViewComponent`, plus multi-component end-to-end routing/HTTP integration tests in `src/app/integration/payroll-flows.integration.spec.ts`.

---

## Solution & Folder Structure

```text
employee-payroll-system/
├── .dockerignore
├── .env.example
├── .gitignore
├── docker-compose.yml
├── README.md
├── ai-usage/
│   ├── README.md
│   └── decisions-log.md
├── backend/
│   ├── EmployeePayroll.sln
│   ├── src/
│   │   ├── EmployeePayroll.Domain/          # Entities, Money ValueObject, Enums, Exceptions, Interfaces (0 NuGet deps)
│   │   ├── EmployeePayroll.Application/     # PayrollCalculator, Services, DTOs, Options, FluentValidation
│   │   ├── EmployeePayroll.Infrastructure/  # EF Core DbContext, SQL Server configs, Migrations, Seeder, JWT/PBKDF2
│   │   └── EmployeePayroll.API/             # Thin Controllers, GlobalExceptionHandler (RFC 7807), Serilog, Swagger, HealthChecks
│   └── tests/
│       ├── EmployeePayroll.UnitTests/       # Isolated unit tests
│       └── EmployeePayroll.IntegrationTests/# Full HTTP + Auth + EF Core integration tests
└── frontend/
    ├── Dockerfile
    ├── nginx.conf
    ├── proxy.conf.json
    └── src/app/
        ├── core/                            # Models, Signal AuthService, API services, Guards, Functional Interceptors
        ├── shared/                          # Navbar, ToastContainer, StatusBadge, ConfirmDialog, Form Validators
        ├── features/                        # Login, Employee Directory, Employee Form Modal, Payslip Breakdown View
        └── integration/                     # End-to-end Router + Guards + Interceptors + Components integration specs
```

---

## Financial Rounding Rules & Assumptions

- **Decimal Precision:** All monetary values use C# `decimal` mapped to SQL Server `decimal(18,2)`. `float` and `double` are never used.
- **Rounding Rule:** `MidpointRounding.AwayFromZero` to 2 decimal places (`Money.StandardRounding`). Total `IncomeTax` is the sum of rounded bracket taxes so the displayed bracket table always reconciles exactly to `IncomeTax`.
- **Hire Date Month Rule:** Payslips are rejected (`422`) for months strictly prior to the employee's hire month; employees hired mid-month are eligible for that month's payslip (daily proration is on the future roadmap).
- **Soft Delete:** Deleting an employee archives the record (`IsDeleted = true`, `Status = Inactive`) while preserving audit history.
