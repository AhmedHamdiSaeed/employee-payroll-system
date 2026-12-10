using System.Text;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeePayroll.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "HR,PayrollClerk")]
public sealed class ImportsController(IImportService importService) : ControllerBase
{
    [HttpGet("template")]
    public async Task<IActionResult> DownloadTemplate(
        [FromQuery] int sampleRows = 0,
        [FromQuery] string format = "xlsx",
        [FromQuery] bool multiSheet = true,
        CancellationToken cancellationToken = default)
    {
        var (fileName, contentType, content) = await importService.GetEmployeesTemplateAsync(
            sampleRows,
            format,
            multiSheet,
            cancellationToken);
        return File(content, contentType, fileName);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ImportBatchDto>>> GetHistory(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await importService.GetHistoryAsync(pageNumber, pageSize, cancellationToken));

    [HttpPost("employees")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<ActionResult<ImportBatchDto>> ImportEmployees(IFormFile file, CancellationToken cancellationToken)
    {
        await using var ms = new MemoryStream();
        await file.CopyToAsync(ms, cancellationToken);
        var batch = await importService.EnqueueEmployeesImportAsync(file.FileName, ms.ToArray(), cancellationToken);
        return Accepted(batch);
    }

    [HttpGet("{id:guid}/report")]
    public async Task<IActionResult> DownloadReport(
        Guid id,
        [FromQuery] string format = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var (fileName, contentType, content) = await importService.DownloadReportAsync(id, format, cancellationToken);
        return File(content, contentType, fileName);
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class HolidaysController(ILeaveAndHolidayService leaveService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<PublicHolidayDto>>> GetHolidays(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await leaveService.GetHolidaysAsync(pageNumber, pageSize, cancellationToken));

    [HttpPost]
    [Authorize(Roles = "HR")]
    public async Task<ActionResult<PublicHolidayDto>> CreateHoliday(
        [FromBody] CreateHolidayRequest request,
        CancellationToken cancellationToken) =>
        Ok(await leaveService.CreateHolidayAsync(request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "HR")]
    public async Task<IActionResult> DeleteHoliday(Guid id, CancellationToken cancellationToken)
    {
        await leaveService.DeleteHolidayAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class LeavesController(ILeaveAndHolidayService leaveService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<LeaveRequestDto>>> GetLeaves(
        [FromQuery] Guid? employeeId,
        [FromQuery] LeaveStatus? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await leaveService.GetLeaveRequestsAsync(employeeId, status, pageNumber, pageSize, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<LeaveRequestDto>> SubmitLeave(
        [FromBody] CreateLeaveRequest request,
        CancellationToken cancellationToken) =>
        Ok(await leaveService.SubmitLeaveAsync(request, cancellationToken));

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = "HR,DepartmentManager")]
    public async Task<ActionResult<LeaveRequestDto>> ApproveLeave(Guid id, CancellationToken cancellationToken) =>
        Ok(await leaveService.ApproveLeaveAsync(id, cancellationToken));

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = "HR,DepartmentManager")]
    public async Task<ActionResult<LeaveRequestDto>> RejectLeave(Guid id, CancellationToken cancellationToken) =>
        Ok(await leaveService.RejectLeaveAsync(id, cancellationToken));
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class OrganizationController(IOrganizationService orgService) : ControllerBase
{
    [HttpGet("branches")]
    public async Task<ActionResult<PagedResult<BranchDto>>> GetBranches(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await orgService.GetBranchesAsync(pageNumber, pageSize, cancellationToken));

    [HttpPost("branches")]
    [Authorize(Roles = "HR")]
    public async Task<ActionResult<BranchDto>> CreateBranch([FromBody] CreateBranchRequest request, CancellationToken cancellationToken) =>
        Ok(await orgService.CreateBranchAsync(request, cancellationToken));

    [HttpDelete("branches/{id:guid}")]
    [Authorize(Roles = "HR")]
    public async Task<IActionResult> DeleteBranch(Guid id, CancellationToken cancellationToken)
    {
        await orgService.DeleteBranchAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("departments")]
    public async Task<ActionResult<PagedResult<DepartmentEntityDto>>> GetDepartments(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await orgService.GetDepartmentsAsync(pageNumber, pageSize, cancellationToken));

    [HttpPost("departments")]
    [Authorize(Roles = "HR")]
    public async Task<ActionResult<DepartmentEntityDto>> CreateDepartment([FromBody] CreateDepartmentRequest request, CancellationToken cancellationToken) =>
        Ok(await orgService.CreateDepartmentAsync(request, cancellationToken));

    [HttpDelete("departments/{id:guid}")]
    [Authorize(Roles = "HR")]
    public async Task<IActionResult> DeleteDepartment(Guid id, CancellationToken cancellationToken)
    {
        await orgService.DeleteDepartmentAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("job-titles")]
    public async Task<ActionResult<PagedResult<JobTitleEntityDto>>> GetJobTitles(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await orgService.GetJobTitlesAsync(pageNumber, pageSize, cancellationToken));

    [HttpPost("job-titles")]
    [Authorize(Roles = "HR")]
    public async Task<ActionResult<JobTitleEntityDto>> CreateJobTitle([FromBody] CreateJobTitleRequest request, CancellationToken cancellationToken) =>
        Ok(await orgService.CreateJobTitleAsync(request, cancellationToken));

    [HttpDelete("job-titles/{id:guid}")]
    [Authorize(Roles = "HR")]
    public async Task<IActionResult> DeleteJobTitle(Guid id, CancellationToken cancellationToken)
    {
        await orgService.DeleteJobTitleAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("chart")]
    public async Task<ActionResult<PagedResult<OrgChartNodeDto>>> GetOrgChart(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await orgService.GetOrgChartAsync(pageNumber, pageSize, cancellationToken));
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class LoansController(ILoanService loanService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<EmployeeLoanDto>>> GetLoans(
        [FromQuery] Guid? employeeId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await loanService.GetLoansAsync(employeeId, pageNumber, pageSize, cancellationToken));

    [HttpPost]
    [Authorize(Roles = "HR,PayrollClerk")]
    public async Task<ActionResult<EmployeeLoanDto>> CreateLoan(
        [FromBody] CreateLoanRequest request,
        CancellationToken cancellationToken) =>
        Ok(await loanService.CreateLoanAsync(request, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "HR")]
    public async Task<ActionResult<EmployeeLoanDto>> CancelLoan(Guid id, CancellationToken cancellationToken) =>
        Ok(await loanService.CancelLoanAsync(id, cancellationToken));
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationLogDto>>> GetRecent(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await notificationService.GetRecentAsync(pageNumber, pageSize, cancellationToken));
}

[ApiController]
[Authorize]
public sealed class DocumentsAndAssetsController(IDocumentAndAssetService service) : ControllerBase
{
    [HttpGet("api/employees/{employeeId:guid}/documents")]
    public async Task<ActionResult<PagedResult<EmployeeDocumentDto>>> GetDocuments(
        Guid employeeId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await service.GetDocumentsAsync(employeeId, pageNumber, pageSize, cancellationToken));

    [HttpPost("api/documents")]
    [Authorize(Roles = "HR")]
    public async Task<ActionResult<EmployeeDocumentDto>> AddDocument([FromBody] CreateDocumentRequest request, CancellationToken cancellationToken) =>
        Ok(await service.AddDocumentAsync(request, cancellationToken));

    [HttpDelete("api/documents/{id:guid}")]
    [Authorize(Roles = "HR")]
    public async Task<IActionResult> DeleteDocument(Guid id, CancellationToken cancellationToken)
    {
        await service.DeleteDocumentAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("api/assets")]
    public async Task<ActionResult<PagedResult<CompanyAssetDto>>> GetAssets(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await service.GetAssetsAsync(pageNumber, pageSize, cancellationToken));

    [HttpPost("api/assets")]
    [Authorize(Roles = "HR")]
    public async Task<ActionResult<CompanyAssetDto>> CreateAsset([FromBody] CreateAssetRequest request, CancellationToken cancellationToken) =>
        Ok(await service.CreateAssetAsync(request, cancellationToken));

    [HttpPost("api/assets/{assetId:guid}/assign")]
    [Authorize(Roles = "HR")]
    public async Task<ActionResult<CompanyAssetDto>> AssignAsset(Guid assetId, [FromBody] AssignAssetRequest request, CancellationToken cancellationToken) =>
        Ok(await service.AssignAssetAsync(assetId, request, cancellationToken));

    [HttpPost("api/assets/{assetId:guid}/return")]
    [Authorize(Roles = "HR")]
    public async Task<ActionResult<CompanyAssetDto>> ReturnAsset(Guid assetId, CancellationToken cancellationToken) =>
        Ok(await service.ReturnAssetAsync(assetId, cancellationToken));
}

