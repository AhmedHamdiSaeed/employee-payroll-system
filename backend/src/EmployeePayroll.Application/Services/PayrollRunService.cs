using System.Globalization;
using System.Text;
using System.Text.Json;
using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;
using EmployeePayroll.Domain.ValueObjects;
using FluentValidation;

namespace EmployeePayroll.Application.Services;

public sealed class PayrollRunService : IPayrollRunService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPayrollRunRepository _runRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPayrollAdjustmentRepository _adjustmentRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IPayrollSettingsProvider _settingsProvider;
    private readonly IPayrollCalculator _payrollCalculator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IValidator<CreatePayrollRunRequest> _createValidator;
    private readonly TimeProvider _timeProvider;

    public PayrollRunService(
        IPayrollRunRepository runRepository,
        IEmployeeRepository employeeRepository,
        IPayrollAdjustmentRepository adjustmentRepository,
        ILoanRepository loanRepository,
        INotificationRepository notificationRepository,
        IPayrollSettingsProvider settingsProvider,
        IPayrollCalculator payrollCalculator,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditLogService auditLogService,
        IValidator<CreatePayrollRunRequest> createValidator,
        TimeProvider? timeProvider = null)
    {
        _runRepository = runRepository;
        _employeeRepository = employeeRepository;
        _adjustmentRepository = adjustmentRepository;
        _loanRepository = loanRepository;
        _notificationRepository = notificationRepository;
        _settingsProvider = settingsProvider;
        _payrollCalculator = payrollCalculator;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _createValidator = createValidator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PagedResult<PayrollRunSummaryDto>> GetPagedAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        EnsureOperatorOrApprover();
        var paged = await _runRepository.GetPagedAsync(pageNumber, pageSize, cancellationToken);
        return new PagedResult<PayrollRunSummaryDto>(
            paged.Items.Select(MapSummary).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<PagedResult<PayslipSnapshotSummaryDto>> GetSnapshotsPagedAsync(
        Guid payrollRunId,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        EnsureOperatorOrApprover();
        _ = await _runRepository.GetByIdAsync(payrollRunId, includeSnapshots: false, cancellationToken)
            ?? throw new NotFoundException($"Payroll run '{payrollRunId}' was not found.", "payroll_run_not_found");

        var paged = await _runRepository.GetSnapshotsPagedAsync(payrollRunId, pageNumber, pageSize, cancellationToken);
        return new PagedResult<PayslipSnapshotSummaryDto>(
            paged.Items.Select(MapSnapshotSummary).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<PayrollRunDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureOperatorOrApprover();
        var run = await _runRepository.GetByIdAsync(id, includeSnapshots: true, cancellationToken)
            ?? throw new NotFoundException($"Payroll run '{id}' was not found.", "payroll_run_not_found");

        return MapDetail(run);
    }

    public async Task<PayrollRunDto> CreateOrRecalculateDraftAsync(
        CreatePayrollRunRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureOperator();
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var parsedMonth = PayPeriodParser.ParseRequiredMonth(request.PayPeriod, nameof(request.PayPeriod));
        var payPeriod = $"{parsedMonth.Year:D4}-{parsedMonth.Month:D2}";

        var existingRun = await _runRepository.GetByPayPeriodAsync(payPeriod, includeSnapshots: true, cancellationToken);
        if (existingRun is not null && existingRun.Status != PayrollRunStatus.Draft)
        {
            throw new BusinessRuleException(
                $"Payroll run for '{payPeriod}' is already {existingRun.Status} and cannot be recalculated.",
                "payroll_run_locked");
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

        var eligibleEmployees = activeEmployees
            .Where(e => new DateOnly(e.HireDate.Year, e.HireDate.Month, 1) <= parsedMonth)
            .OrderBy(e => e.FullName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (eligibleEmployees.Count == 0)
        {
            throw new BusinessRuleException(
                $"No active employees are eligible for payroll in '{payPeriod}'.",
                "no_eligible_employees");
        }

        var now = _timeProvider.GetUtcNow();
        var run = existingRun ?? new PayrollRun
        {
            Id = Guid.NewGuid(),
            PayPeriod = payPeriod,
            Status = PayrollRunStatus.Draft,
            CreatedByEmail = _currentUser.Email ?? "hr@payrollpro.local",
            CreatedAtUtc = now
        };

        run.Snapshots.Clear();

        foreach (var emp in eligibleEmployees)
        {
            adjustmentsByEmp.TryGetValue(emp.Id, out var empAdjustments);
            loansByEmp.TryGetValue(emp.Id, out var empLoans);
            var slip = _payrollCalculator.CalculatePayslip(
                emp,
                parsedMonth.Year,
                parsedMonth.Month,
                empAdjustments,
                settings,
                empLoans);

            var snapshotSlip = slip with { IsSnapshot = true };

            run.Snapshots.Add(new PayslipSnapshot
            {
                Id = Guid.NewGuid(),
                PayrollRunId = run.Id,
                EmployeeId = emp.Id,
                EmployeeName = slip.EmployeeName,
                EmployeeEmail = slip.EmployeeEmail,
                Department = slip.Department,
                JobTitle = slip.JobTitle,
                PayPeriod = payPeriod,
                Currency = slip.Currency,
                BaseMonthlySalary = slip.BaseMonthlySalary,
                ProratedBaseSalary = slip.ProratedBaseSalary,
                IsProrated = slip.IsProrated,
                TotalAllowances = slip.TotalAllowances,
                TotalAdjustmentEarnings = slip.TotalAdjustmentEarnings,
                GrossSalary = slip.GrossSalary,
                IncomeTax = slip.IncomeTax,
                SocialInsurance = slip.SocialInsurance,
                TotalOtherDeductions = slip.TotalOtherDeductions,
                NetSalary = slip.NetSalary,
                PayslipJson = JsonSerializer.Serialize(snapshotSlip, JsonOptions),
                GeneratedAtUtc = now
            });
        }

        run.EmployeeCount = run.Snapshots.Count;
        run.TotalGross = Money.Round(run.Snapshots.Sum(s => s.GrossSalary));
        run.TotalIncomeTax = Money.Round(run.Snapshots.Sum(s => s.IncomeTax));
        run.TotalSocialInsurance = Money.Round(run.Snapshots.Sum(s => s.SocialInsurance));
        run.TotalOtherDeductions = Money.Round(run.Snapshots.Sum(s => s.TotalOtherDeductions));
        run.TotalNet = Money.Round(run.Snapshots.Sum(s => s.NetSalary));

        if (existingRun is null)
        {
            await _runRepository.AddAsync(run, cancellationToken);
        }

        await _auditLogService.RecordAsync(
            existingRun is null ? "PayrollRunCreated" : "PayrollRunRecalculated",
            "PayrollRun",
            run.Id.ToString(),
            $"Prepared draft payroll run for {payPeriod} ({run.EmployeeCount} employees, Net {run.TotalNet:N2}).",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapDetail(run);
    }

    public async Task<PayrollRunDto> ReviewAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureOperatorOrApprover();
        var run = await _runRepository.GetByIdAsync(id, includeSnapshots: true, cancellationToken)
            ?? throw new NotFoundException($"Payroll run '{id}' was not found.", "payroll_run_not_found");

        if (run.Status != PayrollRunStatus.Draft)
        {
            throw new BusinessRuleException(
                $"Only Draft payroll runs can be marked Reviewed (current status: {run.Status}).",
                "invalid_payroll_run_transition");
        }

        run.Status = PayrollRunStatus.Reviewed;

        await _auditLogService.RecordAsync(
            "PayrollRunReviewed",
            "PayrollRun",
            run.Id.ToString(),
            $"Reviewed payroll run for {run.PayPeriod} awaiting final finance approval.",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapDetail(run);
    }

    public async Task<PayrollRunDto> FinalizeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureApprover();
        var run = await _runRepository.GetByIdAsync(id, includeSnapshots: true, cancellationToken)
            ?? throw new NotFoundException($"Payroll run '{id}' was not found.", "payroll_run_not_found");

        if (run.Status is not (PayrollRunStatus.Draft or PayrollRunStatus.Reviewed))
        {
            throw new BusinessRuleException(
                $"Only Draft or Reviewed payroll runs can be finalized (current status: {run.Status}).",
                "invalid_payroll_run_transition");
        }

        var now = _timeProvider.GetUtcNow();
        run.Status = PayrollRunStatus.Finalized;
        run.FinalizedAtUtc = now;

        // Spec 06: Apply monthly loan installment repayments atomically on finalization
        var activeLoans = await _loanRepository.GetActiveForPeriodAsync(null, run.PayPeriod, cancellationToken);
        var snapshotEmployeeIds = run.Snapshots.Select(s => s.EmployeeId).ToHashSet();
        foreach (var loan in activeLoans.Where(l => snapshotEmployeeIds.Contains(l.EmployeeId)))
        {
            var deduction = Money.Round(Math.Min(loan.MonthlyInstallment, loan.RemainingBalance));
            loan.RemainingBalance = Money.Round(loan.RemainingBalance - deduction);
            if (loan.RemainingBalance <= 0m)
            {
                loan.RemainingBalance = 0m;
                loan.Status = LoanStatus.PaidOff;
            }
            _loanRepository.Update(loan);
        }

        // Spec 07: Queue finalized payslip notifications
        var notifications = run.Snapshots.Select(s => new NotificationLog
        {
            Id = Guid.NewGuid(),
            EmployeeId = s.EmployeeId,
            RecipientEmail = s.EmployeeEmail,
            Subject = $"Payslip Finalized for {run.PayPeriod}",
            BodyPreview = $"Your {run.PayPeriod} payslip is finalized. Net Salary: {s.NetSalary:N2} {s.Currency}.",
            Status = "Queued",
            CreatedAtUtc = now
        });
        await _notificationRepository.AddRangeAsync(notifications, cancellationToken);

        await _auditLogService.RecordAsync(
            "PayrollRunFinalized",
            "PayrollRun",
            run.Id.ToString(),
            $"Finalized payroll run for {run.PayPeriod} (Net {run.TotalNet:N2}).",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapDetail(run);
    }

    public async Task<PayrollRunDto> MarkPaidAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureApprover();
        var run = await _runRepository.GetByIdAsync(id, includeSnapshots: true, cancellationToken)
            ?? throw new NotFoundException($"Payroll run '{id}' was not found.", "payroll_run_not_found");

        if (run.Status != PayrollRunStatus.Finalized)
        {
            throw new BusinessRuleException(
                $"Only Finalized payroll runs can be marked as Paid (current status: {run.Status}).",
                "invalid_payroll_run_transition");
        }

        var now = _timeProvider.GetUtcNow();
        run.Status = PayrollRunStatus.Paid;
        run.PaidAtUtc = now;

        var notifications = run.Snapshots.Select(s => new NotificationLog
        {
            Id = Guid.NewGuid(),
            EmployeeId = s.EmployeeId,
            RecipientEmail = s.EmployeeEmail,
            Subject = $"Salary Disbursed ({run.PayPeriod})",
            BodyPreview = $"Disbursement of {s.NetSalary:N2} {s.Currency} for {run.PayPeriod} has been marked Paid.",
            Status = "Sent",
            CreatedAtUtc = now
        });
        await _notificationRepository.AddRangeAsync(notifications, cancellationToken);

        await _auditLogService.RecordAsync(
            "PayrollRunPaid",
            "PayrollRun",
            run.Id.ToString(),
            $"Marked payroll run {run.PayPeriod} as Paid.",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapDetail(run);
    }

    public async Task<(string FileName, byte[] Content)> ExportCsvAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureOperatorOrApprover();
        var run = await _runRepository.GetByIdAsync(id, includeSnapshots: true, cancellationToken)
            ?? throw new NotFoundException($"Payroll run '{id}' was not found.", "payroll_run_not_found");

        var sb = new StringBuilder();
        sb.AppendLine("EmployeeId,EmployeeName,Email,Department,JobTitle,PayPeriod,Currency,BaseSalary,ProratedBase,Allowances,AdjustmentEarnings,GrossSalary,IncomeTax,SocialInsurance,OtherDeductions,NetSalary");

        foreach (var s in run.Snapshots.OrderBy(x => x.EmployeeName, StringComparer.OrdinalIgnoreCase))
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(s.EmployeeId.ToString()),
                EscapeCsv(s.EmployeeName),
                EscapeCsv(s.EmployeeEmail),
                EscapeCsv(s.Department),
                EscapeCsv(s.JobTitle),
                EscapeCsv(s.PayPeriod),
                EscapeCsv(s.Currency),
                s.BaseMonthlySalary.ToString("F2", CultureInfo.InvariantCulture),
                s.ProratedBaseSalary.ToString("F2", CultureInfo.InvariantCulture),
                s.TotalAllowances.ToString("F2", CultureInfo.InvariantCulture),
                s.TotalAdjustmentEarnings.ToString("F2", CultureInfo.InvariantCulture),
                s.GrossSalary.ToString("F2", CultureInfo.InvariantCulture),
                s.IncomeTax.ToString("F2", CultureInfo.InvariantCulture),
                s.SocialInsurance.ToString("F2", CultureInfo.InvariantCulture),
                s.TotalOtherDeductions.ToString("F2", CultureInfo.InvariantCulture),
                s.NetSalary.ToString("F2", CultureInfo.InvariantCulture)));
        }

        return ($"payroll-{run.PayPeriod}-{run.Status.ToString().ToLowerInvariant()}.csv", Encoding.UTF8.GetBytes(sb.ToString()));
    }

    public async Task<(string FileName, byte[] Content)> ExportWpsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureOperatorOrApprover();
        var run = await _runRepository.GetByIdAsync(id, includeSnapshots: true, cancellationToken)
            ?? throw new NotFoundException($"Payroll run '{id}' was not found.", "payroll_run_not_found");

        var employees = await _employeeRepository.GetAllActiveWithDetailsAsync(cancellationToken);
        var bankLookup = employees.ToDictionary(e => e.Id);

        var sb = new StringBuilder();
        sb.AppendLine("SCR,PAY_PERIOD,EMP_ID,EMP_NAME,BANK_NAME,IBAN,ACCOUNT_NO,CURRENCY,NET_AMOUNT");

        foreach (var s in run.Snapshots.OrderBy(x => x.EmployeeName, StringComparer.OrdinalIgnoreCase))
        {
            bankLookup.TryGetValue(s.EmployeeId, out var emp);
            sb.AppendLine(string.Join(",",
                "EDR",
                EscapeCsv(run.PayPeriod),
                EscapeCsv(s.EmployeeId.ToString()),
                EscapeCsv(s.EmployeeName),
                EscapeCsv(emp?.BankName ?? "UNSPECIFIED"),
                EscapeCsv(emp?.Iban ?? "N/A"),
                EscapeCsv(emp?.BankAccountNumber ?? "N/A"),
                EscapeCsv(s.Currency),
                s.NetSalary.ToString("F2", CultureInfo.InvariantCulture)));
        }

        sb.AppendLine($"FTR,{run.PayPeriod},{run.EmployeeCount},{run.TotalNet.ToString("F2", CultureInfo.InvariantCulture)}");

        return ($"wps-{run.PayPeriod}.sif.csv", Encoding.UTF8.GetBytes(sb.ToString()));
    }

    private void EnsureOperator()
    {
        if (!_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can prepare payroll runs.");
        }
    }

    private void EnsureApprover()
    {
        if (!_currentUser.IsPayrollApprover)
        {
            throw new ForbiddenException("Only HR or FinanceApprover users can finalize or mark runs paid.");
        }
    }

    private void EnsureOperatorOrApprover()
    {
        if (!_currentUser.IsPayrollOperator && !_currentUser.IsPayrollApprover)
        {
            throw new ForbiddenException("You do not have permission to view batch payroll runs.");
        }
    }

    private static string EscapeCsv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    private static PayrollRunSummaryDto MapSummary(PayrollRun run) => new(
        run.Id,
        run.PayPeriod,
        run.Status,
        run.EmployeeCount,
        run.TotalGross,
        run.TotalIncomeTax,
        run.TotalSocialInsurance,
        run.TotalOtherDeductions,
        run.TotalNet,
        run.CreatedByEmail,
        run.CreatedAtUtc,
        run.FinalizedAtUtc,
        run.PaidAtUtc);

    private static PayrollRunDto MapDetail(PayrollRun run) => new(
        run.Id,
        run.PayPeriod,
        run.Status,
        run.EmployeeCount,
        run.TotalGross,
        run.TotalIncomeTax,
        run.TotalSocialInsurance,
        run.TotalOtherDeductions,
        run.TotalNet,
        run.CreatedByEmail,
        run.CreatedAtUtc,
        run.FinalizedAtUtc,
        run.PaidAtUtc,
        run.Snapshots
            .OrderBy(s => s.EmployeeName, StringComparer.OrdinalIgnoreCase)
            .Select(MapSnapshotSummary)
            .ToList());

    private static PayslipSnapshotSummaryDto MapSnapshotSummary(PayslipSnapshot s) => new(
        s.Id,
        s.EmployeeId,
        s.EmployeeName,
        s.EmployeeEmail,
        s.Department,
        s.JobTitle,
        s.IsProrated,
        s.BaseMonthlySalary,
        s.ProratedBaseSalary,
        s.TotalAllowances,
        s.TotalAdjustmentEarnings,
        s.GrossSalary,
        s.IncomeTax,
        s.SocialInsurance,
        s.TotalOtherDeductions,
        s.NetSalary);
}
