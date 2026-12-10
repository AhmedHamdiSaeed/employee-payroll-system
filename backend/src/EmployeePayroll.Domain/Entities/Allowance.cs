namespace EmployeePayroll.Domain.Entities;

public class Allowance
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public bool IsTaxable { get; set; } = true;

    public Employee Employee { get; set; } = null!;
}

