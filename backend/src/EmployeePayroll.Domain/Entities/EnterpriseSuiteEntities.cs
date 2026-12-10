using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Interfaces;

namespace EmployeePayroll.Domain.Entities;

// Spec 03: Bulk Data Import
public class ImportBatch
{
    public Guid Id { get; set; }
    public string EntityType { get; set; } = "Employees";
    public string FileName { get; set; } = string.Empty;
    public ImportBatchStatus Status { get; set; } = ImportBatchStatus.Queued;
    public string? HangfireJobId { get; set; }
    public string? ErrorMessage { get; set; }
    public byte[]? SourceFileBytes { get; set; }
    public int TotalRows { get; set; }
    public int SucceededRows { get; set; }
    public int FailedRows { get; set; }
    public string UploadedByEmail { get; set; } = string.Empty;
    public string ResultReportCsv { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
}

// Spec 04: Public Holidays & Leave Management
public class PublicHoliday
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public bool IsRecurring { get; set; }
}

public class LeaveRequest : IConcurrencyAware
{
    public Guid Id { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public LeaveType LeaveType { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int DaysCount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public string? ReviewedByEmail { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public Employee Employee { get; set; } = null!;
}

// Spec 05: Organization Master Data
public class Branch
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
}

public class DepartmentEntity
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string CostCenter { get; set; } = string.Empty;
}

public class JobTitleEntity
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
}

// Spec 06: Employee Loans & Salary Advances
public class EmployeeLoan : IConcurrencyAware
{
    public Guid Id { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal PrincipalAmount { get; set; }
    public decimal MonthlyInstallment { get; set; }
    public decimal RemainingBalance { get; set; }
    public string StartPayPeriod { get; set; } = string.Empty; // yyyy-MM
    public LoanStatus Status { get; set; } = LoanStatus.Active;
    public DateTimeOffset CreatedAtUtc { get; set; }

    public Employee Employee { get; set; } = null!;
}

// Spec 07: Notifications Outbox
public class NotificationLog
{
    public Guid Id { get; set; }
    public Guid? EmployeeId { get; set; }
    public string RecipientEmail { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string BodyPreview { get; set; } = string.Empty;
    public string Status { get; set; } = "Queued";
    public DateTimeOffset CreatedAtUtc { get; set; }
}

// Spec 08: Documents & Company Assets
public class EmployeeDocument
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DocumentCategory Category { get; set; }
    public string FileName { get; set; } = string.Empty;
    public DateOnly? ExpiresOn { get; set; }
    public DateTimeOffset UploadedAtUtc { get; set; }

    public Employee Employee { get; set; } = null!;
}

public class CompanyAsset : IConcurrencyAware
{
    public Guid Id { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
    public string AssetTag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public Guid? AssignedEmployeeId { get; set; }
    public DateTimeOffset? AssignedAtUtc { get; set; }
    public AssetStatus Status { get; set; } = AssetStatus.Available;

    public Employee? AssignedEmployee { get; set; }
}

