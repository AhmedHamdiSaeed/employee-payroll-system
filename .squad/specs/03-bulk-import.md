# Spec 03: Bulk Data Import, Excel Template, Hangfire & SignalR

## Scope
- Styled Excel (`.xlsx` using `ClosedXML`) download template matching enterprise HR design:
  - Pale yellow instruction banner row(s) with formatting/lookup guidance.
  - Light-blue header row (`#D9E1F2`) with rich-text **red `*`** markers on all required fields (`FullName *`, `Email *`, `JobTitle *`, `Department *`, `HireDate *`, `BaseMonthlySalary *`, `Status *`) plus optional columns (`Branch`, `ManagerEmail`, `BankName`, `Iban`, `BankAccountNumber`).
  - Excel column dropdown/data validations backed by a `Lookups` sheet.
  - Sample 1,000-employee realistic Excel dataset generator (`samples/employees-sample-1000.xlsx` & downloadable from UI/API).
- Full column-by-column validation on `.xlsx` or `.csv` upload (`FullName`, `Email`, `JobTitle`, `Department`, `HireDate`, `BaseMonthlySalary`, `Status`, `Branch`, `ManagerEmail`, `BankName`, `Iban`, `BankAccountNumber`), preloading lookup caches for fast 1,000+ row batch processing.
- Asynchronous background processing via **Hangfire** (`202 Accepted`, `ImportBatchStatus`: `Queued -> Processing -> Completed | Failed`), persisting `ImportBatch`, `AuditLog`, and `NotificationLog`.
- Real-time **SignalR** notifications (`/hubs/imports`) pushing live progress & completion messages to the Angular `/import` view, alongside an immediate queued confirmation toast ("will send you a notification when finished").

## Done When Criteria
- [x] `GET /api/imports/template` returns a styled `.xlsx` workbook (yellow instructions banner, light-blue header with red `*` on required columns, Excel data validations & `Lookups` sheet); `?format=csv` and `?sampleRows=1000` (realistic data) are also supported.
- [x] `POST /api/imports/employees` accepts `.xlsx` and `.csv`, enqueues a **Hangfire** background job, returns `202 Accepted` (`Queued`), and displays confirmation that a notification will arrive when complete.
- [x] Background processor validates every column, resolves `Branch`/`Department`/`JobTitle`/`Manager`, persists valid rows + `ImportBatch` report, logs a `NotificationLog`, and pushes **SignalR** `ImportProgress` / `ImportCompleted` events in real time.
- [x] `GET /api/imports` & `GET /api/imports/{id}/report` expose batch status, job ID, history, and downloadable per-row outcome CSV.
- [x] Repository includes `samples/employees-sample-1000.xlsx` containing 1,000 realistic employees (no generic `Employee 1`/`Employee 2` names).
- [x] Angular `/import` view shows live SignalR status updates, completion toast notification, sample 1,000-employee download, and EN/AR Guided Tour.
