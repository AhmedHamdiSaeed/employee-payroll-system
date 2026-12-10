using System.Text.Json;
using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Interfaces;
using Microsoft.Extensions.Options;

namespace EmployeePayroll.Application.Services;

public sealed class PayrollSettingsProvider : IPayrollSettingsProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPayrollConfigurationRepository _configRepository;
    private readonly PayrollSettings _fallbackSettings;

    public PayrollSettingsProvider(
        IPayrollConfigurationRepository configRepository,
        IOptions<PayrollSettings> fallbackOptions)
    {
        _configRepository = configRepository;
        _fallbackSettings = fallbackOptions.Value;
    }

    public async Task<PayrollSettings> GetEffectiveSettingsAsync(CancellationToken cancellationToken = default)
    {
        var dbConfig = await _configRepository.GetActiveAsync(cancellationToken);
        if (dbConfig is null)
        {
            return _fallbackSettings;
        }

        var brackets = JsonSerializer.Deserialize<List<TaxBracketSetting>>(dbConfig.TaxBracketsJson, JsonOptions)
                       ?? new List<TaxBracketSetting>();

        return new PayrollSettings
        {
            Currency = dbConfig.Currency,
            SocialInsuranceRate = dbConfig.SocialInsuranceRate,
            SocialInsuranceCap = dbConfig.SocialInsuranceCap,
            TaxBrackets = brackets
        };
    }
}
