using System.Globalization;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;
using EmployeePayroll.Domain.ValueObjects;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace EmployeePayroll.Application.Services;

public sealed partial class ImportService : IImportService
{
    public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string CsvContentType = "text/csv";

    private static readonly (string Key, string HeaderLabel, bool Required)[] TemplateColumns =
    [
        ("FullName", "FullName", true),
        ("Email", "Email", true),
        ("JobTitle", "JobTitle", true),
        ("Department", "Department", true),
        ("HireDate", "HireDate", true),
        ("BaseMonthlySalary", "BaseMonthlySalary", true),
        ("Status", "Status", true),
        ("Branch", "Branch", false),
        ("ManagerEmail", "ManagerEmail", false),
        ("BankName", "BankName", false),
        ("Iban", "Iban", false),
        ("BankAccountNumber", "BankAccountNumber", false)
    ];

    private readonly IImportBatchRepository _importRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IImportBackgroundScheduler _backgroundScheduler;
    private readonly IImportProgressNotifier _progressNotifier;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IValidator<CreateEmployeeRequest> _employeeValidator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ImportService> _logger;

    public ImportService(
        IImportBatchRepository importRepository,
        IEmployeeRepository employeeRepository,
        IOrganizationRepository organizationRepository,
        INotificationRepository notificationRepository,
        IImportBackgroundScheduler backgroundScheduler,
        IImportProgressNotifier progressNotifier,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditLogService auditLogService,
        IValidator<CreateEmployeeRequest> employeeValidator,
        ILogger<ImportService> logger,
        TimeProvider? timeProvider = null)
    {
        _importRepository = importRepository;
        _employeeRepository = employeeRepository;
        _organizationRepository = organizationRepository;
        _notificationRepository = notificationRepository;
        _backgroundScheduler = backgroundScheduler;
        _progressNotifier = progressNotifier;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _employeeValidator = employeeValidator;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<(string FileName, string ContentType, byte[] Content)> GetEmployeesTemplateAsync(
        int sampleRows = 1,
        string format = "xlsx",
        CancellationToken cancellationToken = default)
    {
        var boundedRows = Math.Clamp(sampleRows, 1, 5000);
        var dataset = RealisticEmployeeDatasetGenerator.Generate(boundedRows);

        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            var csv = new StringBuilder();
            csv.AppendLine(string.Join(",", TemplateColumns.Select(c => c.Key)));
            foreach (var r in dataset)
            {
                csv.AppendLine(string.Join(",",
                    EscapeCsv(r.FullName),
                    EscapeCsv(r.Email),
                    EscapeCsv(r.JobTitle),
                    EscapeCsv(r.Department),
                    r.HireDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    r.BaseMonthlySalary.ToString("0.00", CultureInfo.InvariantCulture),
                    r.Status.ToString(),
                    EscapeCsv(r.Branch),
                    EscapeCsv(r.ManagerEmail),
                    EscapeCsv(r.BankName),
                    EscapeCsv(r.Iban),
                    EscapeCsv(r.BankAccountNumber)));
            }

            var csvFileName = boundedRows > 1
                ? $"employees-sample-{boundedRows}.csv"
                : "employees-import-template.csv";
            return (csvFileName, CsvContentType, Encoding.UTF8.GetBytes(csv.ToString()));
        }

        var branches = await _organizationRepository.GetBranchesAsync(cancellationToken);
        var departments = await _organizationRepository.GetDepartmentsAsync(cancellationToken);
        var jobTitles = await _organizationRepository.GetJobTitlesAsync(cancellationToken);

        var bytes = BuildStyledExcelWorkbook(
            dataset,
            branches.Select(b => b.Name).ToList(),
            departments.Select(d => d.Name).ToList(),
            jobTitles.Select(j => j.Title).ToList());

        var xlsxFileName = boundedRows > 1
            ? $"employees-sample-{boundedRows}.xlsx"
            : "employees-import-template.xlsx";
        return (xlsxFileName, ExcelContentType, bytes);
    }

    public async Task<ImportBatchDto> EnqueueEmployeesImportAsync(
        string fileName,
        byte[] fileBytes,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can import employee data.");
        }

