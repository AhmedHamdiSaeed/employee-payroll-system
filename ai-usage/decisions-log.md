# Architectural Decisions Log

| Area | Decision | Rationale |
| :--- | :--- | :--- |
| **Financial Precision** | `decimal(18,2)` + `Money` value object with `MidpointRounding.AwayFromZero` | Avoids binary floating-point drift; guarantees line-item tax brackets sum cleanly to total `IncomeTax`. |
| **Delete Strategy** | Soft delete (`IsDeleted`, `DeletedAtUtc`, `Status = Inactive`) + filtered unique index `[IsDeleted] = 0` | Preserves auditability and avoids breaking FK references while allowing re-hiring by email later; automatically returns assigned `CompanyAssets`. |
| **Authorization** | 5-role JWT policies (`HR`, `PayrollClerk`, `FinanceApprover`, `DepartmentManager`, `Employee`) + Application resource checks | Enforces security server-side (not just UI hiding) while separating Draft preparation from Final approval. |
| **Error Contract** | `IExceptionHandler` returning RFC 7807 `ProblemDetails` / `ValidationProblemDetails` | Eliminates scattered `try/catch` blocks; provides uniform machine-readable errors consumed by Angular's `problemDetailsInterceptor`. |
| **Payroll Snapshot Freezing** | `PayrollRuns` + serialized `PayslipSnapshots` upon Finalization | Historical payslips and analytics never drift when salaries or tax/insurance settings change later. |
| **Bulk Excel & Background Jobs** | `ClosedXML` styled `.xlsx` + **Hangfire** (`202 Accepted`) + **SignalR** (`/hubs/imports`) | Gives HR clear red-`*` required headers & dropdowns, validates all columns safely for 1,000+ employees without HTTP timeouts, and sends live completion alerts. |
| **Frontend Reactivity & i18n** | Angular 19 `provideExperimentalZonelessChangeDetection()`, `OnPush`, Signals, `rxResource`, EN/AR (`RTL`) | Fast initial bundle, declarative async state, full Arabic RTL layout mirroring, and plain-language non-technical Guided Tours. |
| **Dev & Prod Parity** | Angular `proxy.conf.json` locally + Nginx `/api`, `/hubs`, `/hangfire`, `/health` reverse proxy in Docker | Identical relative URLs and WebSocket routing in both local CLI development and Docker Compose. |
