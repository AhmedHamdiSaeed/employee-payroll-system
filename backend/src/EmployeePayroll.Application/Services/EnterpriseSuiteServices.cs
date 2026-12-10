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

public sealed class LeaveAndHolidayService : ILeaveAndHolidayService
{
    private readonly IHolidayRepository _holidayRepository;
    private readonly ILeaveRequestRepository _leaveRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPayrollAdjustmentRepository _adjustmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IValidator<CreateHolidayRequest> _holidayValidator;
    private readonly IValidator<CreateLeaveRequest> _leaveValidator;
    private readonly TimeProvider _timeProvider;

    public LeaveAndHolidayService(
        IHolidayRepository holidayRepository,
        ILeaveRequestRepository leaveRepository,
        IEmployeeRepository employeeRepository,
        IPayrollAdjustmentRepository adjustmentRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditLogService auditLogService,
        IValidator<CreateHolidayRequest> holidayValidator,
        IValidator<CreateLeaveRequest> leaveValidator,
        TimeProvider? timeProvider = null)
    {
        _holidayRepository = holidayRepository;
        _leaveRepository = leaveRepository;
        _employeeRepository = employeeRepository;
        _adjustmentRepository = adjustmentRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _holidayValidator = holidayValidator;
        _leaveValidator = leaveValidator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PagedResult<PublicHolidayDto>> GetHolidaysAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var paged = await _holidayRepository.GetPagedAsync(pageNumber, pageSize, cancellationToken);
        return new PagedResult<PublicHolidayDto>(
            paged.Items.Select(h => new PublicHolidayDto(h.Id, h.Name, h.Date, h.IsRecurring)).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<PublicHolidayDto> CreateHolidayAsync(CreateHolidayRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can manage public holidays.");
        }

        await _holidayValidator.ValidateAndThrowAsync(request, cancellationToken);
        var entity = new PublicHoliday
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Date = request.Date,
            IsRecurring = request.IsRecurring
        };

        await _holidayRepository.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new PublicHolidayDto(entity.Id, entity.Name, entity.Date, entity.IsRecurring);
    }

