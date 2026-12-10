# AI Usage, Spec-Driven Development (SDD) & Engineering Transparency Log

This folder explains how AI tooling and a structured engineering workflow were used to build, verify, and maintain **PayrollPro**, in full alignment with the assessment's transparency guidelines.

---

## 1. What Is the SDD Approach (in Simple Words)?

**SDD (Spec-Driven Development)** simply means:
> **Write down clearly *what* a feature must do and *how we know it works* before writing any code.**

Instead of asking AI to "just build payroll runs" or "add bulk import" with vague prompts, every new feature goes through a tiny 3-step loop:
1. **Write a short Specification ("Spec"):** A 1-page checklist explaining the exact rules (fields, calculations, permissions, error cases, and UI screens).
2. **Build to Match the Spec:** Implement the backend, database, frontend, and automated tests directly against those checklist items.
3. **Verify & Check Off:** Only mark a checklist item `[x]` Done after real automated tests prove it passes.

---

## 2. How We Used Squad-Kit (`.squad/`) to Implement SDD

We adopted the **[AzmSquad/Squad-Kit](https://github.com/AzmSquad/Squad-Kit)** pattern directly inside [`.squad/`](../.squad/) so both human reviewers and AI sessions share one clear system:

- **Role Charters ([`.squad/roles/`](../.squad/roles/)):** Separate focus guides for **Analyst** (clear specs & Done-When criteria), **Architect** (Clean Architecture layers & boundaries), **Builder** (isolated code + unit/integration tests), **Reviewer** (code quality, no duplication, error handling), and **Tester** (end-to-end checks).
- **Feature Specs ([`.squad/specs/`](../.squad/specs/)):** Traceable specifications covering the entire project (`01-core-payroll-and-auth.md`, `enterprise-payroll-and-i18n.md`, and `03-bulk-import.md` through `09-roles-and-eosb.md`).
- **Shared Team Decisions ([`.squad/decisions.md`](../.squad/decisions.md)):** Single source of truth for non-negotiable rules (e.g., decimal precision & `MidpointRounding.AwayFromZero`, frozen finalized payslips, English default + Arabic RTL, RFC 7807 error format, plain non-technical UI guides).
- **Session Handover ([`HANDOVER.md`](../HANDOVER.md) & [`CHANGELOG.md`](../CHANGELOG.md)):** Keeps setup steps, verified test counts, and release notes accurate between sessions.

---

## 3. What Problems SDD Solved on This Project

Building a full HR & Payroll system involves sensitive math, strict permissions, and many interconnected modules. Without SDD + Squad-Kit, AI coding commonly drifts; using SDD directly solved five major issues:

1. **Stopped Requirement Drift & Forgotten Edge Cases:** Every payroll rule (tax bracket boundaries, `$400` social insurance cap, `422` errors for inactive/pre-hire employees, mid-month proration, duplicate code `409 Conflict` checks) was written as a testable Done-When item up front—nothing was skipped accidentally.
2. **Kept Numbers Consistent Everywhere:** By locking rounding (`MidpointRounding.AwayFromZero`) and formulas (such as Unpaid Leave = `BaseSalary / 30 * Days`) in specs and `.squad/decisions.md`, payslips, analytics, Excel imports, and EOSB calculators always match down to the cent.
3. **Prevented Breaking Old Features When Adding New Ones:** Adding 7 enterprise modules (Bulk Import, Leaves, Organization, Loans, WPS, Assets/Documents, Granular Roles & EOSB) was split into scoped specs on dedicated feature branches (`feat/enterprise-suite-specs-03-09`, `feat/full-seeding-excel-hangfire-signalr`, `fix/non-tech-guides-and-copy`) with regression tests guarding earlier specs.
4. **Improved User Clarity:** Spec reviews caught developer jargon in UI help popups and Excel templates—leading directly to plain HR/business guides, red `*` required markers on every Excel sheet, and the top-bar notification bell.
5. **Auditable Quality:** Every feature in code traces directly to a spec file, a migration, and passing unit + integration tests.

---

## 4. Chat Session Summary, Tools & Skills Used

### Key User Prompts & Milestones (Session Summary)
1. **Core Assessment Build:** Implemented ASP.NET Core 9 Clean Architecture backend (`Domain`, `Application`, `Infrastructure`, `API`), SQL Server EF Core migrations, JWT RBAC, RFC 7807 error handling, Angular 19 standalone UI, and unit + integration tests.
2. **One-Command Docker & Swagger:** Added `docker-compose.yml` running SQL Server 2022 + .NET API (`/swagger`, `/health`) + Angular/Nginx SPA in a single command (`docker compose up --build`), plus comprehensive `README.md`.
3. **Squad-Kit Adoption & Enterprise Modules (Specs 03–09):** Adopted `.squad/` specs/roles/decisions, added monthly Batch Payroll Runs with locked payslips, mid-month hire proration, Overtime/Bonus/Unpaid Leave adjustments, Analytics, dynamic Payroll Rules & Audit Trail, Bilingual EN (default) + AR (`RTL`), custom favicon, Interactive Guided Tours & Help dialogs, Bulk Import, Leaves & Holidays, Organization Master & Org Chart, Loans, WPS export, Assets & Documents, Granular Roles, and EOSB calculator.
4. **Full Seeding, Multi-Sheet 1,000-Employee Excel, Hangfire + SignalR & Header Bell:** Expanded `DatabaseSeeder` across all tables, built styled multi-sheet Excel templates (yellow banner, light-blue headers, red `*` required fields, `1,000` realistic employees in `samples/payrollpro-full-seed-1000.xlsx`), added background processing via Hangfire + live notifications via SignalR and a header bell icon.
5. **Data Integrity & Plain-Language Guides:** Added unique code checks + optimistic concurrency tokens (`ConcurrencyStamp` -> `409 Conflict`), and rewrote every page guide, spotlight tour step, and help modal without technical jargon.

### AI Skills & Custom Configurations Used
- **Custom Specifications & Role Charters (`.squad/`):** Driven by Squad-Kit workflow to plan, implement, review, and verify each ticket spec before completion.
- **Built-in Agent Capabilities Used:** Terminal test/migration runner (`dotnet test`, `dotnet ef`, `ng build`, `ng test`), structured file editing/search, and workspace verification—ensuring every claimed file, count, and test result was verified locally after edits.

---

## 5. AI-Generated vs. Human-Verified Breakdown

- **AI-Assisted Drafting:** Boilerplate DTOs, EF Core configurations, repository implementations, Angular component templates/styles, bilingual translation dictionaries (`EN`/`AR`), realistic dataset generator, and automated unit/integration test scaffolding.
- **Human Direction & Verification:** Architecture boundaries, business rules (tax brackets, insurance caps, EOSB tiers, unpaid leave formula, Excel visual design with red `*` required markers), concurrency/uniqueness requirements, plain-language guide review, Git branch/merge approval, and end-to-end build/test execution.

See [`decisions-log.md`](./decisions-log.md) for architectural trade-offs and external library justifications.
