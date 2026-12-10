using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;

namespace EmployeePayroll.Domain.Interfaces;

public interface IImportBatchRepository
{
    Task<PagedResult<ImportBatch>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<ImportBatch?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ImportBatch?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(ImportBatch batch, CancellationToken cancellationToken = default);
    void Update(ImportBatch batch);
}

public interface IHolidayRepository
{
    Task<IReadOnlyList<PublicHoliday>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<PublicHoliday>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<PublicHoliday?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(PublicHoliday holiday, CancellationToken cancellationToken = default);
    void Remove(PublicHoliday holiday);
}

public interface ILeaveRequestRepository
{
    Task<PagedResult<LeaveRequest>> GetPagedAsync(Guid? employeeId, LeaveStatus? status, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<LeaveRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(LeaveRequest request, CancellationToken cancellationToken = default);
    void Update(LeaveRequest request);
}

public interface IOrganizationRepository
{
    Task<IReadOnlyList<Branch>> GetBranchesAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<Branch>> GetBranchesPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> ExistsBranchCodeAsync(string code, CancellationToken cancellationToken = default);
    Task AddBranchAsync(Branch branch, CancellationToken cancellationToken = default);
    Task<Branch?> GetBranchByIdAsync(Guid id, CancellationToken cancellationToken = default);
    void RemoveBranch(Branch branch);

    Task<IReadOnlyList<DepartmentEntity>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<DepartmentEntity>> GetDepartmentsPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> ExistsDepartmentCodeAsync(string code, CancellationToken cancellationToken = default);
    Task AddDepartmentAsync(DepartmentEntity department, CancellationToken cancellationToken = default);
    Task<DepartmentEntity?> GetDepartmentByIdAsync(Guid id, CancellationToken cancellationToken = default);
    void RemoveDepartment(DepartmentEntity department);

    Task<IReadOnlyList<JobTitleEntity>> GetJobTitlesAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<JobTitleEntity>> GetJobTitlesPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> ExistsJobTitleCodeAsync(string code, CancellationToken cancellationToken = default);
    Task AddJobTitleAsync(JobTitleEntity jobTitle, CancellationToken cancellationToken = default);
    Task<JobTitleEntity?> GetJobTitleByIdAsync(Guid id, CancellationToken cancellationToken = default);
    void RemoveJobTitle(JobTitleEntity jobTitle);
}

public interface ILoanRepository
{
    Task<PagedResult<EmployeeLoan>> GetPagedAsync(Guid? employeeId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EmployeeLoan>> GetActiveForPeriodAsync(Guid? employeeId, string payPeriod, CancellationToken cancellationToken = default);
    Task<EmployeeLoan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(EmployeeLoan loan, CancellationToken cancellationToken = default);
    void Update(EmployeeLoan loan);
}

public interface INotificationRepository
{
    Task<PagedResult<NotificationLog>> GetPagedAsync(Guid? employeeId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<NotificationLog> notifications, CancellationToken cancellationToken = default);
}

public interface IDocumentRepository
{
    Task<PagedResult<EmployeeDocument>> GetPagedForEmployeeAsync(Guid employeeId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<EmployeeDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(EmployeeDocument document, CancellationToken cancellationToken = default);
    void Remove(EmployeeDocument document);
}

public interface IAssetRepository
{
    Task<IReadOnlyList<CompanyAsset>> GetAllAsync(Guid? employeeId = null, CancellationToken cancellationToken = default);
    Task<PagedResult<CompanyAsset>> GetPagedAsync(Guid? employeeId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> ExistsByTagAsync(string assetTag, CancellationToken cancellationToken = default);
    Task<CompanyAsset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(CompanyAsset asset, CancellationToken cancellationToken = default);
    void Update(CompanyAsset asset);
}

