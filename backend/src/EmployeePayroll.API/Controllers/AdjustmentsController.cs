using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeePayroll.API.Controllers;

[ApiController]
[Authorize]
public sealed class AdjustmentsController : ControllerBase
{
    private readonly IPayrollAdjustmentService _adjustmentService;

    public AdjustmentsController(IPayrollAdjustmentService adjustmentService)
    {
        _adjustmentService = adjustmentService;
    }

    [HttpGet("api/employees/{employeeId:guid}/adjustments")]
    [ProducesResponseType(typeof(IReadOnlyList<PayrollAdjustmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PayrollAdjustmentDto>>> GetForEmployeePeriod(
        Guid employeeId,
        [FromQuery] string month,
        CancellationToken cancellationToken)
    {
        var items = await _adjustmentService.GetForEmployeePeriodAsync(employeeId, month, cancellationToken);
        return Ok(items);
    }

    [HttpPost("api/adjustments")]
    [Authorize(Roles = "HR,PayrollClerk")]
    [ProducesResponseType(typeof(PayrollAdjustmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PayrollAdjustmentDto>> CreateAdjustment(
        [FromBody] CreatePayrollAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _adjustmentService.CreateAsync(request, cancellationToken);
        return Created($"api/employees/{created.EmployeeId}/adjustments?month={created.PayPeriod}", created);
    }

    [HttpDelete("api/adjustments/{id:guid}")]
    [Authorize(Roles = "HR,PayrollClerk")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAdjustment(Guid id, CancellationToken cancellationToken)
    {
        await _adjustmentService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

