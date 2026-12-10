# Project Hand-Over Guide

## Current State
- **Git Branch:** `feat/enterprise-suite-specs-03-09` (`master` remains untouched at the previous baseline).
- **Backend:** ASP.NET Core 9 Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`) with EF Core Code-First migrations (`InitialCreate`, `AddEnterprisePayrollFeatures`, `AddEnterpriseSuiteModules`) and 55 automated tests (38 unit + 17 integration).
- **Frontend:** Angular 19 standalone zoneless Signals UI with English (default, LTR) / Arabic (RTL) switching, Spotlight Guided Tour, Page Guide Banner, Directory, Bulk Import, Leaves & Holidays, Organization, Loans, Assets & Documents, Analytics, Payroll Runs (with Review & WPS export), Payslip View (with EOSB preview), Settings, and Audit Log.
- **Containers:** `docker compose up --build` starts SQL Server 2022 (`1433`), .NET API (`5050`), and Angular/Nginx (`8080`).

## Verification Commands
- Backend Tests: `dotnet test backend/EmployeePayroll.sln` (38 UnitTests + 17 IntegrationTests)
- Frontend Build: `cd frontend && npm run build`
- Frontend Tests: `cd frontend && npx ng test --watch=false --browsers=ChromeHeadless` (27 Jasmine specs)
- Full Stack Docker: `docker compose up --build`