    public async Task DeleteHolidayAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can remove public holidays.");
        }

        var entity = await _holidayRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Holiday '{id}' was not found.", "holiday_not_found");
        _holidayRepository.Remove(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<LeaveRequestDto>> GetLeaveRequestsAsync(
        Guid? employeeId = null,
        LeaveStatus? status = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Guid? effectiveEmployeeId = employeeId;
        if (!_currentUser.IsLeaveApprover)
        {
            effectiveEmployeeId = _currentUser.EmployeeId
                ?? throw new ForbiddenException("Your user account is not linked to an employee profile.");
        }

        var paged = await _leaveRepository.GetPagedAsync(effectiveEmployeeId, status, pageNumber, pageSize, cancellationToken);
        return new PagedResult<LeaveRequestDto>(
            paged.Items.Select(MapLeave).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<LeaveRequestDto> SubmitLeaveAsync(CreateLeaveRequest request, CancellationToken cancellationToken = default)
    {
        await _leaveValidator.ValidateAndThrowAsync(request, cancellationToken);

        if (!_currentUser.IsHr && _currentUser.EmployeeId != request.EmployeeId)
        {
            throw new ForbiddenException("You can only submit leave requests for your own profile.");
        }

        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, includeDetails: false, cancellationToken)
            ?? throw new NotFoundException($"Employee '{request.EmployeeId}' was not found.", "employee_not_found");

        var daysCount = request.EndDate.DayNumber - request.StartDate.DayNumber + 1;
        var entity = new LeaveRequest
        {
            Id = Guid.NewGuid(),
            EmployeeId = employee.Id,
            LeaveType = request.LeaveType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            DaysCount = daysCount,
            Reason = request.Reason.Trim(),
            Status = LeaveStatus.Pending,
            CreatedAtUtc = _timeProvider.GetUtcNow(),
            Employee = employee
        };

        await _leaveRepository.AddAsync(entity, cancellationToken);
        await _auditLogService.RecordAsync(
            "LeaveSubmitted",
            "LeaveRequest",
            entity.Id.ToString(),
            $"{employee.FullName} requested {daysCount} day(s) of {entity.LeaveType} leave ({entity.StartDate:yyyy-MM-dd}..{entity.EndDate:yyyy-MM-dd}).",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapLeave(entity);
    }

    public async Task<LeaveRequestDto> ApproveLeaveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsLeaveApprover)
        {
            throw new ForbiddenException("Only HR or DepartmentManager users can approve leave requests.");
        }

        var leave = await _leaveRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Leave request '{id}' was not found.", "leave_not_found");

        if (leave.Status != LeaveStatus.Pending)
        {
            throw new BusinessRuleException("Only Pending leave requests can be approved.", "leave_already_reviewed");
        }

        var now = _timeProvider.GetUtcNow();
        leave.Status = LeaveStatus.Approved;
        leave.ReviewedByEmail = _currentUser.Email;
        leave.ReviewedAtUtc = now;
        _leaveRepository.Update(leave);

        if (leave.LeaveType == LeaveType.Unpaid)
        {
            var dailyRate = leave.Employee.BaseMonthlySalary / 30m;
            var deductionAmount = Money.Round(dailyRate * leave.DaysCount);
            var payPeriod = $"{leave.StartDate.Year:D4}-{leave.StartDate.Month:D2}";

            await _adjustmentRepository.AddAsync(new PayrollAdjustment
            {
                Id = Guid.NewGuid(),
                EmployeeId = leave.EmployeeId,
                PayPeriod = payPeriod,
                Type = AdjustmentType.UnpaidLeave,
                Description = $"Approved Unpaid Leave ({leave.DaysCount}d: {leave.StartDate:MM-dd}..{leave.EndDate:MM-dd})",
                Amount = deductionAmount,
                CreatedAtUtc = now
            }, cancellationToken);
        }

        await _auditLogService.RecordAsync(
            "LeaveApproved",
            "LeaveRequest",
            leave.Id.ToString(),
            $"Approved {leave.LeaveType} leave ({leave.DaysCount}d) for {leave.Employee.FullName}.",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapLeave(leave);
    }

    public async Task<LeaveRequestDto> RejectLeaveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsLeaveApprover)
        {
            throw new ForbiddenException("Only HR or DepartmentManager users can reject leave requests.");
        }

        var leave = await _leaveRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Leave request '{id}' was not found.", "leave_not_found");

        if (leave.Status != LeaveStatus.Pending)
        {
            throw new BusinessRuleException("Only Pending leave requests can be rejected.", "leave_already_reviewed");
        }

        leave.Status = LeaveStatus.Rejected;
        leave.ReviewedByEmail = _currentUser.Email;
        leave.ReviewedAtUtc = _timeProvider.GetUtcNow();
        _leaveRepository.Update(leave);

        await _auditLogService.RecordAsync(
            "LeaveRejected",
            "LeaveRequest",
            leave.Id.ToString(),
            $"Rejected {leave.LeaveType} leave request for {leave.Employee.FullName}.",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapLeave(leave);
    }

    private static LeaveRequestDto MapLeave(LeaveRequest l) => new(
        l.Id,
        l.EmployeeId,
        l.Employee?.FullName ?? string.Empty,
        l.LeaveType,
        l.StartDate,
        l.EndDate,
        l.DaysCount,
        l.Reason,
        l.Status,
        l.ReviewedByEmail,
        l.ReviewedAtUtc,
        l.CreatedAtUtc);
}

public sealed class OrganizationService : IOrganizationService
{
    private readonly IOrganizationRepository _orgRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<CreateBranchRequest> _branchValidator;
    private readonly IValidator<CreateDepartmentRequest> _deptValidator;
    private readonly IValidator<CreateJobTitleRequest> _jobValidator;

    public OrganizationService(
        IOrganizationRepository orgRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IValidator<CreateBranchRequest> branchValidator,
        IValidator<CreateDepartmentRequest> deptValidator,
        IValidator<CreateJobTitleRequest> jobValidator)
    {
        _orgRepository = orgRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _branchValidator = branchValidator;
        _deptValidator = deptValidator;
        _jobValidator = jobValidator;
    }

