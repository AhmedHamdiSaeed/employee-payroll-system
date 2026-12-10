using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EmployeePayroll.Infrastructure.Persistence.Repositories;

public sealed class EmployeeRepository : IEmployeeRepository
{
    private readonly ApplicationDbContext _dbContext;

    public EmployeeRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<Employee>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? department,
        EmployeeStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Employees
            .AsNoTracking()
            .Include(e => e.Allowances)
            .Include(e => e.OtherDeductions)
            .AsSplitQuery()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            query = query.Where(e =>
                e.FullName.Contains(term) ||
                e.Email.Contains(term) ||
                e.JobTitle.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(department))
        {
            var dept = department.Trim();
            query = query.Where(e => e.Department == dept);
        }

        if (status.HasValue)
        {
            query = query.Where(e => e.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(e => e.FullName)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Employee>(items, pageNumber, pageSize, totalCount);
    }

    public async Task<Employee?> GetByIdAsync(
        Guid id,
        bool includeDetails = true,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Employees.AsQueryable();

        if (includeDetails)
        {
            query = query
                .Include(e => e.Allowances)
                .Include(e => e.OtherDeductions)
                .AsSplitQuery();
        }

        return await query.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        Guid? excludeEmployeeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var query = _dbContext.Employees.Where(e => e.Email == normalized);

        if (excludeEmployeeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeEmployeeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<Dictionary<string, Guid>> GetEmailIdMapAsync(CancellationToken cancellationToken = default)
    {
        var items = await _dbContext.Employees
            .AsNoTracking()
            .Select(e => new { e.Email, e.Id })
            .ToListAsync(cancellationToken);

        return items.ToDictionary(x => x.Email.Trim().ToLowerInvariant(), x => x.Id, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .AsNoTracking()
            .Select(e => e.Department)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Employee>> GetAllActiveWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Employees
            .AsNoTracking()
            .Where(e => e.Status == EmployeeStatus.Active)
            .Include(e => e.Allowances)
            .Include(e => e.OtherDeductions)
            .AsSplitQuery()
            .OrderBy(e => e.FullName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        await _dbContext.Employees.AddAsync(employee, cancellationToken);
    }

    public void Update(Employee employee)
    {
        if (_dbContext.Entry(employee).State == EntityState.Detached)
        {
            _dbContext.Employees.Update(employee);
        }
    }
}

