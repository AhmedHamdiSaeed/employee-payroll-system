using System.Text.Json;
using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.DTOs.Payroll;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;
using EmployeePayroll.Domain.ValueObjects;
using FluentValidation;

namespace EmployeePayroll.Application.Services;

public sealed class EmployeeService : IEmployeeService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IPayrollRunRepository _runRepository;
    private readonly IPayrollAdjustmentRepository _adjustmentRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IPayrollSettingsProvider _settingsProvider;
    private readonly IAuditLogService _auditLogService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPayrollCalculator _payrollCalculator;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<CreateEmployeeRequest> _createValidator;
    private readonly IValidator<UpdateEmployeeRequest> _updateValidator;
    private readonly IValidator<EmployeeQueryParameters> _queryValidator;
    private readonly TimeProvider _timeProvider;

    public EmployeeService(
        IEmployeeRepository employeeRepository,
        IUserRepository userRepository,
        IPayrollRunRepository runRepository,
        IPayrollAdjustmentRepository adjustmentRepository,
        ILoanRepository loanRepository,
        IAssetRepository assetRepository,
        IPayrollSettingsProvider settingsProvider,
        IAuditLogService auditLogService,
        IPasswordHasher passwordHasher,
        IUnitOfWork unitOfWork,
        IPayrollCalculator payrollCalculator,
        ICurrentUserService currentUser,
        IValidator<CreateEmployeeRequest> createValidator,
        IValidator<UpdateEmployeeRequest> updateValidator,
        IValidator<EmployeeQueryParameters> queryValidator,
        TimeProvider? timeProvider = null)
    {
        _employeeRepository = employeeRepository;
        _userRepository = userRepository;
        _runRepository = runRepository;
        _adjustmentRepository = adjustmentRepository;
        _loanRepository = loanRepository;
        _assetRepository = assetRepository;
        _settingsProvider = settingsProvider;
        _auditLogService = auditLogService;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
        _payrollCalculator = payrollCalculator;
        _currentUser = currentUser;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _queryValidator = queryValidator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PagedResult<EmployeeDto>> GetPagedAsync(
        EmployeeQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        EnsureDirectoryReader();
        await _queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        var paged = await _employeeRepository.GetPagedAsync(
            query.PageNumber,
            query.PageSize,
            query.SearchTerm,
            query.Department,
            query.Status,
            cancellationToken);

        var items = paged.Items.Select(MapToDto).ToList();
        return new PagedResult<EmployeeDto>(items, paged.PageNumber, paged.PageSize, paged.TotalCount);
    }

    public async Task<EmployeeDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureCanAccessEmployee(id);

        var employee = await _employeeRepository.GetByIdAsync(id, includeDetails: true, cancellationToken)
            ?? throw new NotFoundException($"Employee with id '{id}' was not found.", "employee_not_found");

        return MapToDto(employee);
    }

    public async Task<EmployeeDto> CreateAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureHrRole();
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _employeeRepository.ExistsByEmailAsync(normalizedEmail, null, cancellationToken))
        {
            throw new ConflictException($"An employee with email '{normalizedEmail}' already exists.", "duplicate_email");
        }

        if (request.CreateLoginAccount && await _userRepository.ExistsByEmailAsync(normalizedEmail, cancellationToken))
        {
            throw new ConflictException($"A user login with email '{normalizedEmail}' already exists.", "duplicate_user_email");
        }

        var now = _timeProvider.GetUtcNow();
        var employeeId = Guid.NewGuid();

        var employee = new Employee
        {
            Id = employeeId,
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            JobTitle = request.JobTitle.Trim(),
            Department = request.Department.Trim(),
            HireDate = request.HireDate,
            BaseMonthlySalary = Money.Round(request.BaseMonthlySalary),
            Status = request.Status,
            CreatedAtUtc = now,
            BranchId = request.BranchId,
            DepartmentId = request.DepartmentId,
            JobTitleId = request.JobTitleId,
            ManagerId = request.ManagerId,
            BankName = request.BankName?.Trim(),
            Iban = request.Iban?.Trim(),
            BankAccountNumber = request.BankAccountNumber?.Trim(),
            Allowances = BuildAllowances(employeeId, request.Allowances),
            OtherDeductions = BuildDeductions(employeeId, request.OtherDeductions)
        };

        await _employeeRepository.AddAsync(employee, cancellationToken);

        if (request.CreateLoginAccount && !string.IsNullOrWhiteSpace(request.InitialPassword))
        {
            await _userRepository.AddAsync(new AppUser
            {
                Id = Guid.NewGuid(),
                Email = normalizedEmail,
                FullName = employee.FullName,
                PasswordHash = _passwordHasher.HashPassword(request.InitialPassword),
                Role = UserRole.Employee,
                EmployeeId = employeeId
            }, cancellationToken);
        }

        await _auditLogService.RecordAsync(
            "EmployeeCreated",
            "Employee",
            employee.Id.ToString(),
            $"Created employee '{employee.FullName}' ({employee.Department}, Base {employee.BaseMonthlySalary:N2}).",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(employee);
    }

    public async Task<EmployeeDto> UpdateAsync(
        Guid id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        EnsureHrRole();
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var employee = await _employeeRepository.GetByIdAsync(id, includeDetails: true, cancellationToken)
            ?? throw new NotFoundException($"Employee with id '{id}' was not found.", "employee_not_found");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        if (await _employeeRepository.ExistsByEmailAsync(normalizedEmail, id, cancellationToken))
        {
            throw new ConflictException($"An employee with email '{normalizedEmail}' already exists.", "duplicate_email");
        }

        var previousSalary = employee.BaseMonthlySalary;
        var previousStatus = employee.Status;

        employee.FullName = request.FullName.Trim();
        employee.Email = normalizedEmail;
        employee.JobTitle = request.JobTitle.Trim();
        employee.Department = request.Department.Trim();
        employee.HireDate = request.HireDate;
        employee.BaseMonthlySalary = Money.Round(request.BaseMonthlySalary);
        employee.Status = request.Status;
        employee.BranchId = request.BranchId;
        employee.DepartmentId = request.DepartmentId;
        employee.JobTitleId = request.JobTitleId;
        employee.ManagerId = request.ManagerId;
        employee.BankName = request.BankName?.Trim();
        employee.Iban = request.Iban?.Trim();
        employee.BankAccountNumber = request.BankAccountNumber?.Trim();
        employee.UpdatedAtUtc = _timeProvider.GetUtcNow();

        employee.Allowances.Clear();
        foreach (var allowance in BuildAllowances(employee.Id, request.Allowances))
        {
            employee.Allowances.Add(allowance);
        }

        employee.OtherDeductions.Clear();
        foreach (var deduction in BuildDeductions(employee.Id, request.OtherDeductions))
        {
            employee.OtherDeductions.Add(deduction);
        }

        _employeeRepository.Update(employee);

        await _auditLogService.RecordAsync(
            "EmployeeUpdated",
            "Employee",
            employee.Id.ToString(),
            $"Updated '{employee.FullName}' (Salary {previousSalary:N2} -> {employee.BaseMonthlySalary:N2}, Status {previousStatus} -> {employee.Status}).",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(employee);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureHrRole();

        var employee = await _employeeRepository.GetByIdAsync(id, includeDetails: false, cancellationToken)
            ?? throw new NotFoundException($"Employee with id '{id}' was not found.", "employee_not_found");

        var now = _timeProvider.GetUtcNow();
        employee.IsDeleted = true;
        employee.Status = EmployeeStatus.Inactive;
        employee.DeletedAtUtc = now;
        employee.UpdatedAtUtc = now;

        _employeeRepository.Update(employee);

        // Spec 08: Release any assigned company assets upon archival
        var assignedAssets = await _assetRepository.GetAllAsync(employee.Id, cancellationToken);
        foreach (var asset in assignedAssets)
        {
            asset.AssignedEmployeeId = null;
            asset.AssignedAtUtc = null;
            asset.Status = AssetStatus.Available;
            _assetRepository.Update(asset);
        }

        await _auditLogService.RecordAsync(
            "EmployeeArchived",
            "Employee",
            employee.Id.ToString(),
            $"Archived employee '{employee.FullName}' (released {assignedAssets.Count} assigned asset(s)).",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        EnsureDirectoryReader();
        return await _employeeRepository.GetDepartmentsAsync(cancellationToken);
    }

    public async Task<PayslipDto> GeneratePayslipAsync(
        Guid employeeId,
        string month,
        CancellationToken cancellationToken = default)
    {
        EnsureCanAccessEmployee(employeeId);

        var parsedMonth = PayPeriodParser.ParseRequiredMonth(month);
        var payPeriod = $"{parsedMonth.Year:D4}-{parsedMonth.Month:D2}";

        var snapshot = await _runRepository.GetSnapshotForEmployeeAsync(employeeId, payPeriod, cancellationToken);
        if (snapshot is not null)
        {
            var frozen = JsonSerializer.Deserialize<PayslipDto>(snapshot.PayslipJson, JsonOptions);
            if (frozen is not null)
            {
                return frozen with { IsSnapshot = true };
            }
        }

        var employee = await _employeeRepository.GetByIdAsync(employeeId, includeDetails: true, cancellationToken)
            ?? throw new NotFoundException($"Employee with id '{employeeId}' was not found.", "employee_not_found");

        var adjustments = await _adjustmentRepository.GetForEmployeePeriodAsync(employeeId, payPeriod, cancellationToken);
        var activeLoans = await _loanRepository.GetActiveForPeriodAsync(employeeId, payPeriod, cancellationToken);
        var effectiveSettings = await _settingsProvider.GetEffectiveSettingsAsync(cancellationToken);

        return _payrollCalculator.CalculatePayslip(
            employee,
            parsedMonth.Year,
            parsedMonth.Month,
            adjustments,
            effectiveSettings,
            activeLoans);
    }

    private void EnsureHrRole()
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can perform this operation.");
        }
    }

    private void EnsureDirectoryReader()
    {
        if (!_currentUser.IsHr && !_currentUser.IsPayrollOperator && !_currentUser.IsPayrollApprover && !_currentUser.IsLeaveApprover)
        {
            throw new ForbiddenException("You do not have permission to view the employee directory.");
        }
    }

    private void EnsureCanAccessEmployee(Guid targetEmployeeId)
    {
        if (_currentUser.IsHr || _currentUser.IsPayrollOperator || _currentUser.IsPayrollApprover)
        {
            return;
        }

        if (_currentUser.EmployeeId.HasValue && _currentUser.EmployeeId.Value == targetEmployeeId)
        {
            return;
        }

        throw new ForbiddenException("You can only view your own employee profile and payslips.");
    }

    private static List<Allowance> BuildAllowances(Guid employeeId, IReadOnlyList<AllowanceInput>? inputs) =>
        (inputs ?? Array.Empty<AllowanceInput>())
            .Select(a => new Allowance
            {
                Id = Guid.NewGuid(),
                EmployeeId = employeeId,
                Name = a.Name.Trim(),
                Amount = Money.Round(a.Amount),
                IsTaxable = a.IsTaxable
            })
            .ToList();

    private static List<OtherDeduction> BuildDeductions(Guid employeeId, IReadOnlyList<OtherDeductionInput>? inputs) =>
        (inputs ?? Array.Empty<OtherDeductionInput>())
            .Select(d => new OtherDeduction
            {
                Id = Guid.NewGuid(),
                EmployeeId = employeeId,
                Name = d.Name.Trim(),
                Amount = Money.Round(d.Amount)
            })
            .ToList();

    private static EmployeeDto MapToDto(Employee employee) => new(
        Id: employee.Id,
        FullName: employee.FullName,
        Email: employee.Email,
        JobTitle: employee.JobTitle,
        Department: employee.Department,
        HireDate: employee.HireDate,
        BaseMonthlySalary: employee.BaseMonthlySalary,
        Status: employee.Status,
        Allowances: employee.Allowances
            .OrderBy(a => a.Name)
            .Select(a => new AllowanceDto(a.Id, a.Name, a.Amount, a.IsTaxable))
            .ToList(),
        OtherDeductions: employee.OtherDeductions
            .OrderBy(d => d.Name)
            .Select(d => new OtherDeductionDto(d.Id, d.Name, d.Amount))
            .ToList(),
        CreatedAtUtc: employee.CreatedAtUtc,
        UpdatedAtUtc: employee.UpdatedAtUtc,
        BranchId: employee.BranchId,
        DepartmentId: employee.DepartmentId,
        JobTitleId: employee.JobTitleId,
        ManagerId: employee.ManagerId,
        BankName: employee.BankName,
        Iban: employee.Iban,
        BankAccountNumber: employee.BankAccountNumber);
}