    public async Task<PagedResult<BranchDto>> GetBranchesAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var paged = await _orgRepository.GetBranchesPagedAsync(pageNumber, pageSize, cancellationToken);
        return new PagedResult<BranchDto>(
            paged.Items.Select(b => new BranchDto(b.Id, b.Code, b.Name, b.City, b.Country)).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<BranchDto> CreateBranchAsync(CreateBranchRequest request, CancellationToken cancellationToken = default)
    {
        EnsureHr();
        await _branchValidator.ValidateAndThrowAsync(request, cancellationToken);
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await _orgRepository.ExistsBranchCodeAsync(normalizedCode, cancellationToken))
        {
            throw new ConflictException($"Branch code '{normalizedCode}' is already in use.", "duplicate_branch_code");
        }

        var entity = new Branch
        {
            Id = Guid.NewGuid(),
            Code = normalizedCode,
            Name = request.Name.Trim(),
            City = request.City.Trim(),
            Country = request.Country.Trim()
        };
        await _orgRepository.AddBranchAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new BranchDto(entity.Id, entity.Code, entity.Name, entity.City, entity.Country);
    }

    public async Task DeleteBranchAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureHr();
        var item = await _orgRepository.GetBranchByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Branch '{id}' was not found.", "branch_not_found");
        _orgRepository.RemoveBranch(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<DepartmentEntityDto>> GetDepartmentsAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var paged = await _orgRepository.GetDepartmentsPagedAsync(pageNumber, pageSize, cancellationToken);
        return new PagedResult<DepartmentEntityDto>(
            paged.Items.Select(d => new DepartmentEntityDto(d.Id, d.Code, d.Name, d.CostCenter)).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<DepartmentEntityDto> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        EnsureHr();
        await _deptValidator.ValidateAndThrowAsync(request, cancellationToken);
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await _orgRepository.ExistsDepartmentCodeAsync(normalizedCode, cancellationToken))
        {
            throw new ConflictException($"Department code '{normalizedCode}' is already in use.", "duplicate_department_code");
        }

        var entity = new DepartmentEntity
        {
            Id = Guid.NewGuid(),
            Code = normalizedCode,
            Name = request.Name.Trim(),
            CostCenter = request.CostCenter.Trim().ToUpperInvariant()
        };
        await _orgRepository.AddDepartmentAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new DepartmentEntityDto(entity.Id, entity.Code, entity.Name, entity.CostCenter);
    }

    public async Task DeleteDepartmentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureHr();
        var item = await _orgRepository.GetDepartmentByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Department '{id}' was not found.", "department_not_found");
        _orgRepository.RemoveDepartment(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<JobTitleEntityDto>> GetJobTitlesAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var paged = await _orgRepository.GetJobTitlesPagedAsync(pageNumber, pageSize, cancellationToken);
        return new PagedResult<JobTitleEntityDto>(
            paged.Items.Select(j => new JobTitleEntityDto(j.Id, j.Code, j.Title)).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<JobTitleEntityDto> CreateJobTitleAsync(CreateJobTitleRequest request, CancellationToken cancellationToken = default)
    {
        EnsureHr();
        await _jobValidator.ValidateAndThrowAsync(request, cancellationToken);
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await _orgRepository.ExistsJobTitleCodeAsync(normalizedCode, cancellationToken))
        {
            throw new ConflictException($"Job title code '{normalizedCode}' is already in use.", "duplicate_job_title_code");
        }

        var entity = new JobTitleEntity
        {
            Id = Guid.NewGuid(),
            Code = normalizedCode,
            Title = request.Title.Trim()
        };
        await _orgRepository.AddJobTitleAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new JobTitleEntityDto(entity.Id, entity.Code, entity.Title);
    }

    public async Task DeleteJobTitleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureHr();
        var item = await _orgRepository.GetJobTitleByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Job title '{id}' was not found.", "job_title_not_found");
        _orgRepository.RemoveJobTitle(item);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<OrgChartNodeDto>> GetOrgChartAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var active = await _employeeRepository.GetAllActiveWithDetailsAsync(cancellationToken);
        var lookup = active.ToLookup(e => e.ManagerId);
        var ids = active.Select(e => e.Id).ToHashSet();

        OrgChartNodeDto BuildNode(Employee emp) => new(
            emp.Id,
            emp.FullName,
            emp.JobTitle,
            emp.Department,
            emp.ManagerId,
            lookup[emp.Id].Select(BuildNode).ToList());

        var roots = active
            .Where(e => !e.ManagerId.HasValue || !ids.Contains(e.ManagerId.Value))
            .Select(BuildNode)
            .ToList();

        var safePage = Math.Max(1, pageNumber);
        var safeSize = Math.Clamp(pageSize <= 0 ? 20 : pageSize, 1, 200);
        var pageItems = roots.Skip((safePage - 1) * safeSize).Take(safeSize).ToList();
        return new PagedResult<OrgChartNodeDto>(pageItems, safePage, safeSize, roots.Count);
    }

