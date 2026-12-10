# Spec 08: Documents, Contracts & Company Assets

## Scope
- `EmployeeDocument` metadata & expiry tracking (`Contract`, `NationalId`, `Certificate`, `Other`).
- `CompanyAsset` inventory (`Available`, `Assigned`, `Maintenance`) assignable to employees, with unreturned asset check/warning on archiving.

## Done When Criteria
- [x] `GET/POST/DELETE /api/employees/{id}/documents` manages employee documents and expiry dates.
- [x] `GET/POST /api/assets`, `POST /api/assets/{id}/assign`, and `POST /api/assets/{id}/return` track asset lifecycle.
- [x] Archiving an employee with assigned assets automatically marks them available/unassigned or records return in AuditLog (cleanly documented).
- [x] Angular `/assets-docs` (and employee documents panel) manages assets & documents.
