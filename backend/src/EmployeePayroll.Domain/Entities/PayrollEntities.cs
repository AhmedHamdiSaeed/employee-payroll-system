using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Interfaces;

namespace EmployeePayroll.Domain.Entities;

public class PayrollAdjustment
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string PayPeriod { get; set; } = string.Empty; // yyyy-MM
    public AdjustmentType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public Employee Employee { get; set; } = null!;
}

public class PayrollRun : IConcurrencyAware
{
    public Guid Id { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
    public string PayPeriod { get; set; } = string.Empty; // yyyy-MM
    public PayrollRunStatus Status { get; set; } = PayrollRunStatus.Draft;
    public int EmployeeCount { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalIncomeTax { get; set; }
    public decimal TotalSocialInsurance { get; set; }
    public decimal TotalOtherDeductions { get; set; }
    public decimal TotalNet { get; set; }
    public string CreatedByEmail { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? FinalizedAtUtc { get; set; }
    public DateTimeOffset? PaidAtUtc { get; set; }

    public ICollection<PayslipSnapshot> Snapshots { get; set; } = new List<PayslipSnapshot>();
}

public class PayslipSnapshot
{
    public Guid Id { get; set; }
    public Guid PayrollRunId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string PayPeriod { get; set; } = string.Empty;
    public string Currency { get; set; } = "USD";
    public decimal BaseMonthlySalary { get; set; }
    public decimal ProratedBaseSalary { get; set; }
    public bool IsProrated { get; set; }
    public decimal TotalAllowances { get; set; }
    public decimal TotalAdjustmentEarnings { get; set; }
    public decimal GrossSalary { get; set; }
    public decimal IncomeTax { get; set; }
    public decimal SocialInsurance { get; set; }
    public decimal TotalOtherDeductions { get; set; }
    public decimal NetSalary { get; set; }
    public string PayslipJson { get; set; } = string.Empty;
    public DateTimeOffset GeneratedAtUtc { get; set; }

    public PayrollRun PayrollRun { get; set; } = null!;
}

public class PayrollConfiguration
{
    public Guid Id { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal SocialInsuranceRate { get; set; }
    public decimal? SocialInsuranceCap { get; set; }
    public string TaxBracketsJson { get; set; } = "[]";
    public DateTimeOffset EffectiveFromUtc { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public string UpdatedByEmail { get; set; } = string.Empty;
}

public class AuditLog
{
    public Guid Id { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; set; }
}
