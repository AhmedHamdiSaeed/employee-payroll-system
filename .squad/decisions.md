# Persistent Team Decisions

1. **Financial Precision:** Always use `decimal(18,2)` and `Money.StandardRounding` (`MidpointRounding.AwayFromZero` to 2 decimal places). Never use `float` or `double`.
2. **Configuration & Snapshots:** Active payroll settings are stored in SQL Server (`PayrollConfigurations` table, seeded from `PayrollSettings` defaults on startup). Finalized `PayrollRuns` persist immutable `PayslipSnapshots` so historical payslips never drift when rates change.
3. **Proration Formula:** When an active employee's `HireDate` falls inside the requested pay month (`HireDate.Year == year && HireDate.Month == month && HireDate.Day > 1`), base monthly salary is pro-rated by calendar days: `Money.Round(BaseMonthlySalary * ((daysInMonth - HireDate.Day + 1) / (decimal)daysInMonth))`.
4. **Localization & Direction:** Default language is English (`en`, `dir="ltr"`). Switching to Arabic (`ar`, `dir="rtl"`) updates `<html lang="ar" dir="rtl">` via `I18nService` and persists in `localStorage`.
5. **Interactive Guided Tour:** Every major page renders a dismissible `PageGuideBannerComponent` ("Explain this page" / "Help") and launches `GuidedTourOverlayComponent` spotlighting `[data-tour-id]` targets step-by-step.
6. **Error Contract:** All API errors return RFC 7807 `ProblemDetails` or `ValidationProblemDetails` via `GlobalExceptionHandler`.
