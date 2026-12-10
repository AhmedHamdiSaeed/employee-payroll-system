using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Payroll;
using EmployeePayroll.Domain.Entities;

namespace EmployeePayroll.Application.Interfaces;

public interface IPayrollCalculator
{
    PayslipDto CalculatePayslip(Employee employee, int year, int month);

    PayslipDto CalculatePayslip(
        Employee employee,
        int year,
        int month,
        IReadOnlyList<PayrollAdjustment>? adjustments,
        PayrollSettings? overrideSettings = null,
        IReadOnlyList<EmployeeLoan>? activeLoans = null);
}
