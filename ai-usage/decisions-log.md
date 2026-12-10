# Architectural Decisions Log

| Area | Decision | Rationale |
| :--- | :--- | :--- |
| **Financial Precision** | `decimal(18,2)` + `Money` value object with `MidpointRounding.AwayFromZero` | Avoids binary floating-point drift; guarantees line-item tax brackets sum cleanly to total `IncomeTax`. |
| **Delete Strategy** | Soft delete (`IsDeleted`, `DeletedAtUtc`, `Status = Inactive`) + filtered unique index `[IsDeleted] = 0` | Preserves auditability and avoids breaking FK references while allowing re-hiring by email later. |
| **Authorization** | Role checks on controllers (`[Authorize(Roles = "HR")]`) + resource-based check in `EmployeeService` | Ensures `Employee` users can only read their own profile and payslip even across direct API calls. |
| **Error Contract** | `IExceptionHandler` returning RFC 7807 `ProblemDetails` / `ValidationProblemDetails` | Eliminates scattered `try/catch` blocks; provides uniform machine-readable errors consumed by Angular's `problemDetailsInterceptor`. |
| **Frontend Reactivity** | Angular 19 `provideExperimentalZonelessChangeDetection()`, `OnPush`, Signals, and `rxResource` | Minimizes bundle footprint (~291 kB initial raw), eliminates `Zone.js` overhead, and ties async loading/error states declaratively to signals. |
| **Dev & Prod Parity** | Angular `proxy.conf.json` locally + Nginx `/api` reverse proxy in Docker | Identical `/api/...` relative URLs in both development and containerized production. |

