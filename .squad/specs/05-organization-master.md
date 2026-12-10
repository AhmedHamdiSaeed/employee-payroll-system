# Spec 05: Organization Master Data & Hierarchy

## Scope
- Managed master tables for `Branches`, `Departments`, and `JobTitles`.
- Optional foreign keys (`BranchId`, `DepartmentId`, `JobTitleId`, `ManagerId`) on `Employee` while maintaining string `Department`/`JobTitle` parity.
- Org hierarchy endpoint returning reporting lines (`ManagerId` -> direct reports).

## Done When Criteria
- [x] CRUD endpoints for `/api/organization/branches`, `/api/organization/departments`, and `/api/organization/job-titles`.
- [x] `/api/organization/chart` returns employee reporting hierarchy.
- [x] Angular `/organization` page manages branches, departments, job titles, and displays the reporting tree.
