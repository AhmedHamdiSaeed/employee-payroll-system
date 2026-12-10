using EmployeePayroll.Application.Common;
using EmployeePayroll.Domain.Enums;

namespace EmployeePayroll.Application.DTOs.Enterprise;

public sealed record PayrollAdjustmentDto(
    Guid Id,
    Guid EmployeeId,
    string PayPeriod,
    AdjustmentType Type,
    string Description,
    decimal Amount,
    DateTimeOffset CreatedAtUtc);

public sealed record CreatePayrollAdjustmentRequest(
    Guid EmployeeId,
    string PayPeriod,
    AdjustmentType Type,
    string Description,
    decimal Amount);

public sealed record PayslipSnapshotSummaryDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string EmployeeEmail,
    string Department,
    string JobTitle,
    bool IsProrated,
    decimal BaseMonthlySalary,
    decimal ProratedBaseSalary,
    decimal TotalAllowances,
    decimal TotalAdjustmentEarnings,
    decimal GrossSalary,
    decimal IncomeTax,
    decimal SocialInsurance,
    decimal TotalOtherDeductions,
    decimal NetSalary);

public sealed record PayrollRunSummaryDto(
    Guid Id,
    string PayPeriod,
    PayrollRunStatus Status,
    int EmployeeCount,
    decimal TotalGross,
    decimal TotalIncomeTax,
    decimal TotalSocialInsurance,
    decimal TotalOtherDeductions,
    decimal TotalNet,
    string CreatedByEmail,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? FinalizedAtUtc,
    DateTimeOffset? PaidAtUtc);

public sealed record PayrollRunDto(
    Guid Id,
    string PayPeriod,
    PayrollRunStatus Status,
    int EmployeeCount,
    decimal TotalGross,
    decimal TotalIncomeTax,
    decimal TotalSocialInsurance,
    decimal TotalOtherDeductions,
    decimal TotalNet,
    string CreatedByEmail,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? FinalizedAtUtc,
    DateTimeOffset? PaidAtUtc,
    IReadOnlyList<PayslipSnapshotSummaryDto> Snapshots);

public sealed record CreatePayrollRunRequest(string PayPeriod);

public sealed record PayrollConfigurationDto(
    Guid Id,
    string Currency,
    decimal SocialInsuranceRate,
    decimal? SocialInsuranceCap,
    IReadOnlyList<TaxBracketSetting> TaxBrackets,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset UpdatedAtUtc,
    string UpdatedByEmail);

public sealed record UpdatePayrollConfigurationRequest(
    string Currency,
    decimal SocialInsuranceRate,
    decimal? SocialInsuranceCap,
    IReadOnlyList<TaxBracketSetting> TaxBrackets);

public sealed record DepartmentPayrollBreakdownDto(
    string Department,
    int EmployeeCount,
    decimal TotalGross,
    decimal TotalNet,
    decimal TotalTax,
    decimal TotalSocialInsurance);

public sealed record PayrollAnalyticsDto(
    string PayPeriod,
    string Currency,
    bool FromFinalizedRun,
    int ActiveEmployees,
    int InactiveEmployees,
    decimal TotalGrossPayroll,
    decimal TotalNetPayroll,
    decimal TotalIncomeTax,
    decimal TotalSocialInsurance,
    decimal TotalOtherDeductions,
    decimal AverageNetSalary,
    IReadOnlyList<DepartmentPayrollBreakdownDto> Departments);

public sealed record AuditLogDto(
    Guid Id,
    string ActorEmail,
    string Action,
    string EntityType,
    string EntityId,
    string Summary,
    DateTimeOffset OccurredAtUtc);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword);
