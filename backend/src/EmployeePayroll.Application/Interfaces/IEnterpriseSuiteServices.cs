using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Enums;

namespace EmployeePayroll.Application.Interfaces;

public interface IImportService
{
    Task<(string FileName, string ContentType, byte[] Content)> GetEmployeesTemplateAsync(
        int sampleRows = 0,
        string format = "xlsx",
        bool multiSheet = true,
        CancellationToken cancellationToken = default);
    Task<ImportBatchDto> EnqueueEmployeesImportAsync(
        string fileName,
        byte[] fileBytes,
        CancellationToken cancellationToken = default);
    Task ProcessBatchAsync(Guid batchId, CancellationToken cancellationToken = default);
    Task<PagedResult<ImportBatchDto>> GetHistoryAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<(string FileName, string ContentType, byte[] Content)> DownloadReportAsync(Guid id, string format = "xlsx", CancellationToken cancellationToken = default);
}

public interface IImportProgressNotifier
{
    Task NotifyProgressAsync(ImportProgressNotification notification, CancellationToken cancellationToken = default);
    Task NotifyCompletedAsync(ImportProgressNotification notification, CancellationToken cancellationToken = default);
}

public interface IImportBackgroundScheduler
{
    string EnqueueEmployeeImport(Guid batchId);
}

public interface ILeaveAndHolidayService
{
    Task<PagedResult<PublicHolidayDto>> GetHolidaysAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<PublicHolidayDto> CreateHolidayAsync(CreateHolidayRequest request, CancellationToken cancellationToken = default);
    Task DeleteHolidayAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<LeaveRequestDto>> GetLeaveRequestsAsync(Guid? employeeId = null, LeaveStatus? status = null, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> SubmitLeaveAsync(CreateLeaveRequest request, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> ApproveLeaveAsync(Guid id, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> RejectLeaveAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IOrganizationService
{
    Task<PagedResult<BranchDto>> GetBranchesAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<BranchDto> CreateBranchAsync(CreateBranchRequest request, CancellationToken cancellationToken = default);
    Task DeleteBranchAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<DepartmentEntityDto>> GetDepartmentsAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<DepartmentEntityDto> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteDepartmentAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<JobTitleEntityDto>> GetJobTitlesAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<JobTitleEntityDto> CreateJobTitleAsync(CreateJobTitleRequest request, CancellationToken cancellationToken = default);
    Task DeleteJobTitleAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<OrgChartNodeDto>> GetOrgChartAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
}

public interface ILoanService
{
    Task<PagedResult<EmployeeLoanDto>> GetLoansAsync(Guid? employeeId = null, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<EmployeeLoanDto> CreateLoanAsync(CreateLoanRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeLoanDto> CancelLoanAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<PagedResult<NotificationLogDto>> GetRecentAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
}

public interface IDocumentAndAssetService
{
    Task<PagedResult<EmployeeDocumentDto>> GetDocumentsAsync(Guid employeeId, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<EmployeeDocumentDto> AddDocumentAsync(CreateDocumentRequest request, CancellationToken cancellationToken = default);
    Task DeleteDocumentAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<CompanyAssetDto>> GetAssetsAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<CompanyAssetDto> CreateAssetAsync(CreateAssetRequest request, CancellationToken cancellationToken = default);
    Task<CompanyAssetDto> AssignAssetAsync(Guid assetId, AssignAssetRequest request, CancellationToken cancellationToken = default);
    Task<CompanyAssetDto> ReturnAssetAsync(Guid assetId, CancellationToken cancellationToken = default);
}

public interface IEosbService
{
    Task<EosbCalculationDto> CalculateAsync(Guid employeeId, DateOnly terminationDate, TerminationReason reason, CancellationToken cancellationToken = default);
}

