using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeePayroll.API.Controllers;

[ApiController]
[Route("api/payroll-runs")]
[Authorize(Roles = "HR,PayrollClerk,FinanceApprover")]
public sealed class PayrollRunsController : ControllerBase
{
    private readonly IPayrollRunService _payrollRunService;

    public PayrollRunsController(IPayrollRunService payrollRunService)
    {
        _payrollRunService = payrollRunService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PayrollRunSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<PayrollRunSummaryDto>>> GetRuns(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var runs = await _payrollRunService.GetPagedAsync(pageNumber, pageSize, cancellationToken);
        return Ok(runs);
    }

    [HttpGet("{id:guid}/snapshots")]
    [ProducesResponseType(typeof(PagedResult<PayslipSnapshotSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<PayslipSnapshotSummaryDto>>> GetRunSnapshots(
        Guid id,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var snapshots = await _payrollRunService.GetSnapshotsPagedAsync(id, pageNumber, pageSize, cancellationToken);
        return Ok(snapshots);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PayrollRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PayrollRunDto>> GetRunById(Guid id, CancellationToken cancellationToken)
    {
        var run = await _payrollRunService.GetByIdAsync(id, cancellationToken);
        return Ok(run);
    }

    [HttpPost]
    [Authorize(Roles = "HR,PayrollClerk")]
    [ProducesResponseType(typeof(PayrollRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PayrollRunDto>> CreateOrRecalculateDraft(
        [FromBody] CreatePayrollRunRequest request,
        CancellationToken cancellationToken)
    {
        var run = await _payrollRunService.CreateOrRecalculateDraftAsync(request, cancellationToken);
        return Ok(run);
    }

    [HttpPost("{id:guid}/review")]
    [Authorize(Roles = "HR,PayrollClerk,FinanceApprover")]
    [ProducesResponseType(typeof(PayrollRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PayrollRunDto>> ReviewRun(Guid id, CancellationToken cancellationToken)
    {
        var run = await _payrollRunService.ReviewAsync(id, cancellationToken);
        return Ok(run);
    }

    [HttpPost("{id:guid}/finalize")]
    [Authorize(Roles = "HR,FinanceApprover")]
    [ProducesResponseType(typeof(PayrollRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PayrollRunDto>> FinalizeRun(Guid id, CancellationToken cancellationToken)
    {
        var run = await _payrollRunService.FinalizeAsync(id, cancellationToken);
        return Ok(run);
    }

    [HttpPost("{id:guid}/mark-paid")]
    [Authorize(Roles = "HR,FinanceApprover")]
    [ProducesResponseType(typeof(PayrollRunDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PayrollRunDto>> MarkPaid(Guid id, CancellationToken cancellationToken)
    {
        var run = await _payrollRunService.MarkPaidAsync(id, cancellationToken);
        return Ok(run);
    }

    [HttpGet("{id:guid}/export-csv")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportCsv(Guid id, CancellationToken cancellationToken)
    {
        var (fileName, content) = await _payrollRunService.ExportCsvAsync(id, cancellationToken);
        return File(content, "text/csv", fileName);
    }

    [HttpGet("{id:guid}/export-wps")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportWps(Guid id, CancellationToken cancellationToken)
    {
        var (fileName, content) = await _payrollRunService.ExportWpsAsync(id, cancellationToken);
        return File(content, "text/csv", fileName);
    }
}
