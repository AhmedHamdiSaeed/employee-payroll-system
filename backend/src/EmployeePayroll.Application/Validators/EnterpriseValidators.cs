using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Enterprise;
using FluentValidation;

namespace EmployeePayroll.Application.Validators;

public sealed class CreatePayrollAdjustmentRequestValidator : AbstractValidator<CreatePayrollAdjustmentRequest>
{
    public CreatePayrollAdjustmentRequestValidator()
    {
        RuleFor(x => x.EmployeeId)
            .NotEmpty().WithMessage("Employee ID is required.");

        RuleFor(x => x.PayPeriod)
            .Must(PayPeriodParser.IsValidFormat)
            .WithMessage("Pay period must be in 'yyyy-MM' format (e.g., 2026-03).");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Invalid adjustment type.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(150).WithMessage("Description must not exceed 150 characters.");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero.");
    }
}

public sealed class CreatePayrollRunRequestValidator : AbstractValidator<CreatePayrollRunRequest>
{
    public CreatePayrollRunRequestValidator()
    {
        RuleFor(x => x.PayPeriod)
            .Must(PayPeriodParser.IsValidFormat)
            .WithMessage("Pay period must be in 'yyyy-MM' format (e.g., 2026-03).");
    }
}

public sealed class UpdatePayrollConfigurationRequestValidator : AbstractValidator<UpdatePayrollConfigurationRequest>
{
    public UpdatePayrollConfigurationRequestValidator()
    {
        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required.")
            .Length(3).WithMessage("Currency must be a 3-letter ISO code (e.g., USD).");

        RuleFor(x => x.SocialInsuranceRate)
            .InclusiveBetween(0m, 1m).WithMessage("Social insurance rate must be between 0 and 1 (e.g., 0.08 for 8%).");

        RuleFor(x => x.SocialInsuranceCap)
            .GreaterThan(0m).When(x => x.SocialInsuranceCap.HasValue)
            .WithMessage("Social insurance cap must be greater than zero when specified.");

        RuleFor(x => x.TaxBrackets)
            .NotEmpty().WithMessage("At least one tax bracket is required.")
            .Must(brackets => brackets is null || brackets.Count(b => !b.UpTo.HasValue) <= 1)
            .WithMessage("At most one unbounded top tax bracket (UpTo = null) is allowed.");

        RuleForEach(x => x.TaxBrackets).ChildRules(bracket =>
        {
            bracket.RuleFor(b => b.Label)
                .NotEmpty().WithMessage("Bracket label is required.")
                .MaximumLength(100);

            bracket.RuleFor(b => b.Rate)
                .InclusiveBetween(0m, 1m).WithMessage("Tax rate must be between 0 and 1.");

            bracket.RuleFor(b => b.UpTo)
                .GreaterThan(0m).When(b => b.UpTo.HasValue)
                .WithMessage("Bracket upper bound must be greater than zero.");
        });
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current password is required.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(8).WithMessage("New password must be at least 8 characters long.");
    }
}
