using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;

namespace EmployeePayroll.Application.Services;

public sealed class AuditLogService : IAuditLogService
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly TimeProvider _timeProvider;

    public AuditLogService(
        IAuditLogRepository auditLogRepository,
        ICurrentUserService currentUser,
        TimeProvider? timeProvider = null)
    {
        _auditLogRepository = auditLogRepository;
        _currentUser = currentUser;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PagedResult<AuditLogDto>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        string? entityType = null,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsHr)
        {
            throw new ForbiddenException("Only HR users can view audit logs.");
        }

        var safePage = Math.Max(1, pageNumber);
        var safeSize = Math.Clamp(pageSize, 1, 100);
        var paged = await _auditLogRepository.GetPagedAsync(safePage, safeSize, entityType, cancellationToken);

        var items = paged.Items
            .Select(x => new AuditLogDto(
                x.Id,
                x.ActorEmail,
                x.Action,
                x.EntityType,
                x.EntityId,
                x.Summary,
                x.OccurredAtUtc))
            .ToList();

        return new PagedResult<AuditLogDto>(items, paged.PageNumber, paged.PageSize, paged.TotalCount);
    }

    public async Task RecordAsync(
        string action,
        string entityType,
        string entityId,
        string summary,
        CancellationToken cancellationToken = default)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorEmail = _currentUser.Email ?? "system@payrollpro.local",
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Summary = summary,
            OccurredAtUtc = _timeProvider.GetUtcNow()
        };

        await _auditLogRepository.AddAsync(log, cancellationToken);
    }
}
