namespace EmployeePayroll.Domain.Enums;

public enum PayrollRunStatus
{
    Draft = 1,
    Reviewed = 2,
    Finalized = 3,
    Paid = 4
}

public enum AdjustmentType
{
    Overtime = 1,
    Bonus = 2,
    UnpaidLeave = 3
}
