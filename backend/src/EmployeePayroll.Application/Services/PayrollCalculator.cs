using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Payroll;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace EmployeePayroll.Application.Services;

public sealed class PayrollCalculator : IPayrollCalculator
{
    private readonly PayrollSettings _settings;
    private readonly TimeProvider _timeProvider;

    public PayrollCalculator(IOptions<PayrollSettings> options, TimeProvider? timeProvider = null)
    {
        _settings = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public PayslipDto CalculatePayslip(Employee employee, int year, int month) =>
        CalculatePayslip(employee, year, month, adjustments: null, overrideSettings: null, activeLoans: null);

    public PayslipDto CalculatePayslip(
        Employee employee,
        int year,
        int month,
        IReadOnlyList<PayrollAdjustment>? adjustments,
        PayrollSettings? overrideSettings = null,
        IReadOnlyList<EmployeeLoan>? activeLoans = null)
    {
        ArgumentNullException.ThrowIfNull(employee);

        if (year < 1900 || year > 2100)
        {
            throw new BusinessRuleException($"Invalid payroll year '{year}'.", "invalid_pay_period");
        }

        if (month < 1 || month > 12)
        {
            throw new BusinessRuleException($"Invalid payroll month '{month}'.", "invalid_pay_period");
        }

        if (employee.IsDeleted || employee.Status != EmployeeStatus.Active)
        {
            throw new BusinessRuleException(
                $"Payslips cannot be generated for inactive employee '{employee.FullName}'.",
                "employee_inactive");
        }

        var requestedMonthStart = new DateOnly(year, month, 1);
        var hireMonthStart = new DateOnly(employee.HireDate.Year, employee.HireDate.Month, 1);
        if (requestedMonthStart < hireMonthStart)
        {
            throw new BusinessRuleException(
                $"Requested pay period {year:D4}-{month:D2} is prior to employee hire date ({employee.HireDate:yyyy-MM-dd}).",
                "month_before_hire_date");
        }

        var activeSettings = overrideSettings ?? _settings;
        var currency = string.IsNullOrWhiteSpace(activeSettings.Currency)
            ? "USD"
            : activeSettings.Currency.Trim().ToUpperInvariant();

        var fullBaseSalary = Money.Of(employee.BaseMonthlySalary, currency);
        var totalDaysInMonth = DateTime.DaysInMonth(year, month);
        var isProrated = employee.HireDate.Year == year
                         && employee.HireDate.Month == month
                         && employee.HireDate.Day > 1;
        var workedDays = isProrated
            ? totalDaysInMonth - employee.HireDate.Day + 1
            : totalDaysInMonth;

        var effectiveBaseSalary = isProrated
            ? Money.Of(fullBaseSalary.Amount * (workedDays / (decimal)totalDaysInMonth), currency)
            : fullBaseSalary;

        var allowances = (employee.Allowances ?? Array.Empty<Allowance>())
            .OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .Select(a => new PayslipLineItemDto(a.Name, Money.Round(a.Amount), a.IsTaxable))
            .ToList();

        var totalAllowances = allowances.Aggregate(
            Money.Zero(currency),
            (acc, item) => acc + Money.Of(item.Amount, currency));

        var taxableAllowances = allowances
            .Where(a => a.IsTaxable)
            .Aggregate(Money.Zero(currency), (acc, item) => acc + Money.Of(item.Amount, currency));

        var periodAdjustments = adjustments ?? Array.Empty<PayrollAdjustment>();

        var adjustmentEarnings = periodAdjustments
            .Where(a => a.Type is AdjustmentType.Overtime or AdjustmentType.Bonus)
            .OrderBy(a => a.Type)
            .ThenBy(a => a.Description, StringComparer.OrdinalIgnoreCase)
            .Select(a => new PayslipLineItemDto($"{a.Type}: {a.Description}", Money.Round(a.Amount), IsTaxable: true))
            .ToList();

        var totalAdjustmentEarnings = adjustmentEarnings.Aggregate(
            Money.Zero(currency),
            (acc, item) => acc + Money.Of(item.Amount, currency));

        var adjustmentDeductions = periodAdjustments
            .Where(a => a.Type == AdjustmentType.UnpaidLeave)
            .OrderBy(a => a.Description, StringComparer.OrdinalIgnoreCase)
            .Select(a => new PayslipLineItemDto($"Unpaid Leave: {a.Description}", Money.Round(a.Amount), IsTaxable: false))
            .ToList();

        var totalAdjustmentDeductions = adjustmentDeductions.Aggregate(
            Money.Zero(currency),
            (acc, item) => acc + Money.Of(item.Amount, currency));

        var grossSalary = effectiveBaseSalary + totalAllowances + totalAdjustmentEarnings;
        var taxableIncome = effectiveBaseSalary + taxableAllowances + totalAdjustmentEarnings;

        var taxBreakdowns = CalculateProgressiveTax(taxableIncome.Amount, activeSettings.TaxBrackets);
        var incomeTax = Money.Of(taxBreakdowns.Sum(b => b.TaxAmount), currency);

        var rawSocialInsurance = effectiveBaseSalary * activeSettings.SocialInsuranceRate;
        Money socialInsurance;
        bool capApplied;

        if (activeSettings.SocialInsuranceCap.HasValue)
        {
            var cap = Money.Of(activeSettings.SocialInsuranceCap.Value, currency);
            capApplied = rawSocialInsurance > cap;
            socialInsurance = Money.Min(rawSocialInsurance, cap);
        }
        else
        {
            capApplied = false;
            socialInsurance = rawSocialInsurance;
        }

        var fixedDeductions = (employee.OtherDeductions ?? Array.Empty<OtherDeduction>())
            .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .Select(d => new PayslipLineItemDto(d.Name, Money.Round(d.Amount), IsTaxable: false))
            .ToList();

        var payPeriodStr = $"{year:D4}-{month:D2}";
        var loanDeductions = (activeLoans ?? Array.Empty<EmployeeLoan>())
            .Where(l => l.Status == LoanStatus.Active
                        && l.RemainingBalance > 0m
                        && string.CompareOrdinal(l.StartPayPeriod, payPeriodStr) <= 0)
            .OrderBy(l => l.Title, StringComparer.OrdinalIgnoreCase)
            .Select(l => new PayslipLineItemDto(
                $"Loan: {l.Title}",
                Money.Round(Math.Min(l.MonthlyInstallment, l.RemainingBalance)),
                IsTaxable: false))
            .ToList();

        var combinedOtherDeductions = fixedDeductions
            .Concat(adjustmentDeductions)
            .Concat(loanDeductions)
            .ToList();

        var totalOtherDeductions = combinedOtherDeductions.Aggregate(
            Money.Zero(currency),
            (acc, item) => acc + Money.Of(item.Amount, currency));

        var totalDeductions = incomeTax + socialInsurance + totalOtherDeductions;
        var netSalary = grossSalary - totalDeductions;

        return new PayslipDto(
            EmployeeId: employee.Id,
            EmployeeName: employee.FullName,
            EmployeeEmail: employee.Email,
            JobTitle: employee.JobTitle,
            Department: employee.Department,
            HireDate: employee.HireDate,
            PayPeriod: $"{year:D4}-{month:D2}",
            Currency: currency,
            RoundingRule: $"{Money.StandardRounding} ({Money.DecimalPlaces} decimal places)",
            BaseMonthlySalary: fullBaseSalary.Amount,
            Allowances: allowances,
            TotalAllowances: totalAllowances.Amount,
            GrossSalary: grossSalary.Amount,
            TaxableIncome: taxableIncome.Amount,
            TaxBreakdown: taxBreakdowns,
            IncomeTax: incomeTax.Amount,
            SocialInsuranceRate: activeSettings.SocialInsuranceRate,
            SocialInsuranceCap: activeSettings.SocialInsuranceCap.HasValue
                ? Money.Round(activeSettings.SocialInsuranceCap.Value)
                : null,
            SocialInsuranceCapApplied: capApplied,
            SocialInsurance: socialInsurance.Amount,
            OtherDeductions: combinedOtherDeductions,
            TotalOtherDeductions: totalOtherDeductions.Amount,
            TotalDeductions: totalDeductions.Amount,
            NetSalary: netSalary.Amount,
            GeneratedAtUtc: _timeProvider.GetUtcNow(),
            ProratedBaseSalary: effectiveBaseSalary.Amount,
            IsProrated: isProrated,
            WorkedDays: workedDays,
            TotalDaysInMonth: totalDaysInMonth,
            AdjustmentEarnings: adjustmentEarnings,
            TotalAdjustmentEarnings: totalAdjustmentEarnings.Amount,
            AdjustmentDeductions: adjustmentDeductions,
            TotalAdjustmentDeductions: totalAdjustmentDeductions.Amount,
            IsSnapshot: false);
    }

    private static IReadOnlyList<TaxBracketBreakdownDto> CalculateProgressiveTax(
        decimal taxableIncome,
        IReadOnlyCollection<TaxBracketSetting>? taxBrackets)
    {
        if (taxBrackets is null || taxBrackets.Count == 0)
        {
            return Array.Empty<TaxBracketBreakdownDto>();
        }

        var sortedBrackets = taxBrackets
            .OrderBy(b => b.UpTo ?? decimal.MaxValue)
            .ToList();

        var breakdown = new List<TaxBracketBreakdownDto>(sortedBrackets.Count);
        var previousLimit = 0m;

        foreach (var bracket in sortedBrackets)
        {
            var upperLimit = bracket.UpTo ?? decimal.MaxValue;
            var taxableInBracket = 0m;
            var taxAmount = 0m;

            if (taxableIncome > previousLimit && upperLimit > previousLimit)
            {
                taxableInBracket = Money.Round(Math.Min(taxableIncome, upperLimit) - previousLimit);
                taxAmount = Money.Round(taxableInBracket * bracket.Rate);
            }

            var label = string.IsNullOrWhiteSpace(bracket.Label)
                ? bracket.UpTo.HasValue
                    ? $"{previousLimit:N0} - {bracket.UpTo.Value:N0} ({bracket.Rate:P0})"
                    : $"Above {previousLimit:N0} ({bracket.Rate:P0})"
                : bracket.Label;

            breakdown.Add(new TaxBracketBreakdownDto(
                Label: label,
                BracketFrom: previousLimit,
                BracketTo: bracket.UpTo,
                Rate: bracket.Rate,
                TaxableAmountInBracket: taxableInBracket,
                TaxAmount: taxAmount));

            if (upperLimit > previousLimit)
            {
                previousLimit = upperLimit;
            }
        }

        return breakdown;
    }
}
