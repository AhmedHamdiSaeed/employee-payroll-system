# Spec 09: Granular Roles, Two-Step Review & EOSB Gratuity Calculator

## Scope
- Expand `UserRole` with `PayrollClerk`, `FinanceApprover`, and `DepartmentManager` alongside `HR` and `Employee` (with seeded demo credentials).
- Add `PayrollRunStatus.Reviewed` and `POST /api/payroll-runs/{id}/review` supporting `Draft -> Reviewed -> Finalized -> Paid` (while preserving `Draft -> Finalized` for `HR`/`FinanceApprover`).
- End-of-Service Benefit (EOSB / Gratuity) calculator (`GET /api/employees/{id}/eosb?terminationDate=YYYY-MM-DD&reason=Resignation|Termination`) using progressive tenure accrual:
  - First 5 years: `0.5 * BaseMonthlySalary` per year of service.
  - Beyond 5 years: `1.0 * BaseMonthlySalary` per year of service.
  - Resignation factor: `< 2 yrs = 0%`, `2..5 yrs = 1/3`, `5..10 yrs = 2/3`, `>= 10 yrs = 100%`; Termination = `100%`.

## Done When Criteria
- [x] Granular role policies enforced on Payroll Runs, Leaves, Settings, and Analytics.
- [x] `POST /api/payroll-runs/{id}/review` transitions `Draft -> Reviewed`.
- [x] `EosbCalculator` computes exact `MidpointRounding.AwayFromZero` severance with unit & integration test coverage.
- [x] Angular UI exposes Review action, EOSB Calculator panel, and quick-demo role support.
