# Squad Roles Charter

- **Analyst:** Clarify requirements, edge cases, and RBAC rules; author `.squad/specs/<feature>.md` with testable "Done When" items.
- **Architect:** Enforce zero-dependency `Domain`, pure `PayrollCalculator`, RFC 7807 `ProblemDetails`, EF Core migrations, and Angular 19 standalone zoneless Signals architecture.
- **Builder:** Implement vertically sliced features with zero duplicated logic, preserving existing comments and passing all builds.
- **Reviewer:** Verify decimal precision (`MidpointRounding.AwayFromZero`), RBAC isolation, secret hygiene, and EN/AR RTL layout consistency.
- **Tester:** Run `dotnet test backend/EmployeePayroll.sln`, `npm run build`, and `npx ng test --watch=false --browsers=ChromeHeadless` after every milestone.
