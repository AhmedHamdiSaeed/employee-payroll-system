using System.Text.Json;
using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;
using EmployeePayroll.Domain.ValueObjects;
using FluentValidation;
using Microsoft.Extensions.Options;

namespace EmployeePayroll.Application.Services;

public sealed class PayrollConfigurationService : IPayrollConfigurationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPayrollConfigurationRepository _configRepository;
    private readonly PayrollSettings _fallbackSettings;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IValidator<UpdatePayrollConfigurationRequest> _validator;
    private readonly TimeProvider _timeProvider;

    public PayrollConfigurationService(
        IPayrollConfigurationRepository configRepository,
        IOptions<PayrollSettings> fallbackOptions,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditLogService auditLogService,
        IValidator<UpdatePayrollConfigurationRequest> validator,
        TimeProvider? timeProvider = null)
    {
        _configRepository = configRepository;
        _fallbackSettings = fallbackOptions.Value;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _validator = validator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PayrollConfigurationDto> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can view payroll configuration settings.");
        }

        var entity = await _configRepository.GetActiveAsync(cancellationToken);
        if (entity is null)
        {
            var now = _timeProvider.GetUtcNow();
            return new PayrollConfigurationDto(
                Guid.Empty,
                _fallbackSettings.Currency,
                _fallbackSettings.SocialInsuranceRate,
                _fallbackSettings.SocialInsuranceCap,
                _fallbackSettings.TaxBrackets,
                now,
                now,
                "system-defaults");
        }

        var brackets = JsonSerializer.Deserialize<List<TaxBracketSetting>>(entity.TaxBracketsJson, JsonOptions)
                       ?? new List<TaxBracketSetting>();

        return new PayrollConfigurationDto(
            entity.Id,
            entity.Currency,
            entity.SocialInsuranceRate,
            entity.SocialInsuranceCap,
            brackets,
            entity.EffectiveFromUtc,
            entity.UpdatedAtUtc,
            entity.UpdatedByEmail);
    }

    public async Task<PayrollConfigurationDto> UpdateAsync(
        UpdatePayrollConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can update payroll configuration settings.");
        }

        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var sortedBrackets = request.TaxBrackets
            .OrderBy(b => b.UpTo ?? decimal.MaxValue)
            .Select(b => new TaxBracketSetting
            {
                Label = b.Label.Trim(),
                UpTo = b.UpTo.HasValue ? Money.Round(b.UpTo.Value) : null,
                Rate = b.Rate
            })
            .ToList();

        var now = _timeProvider.GetUtcNow();
        var actor = _currentUser.Email ?? "hr@payrollpro.local";
        var existing = await _configRepository.GetActiveAsync(cancellationToken);

        if (existing is null)
        {
            existing = new PayrollConfiguration
            {
                Id = Guid.NewGuid(),
                Currency = request.Currency.Trim().ToUpperInvariant(),
                SocialInsuranceRate = request.SocialInsuranceRate,
                SocialInsuranceCap = request.SocialInsuranceCap.HasValue
                    ? Money.Round(request.SocialInsuranceCap.Value)
                    : null,
                TaxBracketsJson = JsonSerializer.Serialize(sortedBrackets, JsonOptions),
                EffectiveFromUtc = now,
                UpdatedAtUtc = now,
                UpdatedByEmail = actor
            };
            await _configRepository.AddAsync(existing, cancellationToken);
        }
        else
        {
            existing.Currency = request.Currency.Trim().ToUpperInvariant();
            existing.SocialInsuranceRate = request.SocialInsuranceRate;
            existing.SocialInsuranceCap = request.SocialInsuranceCap.HasValue
                ? Money.Round(request.SocialInsuranceCap.Value)
                : null;
            existing.TaxBracketsJson = JsonSerializer.Serialize(sortedBrackets, JsonOptions);
            existing.EffectiveFromUtc = now;
            existing.UpdatedAtUtc = now;
            existing.UpdatedByEmail = actor;
            _configRepository.Update(existing);
        }

        await _auditLogService.RecordAsync(
            "SettingsUpdated",
            "PayrollConfiguration",
            existing.Id.ToString(),
            $"Updated payroll settings ({existing.Currency}, SI rate {existing.SocialInsuranceRate:P1}, {sortedBrackets.Count} tax tiers).",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new PayrollConfigurationDto(
            existing.Id,
            existing.Currency,
            existing.SocialInsuranceRate,
            existing.SocialInsuranceCap,
            sortedBrackets,
            existing.EffectiveFromUtc,
            existing.UpdatedAtUtc,
            existing.UpdatedByEmail);
    }
}
