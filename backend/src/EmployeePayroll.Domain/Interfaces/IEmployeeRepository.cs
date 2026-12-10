using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;

namespace EmployeePayroll.Domain.Interfaces;

public interface IEmployeeRepository
{
    Task<PagedResult<Employee>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? searchTerm,
        string? department,
        EmployeeStatus? status,
        CancellationToken cancellationToken = default);

    Task<Employee?> GetByIdAsync(Guid id, bool includeDetails = true, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(string email, Guid? excludeEmployeeId = null, CancellationToken cancellationToken = default);

    Task<Dictionary<string, Guid>> GetEmailIdMapAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Employee>> GetAllActiveWithDetailsAsync(CancellationToken cancellationToken = default);

    Task AddAsync(Employee employee, CancellationToken cancellationToken = default);

    void Update(Employee employee);
}

