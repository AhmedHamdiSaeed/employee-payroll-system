namespace EmployeePayroll.Domain.Enums;

public enum PayrollRunStatus
{
    Draft = 1,
    Finalized = 2,
    Paid = 3
}

public enum AdjustmentType
{
    Overtime = 1,
    Bonus = 2,
    UnpaidLeave = 3
}
