using System.Linq.Expressions;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Domain.Enums;
using FluentValidation;

namespace EmployeePayroll.Application.Validators;

internal static class EmployeeValidationRules
{
    public static void ConfigureEmployeeRules<T>(
        AbstractValidator<T> validator,
        TimeProvider clock,
        Expression<Func<T, string>> fullNameSelector,
        Expression<Func<T, string>> emailSelector,
        Expression<Func<T, string>> jobTitleSelector,
        Expression<Func<T, string>> departmentSelector,
        Expression<Func<T, DateOnly>> hireDateSelector,
        Expression<Func<T, decimal>> salarySelector,
        Expression<Func<T, EmployeeStatus>> statusSelector,
        Expression<Func<T, IEnumerable<AllowanceInput>?>> allowancesSelector,
        Expression<Func<T, IEnumerable<OtherDeductionInput>?>> deductionsSelector)
    {
        validator.RuleFor(fullNameSelector)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(100).WithMessage("Full name must not exceed 100 characters.");

        validator.RuleFor(emailSelector)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(256).WithMessage("Email must not exceed 256 characters.")
            .EmailAddress().WithMessage("A valid email address is required.");

        validator.RuleFor(jobTitleSelector)
            .NotEmpty().WithMessage("Job title is required.")
            .MaximumLength(100).WithMessage("Job title must not exceed 100 characters.");

        validator.RuleFor(departmentSelector)
            .NotEmpty().WithMessage("Department is required.")
            .MaximumLength(100).WithMessage("Department must not exceed 100 characters.");

        validator.RuleFor(hireDateSelector)
            .NotEmpty().WithMessage("Hire date is required.")
            .Must(date => date <= DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime))
            .WithMessage("Hire date cannot be in the future.");

        validator.RuleFor(salarySelector)
            .GreaterThan(0).WithMessage("Base monthly salary must be greater than zero.");

        validator.RuleFor(statusSelector)
            .IsInEnum().WithMessage("Employee status must be Active or Inactive.");

        validator.RuleForEach(allowancesSelector).SetValidator(new AllowanceInputValidator());
        validator.RuleForEach(deductionsSelector).SetValidator(new OtherDeductionInputValidator());
    }
}

public sealed class AllowanceInputValidator : AbstractValidator<AllowanceInput>
{
    public AllowanceInputValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Allowance name is required.")
            .MaximumLength(100).WithMessage("Allowance name must not exceed 100 characters.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Allowance amount must be greater than zero.");
    }
}

public sealed class OtherDeductionInputValidator : AbstractValidator<OtherDeductionInput>
{
    public OtherDeductionInputValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Deduction name is required.")
            .MaximumLength(100).WithMessage("Deduction name must not exceed 100 characters.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Deduction amount must be greater than zero.");
    }
}

public sealed class CreateEmployeeRequestValidator : AbstractValidator<CreateEmployeeRequest>
{
    public CreateEmployeeRequestValidator(TimeProvider? timeProvider = null)
    {
        EmployeeValidationRules.ConfigureEmployeeRules(
            this,
            timeProvider ?? TimeProvider.System,
            x => x.FullName,
            x => x.Email,
            x => x.JobTitle,
            x => x.Department,
            x => x.HireDate,
            x => x.BaseMonthlySalary,
            x => x.Status,
            x => x.Allowances,
            x => x.OtherDeductions);

        RuleFor(x => x.InitialPassword)
            .NotEmpty().WithMessage("Initial password is required when creating a login account.")
            .MinimumLength(8).WithMessage("Initial password must be at least 8 characters long.")
            .When(x => x.CreateLoginAccount);
    }
}

public sealed class UpdateEmployeeRequestValidator : AbstractValidator<UpdateEmployeeRequest>
{
    public UpdateEmployeeRequestValidator(TimeProvider? timeProvider = null)
    {
        EmployeeValidationRules.ConfigureEmployeeRules(
            this,
            timeProvider ?? TimeProvider.System,
            x => x.FullName,
            x => x.Email,
            x => x.JobTitle,
            x => x.Department,
            x => x.HireDate,
            x => x.BaseMonthlySalary,
            x => x.Status,
            x => x.Allowances,
            x => x.OtherDeductions);
    }
}
