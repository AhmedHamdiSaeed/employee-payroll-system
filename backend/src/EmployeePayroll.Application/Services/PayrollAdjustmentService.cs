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

public sealed class PayrollAdjustmentService : IPayrollAdjustmentService
{
    private readonly IPayrollAdjustmentRepository _adjustmentRepository;
    private readonly IPayrollRunRepository _runRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IValidator<CreatePayrollAdjustmentRequest> _validator;
    private readonly TimeProvider _timeProvider;

    public PayrollAdjustmentService(
        IPayrollAdjustmentRepository adjustmentRepository,
        IPayrollRunRepository runRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditLogService auditLogService,
        IValidator<CreatePayrollAdjustmentRequest> validator,
        TimeProvider? timeProvider = null)
    {
        _adjustmentRepository = adjustmentRepository;
        _runRepository = runRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _validator = validator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PagedResult<PayrollAdjustmentDto>> GetForEmployeePeriodAsync(
        Guid employeeId,
        string month,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr && _currentUser.EmployeeId != employeeId)
        {
            throw new ForbiddenException("You can only view adjustments for your own profile.");
        }

        var parsed = PayPeriodParser.ParseRequiredMonth(month);
        var payPeriod = $"{parsed.Year:D4}-{parsed.Month:D2}";
        var paged = await _adjustmentRepository.GetPagedForEmployeePeriodAsync(
            employeeId, payPeriod, pageNumber, pageSize, cancellationToken);

        return new PagedResult<PayrollAdjustmentDto>(
            paged.Items.Select(MapToDto).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<PayrollAdjustmentDto> CreateAsync(
        CreatePayrollAdjustmentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can add monthly payroll adjustments.");
        }

        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var parsed = PayPeriodParser.ParseRequiredMonth(request.PayPeriod, nameof(request.PayPeriod));
        var payPeriod = $"{parsed.Year:D4}-{parsed.Month:D2}";

        var existingRun = await _runRepository.GetByPayPeriodAsync(payPeriod, includeSnapshots: false, cancellationToken);
        if (existingRun is not null && existingRun.Status != PayrollRunStatus.Draft)
        {
            throw new BusinessRuleException(
                $"Cannot add adjustments to '{payPeriod}' because its payroll run is {existingRun.Status}.",
                "payroll_run_locked");
        }

        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, includeDetails: false, cancellationToken)
            ?? throw new NotFoundException($"Employee '{request.EmployeeId}' was not found.", "employee_not_found");

        var adjustment = new PayrollAdjustment
        {
            Id = Guid.NewGuid(),
            EmployeeId = employee.Id,
            PayPeriod = payPeriod,
            Type = request.Type,
            Description = request.Description.Trim(),
            Amount = Money.Round(request.Amount),
            CreatedAtUtc = _timeProvider.GetUtcNow()
        };

        await _adjustmentRepository.AddAsync(adjustment, cancellationToken);
        await _auditLogService.RecordAsync(
            "AdjustmentAdded",
            "PayrollAdjustment",
            adjustment.Id.ToString(),
            $"Added {adjustment.Type} ({adjustment.Amount:N2}) for {employee.FullName} in {payPeriod}.",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(adjustment);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can delete monthly payroll adjustments.");
        }

        var adjustment = await _adjustmentRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Adjustment '{id}' was not found.", "adjustment_not_found");

        var existingRun = await _runRepository.GetByPayPeriodAsync(adjustment.PayPeriod, includeSnapshots: false, cancellationToken);
        if (existingRun is not null && existingRun.Status != PayrollRunStatus.Draft)
        {
            throw new BusinessRuleException(
                $"Cannot remove adjustments from '{adjustment.PayPeriod}' because its payroll run is {existingRun.Status}.",
                "payroll_run_locked");
        }

        _adjustmentRepository.Remove(adjustment);
        await _auditLogService.RecordAsync(
            "AdjustmentRemoved",
            "PayrollAdjustment",
            adjustment.Id.ToString(),
            $"Removed {adjustment.Type} ({adjustment.Amount:N2}) for period {adjustment.PayPeriod}.",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static PayrollAdjustmentDto MapToDto(PayrollAdjustment a) => new(
        a.Id,
        a.EmployeeId,
        a.PayPeriod,
        a.Type,
        a.Description,
        a.Amount,
        a.CreatedAtUtc);
}
