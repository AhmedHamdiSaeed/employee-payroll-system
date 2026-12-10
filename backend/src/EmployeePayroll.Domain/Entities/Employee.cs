using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Interfaces;

namespace EmployeePayroll.Domain.Entities;

public class Employee : IConcurrencyAware
{
    public Guid Id { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public DateOnly HireDate { get; set; }
    public decimal BaseMonthlySalary { get; set; }
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }

    // Spec 05: Organization Master & Reporting Line
    public Guid? BranchId { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? JobTitleId { get; set; }
    public Guid? ManagerId { get; set; }

    // Spec 07: Bank / WPS Disbursement Details
    public string? BankName { get; set; }
    public string? Iban { get; set; }
    public string? BankAccountNumber { get; set; }
    public string NormalizedSearchKey { get; set; } = string.Empty;

    public Branch? Branch { get; set; }
    public DepartmentEntity? DepartmentEntity { get; set; }
    public JobTitleEntity? JobTitleEntity { get; set; }
    public Employee? Manager { get; set; }

    public ICollection<Allowance> Allowances { get; set; } = new List<Allowance>();
    public ICollection<OtherDeduction> OtherDeductions { get; set; } = new List<OtherDeduction>();
}
