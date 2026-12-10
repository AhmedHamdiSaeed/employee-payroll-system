using ClosedXML.Excel;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Application.Services;
using EmployeePayroll.Application.Validators;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace EmployeePayroll.UnitTests.Services;

public sealed class ImportServiceTests
{
    private readonly IImportBatchRepository _importRepo = Substitute.For<IImportBatchRepository>();
    private readonly IEmployeeRepository _employeeRepo = Substitute.For<IEmployeeRepository>();
    private readonly IOrganizationRepository _orgRepo = Substitute.For<IOrganizationRepository>();
    private readonly IHolidayRepository _holidayRepo = Substitute.For<IHolidayRepository>();
    private readonly ILeaveRequestRepository _leaveRepo = Substitute.For<ILeaveRequestRepository>();
    private readonly ILoanRepository _loanRepo = Substitute.For<ILoanRepository>();
    private readonly IDocumentRepository _docRepo = Substitute.For<IDocumentRepository>();
    private readonly IAssetRepository _assetRepo = Substitute.For<IAssetRepository>();
    private readonly IPayrollAdjustmentRepository _adjRepo = Substitute.For<IPayrollAdjustmentRepository>();
    private readonly INotificationRepository _notifRepo = Substitute.For<INotificationRepository>();
    private readonly IImportBackgroundScheduler _scheduler = Substitute.For<IImportBackgroundScheduler>();
    private readonly IImportProgressNotifier _notifier = Substitute.For<IImportProgressNotifier>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IAuditLogService _auditLogService = Substitute.For<IAuditLogService>();

    private ImportService CreateSut() => new(
        _importRepo,
        _employeeRepo,
        _orgRepo,
        _holidayRepo,
        _leaveRepo,
        _loanRepo,
        _docRepo,
        _assetRepo,
        _adjRepo,
        _notifRepo,
        _scheduler,
        _notifier,
        _unitOfWork,
        _currentUser,
        _auditLogService,
        new CreateEmployeeRequestValidator(),
        NullLogger<ImportService>.Instance);

    public ImportServiceTests()
    {
        _currentUser.IsPayrollOperator.Returns(true);
        _currentUser.Email.Returns("clerk@payrollpro.local");
        _orgRepo.GetBranchesAsync(Arg.Any<CancellationToken>())
            .Returns([new Branch { Id = Guid.NewGuid(), Code = "HQ-US", Name = "Headquarters", City = "New York", Country = "USA" }]);
        _orgRepo.GetDepartmentsAsync(Arg.Any<CancellationToken>())
            .Returns([new DepartmentEntity { Id = Guid.NewGuid(), Code = "ENG", Name = "Engineering", CostCenter = "CC-100" }]);
        _orgRepo.GetJobTitlesAsync(Arg.Any<CancellationToken>())
            .Returns([new JobTitleEntity { Id = Guid.NewGuid(), Code = "SWE-P", Title = "Backend Software Engineer" }]);
    }

