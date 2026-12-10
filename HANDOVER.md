# Project Hand-Over Guide

## Current State
- **Git Branch:** `feat/full-seeding-excel-hangfire-signalr` (branched cleanly off `master`; contains full system seeding + styled Excel + Hangfire/SignalR import + 1,000-employee workbook).
- **Backend:** ASP.NET Core 9 Clean Architecture (`Domain`, `Application`, `Infrastructure`, `API`) with EF Core Code-First migrations (`InitialCreate`, `AddEnterprisePayrollFeatures`, `AddEnterpriseSuiteModules`, `AddImportBackgroundJobFields`), **Hangfire**, **SignalR** (`/hubs/imports`), **ClosedXML** Excel templates, complete startup seeding, and **57 automated tests** (40 unit + 17 integration).
- **Frontend:** Angular 19 standalone zoneless Signals UI with English (default, LTR) / Arabic (RTL) switching, `@microsoft/signalr` live import notifications, 1,000-employee `.xlsx` download, Spotlight Guided Tour, Page Guide Banner, and all HR/Payroll views.
- **Sample Data:** [`samples/employees-sample-1000.xlsx`](samples/employees-sample-1000.xlsx) ready for upload testing.
- **Containers:** `docker compose up --build` starts SQL Server 2022 (`1433`), .NET API + Hangfire (`/hangfire`) + SignalR (`5050`), and Angular/Nginx (`8080`).

## Verification Commands
- Backend Tests: `dotnet test backend/EmployeePayroll.sln` (40 UnitTests + 17 IntegrationTests)
- Frontend Build: `cd frontend && npm run build`
- Frontend Tests: `cd frontend && npx ng test --watch=false --browsers=ChromeHeadless` (27 Jasmine specs)
- Full Stack Docker: `docker compose up --build`