    private void EnsureHr()
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can manage organization master data.");
        }
    }
}

public sealed class LoanService : ILoanService
{
    private readonly ILoanRepository _loanRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IValidator<CreateLoanRequest> _validator;
    private readonly TimeProvider _timeProvider;

    public LoanService(
        ILoanRepository loanRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditLogService auditLogService,
        IValidator<CreateLoanRequest> validator,
        TimeProvider? timeProvider = null)
    {
        _loanRepository = loanRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _validator = validator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PagedResult<EmployeeLoanDto>> GetLoansAsync(
        Guid? employeeId = null,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Guid? targetId = employeeId;
        if (!_currentUser.IsPayrollOperator && !_currentUser.IsPayrollApprover)
        {
            targetId = _currentUser.EmployeeId
                ?? throw new ForbiddenException("You can only view your own loans.");
        }

        var paged = await _loanRepository.GetPagedAsync(targetId, pageNumber, pageSize, cancellationToken);
        return new PagedResult<EmployeeLoanDto>(
            paged.Items.Select(MapLoan).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<EmployeeLoanDto> CreateLoanAsync(CreateLoanRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr && !_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can create loans.");
        }

        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId, includeDetails: false, cancellationToken)
            ?? throw new NotFoundException($"Employee '{request.EmployeeId}' was not found.", "employee_not_found");

        var loan = new EmployeeLoan
        {
            Id = Guid.NewGuid(),
            EmployeeId = employee.Id,
            Title = request.Title.Trim(),
            PrincipalAmount = Money.Round(request.PrincipalAmount),
            MonthlyInstallment = Money.Round(request.MonthlyInstallment),
            RemainingBalance = Money.Round(request.PrincipalAmount),
            StartPayPeriod = request.StartPayPeriod.Trim(),
            Status = LoanStatus.Active,
            CreatedAtUtc = _timeProvider.GetUtcNow(),
            Employee = employee
        };

        await _loanRepository.AddAsync(loan, cancellationToken);
        await _auditLogService.RecordAsync(
            "LoanCreated",
            "EmployeeLoan",
            loan.Id.ToString(),
            $"Issued loan '{loan.Title}' ({loan.PrincipalAmount:N2}, {loan.MonthlyInstallment:N2}/mo) to {employee.FullName}.",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapLoan(loan);
    }

    public async Task<EmployeeLoanDto> CancelLoanAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can cancel loans.");
        }

        var loan = await _loanRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Loan '{id}' was not found.", "loan_not_found");

        loan.Status = LoanStatus.Cancelled;
        _loanRepository.Update(loan);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapLoan(loan);
    }

    private static EmployeeLoanDto MapLoan(EmployeeLoan l) => new(
        l.Id,
        l.EmployeeId,
        l.Employee?.FullName ?? string.Empty,
        l.Title,
        l.PrincipalAmount,
        l.MonthlyInstallment,
        l.RemainingBalance,
        l.StartPayPeriod,
        l.Status,
        l.CreatedAtUtc);
}

public sealed class NotificationService : INotificationService
{
    private readonly INotificationRepository _repository;
    private readonly ICurrentUserService _currentUser;

    public NotificationService(INotificationRepository repository, ICurrentUserService currentUser)
    {
        _repository = repository;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<NotificationLogDto>> GetRecentAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Guid? employeeId = _currentUser.IsHr || _currentUser.IsPayrollApprover ? null : _currentUser.EmployeeId;
        var paged = await _repository.GetPagedAsync(employeeId, pageNumber, pageSize, cancellationToken);
        return new PagedResult<NotificationLogDto>(
            paged.Items.Select(n => new NotificationLogDto(
                n.Id,
                n.EmployeeId,
                n.RecipientEmail,
                n.Subject,
                n.BodyPreview,
                n.Status,
                n.CreatedAtUtc)).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }
}

public sealed class DocumentAndAssetService : IDocumentAndAssetService
{
    private readonly IDocumentRepository _docRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IValidator<CreateDocumentRequest> _docValidator;
    private readonly IValidator<CreateAssetRequest> _assetValidator;
    private readonly TimeProvider _timeProvider;