        if (fileBytes.Length == 0)
        {
            throw new BusinessRuleException("Uploaded file is empty.", "empty_import_file");
        }

        var normalizedName = string.IsNullOrWhiteSpace(fileName) ? "import.xlsx" : Path.GetFileName(fileName);
        var ext = Path.GetExtension(normalizedName).ToLowerInvariant();
        if (ext is not ".xlsx" and not ".csv")
        {
            throw new BusinessRuleException("Only .xlsx (Excel) or .csv files are supported for employee import.", "unsupported_import_format");
        }

        var batch = new ImportBatch
        {
            Id = Guid.NewGuid(),
            EntityType = "Employees",
            FileName = normalizedName,
            Status = ImportBatchStatus.Queued,
            SourceFileBytes = fileBytes,
            UploadedByEmail = _currentUser.Email ?? "hr@payrollpro.local",
            ResultReportCsv = "RowNumber,Email,Result,Details\n",
            CreatedAtUtc = _timeProvider.GetUtcNow()
        };

        await _importRepository.AddAsync(batch, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var jobId = _backgroundScheduler.EnqueueEmployeeImport(batch.Id);
        var tracked = await _importRepository.GetTrackedByIdAsync(batch.Id, cancellationToken);
        if (tracked is not null)
        {
            tracked.HangfireJobId = jobId;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            batch = tracked;
        }

        await _progressNotifier.NotifyProgressAsync(
            new ImportProgressNotification(
                batch.Id,
                batch.FileName,
                ImportBatchStatus.Queued,
                0,
                0,
                0,
                0,
                batch.UploadedByEmail,
                "Your file has been received and queued for background processing."),
            cancellationToken);

        return MapToDto(batch);
    }

    public async Task ProcessBatchAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        var batch = await _importRepository.GetTrackedByIdAsync(batchId, cancellationToken);
        if (batch is null)
        {
            _logger.LogWarning("Hangfire import job could not locate ImportBatch {BatchId}.", batchId);
            return;
        }

        try
        {
            batch.Status = ImportBatchStatus.Processing;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _progressNotifier.NotifyProgressAsync(
                new ImportProgressNotification(
                    batch.Id,
                    batch.FileName,
                    ImportBatchStatus.Processing,
                    0,
                    0,
                    0,
                    0,
                    batch.UploadedByEmail,
                    "Validating columns and processing rows..."),
                cancellationToken);

            var payload = batch.SourceFileBytes
                ?? throw new BusinessRuleException("Import file payload missing.", "missing_import_payload");

            var ext = Path.GetExtension(batch.FileName).ToLowerInvariant();
            var parsedRows = ext == ".xlsx"
                ? ParseExcelRows(payload)
                : ParseCsvRows(Encoding.UTF8.GetString(payload));

            if (parsedRows.Count == 0)
            {
                throw new BusinessRuleException("Uploaded file contains headers but zero data rows.", "no_import_rows");
            }

            var now = _timeProvider.GetUtcNow();
            var today = DateOnly.FromDateTime(now.UtcDateTime);

            var existingEmailIds = await _employeeRepository.GetEmailIdMapAsync(cancellationToken);
            var branches = await _organizationRepository.GetBranchesAsync(cancellationToken);
            var departments = await _organizationRepository.GetDepartmentsAsync(cancellationToken);
            var jobTitles = await _organizationRepository.GetJobTitlesAsync(cancellationToken);

            var branchByKey = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            foreach (var b in branches)
            {
                branchByKey.TryAdd(b.Name.Trim(), b.Id);
                branchByKey.TryAdd(b.Code.Trim(), b.Id);
            }

            var deptByKey = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in departments)
            {
                deptByKey.TryAdd(d.Name.Trim(), d.Id);
                deptByKey.TryAdd(d.Code.Trim(), d.Id);
            }

            var jobTitleByKey = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            foreach (var j in jobTitles)
            {
                jobTitleByKey.TryAdd(j.Title.Trim(), j.Id);
                jobTitleByKey.TryAdd(j.Code.Trim(), j.Id);
            }

            var report = new StringBuilder();
            report.AppendLine("RowNumber,Email,Result,Details");

            var totalRows = parsedRows.Count;
            var succeeded = 0;
            var failed = 0;

