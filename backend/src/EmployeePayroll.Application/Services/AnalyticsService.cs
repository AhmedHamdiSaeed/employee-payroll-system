using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.DTOs.Payroll;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;
using EmployeePayroll.Domain.ValueObjects;

namespace EmployeePayroll.Application.Services;

public sealed class AnalyticsService : IAnalyticsService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPayrollRunRepository _runRepository;
    private readonly IPayrollAdjustmentRepository _adjustmentRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IPayrollSettingsProvider _settingsProvider;
    private readonly IPayrollCalculator _payrollCalculator;
    private readonly ICurrentUserService _currentUser;

    public AnalyticsService(
        IEmployeeRepository employeeRepository,
        IPayrollRunRepository runRepository,
        IPayrollAdjustmentRepository adjustmentRepository,
        ILoanRepository loanRepository,
        IPayrollSettingsProvider settingsProvider,
        IPayrollCalculator payrollCalculator,
        ICurrentUserService currentUser)
    {
        _employeeRepository = employeeRepository;
        _runRepository = runRepository;
        _adjustmentRepository = adjustmentRepository;
        _loanRepository = loanRepository;
        _settingsProvider = settingsProvider;
        _payrollCalculator = payrollCalculator;
        _currentUser = currentUser;
    }

    public async Task<PayrollAnalyticsDto> GetDashboardAsync(
        string month,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsPayrollOperator && !_currentUser.IsPayrollApprover)
        {
            throw new ForbiddenException("Only HR, PayrollClerk, or FinanceApprover users can view payroll analytics.");
        }

        var parsedMonth = PayPeriodParser.ParseRequiredMonth(month);
        var payPeriod = $"{parsedMonth.Year:D4}-{parsedMonth.Month:D2}";

        var allPaged = await _employeeRepository.GetPagedAsync(1, 500, null, null, null, cancellationToken);
        var activeCount = allPaged.Items.Count(e => e.Status == EmployeeStatus.Active);
        var inactiveCount = allPaged.Items.Count(e => e.Status == EmployeeStatus.Inactive);

        var run = await _runRepository.GetByPayPeriodAsync(payPeriod, includeSnapshots: true, cancellationToken);
        if (run is not null && run.Status != PayrollRunStatus.Draft && run.Snapshots.Count > 0)
        {
            var deptFromRun = run.Snapshots
                .GroupBy(s => s.Department)
                .OrderByDescending(g => g.Sum(x => x.GrossSalary))
                .Select(g => new DepartmentPayrollBreakdownDto(
                    Department: g.Key,
                    EmployeeCount: g.Count(),
                    TotalGross: Money.Round(g.Sum(x => x.GrossSalary)),
                    TotalNet: Money.Round(g.Sum(x => x.NetSalary)),
                    TotalTax: Money.Round(g.Sum(x => x.IncomeTax)),
                    TotalSocialInsurance: Money.Round(g.Sum(x => x.SocialInsurance))))
                .ToList();

            return new PayrollAnalyticsDto(
                PayPeriod: payPeriod,
                Currency: run.Snapshots.First().Currency,
                FromFinalizedRun: true,
                ActiveEmployees: activeCount,
                InactiveEmployees: inactiveCount,
                TotalGrossPayroll: run.TotalGross,
                TotalNetPayroll: run.TotalNet,
                TotalIncomeTax: run.TotalIncomeTax,
                TotalSocialInsurance: run.TotalSocialInsurance,
                TotalOtherDeductions: run.TotalOtherDeductions,
                AverageNetSalary: Money.Round(run.TotalNet / run.EmployeeCount),
                Departments: deptFromRun);
        }

        var settings = await _settingsProvider.GetEffectiveSettingsAsync(cancellationToken);
        var activeEmployees = await _employeeRepository.GetAllActiveWithDetailsAsync(cancellationToken);
        var periodAdjustments = await _adjustmentRepository.GetForPeriodAsync(payPeriod, cancellationToken);
        var activeLoans = await _loanRepository.GetActiveForPeriodAsync(null, payPeriod, cancellationToken);
        var adjustmentsByEmp = periodAdjustments
            .GroupBy(a => a.EmployeeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<PayrollAdjustment>)g.ToList());
        var loansByEmp = activeLoans
            .GroupBy(l => l.EmployeeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<EmployeeLoan>)g.ToList());

        var calculated = new List<PayslipDto>();
        foreach (var emp in activeEmployees)
        {
            if (new DateOnly(emp.HireDate.Year, emp.HireDate.Month, 1) > parsedMonth)
            {
                continue;
            }

            adjustmentsByEmp.TryGetValue(emp.Id, out var empAdjustments);
            loansByEmp.TryGetValue(emp.Id, out var empLoans);
            calculated.Add(_payrollCalculator.CalculatePayslip(
                emp,
                parsedMonth.Year,
                parsedMonth.Month,
                empAdjustments,
                settings,
                empLoans));
        }

        var deptBreakdown = calculated
            .GroupBy(s => s.Department)
            .OrderByDescending(g => g.Sum(x => x.GrossSalary))
            .Select(g => new DepartmentPayrollBreakdownDto(
                Department: g.Key,
                EmployeeCount: g.Count(),
                TotalGross: Money.Round(g.Sum(x => x.GrossSalary)),
                TotalNet: Money.Round(g.Sum(x => x.NetSalary)),
                TotalTax: Money.Round(g.Sum(x => x.IncomeTax)),
                TotalSocialInsurance: Money.Round(g.Sum(x => x.SocialInsurance))))
            .ToList();

        var totalGross = Money.Round(calculated.Sum(s => s.GrossSalary));
        var totalNet = Money.Round(calculated.Sum(s => s.NetSalary));

        return new PayrollAnalyticsDto(
            PayPeriod: payPeriod,
            Currency: settings.Currency,
            FromFinalizedRun: false,
            ActiveEmployees: activeCount,
            InactiveEmployees: inactiveCount,
            TotalGrossPayroll: totalGross,
            TotalNetPayroll: totalNet,
            TotalIncomeTax: Money.Round(calculated.Sum(s => s.IncomeTax)),
            TotalSocialInsurance: Money.Round(calculated.Sum(s => s.SocialInsurance)),
            TotalOtherDeductions: Money.Round(calculated.Sum(s => s.TotalOtherDeductions)),
            AverageNetSalary: calculated.Count > 0 ? Money.Round(totalNet / calculated.Count) : 0m,
            Departments: deptBreakdown);
    }
}
