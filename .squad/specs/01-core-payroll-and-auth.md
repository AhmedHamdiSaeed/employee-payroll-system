# Spec 01: Core Employee Management, Auth & Payroll Engine

## Scope
- 4-layer .NET 9 Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`).
- `Money` value object with `MidpointRounding.AwayFromZero` to 2 decimal places.
- `Employee`, `Allowance`, `OtherDeduction`, `AppUser` persisted in SQL Server with EF Core migrations and idempotent seeding.
- Progressive tax brackets + social insurance cap via `IOptions<PayrollSettings>`.
- RFC 7807 `GlobalExceptionHandler` + FluentValidation + Serilog + Swagger + `/health`.
- Angular 19 standalone zoneless frontend with Signals, `rxResource`, functional guards/interceptors, and printable Payslip UI.

## Done When Criteria
- [x] Zero external dependencies in `Domain`.
- [x] Employee CRUD with pagination, search, department/status filters, soft delete, and unique email index.
- [x] JWT RBAC (`HR` vs `Employee` resource-based isolation).
- [x] Explicit `422` handling for inactive employees and months prior to `HireDate`.
- [x] Automated unit & integration tests passing across backend and frontend.