    public DocumentAndAssetService(
        IDocumentRepository docRepository,
        IAssetRepository assetRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IValidator<CreateDocumentRequest> docValidator,
        IValidator<CreateAssetRequest> assetValidator,
        TimeProvider? timeProvider = null)
    {
        _docRepository = docRepository;
        _assetRepository = assetRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _docValidator = docValidator;
        _assetValidator = assetValidator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PagedResult<EmployeeDocumentDto>> GetDocumentsAsync(
        Guid employeeId,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr && _currentUser.EmployeeId != employeeId)
        {
            throw new ForbiddenException("You can only view your own documents.");
        }

        var paged = await _docRepository.GetPagedForEmployeeAsync(employeeId, pageNumber, pageSize, cancellationToken);
        return new PagedResult<EmployeeDocumentDto>(
            paged.Items.Select(d => new EmployeeDocumentDto(
                d.Id, d.EmployeeId, d.Title, d.Category, d.FileName, d.ExpiresOn, d.UploadedAtUtc)).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<EmployeeDocumentDto> AddDocumentAsync(CreateDocumentRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can upload employee documents.");
        }

        await _docValidator.ValidateAndThrowAsync(request, cancellationToken);
        _ = await _employeeRepository.GetByIdAsync(request.EmployeeId, includeDetails: false, cancellationToken)
            ?? throw new NotFoundException($"Employee '{request.EmployeeId}' was not found.", "employee_not_found");

        var doc = new EmployeeDocument
        {
            Id = Guid.NewGuid(),
            EmployeeId = request.EmployeeId,
            Title = request.Title.Trim(),
            Category = request.Category,
            FileName = request.FileName.Trim(),
            ExpiresOn = request.ExpiresOn,
            UploadedAtUtc = _timeProvider.GetUtcNow()
        };

        await _docRepository.AddAsync(doc, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new EmployeeDocumentDto(doc.Id, doc.EmployeeId, doc.Title, doc.Category, doc.FileName, doc.ExpiresOn, doc.UploadedAtUtc);
    }

    public async Task DeleteDocumentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can delete documents.");
        }

        var doc = await _docRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Document '{id}' was not found.", "document_not_found");
        _docRepository.Remove(doc);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<CompanyAssetDto>> GetAssetsAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        Guid? filterEmp = _currentUser.IsHr ? null : _currentUser.EmployeeId;
        var paged = await _assetRepository.GetPagedAsync(filterEmp, pageNumber, pageSize, cancellationToken);
        return new PagedResult<CompanyAssetDto>(
            paged.Items.Select(MapAsset).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<CompanyAssetDto> CreateAssetAsync(CreateAssetRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can register company assets.");
        }

        await _assetValidator.ValidateAndThrowAsync(request, cancellationToken);
        var normalizedTag = request.AssetTag.Trim().ToUpperInvariant();
        if (await _assetRepository.ExistsByTagAsync(normalizedTag, cancellationToken))
        {
            throw new ConflictException($"Asset tag '{normalizedTag}' is already registered.", "duplicate_asset_tag");
        }

        var asset = new CompanyAsset
        {
            Id = Guid.NewGuid(),
            AssetTag = normalizedTag,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Status = AssetStatus.Available
        };

        await _assetRepository.AddAsync(asset, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapAsset(asset);
    }

    public async Task<CompanyAssetDto> AssignAssetAsync(Guid assetId, AssignAssetRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can assign company assets.");
        }

        var asset = await _assetRepository.GetByIdAsync(assetId, cancellationToken)
            ?? throw new NotFoundException($"Asset '{assetId}' was not found.", "asset_not_found");
        if (asset.Status == AssetStatus.Assigned)
        {
            throw new ConflictException($"Asset '{asset.AssetTag}' is already assigned. Return it before reassigning.", "asset_already_assigned");
        }
        if (asset.Status == AssetStatus.Maintenance)
        {
            throw new BusinessRuleException($"Asset '{asset.AssetTag}' is currently under maintenance and cannot be assigned.", "asset_in_maintenance");
        }

        var emp = await _employeeRepository.GetByIdAsync(request.EmployeeId, includeDetails: false, cancellationToken)
            ?? throw new NotFoundException($"Employee '{request.EmployeeId}' was not found.", "employee_not_found");

        asset.AssignedEmployeeId = emp.Id;
        asset.AssignedEmployee = emp;
        asset.AssignedAtUtc = _timeProvider.GetUtcNow();
        asset.Status = AssetStatus.Assigned;
        _assetRepository.Update(asset);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapAsset(asset);
    }

    public async Task<CompanyAssetDto> ReturnAssetAsync(Guid assetId, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can mark assets returned.");
        }

        var asset = await _assetRepository.GetByIdAsync(assetId, cancellationToken)
            ?? throw new NotFoundException($"Asset '{assetId}' was not found.", "asset_not_found");

        asset.AssignedEmployeeId = null;
        asset.AssignedEmployee = null;
        asset.AssignedAtUtc = null;
        asset.Status = AssetStatus.Available;
        _assetRepository.Update(asset);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapAsset(asset);
    }

