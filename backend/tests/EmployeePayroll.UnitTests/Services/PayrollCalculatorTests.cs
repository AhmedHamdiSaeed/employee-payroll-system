using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.Services;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace EmployeePayroll.UnitTests.Services;

public sealed class PayrollCalculatorTests
{
    private static PayrollCalculator CreateCalculator(
        decimal socialInsuranceRate = 0.08m,
        decimal? socialInsuranceCap = 400.00m)
    {
        var settings = new PayrollSettings
        {
            Currency = "USD",
            SocialInsuranceRate = socialInsuranceRate,
            SocialInsuranceCap = socialInsuranceCap,
            TaxBrackets =
            [
                new TaxBracketSetting { Label = "Personal Allowance (0%)", UpTo = 1500m, Rate = 0.00m },
                new TaxBracketSetting { Label = "Standard Rate (10%)", UpTo = 4000m, Rate = 0.10m },
                new TaxBracketSetting { Label = "Upper Rate (20%)", UpTo = null, Rate = 0.20m }
            ]
        };

        return new PayrollCalculator(Options.Create(settings));
    }

    private static Employee CreateActiveEmployee(
        decimal baseSalary,
        DateOnly? hireDate = null,
        IEnumerable<Allowance>? allowances = null,
        IEnumerable<OtherDeduction>? deductions = null)
    {
        return new Employee
        {
            Id = Guid.NewGuid(),
            FullName = "Jane Doe",
            Email = "jane.doe@example.com",
            JobTitle = "Software Engineer",
            Department = "Engineering",
            HireDate = hireDate ?? new DateOnly(2024, 1, 15),
            BaseMonthlySalary = baseSalary,
            Status = EmployeeStatus.Active,
            Allowances = allowances?.ToList() ?? new List<Allowance>(),
            OtherDeductions = deductions?.ToList() ?? new List<OtherDeduction>()
        };
    }

    [Fact]
    public void CalculatePayslip_StandardCaseWithAllowancesAndDeductions_ShouldComputeExactTotals()
    {
        var calculator = CreateCalculator();
        var employee = CreateActiveEmployee(
            baseSalary: 3500m,
            allowances:
            [
                new Allowance { Id = Guid.NewGuid(), Name = "Housing", Amount = 500m, IsTaxable = true },
                new Allowance { Id = Guid.NewGuid(), Name = "Transport", Amount = 200m, IsTaxable = true }
            ],
            deductions:
            [
                new OtherDeduction { Id = Guid.NewGuid(), Name = "Health Plan", Amount = 100m }
            ]);

        var payslip = calculator.CalculatePayslip(employee, 2026, 3);

        // Gross = 3500 + 700 = 4200
        // Tax on 4200: 1500*0 + 2500*0.10 (250) + 200*0.20 (40) = 290
        // Social Insurance = min(3500 * 0.08 = 280, 400) = 280
        // Net = 4200 - 290 - 280 - 100 = 3530
        payslip.PayPeriod.Should().Be("2026-03");
        payslip.GrossSalary.Should().Be(4200.00m);
        payslip.TotalAllowances.Should().Be(700.00m);
        payslip.TaxableIncome.Should().Be(4200.00m);
        payslip.IncomeTax.Should().Be(290.00m);
        payslip.SocialInsurance.Should().Be(280.00m);
        payslip.SocialInsuranceCapApplied.Should().BeFalse();
        payslip.TotalOtherDeductions.Should().Be(100.00m);
        payslip.TotalDeductions.Should().Be(670.00m);
        payslip.NetSalary.Should().Be(3530.00m);
    }

    [Fact]
    public void CalculatePayslip_ZeroAllowancesAndZeroDeductions_ShouldSucceed()
    {
        var calculator = CreateCalculator();
        var employee = CreateActiveEmployee(baseSalary: 1200m);

        var payslip = calculator.CalculatePayslip(employee, 2026, 3);

        payslip.Allowances.Should().BeEmpty();
        payslip.OtherDeductions.Should().BeEmpty();
        payslip.TotalAllowances.Should().Be(0m);
        payslip.TotalOtherDeductions.Should().Be(0m);
        payslip.GrossSalary.Should().Be(1200.00m);
        payslip.IncomeTax.Should().Be(0.00m);
        payslip.SocialInsurance.Should().Be(96.00m); // 1200 * 0.08
        payslip.NetSalary.Should().Be(1104.00m);
    }

