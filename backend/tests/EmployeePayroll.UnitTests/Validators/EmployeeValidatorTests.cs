using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.Validators;
using EmployeePayroll.Domain.Enums;
using FluentAssertions;

namespace EmployeePayroll.UnitTests.Validators;

public sealed class EmployeeValidatorTests
{
    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private static readonly FixedTimeProvider FixedClock =
        new(new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero));

    private static CreateEmployeeRequest CreateValidRequest() => new(
        FullName: "Ada Lovelace",
        Email: "ada.lovelace@example.com",
        JobTitle: "Staff Mathematician",
        Department: "Engineering",
        HireDate: new DateOnly(2026, 12, 9),
        BaseMonthlySalary: 5000.00m,
        Status: EmployeeStatus.Active,
        Allowances: [new AllowanceInput("Housing", 500m, true)],
        OtherDeductions: [new OtherDeductionInput("Health Plan", 100m)]);

    [Fact]
    public void CreateValidator_ValidRequest_ShouldPass()
    {
        var validator = new CreateEmployeeRequestValidator(FixedClock);
        var result = validator.Validate(CreateValidRequest());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void CreateValidator_EmptyRequiredFields_ShouldFailAllRequiredRules()
    {
        var validator = new CreateEmployeeRequestValidator(FixedClock);
        var request = CreateValidRequest() with
        {
            FullName = "",
            Email = "",
            JobTitle = "",
            Department = ""
        };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.FullName));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.Email));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.JobTitle));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.Department));
    }

    [Fact]
    public void CreateValidator_StringsExceeding100Characters_ShouldFail()
    {
        var validator = new CreateEmployeeRequestValidator(FixedClock);
        var over100 = new string('A', 101);
        var request = CreateValidRequest() with
        {
            FullName = over100,
            JobTitle = over100,
            Department = over100
        };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.FullName));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.JobTitle));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.Department));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("missing-domain@")]
    [InlineData("@no-local.com")]
    public void CreateValidator_InvalidEmail_ShouldFail(string invalidEmail)
    {
        var validator = new CreateEmployeeRequestValidator(FixedClock);
        var request = CreateValidRequest() with { Email = invalidEmail };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.Email));
    }

    [Fact]
    public void CreateValidator_FutureHireDate_ShouldFail()
    {
        var validator = new CreateEmployeeRequestValidator(FixedClock);
        var request = CreateValidRequest() with { HireDate = new DateOnly(2026, 12, 10) };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.HireDate));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void CreateValidator_NonPositiveSalary_ShouldFail(decimal salary)
    {
        var validator = new CreateEmployeeRequestValidator(FixedClock);
        var request = CreateValidRequest() with { BaseMonthlySalary = salary };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateEmployeeRequest.BaseMonthlySalary));
    }

    [Fact]
    public void CreateValidator_InvalidAllowanceAndDeduction_ShouldFail()
    {
        var validator = new CreateEmployeeRequestValidator(FixedClock);
        var request = CreateValidRequest() with
        {
            Allowances = [new AllowanceInput("", 0m, true)],
            OtherDeductions = [new OtherDeductionInput(new string('X', 101), -5m)]
        };

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName.StartsWith("Allowances[0]"));
        result.Errors.Should().Contain(e => e.PropertyName.StartsWith("OtherDeductions[0]"));
    }

    [Fact]
    public void UpdateValidator_FutureHireDateAndInvalidSalary_ShouldFail()
    {
        var validator = new UpdateEmployeeRequestValidator(FixedClock);
        var request = new UpdateEmployeeRequest(
            FullName: "Ada Lovelace",
            Email: "ada@example.com",
            JobTitle: "Engineer",
            Department: "Engineering",
            HireDate: new DateOnly(2027, 1, 1),
            BaseMonthlySalary: 0m,
            Status: EmployeeStatus.Active,
            Allowances: null,
            OtherDeductions: null);

        var result = validator.Validate(request);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateEmployeeRequest.HireDate));
        result.Errors.Should().Contain(e => e.PropertyName == nameof(UpdateEmployeeRequest.BaseMonthlySalary));
    }
}

