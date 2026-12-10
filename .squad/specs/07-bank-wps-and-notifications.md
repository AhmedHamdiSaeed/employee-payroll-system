# Spec 07: Bank IBAN, WPS Disbursement Export & Notifications

## Scope
- Optional `BankName`, `Iban`, and `BankAccountNumber` fields on `Employee`.
- `GET /api/payroll-runs/{id}/export-wps` exporting bank-ready SIF/WPS disbursement file.
- `NotificationLog` outbox recording payslip/disbursement notifications when a `PayrollRun` is finalized or marked paid (`GET /api/notifications`).

## Done When Criteria
- [x] `Employee` supports `BankName`, `Iban`, `BankAccountNumber` in API & Angular form.
- [x] `/api/payroll-runs/{id}/export-wps` downloads formatted bank transfer file.
- [x] Finalizing/paying a run queues employee notifications visible in `/api/notifications`.
