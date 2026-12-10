using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Domain.Common;

namespace EmployeePayroll.Application.Interfaces;

public interface IPayrollSettingsProvider
{
    Task<PayrollSettings> GetEffectiveSettingsAsync(CancellationToken cancellationToken = default);
}

public interface IPayrollRunService
{
    Task<PagedResult<PayrollRunSummaryDto>> GetPagedAsync(int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<PagedResult<PayslipSnapshotSummaryDto>> GetSnapshotsPagedAsync(Guid payrollRunId, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> CreateOrRecalculateDraftAsync(CreatePayrollRunRequest request, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> ReviewAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> FinalizeAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PayrollRunDto> MarkPaidAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(string FileName, byte[] Content)> ExportCsvAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(string FileName, byte[] Content)> ExportWpsAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPayrollAdjustmentService
{
    Task<PagedResult<PayrollAdjustmentDto>> GetForEmployeePeriodAsync(Guid employeeId, string month, int pageNumber = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<PayrollAdjustmentDto> CreateAsync(CreatePayrollAdjustmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IPayrollConfigurationService
{
    Task<PayrollConfigurationDto> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<PayrollConfigurationDto> UpdateAsync(UpdatePayrollConfigurationRequest request, CancellationToken cancellationToken = default);
}

public interface IAuditLogService
{
    Task<PagedResult<AuditLogDto>> GetPagedAsync(int pageNumber, int pageSize, string? entityType = null, CancellationToken cancellationToken = default);
    Task RecordAsync(string action, string entityType, string entityId, string summary, CancellationToken cancellationToken = default);
}

public interface IAnalyticsService
{
    Task<PayrollAnalyticsDto> GetDashboardAsync(string month, CancellationToken cancellationToken = default);
}
