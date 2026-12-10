namespace EmployeePayroll.Domain.Entities;

public class OtherDeduction
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    public Employee Employee { get; set; } = null!;
}

