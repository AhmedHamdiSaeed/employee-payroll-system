using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeePayroll.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "HR,PayrollClerk,FinanceApprover")]
public sealed class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;

    public AnalyticsController(IAnalyticsService analyticsService)
    {
        _analyticsService = analyticsService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PayrollAnalyticsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PayrollAnalyticsDto>> GetDashboard(
        [FromQuery] string month,
        CancellationToken cancellationToken)
    {
        var result = await _analyticsService.GetDashboardAsync(month, cancellationToken);
        return Ok(result);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "HR")]
public sealed class SettingsController : ControllerBase
{
    private readonly IPayrollConfigurationService _configService;

    public SettingsController(IPayrollConfigurationService configService)
    {
        _configService = configService;
    }

    [HttpGet("payroll")]
    [ProducesResponseType(typeof(PayrollConfigurationDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PayrollConfigurationDto>> GetPayrollSettings(CancellationToken cancellationToken)
    {
        var config = await _configService.GetActiveAsync(cancellationToken);
        return Ok(config);
    }

    [HttpPut("payroll")]
    [ProducesResponseType(typeof(PayrollConfigurationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PayrollConfigurationDto>> UpdatePayrollSettings(
        [FromBody] UpdatePayrollConfigurationRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _configService.UpdateAsync(request, cancellationToken);
        return Ok(updated);
    }
}

[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "HR")]
public sealed class AuditLogsController : ControllerBase
{
    private readonly IAuditLogService _auditLogService;

    public AuditLogsController(IAuditLogService auditLogService)
    {
        _auditLogService = auditLogService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AuditLogDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AuditLogDto>>> GetAuditLogs(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? entityType = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _auditLogService.GetPagedAsync(pageNumber, pageSize, entityType, cancellationToken);
        return Ok(result);
    }
}

