namespace EmployeePayroll.Domain.Enums;

public enum LeaveType
{
    Annual = 1,
    Sick = 2,
    Unpaid = 3
}

public enum LeaveStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum LoanStatus
{
    Active = 1,
    PaidOff = 2,
    Cancelled = 3
}

public enum DocumentCategory
{
    Contract = 1,
    NationalId = 2,
    Certificate = 3,
    Other = 4
}

public enum AssetStatus
{
    Available = 1,
    Assigned = 2,
    Maintenance = 3
}

public enum TerminationReason
{
    Resignation = 1,
    Termination = 2
}

public enum ImportBatchStatus
{
    Queued = 1,
    Processing = 2,
    Completed = 3,
    Failed = 4
}

