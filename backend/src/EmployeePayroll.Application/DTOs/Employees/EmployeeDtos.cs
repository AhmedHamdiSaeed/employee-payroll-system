using EmployeePayroll.Domain.Enums;

namespace EmployeePayroll.Application.DTOs.Employees;

public sealed record AllowanceDto(
    Guid Id,
    string Name,
    decimal Amount,
    bool IsTaxable);

public sealed record OtherDeductionDto(
    Guid Id,
    string Name,
    decimal Amount);

public sealed record AllowanceInput(
    string Name,
    decimal Amount,
    bool IsTaxable = true);

public sealed record OtherDeductionInput(
    string Name,
    decimal Amount);

public sealed record EmployeeDto(
    Guid Id,
    string FullName,
    string Email,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    decimal BaseMonthlySalary,
    EmployeeStatus Status,
    IReadOnlyList<AllowanceDto> Allowances,
    IReadOnlyList<OtherDeductionDto> OtherDeductions,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record CreateEmployeeRequest(
    string FullName,
    string Email,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    decimal BaseMonthlySalary,
    EmployeeStatus Status,
    IReadOnlyList<AllowanceInput>? Allowances,
    IReadOnlyList<OtherDeductionInput>? OtherDeductions,
    bool CreateLoginAccount = false,
    string? InitialPassword = null);

public sealed record UpdateEmployeeRequest(
    string FullName,
    string Email,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    decimal BaseMonthlySalary,
    EmployeeStatus Status,
    IReadOnlyList<AllowanceInput>? Allowances,
    IReadOnlyList<OtherDeductionInput>? OtherDeductions);

public sealed record EmployeeQueryParameters(
    int PageNumber = 1,
    int PageSize = 10,
    string? SearchTerm = null,
    string? Department = null,
    EmployeeStatus? Status = null);