    private static CompanyAssetDto MapAsset(CompanyAsset a) => new(
        a.Id,
        a.AssetTag,
        a.Name,
        a.Category,
        a.AssignedEmployeeId,
        a.AssignedEmployee?.FullName,
        a.AssignedAtUtc,
        a.Status);
}

public sealed class EosbService : IEosbService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPayrollSettingsProvider _settingsProvider;
    private readonly ICurrentUserService _currentUser;

    public EosbService(
        IEmployeeRepository employeeRepository,
        IPayrollSettingsProvider settingsProvider,
        ICurrentUserService currentUser)
    {
        _employeeRepository = employeeRepository;
        _settingsProvider = settingsProvider;
        _currentUser = currentUser;
    }

    public async Task<EosbCalculationDto> CalculateAsync(
        Guid employeeId,
        DateOnly terminationDate,
        TerminationReason reason,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr && !_currentUser.IsPayrollApprover && _currentUser.EmployeeId != employeeId)
        {
            throw new ForbiddenException("You can only calculate your own end-of-service benefit.");
        }

        var employee = await _employeeRepository.GetByIdAsync(employeeId, includeDetails: false, cancellationToken)
            ?? throw new NotFoundException($"Employee '{employeeId}' was not found.", "employee_not_found");

        if (terminationDate < employee.HireDate)
        {
            throw new BusinessRuleException(
                $"Termination date ({terminationDate:yyyy-MM-dd}) cannot be prior to hire date ({employee.HireDate:yyyy-MM-dd}).",
                "termination_before_hire");
        }

        var settings = await _settingsProvider.GetEffectiveSettingsAsync(cancellationToken);
        var totalDays = terminationDate.DayNumber - employee.HireDate.DayNumber;
        var years = Math.Round(totalDays / 365.25m, 4, Money.StandardRounding);

        var firstFiveYears = Math.Min(years, 5m);
        var beyondFiveYears = Math.Max(0m, years - 5m);

        var firstFiveAmount = Money.Round(firstFiveYears * employee.BaseMonthlySalary * 0.5m);
        var subsequentAmount = Money.Round(beyondFiveYears * employee.BaseMonthlySalary * 1.0m);

        var multiplier = reason == TerminationReason.Termination
            ? 1.0m
            : years switch
            {
                < 2m => 0.0m,
                < 5m => 1m / 3m,
                < 10m => 2m / 3m,
                _ => 1.0m
            };

        var totalGratuity = Money.Round((firstFiveAmount + subsequentAmount) * multiplier);

        return new EosbCalculationDto(
            employee.Id,
            employee.FullName,
            employee.HireDate,
            terminationDate,
            reason,
            employee.BaseMonthlySalary,
            Math.Round(years, 2, Money.StandardRounding),
            firstFiveAmount,
            subsequentAmount,
            Math.Round(multiplier, 4, Money.StandardRounding),
            totalGratuity,
            settings.Currency);
    }
}

