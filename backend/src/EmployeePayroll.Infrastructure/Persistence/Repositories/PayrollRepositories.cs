using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeePayroll.Infrastructure.Persistence.Repositories;

public sealed class PayrollRunRepository : IPayrollRunRepository
{
    private readonly ApplicationDbContext _dbContext;

    public PayrollRunRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PayrollRun>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.PayrollRuns
            .AsNoTracking()
            .OrderByDescending(r => r.PayPeriod)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<PayrollRun>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.PayrollRuns
            .AsNoTracking()
            .ToPagedResultAsync(
                q => q.OrderByDescending(r => r.PayPeriod),
                items => items.OrderByDescending(r => r.PayPeriod),
                _dbContext.Database.IsSqlServer(),
                pageNumber,
                pageSize,
                cancellationToken);
    }

    public async Task<PagedResult<PayslipSnapshot>> GetSnapshotsPagedAsync(
        Guid payrollRunId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.PayslipSnapshots
            .AsNoTracking()
            .Where(s => s.PayrollRunId == payrollRunId)
            .ToPagedResultAsync(
                q => q.OrderBy(s => s.EmployeeName),
                items => items.OrderBy(s => s.EmployeeName, StringComparer.OrdinalIgnoreCase),
                _dbContext.Database.IsSqlServer(),
                pageNumber,
                pageSize,
                cancellationToken);
    }

    public async Task<PayrollRun?> GetByIdAsync(
        Guid id,
        bool includeSnapshots = true,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.PayrollRuns.AsQueryable();
        if (includeSnapshots)
        {
            query = query.Include(r => r.Snapshots);
        }

        return await query.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<PayrollRun?> GetByPayPeriodAsync(
        string payPeriod,
        bool includeSnapshots = true,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.PayrollRuns.AsQueryable();
        if (includeSnapshots)
        {
            query = query.Include(r => r.Snapshots);
        }

        return await query.FirstOrDefaultAsync(r => r.PayPeriod == payPeriod, cancellationToken);
    }

    public async Task<PayslipSnapshot?> GetSnapshotForEmployeeAsync(
        Guid employeeId,
        string payPeriod,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.PayslipSnapshots
            .AsNoTracking()
            .Where(s => s.EmployeeId == employeeId
                        && s.PayPeriod == payPeriod
                        && s.PayrollRun.Status != PayrollRunStatus.Draft)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(PayrollRun run, CancellationToken cancellationToken = default)
    {
        await _dbContext.PayrollRuns.AddAsync(run, cancellationToken);
    }

    public void Update(PayrollRun run)
    {
        if (_dbContext.Entry(run).State == EntityState.Detached)
        {
            _dbContext.PayrollRuns.Update(run);
        }
    }
}

public sealed class PayrollAdjustmentRepository : IPayrollAdjustmentRepository
{
    private readonly ApplicationDbContext _dbContext;

    public PayrollAdjustmentRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PayrollAdjustment>> GetForEmployeePeriodAsync(
        Guid employeeId,
        string payPeriod,
        CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.PayrollAdjustments
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && a.PayPeriod == payPeriod)
            .ToListAsync(cancellationToken);

        return items.OrderByDescending(a => a.CreatedAtUtc).ToList();
    }

    public async Task<PagedResult<PayrollAdjustment>> GetPagedForEmployeePeriodAsync(
        Guid employeeId,
        string payPeriod,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.PayrollAdjustments
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && a.PayPeriod == payPeriod)
            .ToPagedResultAsync(
                q => q.OrderByDescending(a => a.CreatedAtUtc),
                items => items.OrderByDescending(a => a.CreatedAtUtc),
                _dbContext.Database.IsSqlServer(),
                pageNumber,
                pageSize,
                cancellationToken);
    }

    public async Task<IReadOnlyList<PayrollAdjustment>> GetForPeriodAsync(
        string payPeriod,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.PayrollAdjustments
            .AsNoTracking()
            .Where(a => a.PayPeriod == payPeriod)
            .ToListAsync(cancellationToken);
    }

    public async Task<PayrollAdjustment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.PayrollAdjustments.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task AddAsync(PayrollAdjustment adjustment, CancellationToken cancellationToken = default)
    {
        await _dbContext.PayrollAdjustments.AddAsync(adjustment, cancellationToken);
    }

    public void Remove(PayrollAdjustment adjustment)
    {
        _dbContext.PayrollAdjustments.Remove(adjustment);
    }
}

public sealed class PayrollConfigurationRepository : IPayrollConfigurationRepository
{
    private readonly ApplicationDbContext _dbContext;

    public PayrollConfigurationRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PayrollConfiguration?> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var configs = await _dbContext.PayrollConfigurations.ToListAsync(cancellationToken);
        return configs.OrderByDescending(c => c.UpdatedAtUtc).FirstOrDefault();
    }

    public async Task AddAsync(PayrollConfiguration configuration, CancellationToken cancellationToken = default)
    {
        await _dbContext.PayrollConfigurations.AddAsync(configuration, cancellationToken);
    }

    public void Update(PayrollConfiguration configuration)
    {
        if (_dbContext.Entry(configuration).State == EntityState.Detached)
        {
            _dbContext.PayrollConfigurations.Update(configuration);
        }
    }
}

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly ApplicationDbContext _dbContext;

    public AuditLogRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<AuditLog>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? entityType = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityType))
        {
            var filter = entityType.Trim();
            query = query.Where(l => l.EntityType == filter);
        }

        var total = await query.CountAsync(cancellationToken);
        List<AuditLog> items;

        if (_dbContext.Database.IsSqlServer())
        {
            items = await query
                .OrderByDescending(l => l.OccurredAtUtc)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
        }
        else
        {
            var all = await query.ToListAsync(cancellationToken);
            items = all
                .OrderByDescending(l => l.OccurredAtUtc)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        return new PagedResult<AuditLog>(items, pageNumber, pageSize, total);
    }

    public async Task AddAsync(AuditLog log, CancellationToken cancellationToken = default)
    {
        await _dbContext.AuditLogs.AddAsync(log, cancellationToken);
    }
}