    [Theory]
    [InlineData(1500.00, 0.00)]
    [InlineData(4000.00, 250.00)]
    [InlineData(4000.10, 250.02)]
    public void CalculatePayslip_ExactTaxBracketBoundaries_ShouldApplyProgressiveRatesAccurately(
        decimal baseSalary,
        decimal expectedTax)
    {
        var calculator = CreateCalculator();
        var employee = CreateActiveEmployee(baseSalary: baseSalary);

        var payslip = calculator.CalculatePayslip(employee, 2026, 3);

        payslip.IncomeTax.Should().Be(expectedTax);
    }

    [Fact]
    public void CalculatePayslip_SalaryExceedingSocialInsuranceCap_ShouldClampToCap()
    {
        var calculator = CreateCalculator(socialInsuranceRate: 0.08m, socialInsuranceCap: 400.00m);
        var employee = CreateActiveEmployee(baseSalary: 7500m); // 7500 * 0.08 = 600 > 400

        var payslip = calculator.CalculatePayslip(employee, 2026, 3);

        payslip.SocialInsurance.Should().Be(400.00m);
        payslip.SocialInsuranceCapApplied.Should().BeTrue();
    }

    [Fact]
    public void CalculatePayslip_SalaryHittingExactSocialInsuranceCap_ShouldNotMarkCapExceeded()
    {
        var calculator = CreateCalculator(socialInsuranceRate: 0.08m, socialInsuranceCap: 400.00m);
        var employee = CreateActiveEmployee(baseSalary: 5000m); // 5000 * 0.08 = 400 == 400

        var payslip = calculator.CalculatePayslip(employee, 2026, 3);

        payslip.SocialInsurance.Should().Be(400.00m);
        payslip.SocialInsuranceCapApplied.Should().BeFalse();
    }

    [Fact]
    public void CalculatePayslip_WithoutSocialInsuranceCap_ShouldUseUncappedPercentage()
    {
        var calculator = CreateCalculator(socialInsuranceRate: 0.08m, socialInsuranceCap: null);
        var employee = CreateActiveEmployee(baseSalary: 7500m);

        var payslip = calculator.CalculatePayslip(employee, 2026, 3);

        payslip.SocialInsurance.Should().Be(600.00m);
        payslip.SocialInsuranceCapApplied.Should().BeFalse();
    }

    [Fact]
    public void CalculatePayslip_RoundingEdgeCases_ShouldUseMidpointAwayFromZero()
    {
        var calculator = CreateCalculator(socialInsuranceRate: 0.08m, socialInsuranceCap: 400.00m);
        // Base = 1500.55:
        // Taxable in 10% bracket = 0.55 -> 0.55 * 0.10 = 0.055 -> rounds AwayFromZero to 0.06
        // Social insurance = 1500.55 * 0.08 = 120.044 -> rounds to 120.04
        var employee = CreateActiveEmployee(baseSalary: 1500.55m);

        var payslip = calculator.CalculatePayslip(employee, 2026, 3);

        payslip.IncomeTax.Should().Be(0.06m);
        payslip.SocialInsurance.Should().Be(120.04m);
        payslip.NetSalary.Should().Be(1380.45m);
    }

    [Fact]
    public void CalculatePayslip_NonTaxableAllowance_ShouldIncreaseGrossWithoutIncreasingTaxableIncome()
    {
        var calculator = CreateCalculator();
        var employee = CreateActiveEmployee(
            baseSalary: 1500m,
            allowances:
            [
                new Allowance { Id = Guid.NewGuid(), Name = "Equipment Reimbursement", Amount = 500m, IsTaxable = false }
            ]);

        var payslip = calculator.CalculatePayslip(employee, 2026, 3);

        payslip.GrossSalary.Should().Be(2000.00m);
        payslip.TaxableIncome.Should().Be(1500.00m);
        payslip.IncomeTax.Should().Be(0.00m);
    }

    [Fact]
    public void CalculatePayslip_InactiveEmployee_ShouldThrowBusinessRuleException()
    {
        var calculator = CreateCalculator();
        var employee = CreateActiveEmployee(baseSalary: 3000m);
        employee.Status = EmployeeStatus.Inactive;

        var action = () => calculator.CalculatePayslip(employee, 2026, 3);

        action.Should().Throw<BusinessRuleException>()
            .Which.Code.Should().Be("employee_inactive");
    }

