namespace EmployeePayroll.Application.Common;

public sealed class PayrollSettings
{
    public const string SectionName = "PayrollSettings";

    public string Currency { get; set; } = "USD";
    public decimal SocialInsuranceRate { get; set; } = 0.08m;
    public decimal? SocialInsuranceCap { get; set; } = 400.00m;
    public List<TaxBracketSetting> TaxBrackets { get; set; } = new();
}

public sealed class TaxBracketSetting
{
    public string Label { get; set; } = string.Empty;
    public decimal? UpTo { get; set; }
    public decimal Rate { get; set; }
}