            batch.TotalRows = totalRows;
            await _progressNotifier.NotifyProgressAsync(
                new ImportProgressNotification(
                    batch.Id,
                    batch.FileName,
                    ImportBatchStatus.Processing,
                    0,
                    totalRows,
                    0,
                    0,
                    batch.UploadedByEmail,
                    $"Validating {totalRows} rows..."),
                cancellationToken);

            for (var idx = 0; idx < parsedRows.Count; idx++)
            {
                var row = parsedRows[idx];
                var columnErrors = new List<string>();

                var fullName = row.GetValue("FullName").Trim();
                var rawEmail = row.GetValue("Email").Trim().ToLowerInvariant();
                var jobTitle = row.GetValue("JobTitle").Trim();
                var department = row.GetValue("Department").Trim();
                var rawHireDate = row.GetValue("HireDate").Trim();
                var rawSalary = row.GetValue("BaseMonthlySalary").Trim();
                var rawStatus = row.GetValue("Status").Trim();
                var rawBranch = row.GetValue("Branch").Trim();
                var rawManagerEmail = row.GetValue("ManagerEmail").Trim().ToLowerInvariant();
                var bankName = row.GetValue("BankName").Trim();
                var iban = row.GetValue("Iban").Replace(" ", string.Empty).Trim();
                var bankAccountNumber = row.GetValue("BankAccountNumber").Trim();

                // Required column validation
                if (string.IsNullOrWhiteSpace(fullName))
                    columnErrors.Add("FullName * is required.");
                else if (fullName.Length > 100)
                    columnErrors.Add("FullName exceeds 100 characters.");

                if (string.IsNullOrWhiteSpace(rawEmail))
                    columnErrors.Add("Email * is required.");
                else if (rawEmail.Length > 256 || !IsValidEmail(rawEmail))
                    columnErrors.Add($"Email '{rawEmail}' is invalid.");
                else if (existingEmailIds.ContainsKey(rawEmail))
                    columnErrors.Add($"Email '{rawEmail}' is duplicate or already exists.");

                if (string.IsNullOrWhiteSpace(jobTitle))
                    columnErrors.Add("JobTitle * is required.");
                else if (jobTitle.Length > 100)
                    columnErrors.Add("JobTitle exceeds 100 characters.");

                if (string.IsNullOrWhiteSpace(department))
                    columnErrors.Add("Department * is required.");
                else if (department.Length > 100)
                    columnErrors.Add("Department exceeds 100 characters.");

                DateOnly hireDate = default;
                if (string.IsNullOrWhiteSpace(rawHireDate))
                {
                    columnErrors.Add("HireDate * is required.");
                }
                else if (row.NativeHireDate.HasValue)
                {
                    hireDate = row.NativeHireDate.Value;
                    if (hireDate > today)
                        columnErrors.Add($"HireDate '{hireDate:yyyy-MM-dd}' cannot be in the future.");
                }
                else if (!TryParseFlexibleDate(rawHireDate, out hireDate))
                {
                    columnErrors.Add($"HireDate '{rawHireDate}' is invalid (expected YYYY-MM-DD).");
                }
                else if (hireDate > today)
                {
                    columnErrors.Add($"HireDate '{hireDate:yyyy-MM-dd}' cannot be in the future.");
                }

                decimal salary = 0m;
                if (string.IsNullOrWhiteSpace(rawSalary))
                {
                    columnErrors.Add("BaseMonthlySalary * is required.");
                }
                else if (!decimal.TryParse(rawSalary, NumberStyles.Number, CultureInfo.InvariantCulture, out salary) || salary <= 0m)
                {
                    columnErrors.Add($"BaseMonthlySalary '{rawSalary}' must be a positive decimal.");
                }

                EmployeeStatus status = EmployeeStatus.Active;
                if (string.IsNullOrWhiteSpace(rawStatus))
                {
                    columnErrors.Add("Status * is required (Active or Inactive).");
                }
                else if (!Enum.TryParse(rawStatus, ignoreCase: true, out status))
                {
                    columnErrors.Add($"Status '{rawStatus}' is invalid (use Active or Inactive).");
                }

                // Optional column validations
                Guid? branchId = null;
                if (!string.IsNullOrWhiteSpace(rawBranch))
                {
                    if (branchByKey.TryGetValue(rawBranch, out var matchedBranchId))
                        branchId = matchedBranchId;
                    else
                        columnErrors.Add($"Branch '{rawBranch}' does not match any configured branch.");
                }

                Guid? managerId = null;
                if (!string.IsNullOrWhiteSpace(rawManagerEmail))
                {
                    if (!IsValidEmail(rawManagerEmail))
                        columnErrors.Add($"ManagerEmail '{rawManagerEmail}' is not a valid email.");
                    else if (string.Equals(rawManagerEmail, rawEmail, StringComparison.OrdinalIgnoreCase))
                        columnErrors.Add("ManagerEmail cannot reference the employee's own email.");
                    else if (existingEmailIds.TryGetValue(rawManagerEmail, out var matchedMgrId))
                        managerId = matchedMgrId;
                    else
                        columnErrors.Add($"ManagerEmail '{rawManagerEmail}' was not found among existing employees or earlier rows.");
                }

                if (bankName.Length > 100)
                    columnErrors.Add("BankName exceeds 100 characters.");

                if (!string.IsNullOrWhiteSpace(iban))
                {
                    if (iban.Length > 64 || !IbanRegex().IsMatch(iban))
                        columnErrors.Add($"Iban '{iban}' must be 8-34 alphanumeric characters.");
                }

                if (!string.IsNullOrWhiteSpace(bankAccountNumber))
                {
                    if (bankAccountNumber.Length > 64 || !AccountNumberRegex().IsMatch(bankAccountNumber))
                        columnErrors.Add($"BankAccountNumber '{bankAccountNumber}' is invalid.");
                }

                if (columnErrors.Count == 0)
                {
                    var candidate = new CreateEmployeeRequest(
                        fullName,
                        rawEmail,
                        jobTitle,
                        department,
                        hireDate,
                        salary,
                        status,
                        null,
                        null,
                        BankName: string.IsNullOrWhiteSpace(bankName) ? null : bankName,
                        Iban: string.IsNullOrWhiteSpace(iban) ? null : iban,
                        BankAccountNumber: string.IsNullOrWhiteSpace(bankAccountNumber) ? null : bankAccountNumber,
                        BranchId: branchId,
                        DepartmentId: deptByKey.TryGetValue(department, out var dId) ? dId : null,
                        JobTitleId: jobTitleByKey.TryGetValue(jobTitle, out var jId) ? jId : null,
                        ManagerId: managerId);

                    var fluentValidation = await _employeeValidator.ValidateAsync(candidate, cancellationToken);
                    if (!fluentValidation.IsValid)
                    {
                        columnErrors.AddRange(fluentValidation.Errors.Select(e => e.ErrorMessage));
                    }
                }

                if (columnErrors.Count > 0)
                {
                    failed++;
                    var errText = string.Join("; ", columnErrors).Replace("\"", "'");
                    report.AppendLine($"{row.RowNumber},{EscapeCsv(rawEmail)},Failed,{EscapeCsv(errText)}");
                }
                else
                {
                    var newEmployeeId = Guid.NewGuid();
                    await _employeeRepository.AddAsync(new Employee
                    {
                        Id = newEmployeeId,
                        FullName = fullName,
                        Email = rawEmail,
                        JobTitle = jobTitle,
                        Department = department,
                        HireDate = hireDate,
                        BaseMonthlySalary = Money.Round(salary),
                        Status = status,
                        BranchId = branchId,
                        DepartmentId = deptByKey.TryGetValue(department, out var depId) ? depId : null,
                        JobTitleId = jobTitleByKey.TryGetValue(jobTitle, out var jtId) ? jtId : null,
                        ManagerId = managerId,
                        BankName = string.IsNullOrWhiteSpace(bankName) ? null : bankName,
                        Iban = string.IsNullOrWhiteSpace(iban) ? null : iban,
                        BankAccountNumber = string.IsNullOrWhiteSpace(bankAccountNumber) ? null : bankAccountNumber,
                        CreatedAtUtc = now
                    }, cancellationToken);

                    existingEmailIds[rawEmail] = newEmployeeId;
                    succeeded++;
                    report.AppendLine($"{row.RowNumber},{EscapeCsv(rawEmail)},Succeeded,\"Imported successfully.\"");
                }

                if ((idx + 1) % 200 == 0 && idx + 1 < totalRows)
                {
                    await _progressNotifier.NotifyProgressAsync(
                        new ImportProgressNotification(
                            batch.Id,
                            batch.FileName,
                            ImportBatchStatus.Processing,
                            idx + 1,
                            totalRows,
                            succeeded,
                            failed,
                            batch.UploadedByEmail,
                            $"Processed {idx + 1} of {totalRows} rows..."),
                        cancellationToken);
                }
            }

