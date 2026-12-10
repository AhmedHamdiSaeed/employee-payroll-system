# Feature Spec: Enterprise Payroll Suite, Interactive Guided Tour & Bilingual EN/AR Support

## Scope
1. **Monthly Payroll Runs & Immutable Payslip Snapshots** (`Draft` -> `Finalized` -> `Paid`).
2. **Mid-Month Hire Proration & Per-Period Adjustments** (Overtime, Bonus, Unpaid Leave).
3. **HR Analytics Dashboard & CSV/PDF Batch Export**.
4. **Dynamic Tax & Insurance Settings UI + Audit Trail + Account Provisioning / Refresh Tokens / Password Change**.
5. **Bilingual English (default) / Arabic (RTL) i18n + Spotlight Guided Tour & Page Help Banner + Custom SVG Favicon**.
6. **GitHub Actions CI Pipeline** (`.github/workflows/ci.yml`).

## Done When Criteria
- [x] `PayrollRun`, `PayslipSnapshot`, `PayrollAdjustment`, `PayrollConfiguration`, and `AuditLog` entities persisted via EF Core migration `AddEnterprisePayrollFeatures`.
- [x] `PayrollCalculator` supports mid-month calendar-day proration, per-period adjustments, and active `PayrollConfiguration` rates.
- [x] `HR` can create/finalize/mark-paid batch payroll runs, export CSV, batch-print PDF, adjust monthly overtime/bonuses/unpaid-leave, update tax/insurance settings, and inspect audit logs.
- [x] `HR` can optionally provision a user login when creating an employee; any authenticated user can refresh tokens and change their password.
- [x] Angular UI defaults to English (`ltr`), toggles cleanly to Arabic (`rtl`), replaces the default Angular favicon with a custom PayrollPro SVG icon, and displays the dismissible Page Guide Banner ("Explain this page" / "Help") + interactive Spotlight Tour overlay on every main page.
- [x] GitHub Actions CI workflow (`.github/workflows/ci.yml`) validates backend, frontend, and Docker Compose.
- [x] All backend unit + integration tests (`dotnet test`) and frontend unit + integration tests (`ng test` + `ng build`) pass with 0 failures.
