# Spec 04: Leave, Public Holidays & Attendance Payroll Sync

## Scope
- `PublicHoliday` calendar management (fixed & recurring holidays).
- `LeaveRequest` lifecycle (`Pending` -> `Approved` / `Rejected`) for `Annual`, `Sick`, and `Unpaid` leave types.
- Approving an `Unpaid` leave request automatically calculates daily deduction `(BaseMonthlySalary / 30) * DaysCount` (rounded `AwayFromZero`) and inserts a `PayrollAdjustment` (`UnpaidLeave`) for that month.

## Done When Criteria
- [x] `GET/POST/DELETE /api/holidays` manages public holidays.
- [x] `POST /api/leaves` lets Employees submit leave for themselves (or HR for any employee) with date-range validation.
- [x] `POST /api/leaves/{id}/approve` & `/reject` enforce HR/DepartmentManager permissions and auto-create `UnpaidLeave` adjustment on approved unpaid leave.
- [x] Angular `/leaves` view shows holidays, leave requests, and one-click Approve/Reject.
