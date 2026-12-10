# Spec 06: Employee Loans & Salary Advances

## Scope
- `EmployeeLoan` entity tracking `PrincipalAmount`, `MonthlyInstallment`, `RemainingBalance`, `StartPayPeriod`, and `Status` (`Active`, `PaidOff`, `Cancelled`).
- `PayrollCalculator` deducts active loan installments (`min(MonthlyInstallment, RemainingBalance)`) for periods `>= StartPayPeriod`.
- Finalizing a `PayrollRun` decrements `RemainingBalance` and marks loans `PaidOff` when balance reaches zero.

## Done When Criteria
- [x] `GET/POST /api/loans` and `POST /api/loans/{id}/cancel` with validation (`MonthlyInstallment <= PrincipalAmount`, valid `yyyy-MM`).
- [x] `PayrollCalculator` includes active loan installment deductions cleanly on payslips.
- [x] Finalizing a `PayrollRun` updates loan balances atomically.
- [x] Angular `/loans` page manages loans and displays balances.