    [Fact]
    public void CalculatePayslip_MonthPriorToHireDate_ShouldThrowBusinessRuleException()
    {
        var calculator = CreateCalculator();
        var employee = CreateActiveEmployee(baseSalary: 3000m, hireDate: new DateOnly(2026, 4, 1));

        var action = () => calculator.CalculatePayslip(employee, 2026, 3);

        action.Should().Throw<BusinessRuleException>()
            .Which.Code.Should().Be("month_before_hire_date");
    }

    [Fact]
    public void CalculatePayslip_SameMonthAsHireDate_ShouldSucceed()
    {
        var calculator = CreateCalculator();
        var employee = CreateActiveEmployee(baseSalary: 3000m, hireDate: new DateOnly(2026, 3, 20));

        var payslip = calculator.CalculatePayslip(employee, 2026, 3);

        payslip.PayPeriod.Should().Be("2026-03");
        payslip.NetSalary.Should().BeGreaterThan(0m);
        payslip.IsProrated.Should().BeTrue();
        payslip.WorkedDays.Should().Be(12); // March 20..31 inclusive = 12 of 31 days
        payslip.TotalDaysInMonth.Should().Be(31);
        payslip.ProratedBaseSalary.Should().Be(1161.29m); // 3000 * 12 / 31 = 1161.2903 -> 1161.29
    }

    [Fact]
    public void CalculatePayslip_WithOvertimeBonusAndUnpaidLeaveAdjustments_ShouldIncludeInTotals()
    {
        var calculator = CreateCalculator();
        var employee = CreateActiveEmployee(baseSalary: 3000m, hireDate: new DateOnly(2024, 1, 1));
        var adjustments = new List<PayrollAdjustment>
        {
            new() { Id = Guid.NewGuid(), EmployeeId = employee.Id, PayPeriod = "2026-03", Type = AdjustmentType.Overtime, Description = "Weekend deploy", Amount = 400m },
            new() { Id = Guid.NewGuid(), EmployeeId = employee.Id, PayPeriod = "2026-03", Type = AdjustmentType.Bonus, Description = "Spot bonus", Amount = 600m },
            new() { Id = Guid.NewGuid(), EmployeeId = employee.Id, PayPeriod = "2026-03", Type = AdjustmentType.UnpaidLeave, Description = "1 day off", Amount = 150m }
        };

        var payslip = calculator.CalculatePayslip(employee, 2026, 3, adjustments);

        // Effective base = 3000 (not prorated), adjustment earnings = 1000 => Gross = 4000
        // Tax on 4000 = 250; SI = 3000 * 0.08 = 240; UnpaidLeave = 150 => Net = 4000 - 250 - 240 - 150 = 3360
        payslip.IsProrated.Should().BeFalse();
        payslip.TotalAdjustmentEarnings.Should().Be(1000.00m);
        payslip.TotalAdjustmentDeductions.Should().Be(150.00m);
        payslip.GrossSalary.Should().Be(4000.00m);
        payslip.IncomeTax.Should().Be(250.00m);
        payslip.SocialInsurance.Should().Be(240.00m);
        payslip.NetSalary.Should().Be(3360.00m);
    }

    [Fact]
    public void CalculatePayslip_WithActiveLoans_ShouldDeductCappedAtRemainingBalance()
    {
        var calculator = CreateCalculator();
        var employee = CreateActiveEmployee(baseSalary: 1500m, hireDate: new DateOnly(2024, 1, 1));
        var loans = new List<EmployeeLoan>
        {
            new()
            {
                Id = Guid.NewGuid(),
                EmployeeId = employee.Id,
                Title = "Salary Advance",
                PrincipalAmount = 1000m,
                MonthlyInstallment = 300m,
                RemainingBalance = 120m, // less than monthly installment!
                StartPayPeriod = "2026-01",
                Status = LoanStatus.Active
            },
            new()
            {
                Id = Guid.NewGuid(),
                EmployeeId = employee.Id,
                Title = "Future Loan",
                PrincipalAmount = 500m,
                MonthlyInstallment = 100m,
                RemainingBalance = 500m,
                StartPayPeriod = "2026-05", // starts after 2026-03
                Status = LoanStatus.Active
            }
        };

        var payslip = calculator.CalculatePayslip(employee, 2026, 3, null, null, loans);

        // Base 1500 -> Tax 0, SI 120, Loan 120 -> Net = 1260
        payslip.TotalOtherDeductions.Should().Be(120.00m);
        payslip.OtherDeductions.Should().ContainSingle(d => d.Name == "Loan: Salary Advance" && d.Amount == 120.00m);
        payslip.NetSalary.Should().Be(1260.00m);
    }
}