    [Fact]
    public async Task GetEmployeesTemplateAsync_DefaultEmptyMultiSheet_ShouldContainAllStyledSheetsWithZeroDataRows()
    {
        var sut = CreateSut();

        var (fileName, contentType, content) = await sut.GetEmployeesTemplateAsync();

        fileName.Should().Be("payrollpro-import-template.xlsx");
        contentType.Should().Be(ImportService.ExcelContentType);

        using var ms = new MemoryStream(content);
        using var wb = new XLWorkbook(ms);

        string[] expectedSheets =
        [
            "Branches", "Departments", "JobTitles", "Employees",
            "PublicHolidays", "LeaveRequests", "EmployeeLoans",
            "CompanyAssets", "EmployeeDocuments", "PayrollAdjustments", "Lookups"
        ];
        wb.Worksheets.Select(w => w.Name).Should().Contain(expectedSheets);

        foreach (var ws in wb.Worksheets)
        {
            ws.Cell(1, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should().Be(XLColor.FromHtml("#FFF9C4").Color.ToArgb());
            ws.Cell(3, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should().Be(XLColor.FromHtml("#D9E1F2").Color.ToArgb());
            ws.Cell(3, 1).GetRichText().Should().Contain(rt => rt.Text.Contains('*') && rt.FontColor.Color.ToArgb() == XLColor.Red.Color.ToArgb());
            if (ws.Name != "Lookups")
            {
                ws.LastRowUsed()!.RowNumber().Should().Be(3);
            }
        }
    }

    [Fact]
    public async Task DownloadReportAsync_ShouldGenerateStyledMultiSheetExcelReport()
    {
        var sut = CreateSut();
        var batchId = Guid.NewGuid();
        _importRepo.GetByIdAsync(batchId, Arg.Any<CancellationToken>())
            .Returns(new ImportBatch
            {
                Id = batchId,
                FileName = "payrollpro-full-seed-1000.xlsx",
                Status = ImportBatchStatus.Completed,
                UploadedByEmail = "hr@payrollpro.local",
                TotalRows = 2,
                SucceededRows = 1,
                FailedRows = 1,
                ResultReportCsv =
                    "Sheet,RowNumber,Key,Result,Details\n" +
                    "Branches,4,HQ-US,Failed,\"Duplicate Branch Code 'HQ-US' already exists.\"\n" +
                    "Employees,4,sara.ali@payrollpro.local,Succeeded,\"Imported employee.\"\n"
            });

        var (fileName, contentType, bytes) = await sut.DownloadReportAsync(batchId);

        fileName.Should().Be($"import-report-{batchId:N}.xlsx");
        contentType.Should().Be(ImportService.ExcelContentType);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        wb.Worksheets.Select(w => w.Name).Should().Contain(["Summary", "Branches", "Employees"]);

        foreach (var tab in wb.Worksheets)
        {
            tab.Cell(1, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should().Be(XLColor.FromHtml("#FFF9C4").Color.ToArgb());
            tab.Cell(3, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should().Be(XLColor.FromHtml("#D9E1F2").Color.ToArgb());
        }

        wb.Worksheet("Branches").Cell(4, 3).GetString().Should().Be("Failed");
        wb.Worksheet("Employees").Cell(4, 3).GetString().Should().Be("Succeeded");
    }

    [Fact]
    public async Task GetEmployeesTemplateAsync_With1000RowsAndMultiSheet_ShouldProduceAllStyledSheetsWithRealisticDataAndRedRequiredStars()
    {
        var sut = CreateSut();

        var (fileName, contentType, content) = await sut.GetEmployeesTemplateAsync(1000, "xlsx", multiSheet: true);

        fileName.Should().Be("payrollpro-full-seed-1000.xlsx");
        contentType.Should().Be(ImportService.ExcelContentType);

        using var ms = new MemoryStream(content);
        using var wb = new XLWorkbook(ms);

        string[] expectedSheets =
        [
            "Branches", "Departments", "JobTitles", "Employees",
            "PublicHolidays", "LeaveRequests", "EmployeeLoans",
            "CompanyAssets", "EmployeeDocuments", "PayrollAdjustments", "Lookups"
        ];
        wb.Worksheets.Select(w => w.Name).Should().Contain(expectedSheets);

        foreach (var sheetName in expectedSheets)
        {
            var ws = wb.Worksheet(sheetName);
            ws.Cell(1, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should().Be(XLColor.FromHtml("#FFF9C4").Color.ToArgb());
            ws.Cell(3, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should().Be(XLColor.FromHtml("#D9E1F2").Color.ToArgb());
            ws.Cell(3, 1).GetRichText().Should().Contain(rt => rt.Text.Contains('*') && rt.FontColor.Color.ToArgb() == XLColor.Red.Color.ToArgb());
        }

        var empWs = wb.Worksheet("Employees");
        empWs.LastRowUsed()!.RowNumber().Should().Be(1003);
        var sampledNames = Enumerable.Range(4, 25).Select(r => empWs.Cell(r, 1).GetString()).ToList();
        sampledNames.Should().OnlyContain(n => !n.StartsWith("Employee ", StringComparison.OrdinalIgnoreCase));
        sampledNames.Distinct().Count().Should().BeGreaterThan(15);
    }

    [Fact]
    public async Task EnqueueAndProcessBatchAsync_ShouldValidateAllColumnsAndBroadcastSignalRCompletion()
    {
        var sut = CreateSut();
        var existingMgrId = Guid.NewGuid();
        _employeeRepo.GetEmailIdMapAsync(Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase)
            {
                ["maya.lin@payrollpro.local"] = existingMgrId
            });

        _scheduler.EnqueueEmployeeImport(Arg.Any<Guid>()).Returns("hf-job-42");

        var csv = string.Join("\n",
            "FullName *,Email *,JobTitle *,Department *,HireDate *,BaseMonthlySalary *,Status *,Branch,ManagerEmail,BankName,Iban,BankAccountNumber",
            "Rami Mansour,rami.mansour@payrollpro.local,Backend Software Engineer,Engineering,2026-01-15,5200.00,Active,Headquarters,maya.lin@payrollpro.local,Chase Bank,US64CHAS000100001234,10001234",
            ",bad-email,,,2099-05-01,-50,Suspended,GhostBranch,unknown@payrollpro.local,Bank,12,!!");

        ImportBatch? storedBatch = null;
        _importRepo.AddAsync(Arg.Do<ImportBatch>(b => storedBatch = b), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        _importRepo.GetTrackedByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(_ => storedBatch);

        var queued = await sut.EnqueueEmployeesImportAsync("employees.csv", System.Text.Encoding.UTF8.GetBytes(csv));
        queued.Status.Should().Be(ImportBatchStatus.Queued);
        queued.HangfireJobId.Should().Be("hf-job-42");

        await sut.ProcessBatchAsync(queued.Id);

        storedBatch!.Status.Should().Be(ImportBatchStatus.Completed);
        storedBatch.SucceededRows.Should().Be(1);
        storedBatch.FailedRows.Should().Be(1);
        storedBatch.SourceFileBytes.Should().BeNull();
        storedBatch.ResultReportCsv.Should().Contain("FullName * is required");
        storedBatch.ResultReportCsv.Should().Contain("GhostBranch");
        storedBatch.ResultReportCsv.Should().Contain("unknown@payrollpro.local");

        await _notifier.Received(1).NotifyCompletedAsync(
            Arg.Is<ImportProgressNotification>(n =>
                n.BatchId == queued.Id &&
                n.Status == ImportBatchStatus.Completed &&
                n.SucceededRows == 1 &&
                n.FailedRows == 1),
            Arg.Any<CancellationToken>());
    }
}
