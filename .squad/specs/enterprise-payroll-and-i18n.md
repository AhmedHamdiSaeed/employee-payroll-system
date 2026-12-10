# Feature Spec: Enterprise Payroll Suite, Interactive Guided Tour & Bilingual EN/AR Support

## Scope
1. **Monthly Payroll Runs & Immutable Payslip Snapshots** (`Draft` -> `Finalized` -> `Paid`).
2. **Mid-Month Hire Proration & Per-Period Adjustments** (Overtime, Bonus, Unpaid Leave).
3. **HR Analytics Dashboard & CSV Export**.
4. **Dynamic Tax & Insurance Settings UI + Audit Trail + Account Provisioning / Password Change**.
5. **Bilingual English (default) / Arabic (RTL) i18n + Spotlight Guided Tour & Page Help Banner**.

## Done When Criteria
- [ ] `PayrollRun`, `PayslipSnapshot`, `PayrollAdjustment`, `PayrollConfiguration`, and `AuditLog` entities persisted via EF Core migration `AddEnterprisePayrollFeatures`.
- [ ] `PayrollCalculator` supports mid-month calendar-day proration, per-period adjustments, and active `PayrollConfiguration` rates.
- [ ] `HR` can create/finalize/mark-paid batch payroll runs, export CSV, adjust monthly overtime/bonuses/unpaid-leave, update tax/insurance settings, and inspect audit logs.
- [ ] `HR` can optionally provision a user login when creating an employee; any authenticated user can change their password.
- [ ] Angular UI defaults to English (`ltr`), toggles cleanly to Arabic (`rtl`), replaces the default Angular favicon with a custom PayrollPro SVG icon, and displays the dismissible Page Guide Banner ("Explain this page" / "Help") + interactive Spotlight Tour overlay on every main page.
- [ ] All backend unit + integration tests (`dotnet test`) and frontend unit + integration tests (`ng test` + `ng build`) pass with 0 failures.
