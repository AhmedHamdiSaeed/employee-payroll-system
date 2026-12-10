# AI Usage & Engineering Transparency Log

This folder documents how AI tooling was used to assist in designing, implementing, and verifying the **Employee Management & Payroll Calculation System**, alongside key architectural decisions and human verification steps.

## Workflow Summary

1. **Architecture & Boundary Design:** Defined Clean Architecture layers (`Domain`, `Application`, `Infrastructure`, `API`), explicit dependency rules (zero external packages in `Domain`), and the decoupled `IPayrollCalculator` contract.
2. **Domain & Payroll Engine Implementation:** Built `Money` value object (`MidpointRounding.AwayFromZero`), progressive tax bracket engine (`IOptions<PayrollSettings>`), social insurance cap logic, and explicit edge-case domain exceptions (`422 Unprocessable Entity`).
3. **Persistence, Auth & API:** Configured EF Core SQL Server mappings, filtered unique email index for soft-delete support, Code-First migration (`InitialCreate`), idempotent `DatabaseSeeder`, JWT RBAC (`HR` vs `Employee`), and RFC 7807 `GlobalExceptionHandler`.
4. **Modern Angular 19 Frontend:** Built zoneless-ready standalone components with `rxResource`, Signals, `input()`/`output()`, functional guards/interceptors, typed Reactive Forms, and print-ready payslip breakdown UI.
5. **Verification:** Executed `dotnet build`, `dotnet test` (33 xUnit tests), `ng build`, and `ng test` (Jasmine/Karma unit tests).

See [`decisions-log.md`](./decisions-log.md) for specific architectural trade-offs and verification records.

