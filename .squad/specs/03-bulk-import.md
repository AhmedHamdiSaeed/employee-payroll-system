# Spec 03: Bulk Data Import & Validation Center

## Scope
- Downloadable CSV/Excel-compatible templates for `Employees`.
- Upload endpoint parsing CSV rows, validating every row with `CreateEmployeeRequestValidator`, skipping/reporting invalid or duplicate rows while persisting valid rows, and storing an `ImportBatch` record with downloadable error/result report CSV.
- Angular Import Center page with template download, file upload, summary counts, and report download.

## Done When Criteria
- [x] `GET /api/imports/template` returns downloadable UTF-8 CSV template.
- [x] `POST /api/imports/employees` processes valid rows, skips invalid/duplicate rows with per-row reasons, and persists `ImportBatch`.
- [x] `GET /api/imports` & `GET /api/imports/{id}/report` expose history and downloadable per-row outcome CSV.
- [x] Angular `/import` view supports upload, live results, and EN/AR Guided Tour.