            batch.Status = ImportBatchStatus.Completed;
            batch.TotalRows = totalRows;
            batch.SucceededRows = succeeded;
            batch.FailedRows = failed;
            batch.ResultReportCsv = report.ToString();
            batch.SourceFileBytes = null;
            batch.CompletedAtUtc = _timeProvider.GetUtcNow();

            await _auditLogService.RecordAsync(
                "EmployeesImported",
                "ImportBatch",
                batch.Id.ToString(),
                $"Background import completed for '{batch.FileName}': {succeeded}/{totalRows} imported, {failed} failed.",
                cancellationToken);

            await _notificationRepository.AddRangeAsync(
            [
                new NotificationLog
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = null,
                    RecipientEmail = batch.UploadedByEmail,
                    Subject = $"Bulk Import Completed — {batch.FileName}",
                    BodyPreview = $"{succeeded} of {totalRows} employees imported successfully ({failed} failed/skipped).",
                    Status = "Delivered",
                    CreatedAtUtc = _timeProvider.GetUtcNow()
                }
            ], cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _progressNotifier.NotifyCompletedAsync(
                new ImportProgressNotification(
                    batch.Id,
                    batch.FileName,
                    ImportBatchStatus.Completed,
                    totalRows,
                    totalRows,
                    succeeded,
                    failed,
                    batch.UploadedByEmail,
                    $"Import finished: {succeeded}/{totalRows} imported ({failed} failed)."),
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Hangfire import batch {BatchId} failed.", batchId);

            batch.Status = ImportBatchStatus.Failed;
            batch.ErrorMessage = ex.Message.Length > 480 ? ex.Message[..480] : ex.Message;
            batch.SourceFileBytes = null;
            batch.CompletedAtUtc = _timeProvider.GetUtcNow();
            batch.ResultReportCsv = $"RowNumber,Email,Result,Details\n0,,Failed,{EscapeCsv(ex.Message)}\n";

            await _notificationRepository.AddRangeAsync(
            [
                new NotificationLog
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = null,
                    RecipientEmail = batch.UploadedByEmail,
                    Subject = $"Bulk Import Failed — {batch.FileName}",
                    BodyPreview = batch.ErrorMessage,
                    Status = "Delivered",
                    CreatedAtUtc = _timeProvider.GetUtcNow()
                }
            ], cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _progressNotifier.NotifyCompletedAsync(
                new ImportProgressNotification(
                    batch.Id,
                    batch.FileName,
                    ImportBatchStatus.Failed,
                    batch.TotalRows,
                    batch.TotalRows,
                    batch.SucceededRows,
                    batch.FailedRows,
                    batch.UploadedByEmail,
                    $"Import failed: {batch.ErrorMessage}"),
                cancellationToken);
        }
    }

    public async Task<IReadOnlyList<ImportBatchDto>> GetHistoryAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can view import history.");
        }

        var items = await _importRepository.GetAllAsync(cancellationToken);
        return items.Select(MapToDto).ToList();
    }

    public async Task<(string FileName, byte[] Content)> DownloadReportAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can download import reports.");
        }

        var batch = await _importRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Import batch '{id}' was not found.", "import_batch_not_found");

        return ($"import-report-{batch.Id:N}.csv", Encoding.UTF8.GetBytes(batch.ResultReportCsv));
    }

    private static byte[] BuildStyledExcelWorkbook(
        IReadOnlyList<RealisticEmployeeSeedRow> sampleRows,
        IReadOnlyList<string> branches,
        IReadOnlyList<string> departments,
        IReadOnlyList<string> jobTitles)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Employees");
        var lookups = workbook.Worksheets.Add("Lookups");

        // Populate Lookups reference sheet for Excel dropdowns
        lookups.Cell(1, 1).Value = "Status";
        lookups.Cell(2, 1).Value = "Active";
        lookups.Cell(3, 1).Value = "Inactive";

        var deptList = departments.Count > 0
            ? departments
            : ["Engineering", "Product", "Finance", "Design", "Human Resources", "Operations"];
        lookups.Cell(1, 2).Value = "Departments";
        for (var i = 0; i < deptList.Count; i++) lookups.Cell(i + 2, 2).Value = deptList[i];

        var branchList = branches.Count > 0 ? branches : ["Headquarters", "Cairo Hub", "London Tech Office"];
        lookups.Cell(1, 3).Value = "Branches";
        for (var i = 0; i < branchList.Count; i++) lookups.Cell(i + 2, 3).Value = branchList[i];

        var jobList = jobTitles.Count > 0 ? jobTitles : ["Backend Software Engineer", "Product Manager", "Financial Controller"];
        lookups.Cell(1, 4).Value = "JobTitles";
        for (var i = 0; i < jobList.Count; i++) lookups.Cell(i + 2, 4).Value = jobList[i];

        lookups.Columns().AdjustToContents();

        // Rows 1-2: Pale yellow instruction banner matching enterprise HR template style
        var bannerRange = ws.Range(1, 1, 2, TemplateColumns.Length);
        bannerRange.Merge();
        var bannerCell = ws.Cell(1, 1);
        bannerCell.Value =
            "Please fill in the employee onboarding details below. Fields marked with a red asterisk (*) are required.\n" +
            "Notes: Use YYYY-MM-DD for HireDate (cannot be in the future), positive numbers for BaseMonthlySalary, and select Status / Department / Branch from the dropdown lists. Processing runs in the background and notifies you automatically when complete.";
        bannerCell.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF9C4");
        bannerCell.Style.Font.FontColor = XLColor.FromHtml("#1F2937");
        bannerCell.Style.Font.FontSize = 10;
        bannerCell.Style.Alignment.WrapText = true;
        bannerCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        bannerCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        bannerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        bannerRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#D1D5DB");
        ws.Row(1).Height = 22;
        ws.Row(2).Height = 24;

        // Row 3: Light-blue header row (#D9E1F2) with RED asterisk (*) on required fields
        ws.Row(3).Height = 28;
        for (var c = 0; c < TemplateColumns.Length; c++)
        {
            var col = TemplateColumns[c];
            var cell = ws.Cell(3, c + 1);
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.BottomBorder = XLBorderStyleValues.Medium;
            cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#94A3B8");
            cell.Style.Border.BottomBorderColor = XLColor.FromHtml("#475569");

            var rt = cell.CreateRichText();
            rt.AddText(col.HeaderLabel)
                .SetBold()
                .SetFontColor(XLColor.FromHtml("#0F172A"))
                .SetFontSize(11);

            if (col.Required)
            {
                rt.AddText(" *")
                    .SetBold()
                    .SetFontColor(XLColor.Red)
                    .SetFontSize(12);
            }
        }

        // Write data rows starting at row 4
        var startRow = 4;
        for (var i = 0; i < sampleRows.Count; i++)
        {
            var r = sampleRows[i];
            var excelRow = startRow + i;
            ws.Cell(excelRow, 1).Value = r.FullName;
            ws.Cell(excelRow, 2).Value = r.Email;
            ws.Cell(excelRow, 3).Value = r.JobTitle;
            ws.Cell(excelRow, 4).Value = r.Department;
            ws.Cell(excelRow, 5).Value = r.HireDate.ToDateTime(TimeOnly.MinValue);
            ws.Cell(excelRow, 5).Style.DateFormat.Format = "yyyy-MM-dd";
            ws.Cell(excelRow, 6).Value = r.BaseMonthlySalary;
            ws.Cell(excelRow, 6).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(excelRow, 7).Value = r.Status.ToString();
            ws.Cell(excelRow, 8).Value = r.Branch;
            ws.Cell(excelRow, 9).Value = r.ManagerEmail;
            ws.Cell(excelRow, 10).Value = r.BankName;
            ws.Cell(excelRow, 11).Value = r.Iban;
            ws.Cell(excelRow, 12).Value = r.BankAccountNumber;
        }

        var maxValidatedRow = Math.Max(200, startRow + sampleRows.Count + 50);

        // Excel Data Validations (dropdown lists + date + positive decimal)
        var deptValidation = ws.Range(startRow, 4, maxValidatedRow, 4).CreateDataValidation();
        deptValidation.List(lookups.Range(2, 2, deptList.Count + 1, 2), true);
        deptValidation.IgnoreBlanks = false;

        var hireDateValidation = ws.Range(startRow, 5, maxValidatedRow, 5).CreateDataValidation();
        hireDateValidation.Date.EqualOrLessThan(DateTime.UtcNow.Date);
        hireDateValidation.ErrorTitle = "Invalid Hire Date";
        hireDateValidation.ErrorMessage = "HireDate must be a valid date today or earlier (YYYY-MM-DD).";

        var salaryValidation = ws.Range(startRow, 6, maxValidatedRow, 6).CreateDataValidation();
        salaryValidation.Decimal.GreaterThan(0);
        salaryValidation.ErrorTitle = "Invalid Salary";
        salaryValidation.ErrorMessage = "BaseMonthlySalary must be a positive number greater than 0.";

        var statusValidation = ws.Range(startRow, 7, maxValidatedRow, 7).CreateDataValidation();
        statusValidation.List(lookups.Range(2, 1, 3, 1), true);
        statusValidation.IgnoreBlanks = false;

        var branchValidation = ws.Range(startRow, 8, maxValidatedRow, 8).CreateDataValidation();
        branchValidation.List(lookups.Range(2, 3, branchList.Count + 1, 3), true);
        branchValidation.IgnoreBlanks = true;

        ws.SheetView.FreezeRows(3);

        // Set practical readable widths (avoid slow AdjustToContents over 1000+ rows)
        double[] widths = [24, 34, 28, 20, 16, 20, 14, 20, 32, 20, 28, 20];
        for (var c = 0; c < widths.Length; c++)
        {
            ws.Column(c + 1).Width = widths[c];
        }

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static List<ParsedImportRow> ParseExcelRows(byte[] bytes)
    {
        using var ms = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(ms);
        var ws = workbook.Worksheets.FirstOrDefault(w =>
            string.Equals(w.Name, "Employees", StringComparison.OrdinalIgnoreCase)) ?? workbook.Worksheet(1);

        var lastRowUsed = ws.LastRowUsed()?.RowNumber() ?? 0;
        var lastColUsed = Math.Max(ws.LastColumnUsed()?.ColumnNumber() ?? 0, TemplateColumns.Length);

        // Find header row in top 10 rows (accounts for instruction banner rows 1-2)
        var headerRowNumber = -1;
        Dictionary<string, int> colMap = new(StringComparer.OrdinalIgnoreCase);

        for (var r = 1; r <= Math.Min(10, lastRowUsed); r++)
        {
            var candidateMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var c = 1; c <= lastColUsed; c++)
            {
                var headerText = NormalizeHeaderKey(ws.Cell(r, c).GetString());
                if (!string.IsNullOrWhiteSpace(headerText))
                {
                    candidateMap[headerText] = c;
                }
            }

            if (candidateMap.ContainsKey("FullName") && candidateMap.ContainsKey("Email"))
            {
                headerRowNumber = r;
                colMap = candidateMap;
                break;
            }
        }

        if (headerRowNumber < 0)
        {
            throw new BusinessRuleException(
                "Could not locate required header columns (FullName *, Email *) in the Excel workbook.",
                "invalid_import_headers");
        }

        var missingRequiredHeaders = TemplateColumns
            .Where(t => t.Required && !colMap.ContainsKey(t.Key))
            .Select(t => t.Key)
            .ToList();

        if (missingRequiredHeaders.Count > 0)
        {
            throw new BusinessRuleException(
                $"Missing required header column(s): {string.Join(", ", missingRequiredHeaders)}.",
                "missing_import_columns");
        }

        var rows = new List<ParsedImportRow>();
        for (var r = headerRowNumber + 1; r <= lastRowUsed; r++)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            DateOnly? nativeDate = null;
            var hasAnyValue = false;

            foreach (var (headerKey, colIndex) in colMap)
            {
                var cell = ws.Cell(r, colIndex);
                string strVal;

                if (string.Equals(headerKey, "HireDate", StringComparison.OrdinalIgnoreCase) &&
                    cell.DataType == XLDataType.DateTime)
                {
                    var dt = cell.GetDateTime();
                    nativeDate = DateOnly.FromDateTime(dt);
                    strVal = nativeDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
                else if (string.Equals(headerKey, "BaseMonthlySalary", StringComparison.OrdinalIgnoreCase) &&
                         cell.DataType == XLDataType.Number)
                {
                    strVal = cell.GetDouble().ToString("0.00", CultureInfo.InvariantCulture);
                }
                else
                {
                    strVal = cell.GetFormattedString().Trim();
                    if (string.IsNullOrEmpty(strVal))
                    {
                        strVal = cell.GetString().Trim();
                    }
                }

                if (!string.IsNullOrWhiteSpace(strVal))
                {
                    hasAnyValue = true;
                }

                values[headerKey] = strVal;
            }

            if (hasAnyValue)
            {
                rows.Add(new ParsedImportRow(r, values, nativeDate));
            }
        }

        return rows;
    }

    private static List<ParsedImportRow> ParseCsvRows(string csvContent)
    {
        var lines = csvContent
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        if (lines.Count <= 1)
        {
            return [];
        }

        var headerCols = ParseCsvLine(lines[0]).Select(NormalizeHeaderKey).ToList();
        var colMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headerCols.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(headerCols[i]))
            {
                colMap[headerCols[i]] = i;
            }
        }

        var missingRequiredHeaders = TemplateColumns
            .Where(t => t.Required && !colMap.ContainsKey(t.Key))
            .Select(t => t.Key)
            .ToList();

        if (missingRequiredHeaders.Count > 0)
        {
            throw new BusinessRuleException(
                $"Missing required CSV header column(s): {string.Join(", ", missingRequiredHeaders)}.",
                "missing_import_columns");
        }

        var rows = new List<ParsedImportRow>();
        for (var r = 1; r < lines.Count; r++)
        {
            var cols = ParseCsvLine(lines[r]);
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (key, idx) in colMap)
            {
                values[key] = idx < cols.Count ? cols[idx] : string.Empty;
            }

            rows.Add(new ParsedImportRow(r + 1, values, null));
        }

        return rows;
    }

    private static string NormalizeHeaderKey(string raw) =>
        raw.Trim().TrimEnd('*').Replace(" ", string.Empty, StringComparison.Ordinal);

    private static bool TryParseFlexibleDate(string raw, out DateOnly date)
    {
        string[] formats = ["yyyy-MM-dd", "MM/dd/yyyy", "dd/MM/yyyy", "yyyy/MM/dd"];
        return DateOnly.TryParseExact(raw, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new MailAddress(email);
            return string.Equals(addr.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private static string EscapeCsv(string value)
    {
        var safe = value.Replace("\"", "\"\"");
        return $"\"{safe}\"";
    }

    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == ',' && !inQuotes)
            {
                result.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        result.Add(current.ToString().Trim());
        return result;
    }

    private static ImportBatchDto MapToDto(ImportBatch b) => new(
        b.Id,
        b.EntityType,
        b.FileName,
        b.Status,
        b.HangfireJobId,
        b.ErrorMessage,
        b.TotalRows,
        b.SucceededRows,
        b.FailedRows,
        b.UploadedByEmail,
        b.CreatedAtUtc,
        b.CompletedAtUtc);

    [GeneratedRegex("^[A-Za-z0-9]{8,34}$")]
    private static partial Regex IbanRegex();

    [GeneratedRegex("^[A-Za-z0-9\\-]{4,34}$")]
    private static partial Regex AccountNumberRegex();

    private sealed record ParsedImportRow(
        int RowNumber,
        Dictionary<string, string> Values,
        DateOnly? NativeHireDate)
    {
        public string GetValue(string key) =>
            Values.TryGetValue(key, out var val) ? val : string.Empty;
    }
}
