using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;

namespace EmployeePayroll.Domain.Interfaces;

public interface IPayrollRunRepository
{
    Task<IReadOnlyList<PayrollRun>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<PayrollRun>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<PagedResult<PayslipSnapshot>> GetSnapshotsPagedAsync(Guid payrollRunId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<PayrollRun?> GetByIdAsync(Guid id, bool includeSnapshots = true, CancellationToken cancellationToken = default);
    Task<PayrollRun?> GetByPayPeriodAsync(string payPeriod, bool includeSnapshots = true, CancellationToken cancellationToken = default);
    Task<PayslipSnapshot?> GetSnapshotForEmployeeAsync(Guid employeeId, string payPeriod, CancellationToken cancellationToken = default);
    Task AddAsync(PayrollRun run, CancellationToken cancellationToken = default);
    void Update(PayrollRun run);
}

public interface IPayrollAdjustmentRepository
{
    Task<IReadOnlyList<PayrollAdjustment>> GetForEmployeePeriodAsync(Guid employeeId, string payPeriod, CancellationToken cancellationToken = default);
    Task<PagedResult<PayrollAdjustment>> GetPagedForEmployeePeriodAsync(Guid employeeId, string payPeriod, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayrollAdjustment>> GetForPeriodAsync(string payPeriod, CancellationToken cancellationToken = default);
    Task<PayrollAdjustment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(PayrollAdjustment adjustment, CancellationToken cancellationToken = default);
    void Remove(PayrollAdjustment adjustment);
}

public interface IPayrollConfigurationRepository
{
    Task<PayrollConfiguration?> GetActiveAsync(CancellationToken cancellationToken = default);
    Task AddAsync(PayrollConfiguration configuration, CancellationToken cancellationToken = default);
    void Update(PayrollConfiguration configuration);
}

public interface IAuditLogRepository
{
    Task<PagedResult<AuditLog>> GetPagedAsync(int pageNumber, int pageSize, string? entityType = null, CancellationToken cancellationToken = default);
    Task AddAsync(AuditLog log, CancellationToken cancellationToken = default);
}
