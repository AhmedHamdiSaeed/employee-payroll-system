namespace EmployeePayroll.Application.DTOs.Payroll;

public sealed record PayslipLineItemDto(
    string Name,
    decimal Amount,
    bool IsTaxable = true);

public sealed record TaxBracketBreakdownDto(
    string Label,
    decimal BracketFrom,
    decimal? BracketTo,
    decimal Rate,
    decimal TaxableAmountInBracket,
    decimal TaxAmount);

public sealed record PayslipDto(
    Guid EmployeeId,
    string EmployeeName,
    string EmployeeEmail,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    string PayPeriod,
    string Currency,
    string RoundingRule,
    decimal BaseMonthlySalary,
    IReadOnlyList<PayslipLineItemDto> Allowances,
    decimal TotalAllowances,
    decimal GrossSalary,
    decimal TaxableIncome,
    IReadOnlyList<TaxBracketBreakdownDto> TaxBreakdown,
    decimal IncomeTax,
    decimal SocialInsuranceRate,
    decimal? SocialInsuranceCap,
    bool SocialInsuranceCapApplied,
    decimal SocialInsurance,
    IReadOnlyList<PayslipLineItemDto> OtherDeductions,
    decimal TotalOtherDeductions,
    decimal TotalDeductions,
    decimal NetSalary,
    DateTimeOffset GeneratedAtUtc,
    decimal ProratedBaseSalary = 0m,
    bool IsProrated = false,
    int WorkedDays = 0,
    int TotalDaysInMonth = 0,
    IReadOnlyList<PayslipLineItemDto>? AdjustmentEarnings = null,
    decimal TotalAdjustmentEarnings = 0m,
    IReadOnlyList<PayslipLineItemDto>? AdjustmentDeductions = null,
    decimal TotalAdjustmentDeductions = 0m,
    bool IsSnapshot = false);
