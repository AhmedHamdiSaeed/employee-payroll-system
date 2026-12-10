# Project Hand-Over Guide

## Current State
- **Backend:** ASP.NET Core 9 Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`) with EF Core Code-First migrations (`InitialCreate` + `AddEnterprisePayrollFeatures`) and automated unit + integration tests.
- **Frontend:** Angular 19 standalone zoneless Signals UI with English (default, LTR) / Arabic (RTL) switching, Spotlight Guided Tour, Page Guide Banner, Directory, Analytics, Payroll Runs, Payslip View, Settings, and Audit Log.
- **Containers:** `docker compose up --build` starts SQL Server 2022 (`1433`), .NET API (`5050`), and Angular/Nginx (`8080`).

## Verification Commands
- Backend Tests: `dotnet test backend/EmployeePayroll.sln`
- Frontend Build: `cd frontend && npm run build`
- Frontend Tests: `cd frontend && npx ng test --watch=false --browsers=ChromeHeadless`
- Full Stack Docker: `docker compose up --build`
