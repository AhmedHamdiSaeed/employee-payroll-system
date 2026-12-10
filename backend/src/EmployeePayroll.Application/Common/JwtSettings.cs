namespace EmployeePayroll.Application.Common;

public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "EmployeePayroll.API";
    public string Audience { get; set; } = "EmployeePayroll.Client";
    public int ExpirationMinutes { get; set; } = 480;
}

