using EmployeePayroll.Application.DTOs.Auth;
using EmployeePayroll.Application.DTOs.Employees;
using FluentValidation;

namespace EmployeePayroll.Application.Validators;

public sealed class EmployeeQueryParametersValidator : AbstractValidator<EmployeeQueryParameters>
{
    public EmployeeQueryParametersValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(1).WithMessage("Page number must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Page size must be between 1 and 100.");
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}

