namespace EmployeePayroll.Domain.Interfaces;

public interface IConcurrencyAware
{
    Guid ConcurrencyStamp { get; set; }
}

