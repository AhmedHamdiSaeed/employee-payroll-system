using EmployeePayroll.Domain.Enums;

namespace EmployeePayroll.Application.DTOs.Enterprise;

// Spec 03: Bulk Import
public sealed record ImportBatchDto(
    Guid Id,
    string EntityType,
    string FileName,
    ImportBatchStatus Status,
    string? HangfireJobId,
    string? ErrorMessage,
    int TotalRows,
    int SucceededRows,
    int FailedRows,
    string UploadedByEmail,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc);

public sealed record ImportProgressNotification(
    Guid BatchId,
    string FileName,
    ImportBatchStatus Status,
    int ProcessedRows,
    int TotalRows,
    int SucceededRows,
    int FailedRows,
    string UploadedByEmail,
    string? Message);

// Spec 04: Holidays & Leave
public sealed record PublicHolidayDto(
    Guid Id,
    string Name,
    DateOnly Date,
    bool IsRecurring);

public sealed record CreateHolidayRequest(
    string Name,
    DateOnly Date,
    bool IsRecurring);

public sealed record LeaveRequestDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    LeaveType LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    int DaysCount,
    string Reason,
    LeaveStatus Status,
    string? ReviewedByEmail,
    DateTimeOffset? ReviewedAtUtc,
    DateTimeOffset CreatedAtUtc);

public sealed record CreateLeaveRequest(
    Guid EmployeeId,
    LeaveType LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason);

// Spec 05: Organization Master
public sealed record BranchDto(Guid Id, string Code, string Name, string City, string Country);
public sealed record CreateBranchRequest(string Code, string Name, string City, string Country);

public sealed record DepartmentEntityDto(Guid Id, string Code, string Name, string CostCenter);
public sealed record CreateDepartmentRequest(string Code, string Name, string CostCenter);

public sealed record JobTitleEntityDto(Guid Id, string Code, string Title);
public sealed record CreateJobTitleRequest(string Code, string Title);

public sealed record OrgChartNodeDto(
    Guid EmployeeId,
    string FullName,
    string JobTitle,
    string Department,
    Guid? ManagerId,
    IReadOnlyList<OrgChartNodeDto> DirectReports);

// Spec 06: Loans
public sealed record EmployeeLoanDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string Title,
    decimal PrincipalAmount,
    decimal MonthlyInstallment,
    decimal RemainingBalance,
    string StartPayPeriod,
    LoanStatus Status,
    DateTimeOffset CreatedAtUtc);

public sealed record CreateLoanRequest(
    Guid EmployeeId,
    string Title,
    decimal PrincipalAmount,
    decimal MonthlyInstallment,
    string StartPayPeriod);

// Spec 07: Notifications
public sealed record NotificationLogDto(
    Guid Id,
    Guid? EmployeeId,
    string RecipientEmail,
    string Subject,
    string BodyPreview,
    string Status,
    DateTimeOffset CreatedAtUtc);

// Spec 08: Documents & Assets
public sealed record EmployeeDocumentDto(
    Guid Id,
    Guid EmployeeId,
    string Title,
    DocumentCategory Category,
    string FileName,
    DateOnly? ExpiresOn,
    DateTimeOffset UploadedAtUtc);

public sealed record CreateDocumentRequest(
    Guid EmployeeId,
    string Title,
    DocumentCategory Category,
    string FileName,
    DateOnly? ExpiresOn);

public sealed record CompanyAssetDto(
    Guid Id,
    string AssetTag,
    string Name,
    string Category,
    Guid? AssignedEmployeeId,
    string? AssignedEmployeeName,
    DateTimeOffset? AssignedAtUtc,
    AssetStatus Status);

public sealed record CreateAssetRequest(
    string AssetTag,
    string Name,
    string Category);

public sealed record AssignAssetRequest(Guid EmployeeId);

// Spec 09: End-of-Service Benefit (EOSB)
public sealed record EosbCalculationDto(
    Guid EmployeeId,
    string EmployeeName,
    DateOnly HireDate,
    DateOnly TerminationDate,
    TerminationReason Reason,
    decimal BaseMonthlySalary,
    decimal YearsOfService,
    decimal FirstFiveYearsAmount,
    decimal SubsequentYearsAmount,
    decimal EntitlementMultiplier,
    decimal TotalGratuityAmount,
    string Currency);

