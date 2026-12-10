using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.DTOs.Payroll;
using EmployeePayroll.Domain.Common;

namespace EmployeePayroll.Application.Interfaces;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> GetPagedAsync(EmployeeQueryParameters query, CancellationToken cancellationToken = default);
    Task<EmployeeDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<EmployeeDto> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> GetDepartmentsAsync(CancellationToken cancellationToken = default);
    Task<PayslipDto> GeneratePayslipAsync(Guid employeeId, string month, CancellationToken cancellationToken = default);
}

