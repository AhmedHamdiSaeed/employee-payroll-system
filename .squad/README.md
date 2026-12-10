# Squad-Kit Harness (`.squad/`)

This repository follows the **AzmSquad/Squad-Kit** engineering workflow:

1. **Analyst (`roles/analyst.md`)** — Converts plain-text requests into structured specifications in `.squad/specs/` with explicit **"Done When"** acceptance criteria.
2. **Architect (`roles/architect.md`)** — Designs Clean Architecture boundaries, database migrations, API contracts, and frontend state patterns, logging binding rules in `.squad/decisions.md`.
3. **Builder (`roles/builder.md`)** — Implements changes across backend and frontend while keeping builds clean and writing unit & integration tests.
4. **Reviewer (`roles/reviewer.md`)** — Audits code quality, duplication, security, financial precision, and RTL/i18n parity.
5. **Tester (`roles/tester.md`)** — Validates every **"Done When"** item via `dotnet test`, `ng test`, `ng build`, and live/Docker verification.
