using System.Globalization;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Common;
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

    private sealed record ColumnSpec(string Key, string Label, bool Required, double Width = 20);

    private static readonly ColumnSpec[] BranchColumns =
    [
        new("Code", "Code", true, 16),
        new("Name", "Name", true, 26),
        new("City", "City", true, 20),
        new("Country", "Country", true, 20)
    ];

    private static readonly ColumnSpec[] DepartmentColumns =
    [
        new("Code", "Code", true, 16),
        new("Name", "Name", true, 26),
        new("CostCenter", "CostCenter", true, 18)
    ];

    private static readonly ColumnSpec[] JobTitleColumns =
    [
        new("Code", "Code", true, 16),
        new("Title", "Title", true, 30)
    ];

    private static readonly ColumnSpec[] EmployeeColumns =
    [
        new("FullName", "FullName", true, 24),
        new("Email", "Email", true, 34),
        new("JobTitle", "JobTitle", true, 28),
        new("Department", "Department", true, 20),
        new("HireDate", "HireDate", true, 16),
        new("BaseMonthlySalary", "BaseMonthlySalary", true, 20),
        new("Status", "Status", true, 14),
        new("Branch", "Branch", false, 20),
        new("ManagerEmail", "ManagerEmail", false, 32),
        new("BankName", "BankName", false, 20),
        new("Iban", "Iban", false, 28),
        new("BankAccountNumber", "BankAccountNumber", false, 20)
    ];

    private static readonly ColumnSpec[] HolidayColumns =
    [
        new("Name", "Name", true, 30),
        new("Date", "Date", true, 16),
        new("IsRecurring", "IsRecurring", true, 16)
    ];

    private static readonly ColumnSpec[] LeaveColumns =
    [
        new("EmployeeEmail", "EmployeeEmail", true, 34),
        new("LeaveType", "LeaveType", true, 16),
        new("StartDate", "StartDate", true, 16),
        new("EndDate", "EndDate", true, 16),
        new("Reason", "Reason", true, 34),
        new("Status", "Status", false, 16)
    ];

    private static readonly ColumnSpec[] LoanColumns =
    [
        new("EmployeeEmail", "EmployeeEmail", true, 34),
        new("Title", "Title", true, 32),
        new("PrincipalAmount", "PrincipalAmount", true, 18),
        new("MonthlyInstallment", "MonthlyInstallment", true, 20),
        new("StartPayPeriod", "StartPayPeriod", true, 16)
    ];

    private static readonly ColumnSpec[] AssetColumns =
    [
        new("AssetTag", "AssetTag", true, 18),
        new("Name", "Name", true, 30),
        new("Category", "Category", true, 20),
        new("AssignedEmployeeEmail", "AssignedEmployeeEmail", false, 34),
        new("Status", "Status", false, 16)
    ];

    private static readonly ColumnSpec[] DocumentColumns =
    [
        new("EmployeeEmail", "EmployeeEmail", true, 34),
        new("Title", "Title", true, 30),
        new("Category", "Category", true, 18),
        new("FileName", "FileName", true, 32),
        new("ExpiresOn", "ExpiresOn", false, 16)
    ];

    private static readonly ColumnSpec[] LookupColumns =
    [
        new("Status", "Status", true, 18),
        new("Departments", "Departments", false, 26),
        new("Branches", "Branches", false, 26),
        new("JobTitles", "JobTitles", false, 30)
    ];

    private static readonly ColumnSpec[] ReportSummaryColumns =
    [
        new("Sheet", "Sheet", true, 24),
        new("TotalRows", "TotalRows", true, 16),
        new("Succeeded", "Succeeded", true, 16),
        new("Failed", "Failed", true, 16)
    ];

    private static readonly ColumnSpec[] ReportRowColumns =
    [
        new("RowNumber", "RowNumber", true, 14),
        new("Key", "Key", false, 34),
        new("Result", "Result", true, 16),
        new("Details", "Details", false, 60)
    ];

    private static readonly ColumnSpec[] AdjustmentColumns =
    [
        new("EmployeeEmail", "EmployeeEmail", true, 34),
        new("PayPeriod", "PayPeriod", true, 16),
        new("Type", "Type", true, 18),
        new("Description", "Description", true, 34),
        new("Amount", "Amount", true, 16)
    ];

    private readonly IImportBatchRepository _importRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IHolidayRepository _holidayRepository;
    private readonly ILeaveRequestRepository _leaveRepository;
    private readonly ILoanRepository _loanRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IPayrollAdjustmentRepository _adjustmentRepository;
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
        IHolidayRepository holidayRepository,
        ILeaveRequestRepository leaveRepository,
        ILoanRepository loanRepository,
        IDocumentRepository documentRepository,
        IAssetRepository assetRepository,
        IPayrollAdjustmentRepository adjustmentRepository,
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
        _holidayRepository = holidayRepository;
        _leaveRepository = leaveRepository;
        _loanRepository = loanRepository;
        _documentRepository = documentRepository;
        _assetRepository = assetRepository;
        _adjustmentRepository = adjustmentRepository;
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
        int sampleRows = 0,
        string format = "xlsx",
        bool multiSheet = true,
        CancellationToken cancellationToken = default)
    {
        var boundedRows = Math.Clamp(sampleRows, 0, 5000);

        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            var dataset = boundedRows > 0
                ? RealisticEmployeeDatasetGenerator.Generate(boundedRows)
                : [];
            var csv = new StringBuilder();
            csv.AppendLine(string.Join(",", EmployeeColumns.Select(c => c.Key)));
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

            var csvFileName = boundedRows > 0
                ? $"employees-sample-{boundedRows}.csv"
                : "employees-import-template.csv";
            return (csvFileName, CsvContentType, Encoding.UTF8.GetBytes(csv.ToString()));
        }

        var branches = await _organizationRepository.GetBranchesAsync(cancellationToken);
        var departments = await _organizationRepository.GetDepartmentsAsync(cancellationToken);
        var jobTitles = await _organizationRepository.GetJobTitlesAsync(cancellationToken);
        var lookupBranches = branches.Select(b => b.Name).ToList();
        var lookupDepartments = departments.Select(d => d.Name).ToList();
        var lookupJobTitles = jobTitles.Select(j => j.Title).ToList();

        if (multiSheet)
        {
            var fullDataset = boundedRows > 0
                ? RealisticEmployeeDatasetGenerator.GenerateFullSystemDataset(boundedRows)
                : new FullSystemSeedDataset([], [], [], [], [], [], [], [], [], []);
            var fullBytes = BuildFullSystemStyledWorkbook(fullDataset, lookupDepartments, lookupBranches, lookupJobTitles);
            var fullName = boundedRows > 0
                ? $"payrollpro-full-seed-{boundedRows}.xlsx"
                : "payrollpro-import-template.xlsx";
            return (fullName, ExcelContentType, fullBytes);
        }

        var singleDataset = boundedRows > 0
            ? RealisticEmployeeDatasetGenerator.Generate(boundedRows)
            : [];

        var bytes = BuildSingleEmployeesStyledWorkbook(
            singleDataset,
            lookupBranches,
            lookupDepartments,
            lookupJobTitles);

        var xlsxFileName = boundedRows > 0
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
            throw new ForbiddenException("Only HR or PayrollClerk users can import data.");
        }

        if (fileBytes.Length == 0)
        {
            throw new BusinessRuleException("Uploaded file is empty.", "empty_import_file");
        }

        var normalizedName = string.IsNullOrWhiteSpace(fileName) ? "import.xlsx" : Path.GetFileName(fileName);
        var ext = Path.GetExtension(normalizedName).ToLowerInvariant();
        if (ext is not ".xlsx" and not ".csv")
        {
            throw new BusinessRuleException("Only .xlsx (Excel) or .csv files are supported for bulk import.", "unsupported_import_format");
        }

        var batch = new ImportBatch
        {
            Id = Guid.NewGuid(),
            EntityType = "SystemWorkbook",
            FileName = normalizedName,
            Status = ImportBatchStatus.Queued,
            SourceFileBytes = fileBytes,
            UploadedByEmail = _currentUser.Email ?? "hr@payrollpro.local",
            ResultReportCsv = "Sheet,RowNumber,Key,Result,Details\n",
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
            _logger.LogWarning("Background import could not locate ImportBatch {BatchId}.", batchId);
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
                    "Validating all sheets and columns..."),
                cancellationToken);

            var payload = batch.SourceFileBytes
                ?? throw new BusinessRuleException("Import file payload missing.", "missing_import_payload");

            var ext = Path.GetExtension(batch.FileName).ToLowerInvariant();
            var now = _timeProvider.GetUtcNow();
            var today = DateOnly.FromDateTime(now.UtcDateTime);

            var existingBranches = await _organizationRepository.GetBranchesAsync(cancellationToken);
            var existingDepartments = await _organizationRepository.GetDepartmentsAsync(cancellationToken);
            var existingJobTitles = await _organizationRepository.GetJobTitlesAsync(cancellationToken);
            var existingEmailIds = await _employeeRepository.GetEmailIdMapAsync(cancellationToken);
            var existingSalaryByEmpId = (await _employeeRepository.GetAllActiveWithDetailsAsync(cancellationToken))
                .ToDictionary(e => e.Id, e => e.BaseMonthlySalary);
            var existingHolidays = await _holidayRepository.GetAllAsync(cancellationToken);
            var existingAssets = await _assetRepository.GetAllAsync(null, cancellationToken);

            var branchByCode = existingBranches.ToDictionary(b => b.Code.Trim().ToUpperInvariant(), b => b.Id, StringComparer.OrdinalIgnoreCase);
            var branchByName = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            foreach (var b in existingBranches)
            {
                branchByName.TryAdd(b.Name.Trim(), b.Id);
                branchByName.TryAdd(b.Code.Trim(), b.Id);
            }

            var deptByCode = existingDepartments.ToDictionary(d => d.Code.Trim().ToUpperInvariant(), d => d.Id, StringComparer.OrdinalIgnoreCase);
            var deptByName = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in existingDepartments)
            {
                deptByName.TryAdd(d.Name.Trim(), d.Id);
                deptByName.TryAdd(d.Code.Trim(), d.Id);
            }

            var jobTitleByCode = existingJobTitles.ToDictionary(j => j.Code.Trim().ToUpperInvariant(), j => j.Id, StringComparer.OrdinalIgnoreCase);
            var jobTitleByName = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            foreach (var j in existingJobTitles)
            {
                jobTitleByName.TryAdd(j.Title.Trim(), j.Id);
                jobTitleByName.TryAdd(j.Code.Trim(), j.Id);
            }

            var holidayKeys = existingHolidays
                .Select(h => $"{h.Name.Trim().ToUpperInvariant()}|{h.Date:yyyy-MM-dd}")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var assetTagSet = existingAssets
                .Select(a => a.AssetTag.Trim().ToUpperInvariant())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var report = new StringBuilder();
            report.AppendLine("Sheet,RowNumber,Key,Result,Details");

            var totalRows = 0;
            var succeeded = 0;
            var failed = 0;

            if (ext == ".csv")
            {
                var csvRows = ParseCsvRows(Encoding.UTF8.GetString(payload), EmployeeColumns);
                if (csvRows.Count == 0)
                {
                    throw new BusinessRuleException("Uploaded CSV file contains no data rows.", "no_import_rows");
                }

                totalRows = csvRows.Count;
                await ProcessEmployeesRowsAsync(
                    "Employees",
                    csvRows,
                    now,
                    today,
                    existingEmailIds,
                    existingSalaryByEmpId,
                    branchByName,
                    deptByName,
                    jobTitleByName,
                    report,
                    ok => { if (ok) succeeded++; else failed++; },
                    cancellationToken,
                    async processed => await _progressNotifier.NotifyProgressAsync(
                        new ImportProgressNotification(
                            batch.Id, batch.FileName, ImportBatchStatus.Processing,
                            processed, totalRows, succeeded, failed, batch.UploadedByEmail,
                            $"Validated {processed} of {totalRows} rows..."),
                        cancellationToken));
            }
            else
            {
                using var ms = new MemoryStream(payload);
                using var wb = new XLWorkbook(ms);

                // Count rows across supported sheets first so progress bar is accurate
                var supportedSheets = new (string Name, ColumnSpec[] Cols)[]
                {
                    ("Branches", BranchColumns),
                    ("Departments", DepartmentColumns),
                    ("JobTitles", JobTitleColumns),
                    ("Employees", EmployeeColumns),
                    ("PublicHolidays", HolidayColumns),
                    ("LeaveRequests", LeaveColumns),
                    ("EmployeeLoans", LoanColumns),
                    ("CompanyAssets", AssetColumns),
                    ("EmployeeDocuments", DocumentColumns),
                    ("PayrollAdjustments", AdjustmentColumns)
                };

                var parsedSheets = new Dictionary<string, List<ParsedImportRow>>(StringComparer.OrdinalIgnoreCase);
                foreach (var (name, cols) in supportedSheets)
                {
                    var ws = wb.Worksheets.FirstOrDefault(w => string.Equals(w.Name, name, StringComparison.OrdinalIgnoreCase));
                    if (ws is null && name == "Employees" && wb.Worksheets.Count == 1)
                    {
                        ws = wb.Worksheet(1);
                    }

                    if (ws is not null)
                    {
                        var rows = ParseWorksheetRows(ws, cols);
                        parsedSheets[name] = rows;
                        totalRows += rows.Count;
                    }
                }

                if (totalRows == 0)
                {
                    throw new BusinessRuleException("Uploaded Excel workbook contains zero data rows across supported sheets.", "no_import_rows");
                }

                var processedSoFar = 0;

                if (parsedSheets.TryGetValue("Branches", out var branchRows))
                {
                    foreach (var row in branchRows)
                    {
                        processedSoFar++;
                        var code = row.GetValue("Code").Trim().ToUpperInvariant();
                        var name = row.GetValue("Name").Trim();
                        var city = row.GetValue("City").Trim();
                        var country = row.GetValue("Country").Trim();
                        var errs = new List<string>();
                        if (string.IsNullOrWhiteSpace(code) || code.Length > 20) errs.Add("Code * is required (max 20 chars).");
                        else if (branchByCode.ContainsKey(code)) errs.Add($"Duplicate Branch Code '{code}' already exists.");
                        if (string.IsNullOrWhiteSpace(name) || name.Length > 100) errs.Add("Name * is required (max 100 chars).");
                        if (string.IsNullOrWhiteSpace(city) || city.Length > 80) errs.Add("City * is required (max 80 chars).");
                        if (string.IsNullOrWhiteSpace(country) || country.Length > 80) errs.Add("Country * is required (max 80 chars).");

                        if (errs.Count > 0)
                        {
                            failed++;
                            report.AppendLine($"Branches,{row.RowNumber},{EscapeCsv(code)},Failed,{EscapeCsv(string.Join("; ", errs))}");
                        }
                        else
                        {
                            var bId = Guid.NewGuid();
                            await _organizationRepository.AddBranchAsync(new Branch
                            {
                                Id = bId, Code = code, Name = name, City = city, Country = country
                            }, cancellationToken);
                            branchByCode[code] = bId;
                            branchByName[name] = bId;
                            branchByName[code] = bId;
                            succeeded++;
                            report.AppendLine($"Branches,{row.RowNumber},{EscapeCsv(code)},Succeeded,\"Imported branch.\"");
                        }
                    }
                }

                if (parsedSheets.TryGetValue("Departments", out var deptRows))
                {
                    foreach (var row in deptRows)
                    {
                        processedSoFar++;
                        var code = row.GetValue("Code").Trim().ToUpperInvariant();
                        var name = row.GetValue("Name").Trim();
                        var cc = row.GetValue("CostCenter").Trim().ToUpperInvariant();
                        var errs = new List<string>();
                        if (string.IsNullOrWhiteSpace(code) || code.Length > 20) errs.Add("Code * is required (max 20 chars).");
                        else if (deptByCode.ContainsKey(code)) errs.Add($"Duplicate Department Code '{code}' already exists.");
                        if (string.IsNullOrWhiteSpace(name) || name.Length > 100) errs.Add("Name * is required (max 100 chars).");
                        if (string.IsNullOrWhiteSpace(cc) || cc.Length > 40) errs.Add("CostCenter * is required (max 40 chars).");

                        if (errs.Count > 0)
                        {
                            failed++;
                            report.AppendLine($"Departments,{row.RowNumber},{EscapeCsv(code)},Failed,{EscapeCsv(string.Join("; ", errs))}");
                        }
                        else
                        {
                            var dId = Guid.NewGuid();
                            await _organizationRepository.AddDepartmentAsync(new DepartmentEntity
                            {
                                Id = dId, Code = code, Name = name, CostCenter = cc
                            }, cancellationToken);
                            deptByCode[code] = dId;
                            deptByName[name] = dId;
                            deptByName[code] = dId;
                            succeeded++;
                            report.AppendLine($"Departments,{row.RowNumber},{EscapeCsv(code)},Succeeded,\"Imported department.\"");
                        }
                    }
                }

                if (parsedSheets.TryGetValue("JobTitles", out var titleRows))
                {
                    foreach (var row in titleRows)
                    {
                        processedSoFar++;
                        var code = row.GetValue("Code").Trim().ToUpperInvariant();
                        var title = row.GetValue("Title").Trim();
                        var errs = new List<string>();
                        if (string.IsNullOrWhiteSpace(code) || code.Length > 20) errs.Add("Code * is required (max 20 chars).");
                        else if (jobTitleByCode.ContainsKey(code)) errs.Add($"Duplicate JobTitle Code '{code}' already exists.");
                        if (string.IsNullOrWhiteSpace(title) || title.Length > 100) errs.Add("Title * is required (max 100 chars).");

                        if (errs.Count > 0)
                        {
                            failed++;
                            report.AppendLine($"JobTitles,{row.RowNumber},{EscapeCsv(code)},Failed,{EscapeCsv(string.Join("; ", errs))}");
                        }
                        else
                        {
                            var jId = Guid.NewGuid();
                            await _organizationRepository.AddJobTitleAsync(new JobTitleEntity
                            {
                                Id = jId, Code = code, Title = title
                            }, cancellationToken);
                            jobTitleByCode[code] = jId;
                            jobTitleByName[title] = jId;
                            jobTitleByName[code] = jId;
                            succeeded++;
                            report.AppendLine($"JobTitles,{row.RowNumber},{EscapeCsv(code)},Succeeded,\"Imported job title.\"");
                        }
                    }
                }

                if (parsedSheets.TryGetValue("Employees", out var empRows))
                {
                    await ProcessEmployeesRowsAsync(
                        "Employees",
                        empRows,
                        now,
                        today,
                        existingEmailIds,
                        existingSalaryByEmpId,
                        branchByName,
                        deptByName,
                        jobTitleByName,
                        report,
                        ok => { processedSoFar++; if (ok) succeeded++; else failed++; },
                        cancellationToken,
                        async _ => await _progressNotifier.NotifyProgressAsync(
                            new ImportProgressNotification(
                                batch.Id, batch.FileName, ImportBatchStatus.Processing,
                                processedSoFar, totalRows, succeeded, failed, batch.UploadedByEmail,
                                $"Processed {processedSoFar} of {totalRows} rows..."),
                            cancellationToken));
                }

                if (parsedSheets.TryGetValue("PublicHolidays", out var holidayRows))
                {
                    foreach (var row in holidayRows)
                    {
                        processedSoFar++;
                        var name = row.GetValue("Name").Trim();
                        var rawDate = row.GetValue("Date").Trim();
                        var rawRec = row.GetValue("IsRecurring").Trim();
                        var errs = new List<string>();

                        if (string.IsNullOrWhiteSpace(name) || name.Length > 120) errs.Add("Name * is required (max 120 chars).");
                        DateOnly date = default;
                        if (row.NativeDate.HasValue) date = row.NativeDate.Value;
                        else if (!TryParseFlexibleDate(rawDate, out date)) errs.Add($"Date '{rawDate}' is invalid (expected YYYY-MM-DD).");
                        if (!TryParseBool(rawRec, out var isRecurring)) errs.Add($"IsRecurring '{rawRec}' must be true or false.");

                        var hKey = $"{name.ToUpperInvariant()}|{date:yyyy-MM-dd}";
                        if (errs.Count == 0 && holidayKeys.Contains(hKey))
                            errs.Add($"Public holiday '{name}' on {date:yyyy-MM-dd} already exists.");

                        if (errs.Count > 0)
                        {
                            failed++;
                            report.AppendLine($"PublicHolidays,{row.RowNumber},{EscapeCsv(name)},Failed,{EscapeCsv(string.Join("; ", errs))}");
                        }
                        else
                        {
                            await _holidayRepository.AddAsync(new PublicHoliday
                            {
                                Id = Guid.NewGuid(), Name = name, Date = date, IsRecurring = isRecurring
                            }, cancellationToken);
                            holidayKeys.Add(hKey);
                            succeeded++;
                            report.AppendLine($"PublicHolidays,{row.RowNumber},{EscapeCsv(name)},Succeeded,\"Imported holiday.\"");
                        }
                    }
                }

                if (parsedSheets.TryGetValue("LeaveRequests", out var leaveRows))
                {
                    foreach (var row in leaveRows)
                    {
                        processedSoFar++;
                        var email = row.GetValue("EmployeeEmail").Trim().ToLowerInvariant();
                        var rawType = row.GetValue("LeaveType").Trim();
                        var rawStart = row.GetValue("StartDate").Trim();
                        var rawEnd = row.GetValue("EndDate").Trim();
                        var reason = row.GetValue("Reason").Trim();
                        var rawStatus = row.GetValue("Status").Trim();
                        var errs = new List<string>();

                        if (!existingEmailIds.TryGetValue(email, out var empId))
                            errs.Add($"EmployeeEmail '{email}' was not found.");
                        if (!Enum.TryParse<LeaveType>(rawType, true, out var leaveType))
                            errs.Add($"LeaveType '{rawType}' must be Annual, Sick, or Unpaid.");

                        DateOnly startDate = default, endDate = default;
                        if (row.NativeStartDate.HasValue) startDate = row.NativeStartDate.Value;
                        else if (!TryParseFlexibleDate(rawStart, out startDate)) errs.Add($"StartDate '{rawStart}' is invalid.");
                        if (row.NativeEndDate.HasValue) endDate = row.NativeEndDate.Value;
                        else if (!TryParseFlexibleDate(rawEnd, out endDate)) errs.Add($"EndDate '{rawEnd}' is invalid.");

                        if (errs.Count == 0 && endDate < startDate)
                            errs.Add("EndDate cannot precede StartDate.");
                        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 300)
                            errs.Add("Reason * is required (max 300 chars).");

                        var leaveStatus = LeaveStatus.Pending;
                        if (!string.IsNullOrWhiteSpace(rawStatus) && !Enum.TryParse(rawStatus, true, out leaveStatus))
                            errs.Add($"Status '{rawStatus}' must be Pending, Approved, or Rejected.");

                        if (errs.Count > 0)
                        {
                            failed++;
                            report.AppendLine($"LeaveRequests,{row.RowNumber},{EscapeCsv(email)},Failed,{EscapeCsv(string.Join("; ", errs))}");
                        }
                        else
                        {
                            var days = endDate.DayNumber - startDate.DayNumber + 1;
                            await _leaveRepository.AddAsync(new LeaveRequest
                            {
                                Id = Guid.NewGuid(),
                                EmployeeId = empId,
                                LeaveType = leaveType,
                                StartDate = startDate,
                                EndDate = endDate,
                                DaysCount = days,
                                Reason = reason,
                                Status = leaveStatus,
                                ReviewedByEmail = leaveStatus == LeaveStatus.Pending ? null : batch.UploadedByEmail,
                                ReviewedAtUtc = leaveStatus == LeaveStatus.Pending ? null : now,
                                CreatedAtUtc = now
                            }, cancellationToken);

                            if (leaveStatus == LeaveStatus.Approved && leaveType == LeaveType.Unpaid &&
                                existingSalaryByEmpId.TryGetValue(empId, out var empSalary))
                            {
                                await _adjustmentRepository.AddAsync(new PayrollAdjustment
                                {
                                    Id = Guid.NewGuid(),
                                    EmployeeId = empId,
                                    PayPeriod = $"{startDate.Year:D4}-{startDate.Month:D2}",
                                    Type = AdjustmentType.UnpaidLeave,
                                    Description = $"Unpaid Leave ({days} day(s))",
                                    Amount = Money.Round((empSalary / 30m) * days),
                                    CreatedAtUtc = now
                                }, cancellationToken);
                            }

                            succeeded++;
                            report.AppendLine($"LeaveRequests,{row.RowNumber},{EscapeCsv(email)},Succeeded,\"Imported leave request ({days} day(s)).\"");
                        }
                    }
                }

                if (parsedSheets.TryGetValue("EmployeeLoans", out var loanRows))
                {
                    foreach (var row in loanRows)
                    {
                        processedSoFar++;
                        var email = row.GetValue("EmployeeEmail").Trim().ToLowerInvariant();
                        var title = row.GetValue("Title").Trim();
                        var rawPrincipal = row.GetValue("PrincipalAmount").Trim();
                        var rawInst = row.GetValue("MonthlyInstallment").Trim();
                        var startPeriod = row.GetValue("StartPayPeriod").Trim();
                        var errs = new List<string>();

                        if (!existingEmailIds.TryGetValue(email, out var empId))
                            errs.Add($"EmployeeEmail '{email}' was not found.");
                        if (string.IsNullOrWhiteSpace(title) || title.Length > 120)
                            errs.Add("Title * is required (max 120 chars).");
                        if (!decimal.TryParse(rawPrincipal, NumberStyles.Number, CultureInfo.InvariantCulture, out var principal) || principal <= 0)
                            errs.Add($"PrincipalAmount '{rawPrincipal}' must be > 0.");
                        if (!decimal.TryParse(rawInst, NumberStyles.Number, CultureInfo.InvariantCulture, out var installment) || installment <= 0 || (principal > 0 && installment > principal))
                            errs.Add($"MonthlyInstallment '{rawInst}' must be > 0 and <= PrincipalAmount.");
                        if (!PayPeriodRegex().IsMatch(startPeriod))
                            errs.Add($"StartPayPeriod '{startPeriod}' must use YYYY-MM format.");

                        if (errs.Count > 0)
                        {
                            failed++;
                            report.AppendLine($"EmployeeLoans,{row.RowNumber},{EscapeCsv(email)},Failed,{EscapeCsv(string.Join("; ", errs))}");
                        }
                        else
                        {
                            await _loanRepository.AddAsync(new EmployeeLoan
                            {
                                Id = Guid.NewGuid(),
                                EmployeeId = empId,
                                Title = title,
                                PrincipalAmount = Money.Round(principal),
                                MonthlyInstallment = Money.Round(installment),
                                RemainingBalance = Money.Round(principal),
                                StartPayPeriod = startPeriod,
                                Status = LoanStatus.Active,
                                CreatedAtUtc = now
                            }, cancellationToken);
                            succeeded++;
                            report.AppendLine($"EmployeeLoans,{row.RowNumber},{EscapeCsv(email)},Succeeded,\"Imported loan.\"");
                        }
                    }
                }

                if (parsedSheets.TryGetValue("CompanyAssets", out var assetRows))
                {
                    foreach (var row in assetRows)
                    {
                        processedSoFar++;
                        var tag = row.GetValue("AssetTag").Trim().ToUpperInvariant();
                        var name = row.GetValue("Name").Trim();
                        var category = row.GetValue("Category").Trim();
                        var empEmail = row.GetValue("AssignedEmployeeEmail").Trim().ToLowerInvariant();
                        var rawStatus = row.GetValue("Status").Trim();
                        var errs = new List<string>();

                        if (string.IsNullOrWhiteSpace(tag) || tag.Length > 40) errs.Add("AssetTag * is required (max 40 chars).");
                        else if (assetTagSet.Contains(tag)) errs.Add($"Duplicate AssetTag '{tag}' already exists.");
                        if (string.IsNullOrWhiteSpace(name) || name.Length > 120) errs.Add("Name * is required (max 120 chars).");
                        if (string.IsNullOrWhiteSpace(category) || category.Length > 60) errs.Add("Category * is required (max 60 chars).");

                        Guid? assignedEmpId = null;
                        if (!string.IsNullOrWhiteSpace(empEmail))
                        {
                            if (!existingEmailIds.TryGetValue(empEmail, out var matchedEmpId))
                                errs.Add($"AssignedEmployeeEmail '{empEmail}' was not found.");
                            else
                                assignedEmpId = matchedEmpId;
                        }

                        var assetStatus = assignedEmpId.HasValue ? AssetStatus.Assigned : AssetStatus.Available;
                        if (!string.IsNullOrWhiteSpace(rawStatus) && !Enum.TryParse(rawStatus, true, out assetStatus))
                            errs.Add($"Status '{rawStatus}' must be Available, Assigned, or Maintenance.");

                        if (errs.Count > 0)
                        {
                            failed++;
                            report.AppendLine($"CompanyAssets,{row.RowNumber},{EscapeCsv(tag)},Failed,{EscapeCsv(string.Join("; ", errs))}");
                        }
                        else
                        {
                            await _assetRepository.AddAsync(new CompanyAsset
                            {
                                Id = Guid.NewGuid(),
                                AssetTag = tag,
                                Name = name,
                                Category = category,
                                AssignedEmployeeId = assignedEmpId,
                                AssignedAtUtc = assignedEmpId.HasValue ? now : null,
                                Status = assetStatus
                            }, cancellationToken);
                            assetTagSet.Add(tag);
                            succeeded++;
                            report.AppendLine($"CompanyAssets,{row.RowNumber},{EscapeCsv(tag)},Succeeded,\"Imported company asset.\"");
                        }
                    }
                }

                if (parsedSheets.TryGetValue("EmployeeDocuments", out var docRows))
                {
                    foreach (var row in docRows)
                    {
                        processedSoFar++;
                        var email = row.GetValue("EmployeeEmail").Trim().ToLowerInvariant();
                        var title = row.GetValue("Title").Trim();
                        var rawCat = row.GetValue("Category").Trim();
                        var docFile = row.GetValue("FileName").Trim();
                        var rawExp = row.GetValue("ExpiresOn").Trim();
                        var errs = new List<string>();

                        if (!existingEmailIds.TryGetValue(email, out var empId))
                            errs.Add($"EmployeeEmail '{email}' was not found.");
                        if (string.IsNullOrWhiteSpace(title) || title.Length > 120)
                            errs.Add("Title * is required (max 120 chars).");
                        if (!Enum.TryParse<DocumentCategory>(rawCat, true, out var category))
                            errs.Add($"Category '{rawCat}' must be Contract, NationalId, Certificate, or Other.");
                        if (string.IsNullOrWhiteSpace(docFile) || docFile.Length > 200)
                            errs.Add("FileName * is required (max 200 chars).");

                        DateOnly? expiresOn = null;
                        if (!string.IsNullOrWhiteSpace(rawExp))
                        {
                            if (row.NativeDate.HasValue) expiresOn = row.NativeDate.Value;
                            else if (TryParseFlexibleDate(rawExp, out var parsedExp)) expiresOn = parsedExp;
                            else errs.Add($"ExpiresOn '{rawExp}' is invalid (expected YYYY-MM-DD).");
                        }

                        if (errs.Count > 0)
                        {
                            failed++;
                            report.AppendLine($"EmployeeDocuments,{row.RowNumber},{EscapeCsv(email)},Failed,{EscapeCsv(string.Join("; ", errs))}");
                        }
                        else
                        {
                            await _documentRepository.AddAsync(new EmployeeDocument
                            {
                                Id = Guid.NewGuid(),
                                EmployeeId = empId,
                                Title = title,
                                Category = category,
                                FileName = docFile,
                                ExpiresOn = expiresOn,
                                UploadedAtUtc = now
                            }, cancellationToken);
                            succeeded++;
                            report.AppendLine($"EmployeeDocuments,{row.RowNumber},{EscapeCsv(email)},Succeeded,\"Imported document.\"");
                        }
                    }
                }

                if (parsedSheets.TryGetValue("PayrollAdjustments", out var adjRows))
                {
                    foreach (var row in adjRows)
                    {
                        processedSoFar++;
                        var email = row.GetValue("EmployeeEmail").Trim().ToLowerInvariant();
                        var payPeriod = row.GetValue("PayPeriod").Trim();
                        var rawType = row.GetValue("Type").Trim();
                        var desc = row.GetValue("Description").Trim();
                        var rawAmount = row.GetValue("Amount").Trim();
                        var errs = new List<string>();

                        if (!existingEmailIds.TryGetValue(email, out var empId))
                            errs.Add($"EmployeeEmail '{email}' was not found.");
                        if (!PayPeriodRegex().IsMatch(payPeriod))
                            errs.Add($"PayPeriod '{payPeriod}' must use YYYY-MM format.");
                        if (!Enum.TryParse<AdjustmentType>(rawType, true, out var adjType))
                            errs.Add($"Type '{rawType}' must be Overtime, Bonus, or UnpaidLeave.");
                        if (string.IsNullOrWhiteSpace(desc) || desc.Length > 200)
                            errs.Add("Description * is required (max 200 chars).");
                        if (!decimal.TryParse(rawAmount, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) || amount <= 0)
                            errs.Add($"Amount '{rawAmount}' must be > 0.");

                        if (errs.Count > 0)
                        {
                            failed++;
                            report.AppendLine($"PayrollAdjustments,{row.RowNumber},{EscapeCsv(email)},Failed,{EscapeCsv(string.Join("; ", errs))}");
                        }
                        else
                        {
                            await _adjustmentRepository.AddAsync(new PayrollAdjustment
                            {
                                Id = Guid.NewGuid(),
                                EmployeeId = empId,
                                PayPeriod = payPeriod,
                                Type = adjType,
                                Description = desc,
                                Amount = Money.Round(amount),
                                CreatedAtUtc = now
                            }, cancellationToken);
                            succeeded++;
                            report.AppendLine($"PayrollAdjustments,{row.RowNumber},{EscapeCsv(email)},Succeeded,\"Imported adjustment.\"");
                        }
                    }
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
                "SystemWorkbookImported",
                "ImportBatch",
                batch.Id.ToString(),
                $"Background import completed for '{batch.FileName}': {succeeded}/{totalRows} imported, {failed} failed/skipped.",
                cancellationToken);

            await _notificationRepository.AddRangeAsync(
            [
                new NotificationLog
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = null,
                    RecipientEmail = batch.UploadedByEmail,
                    Subject = $"Bulk Import Completed — {batch.FileName}",
                    BodyPreview = $"{succeeded} of {totalRows} records imported successfully ({failed} failed/skipped).",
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
            _logger.LogError(ex, "Background import batch {BatchId} failed.", batchId);

            batch.Status = ImportBatchStatus.Failed;
            batch.ErrorMessage = ex.Message.Length > 480 ? ex.Message[..480] : ex.Message;
            batch.SourceFileBytes = null;
            batch.CompletedAtUtc = _timeProvider.GetUtcNow();
            batch.ResultReportCsv = $"Sheet,RowNumber,Key,Result,Details\nSystem,0,,Failed,{EscapeCsv(ex.Message)}\n";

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

    private async Task ProcessEmployeesRowsAsync(
        string sheetName,
        IReadOnlyList<ParsedImportRow> rows,
        DateTimeOffset now,
        DateOnly today,
        Dictionary<string, Guid> existingEmailIds,
        Dictionary<Guid, decimal> existingSalaryByEmpId,
        Dictionary<string, Guid> branchByKey,
        Dictionary<string, Guid> deptByKey,
        Dictionary<string, Guid> jobTitleByKey,
        StringBuilder report,
        Action<bool> onRowResult,
        CancellationToken cancellationToken,
        Func<int, Task> reportProgress)
    {
        for (var idx = 0; idx < rows.Count; idx++)
        {
            var row = rows[idx];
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
                columnErrors.Add("HireDate * is required.");
            else if (row.NativeDate.HasValue)
            {
                hireDate = row.NativeDate.Value;
                if (hireDate > today)
                    columnErrors.Add($"HireDate '{hireDate:yyyy-MM-dd}' cannot be in the future.");
            }
            else if (!TryParseFlexibleDate(rawHireDate, out hireDate))
                columnErrors.Add($"HireDate '{rawHireDate}' is invalid (expected YYYY-MM-DD).");
            else if (hireDate > today)
                columnErrors.Add($"HireDate '{hireDate:yyyy-MM-dd}' cannot be in the future.");

            decimal salary = 0m;
            if (string.IsNullOrWhiteSpace(rawSalary))
                columnErrors.Add("BaseMonthlySalary * is required.");
            else if (!decimal.TryParse(rawSalary, NumberStyles.Number, CultureInfo.InvariantCulture, out salary) || salary <= 0m)
                columnErrors.Add($"BaseMonthlySalary '{rawSalary}' must be a positive decimal.");

            EmployeeStatus status = EmployeeStatus.Active;
            if (string.IsNullOrWhiteSpace(rawStatus))
                columnErrors.Add("Status * is required (Active or Inactive).");
            else if (!Enum.TryParse(rawStatus, ignoreCase: true, out status))
                columnErrors.Add($"Status '{rawStatus}' is invalid (use Active or Inactive).");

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

            if (!string.IsNullOrWhiteSpace(iban) && (iban.Length > 64 || !IbanRegex().IsMatch(iban)))
                columnErrors.Add($"Iban '{iban}' must be 8-34 alphanumeric characters.");

            if (!string.IsNullOrWhiteSpace(bankAccountNumber) && (bankAccountNumber.Length > 64 || !AccountNumberRegex().IsMatch(bankAccountNumber)))
                columnErrors.Add($"BankAccountNumber '{bankAccountNumber}' is invalid.");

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
                onRowResult(false);
                var errText = string.Join("; ", columnErrors).Replace("\"", "'");
                report.AppendLine($"{sheetName},{row.RowNumber},{EscapeCsv(rawEmail)},Failed,{EscapeCsv(errText)}");
            }
            else
            {
                var newEmployeeId = Guid.NewGuid();
                var roundedSalary = Money.Round(salary);
                await _employeeRepository.AddAsync(new Employee
                {
                    Id = newEmployeeId,
                    FullName = fullName,
                    Email = rawEmail,
                    JobTitle = jobTitle,
                    Department = department,
                    HireDate = hireDate,
                    BaseMonthlySalary = roundedSalary,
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
                existingSalaryByEmpId[newEmployeeId] = roundedSalary;
                onRowResult(true);
                report.AppendLine($"{sheetName},{row.RowNumber},{EscapeCsv(rawEmail)},Succeeded,\"Imported employee.\"");
            }

            if ((idx + 1) % 200 == 0 && idx + 1 < rows.Count)
            {
                await reportProgress(idx + 1);
            }
        }
    }

    public async Task<PagedResult<ImportBatchDto>> GetHistoryAsync(
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can view import history.");
        }

        var paged = await _importRepository.GetPagedAsync(pageNumber, pageSize, cancellationToken);
        return new PagedResult<ImportBatchDto>(
            paged.Items.Select(MapToDto).ToList(),
            paged.PageNumber,
            paged.PageSize,
            paged.TotalCount);
    }

    public async Task<(string FileName, string ContentType, byte[] Content)> DownloadReportAsync(
        Guid id,
        string format = "xlsx",
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can download import reports.");
        }

        var batch = await _importRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Import batch '{id}' was not found.", "import_batch_not_found");

        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            return ($"import-report-{batch.Id:N}.csv", CsvContentType, Encoding.UTF8.GetBytes(batch.ResultReportCsv));
        }

        var xlsxBytes = BuildStyledImportReportWorkbook(batch);
        return ($"import-report-{batch.Id:N}.xlsx", ExcelContentType, xlsxBytes);
    }

    private static byte[] BuildSingleEmployeesStyledWorkbook(
        IReadOnlyList<RealisticEmployeeSeedRow> sampleRows,
        IReadOnlyList<string> branches,
        IReadOnlyList<string> departments,
        IReadOnlyList<string> jobTitles)
    {
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Employees");
        var lookups = workbook.Worksheets.Add("Lookups");

        var deptList = departments.Count > 0 ? departments : ["Engineering", "Product", "Finance", "Design", "Human Resources", "Operations"];
        var branchList = branches.Count > 0 ? branches : ["Headquarters", "Cairo Hub", "London Tech Office"];
        var jobList = jobTitles.Count > 0 ? jobTitles : ["Backend Software Engineer", "Product Manager", "Financial Controller"];

        PopulateLookupsSheet(lookups, deptList, branchList, jobList);
        WriteEmployeesSheet(ws, lookups, sampleRows, deptList.Count, branchList.Count);

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static byte[] BuildFullSystemStyledWorkbook(
        FullSystemSeedDataset data,
        IReadOnlyList<string>? overrideDepartments = null,
        IReadOnlyList<string>? overrideBranches = null,
        IReadOnlyList<string>? overrideJobTitles = null)
    {
        using var workbook = new XLWorkbook();

        // Create sheets in dependency order so HR & Payroll users can inspect/edit the whole system in one workbook
        var branchesWs = workbook.Worksheets.Add("Branches");
        var deptsWs = workbook.Worksheets.Add("Departments");
        var titlesWs = workbook.Worksheets.Add("JobTitles");
        var empWs = workbook.Worksheets.Add("Employees");
        var holidaysWs = workbook.Worksheets.Add("PublicHolidays");
        var leavesWs = workbook.Worksheets.Add("LeaveRequests");
        var loansWs = workbook.Worksheets.Add("EmployeeLoans");
        var assetsWs = workbook.Worksheets.Add("CompanyAssets");
        var docsWs = workbook.Worksheets.Add("EmployeeDocuments");
        var adjWs = workbook.Worksheets.Add("PayrollAdjustments");
        var lookups = workbook.Worksheets.Add("Lookups");

        var deptNames = data.Departments.Count > 0
            ? data.Departments.Select(d => d.Name).ToList()
            : (overrideDepartments is { Count: > 0 } ? overrideDepartments.ToList() : ["Engineering", "Product", "Finance", "Design", "Human Resources", "Operations"]);
        var branchNames = data.Branches.Count > 0
            ? data.Branches.Select(b => b.Name).ToList()
            : (overrideBranches is { Count: > 0 } ? overrideBranches.ToList() : ["Headquarters", "Cairo Hub", "London Tech Office"]);
        var titleNames = data.JobTitles.Count > 0
            ? data.JobTitles.Select(t => t.Title).ToList()
            : (overrideJobTitles is { Count: > 0 } ? overrideJobTitles.ToList() : ["Backend Software Engineer", "Product Manager", "Financial Controller"]);
        PopulateLookupsSheet(lookups, deptNames, branchNames, titleNames);

        WriteStyledBannerAndHeaders(
            branchesWs,
            BranchColumns,
            "Define unique company branches. Code * must be unique across all branches.",
            data.Branches.Count,
            (ws, rowIdx, r) =>
            {
                ws.Cell(rowIdx, 1).Value = r.Code;
                ws.Cell(rowIdx, 2).Value = r.Name;
                ws.Cell(rowIdx, 3).Value = r.City;
                ws.Cell(rowIdx, 4).Value = r.Country;
            },
            data.Branches);

        WriteStyledBannerAndHeaders(
            deptsWs,
            DepartmentColumns,
            "Define unique departments and cost centers. Code * must be unique.",
            data.Departments.Count,
            (ws, rowIdx, r) =>
            {
                ws.Cell(rowIdx, 1).Value = r.Code;
                ws.Cell(rowIdx, 2).Value = r.Name;
                ws.Cell(rowIdx, 3).Value = r.CostCenter;
            },
            data.Departments);

        WriteStyledBannerAndHeaders(
            titlesWs,
            JobTitleColumns,
            "Define official job titles. Code * must be unique.",
            data.JobTitles.Count,
            (ws, rowIdx, r) =>
            {
                ws.Cell(rowIdx, 1).Value = r.Code;
                ws.Cell(rowIdx, 2).Value = r.Title;
            },
            data.JobTitles);

        WriteEmployeesSheet(empWs, lookups, data.Employees, deptNames.Count, branchNames.Count);

        WriteStyledBannerAndHeaders(
            holidaysWs,
            HolidayColumns,
            "Official public holidays. Date * uses YYYY-MM-DD and IsRecurring * uses true or false.",
            data.Holidays.Count,
            (ws, rowIdx, r) =>
            {
                ws.Cell(rowIdx, 1).Value = r.Name;
                ws.Cell(rowIdx, 2).Value = r.Date.ToDateTime(TimeOnly.MinValue);
                ws.Cell(rowIdx, 2).Style.DateFormat.Format = "yyyy-MM-dd";
                ws.Cell(rowIdx, 3).Value = r.IsRecurring ? "true" : "false";
            },
            data.Holidays);

        WriteStyledBannerAndHeaders(
            leavesWs,
            LeaveColumns,
            "Employee leave requests. Approving Unpaid leave automatically deducts unpaid days in payroll.",
            data.Leaves.Count,
            (ws, rowIdx, r) =>
            {
                ws.Cell(rowIdx, 1).Value = r.EmployeeEmail;
                ws.Cell(rowIdx, 2).Value = r.LeaveType.ToString();
                ws.Cell(rowIdx, 3).Value = r.StartDate.ToDateTime(TimeOnly.MinValue);
                ws.Cell(rowIdx, 3).Style.DateFormat.Format = "yyyy-MM-dd";
                ws.Cell(rowIdx, 4).Value = r.EndDate.ToDateTime(TimeOnly.MinValue);
                ws.Cell(rowIdx, 4).Style.DateFormat.Format = "yyyy-MM-dd";
                ws.Cell(rowIdx, 5).Value = r.Reason;
                ws.Cell(rowIdx, 6).Value = r.Status.ToString();
            },
            data.Leaves);

        WriteStyledBannerAndHeaders(
            loansWs,
            LoanColumns,
            "Employee loans and salary advances. StartPayPeriod * uses YYYY-MM and MonthlyInstallment * must not exceed PrincipalAmount *.",
            data.Loans.Count,
            (ws, rowIdx, r) =>
            {
                ws.Cell(rowIdx, 1).Value = r.EmployeeEmail;
                ws.Cell(rowIdx, 2).Value = r.Title;
                ws.Cell(rowIdx, 3).Value = r.PrincipalAmount;
                ws.Cell(rowIdx, 3).Style.NumberFormat.Format = "#,##0.00";
                ws.Cell(rowIdx, 4).Value = r.MonthlyInstallment;
                ws.Cell(rowIdx, 4).Style.NumberFormat.Format = "#,##0.00";
                ws.Cell(rowIdx, 5).Value = r.StartPayPeriod;
            },
            data.Loans);

        WriteStyledBannerAndHeaders(
            assetsWs,
            AssetColumns,
            "Company assets inventory. AssetTag * must be unique across all assets.",
            data.Assets.Count,
            (ws, rowIdx, r) =>
            {
                ws.Cell(rowIdx, 1).Value = r.AssetTag;
                ws.Cell(rowIdx, 2).Value = r.Name;
                ws.Cell(rowIdx, 3).Value = r.Category;
                ws.Cell(rowIdx, 4).Value = r.AssignedEmployeeEmail ?? string.Empty;
                ws.Cell(rowIdx, 5).Value = r.Status.ToString();
            },
            data.Assets);

        WriteStyledBannerAndHeaders(
            docsWs,
            DocumentColumns,
            "Employee documents & expiry dates (Category *: Contract, NationalId, Certificate, or Other).",
            data.Documents.Count,
            (ws, rowIdx, r) =>
            {
                ws.Cell(rowIdx, 1).Value = r.EmployeeEmail;
                ws.Cell(rowIdx, 2).Value = r.Title;
                ws.Cell(rowIdx, 3).Value = r.Category.ToString();
                ws.Cell(rowIdx, 4).Value = r.FileName;
                if (r.ExpiresOn.HasValue)
                {
                    ws.Cell(rowIdx, 5).Value = r.ExpiresOn.Value.ToDateTime(TimeOnly.MinValue);
                    ws.Cell(rowIdx, 5).Style.DateFormat.Format = "yyyy-MM-dd";
                }
            },
            data.Documents);

        WriteStyledBannerAndHeaders(
            adjWs,
            AdjustmentColumns,
            "Monthly payroll adjustments (Type *: Overtime, Bonus, or UnpaidLeave; PayPeriod * uses YYYY-MM).",
            data.Adjustments.Count,
            (ws, rowIdx, r) =>
            {
                ws.Cell(rowIdx, 1).Value = r.EmployeeEmail;
                ws.Cell(rowIdx, 2).Value = r.PayPeriod;
                ws.Cell(rowIdx, 3).Value = r.Type.ToString();
                ws.Cell(rowIdx, 4).Value = r.Description;
                ws.Cell(rowIdx, 5).Value = r.Amount;
                ws.Cell(rowIdx, 5).Style.NumberFormat.Format = "#,##0.00";
            },
            data.Adjustments);

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static void PopulateLookupsSheet(
        IXLWorksheet lookups,
        IReadOnlyList<string> departments,
        IReadOnlyList<string> branches,
        IReadOnlyList<string> jobTitles)
    {
        var maxCount = Math.Max(2, Math.Max(departments.Count, Math.Max(branches.Count, jobTitles.Count)));
        var statusValues = new[] { "Active", "Inactive" };

        WriteStyledBannerAndHeaders(
            lookups,
            LookupColumns,
            "Reference lookup values powering dropdown validations across workbook sheets.",
            maxCount,
            (ws, rowIdx, i) =>
            {
                if (i < statusValues.Length) ws.Cell(rowIdx, 1).Value = statusValues[i];
                if (i < departments.Count) ws.Cell(rowIdx, 2).Value = departments[i];
                if (i < branches.Count) ws.Cell(rowIdx, 3).Value = branches[i];
                if (i < jobTitles.Count) ws.Cell(rowIdx, 4).Value = jobTitles[i];
            },
            Enumerable.Range(0, maxCount).ToList());
    }

    private sealed record ReportEntry(string Sheet, string RowNumber, string Key, string Result, string Details);

    private static byte[] BuildStyledImportReportWorkbook(ImportBatch batch)
    {
        var entries = ParseReportCsv(batch.ResultReportCsv);
        using var workbook = new XLWorkbook();

        var grouped = entries
            .GroupBy(e => string.IsNullOrWhiteSpace(e.Sheet) ? "General" : e.Sheet, StringComparer.OrdinalIgnoreCase)
            .Select(g => new
            {
                Sheet = g.Key,
                Rows = g.ToList(),
                Total = g.Count(),
                Succeeded = g.Count(r => string.Equals(r.Result, "Succeeded", StringComparison.OrdinalIgnoreCase)),
                Failed = g.Count(r => !string.Equals(r.Result, "Succeeded", StringComparison.OrdinalIgnoreCase))
            })
            .ToList();

        var summaryRows = grouped
            .Select(g => (g.Sheet, g.Total, g.Succeeded, g.Failed))
            .ToList();
        if (summaryRows.Count > 1)
        {
            summaryRows.Add(("TOTAL", entries.Count, summaryRows.Sum(s => s.Succeeded), summaryRows.Sum(s => s.Failed)));
        }

        var summaryWs = workbook.Worksheets.Add("Summary");
        WriteStyledBannerAndHeaders(
            summaryWs,
            ReportSummaryColumns,
            $"Import report for '{batch.FileName}' (Status: {batch.Status}, Uploaded by: {batch.UploadedByEmail}, Succeeded: {batch.SucceededRows}, Failed: {batch.FailedRows}).",
            summaryRows.Count,
            (ws, rowIdx, item) =>
            {
                ws.Cell(rowIdx, 1).Value = item.Sheet;
                ws.Cell(rowIdx, 2).Value = item.Total;
                ws.Cell(rowIdx, 3).Value = item.Succeeded;
                ws.Cell(rowIdx, 4).Value = item.Failed;

                ws.Cell(rowIdx, 3).Style.Font.FontColor = XLColor.FromHtml("#166534");
                ws.Cell(rowIdx, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#DCFCE7");
                if (item.Failed > 0)
                {
                    ws.Cell(rowIdx, 4).Style.Font.FontColor = XLColor.FromHtml("#991B1B");
                    ws.Cell(rowIdx, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#FEE2E2");
                }

                if (item.Sheet == "TOTAL")
                {
                    ws.Range(rowIdx, 1, rowIdx, 4).Style.Font.SetBold();
                }
            },
            summaryRows);

        foreach (var group in grouped)
        {
            var safeTabName = group.Sheet.Length <= 31 ? group.Sheet : group.Sheet[..31];
            if (workbook.Worksheets.Any(w => string.Equals(w.Name, safeTabName, StringComparison.OrdinalIgnoreCase)))
            {
                safeTabName = $"{safeTabName[..Math.Min(safeTabName.Length, 27)]}_{workbook.Worksheets.Count}";
            }

            var tab = workbook.Worksheets.Add(safeTabName);
            WriteStyledBannerAndHeaders(
                tab,
                ReportRowColumns,
                $"Import results for {group.Sheet}: {group.Succeeded} succeeded, {group.Failed} failed/skipped.",
                group.Rows.Count,
                (ws, rowIdx, row) =>
                {
                    if (int.TryParse(row.RowNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var num))
                        ws.Cell(rowIdx, 1).Value = num;
                    else
                        ws.Cell(rowIdx, 1).Value = row.RowNumber;

                    ws.Cell(rowIdx, 2).Value = row.Key;
                    ws.Cell(rowIdx, 3).Value = row.Result;
                    ws.Cell(rowIdx, 4).Value = row.Details;
                    ws.Cell(rowIdx, 4).Style.Alignment.WrapText = true;

                    var isOk = string.Equals(row.Result, "Succeeded", StringComparison.OrdinalIgnoreCase);
                    ws.Cell(rowIdx, 3).Style.Font.SetBold();
                    ws.Cell(rowIdx, 3).Style.Font.FontColor = XLColor.FromHtml(isOk ? "#166534" : "#991B1B");
                    ws.Cell(rowIdx, 3).Style.Fill.BackgroundColor = XLColor.FromHtml(isOk ? "#DCFCE7" : "#FEE2E2");
                },
                group.Rows);
        }

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static List<ReportEntry> ParseReportCsv(string csv)
    {
        var lines = (csv ?? string.Empty)
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Skip(1)
            .ToList();

        var list = new List<ReportEntry>(lines.Count);
        foreach (var line in lines)
        {
            var cols = ParseCsvLine(line);
            if (cols.Count == 0) continue;
            list.Add(new ReportEntry(
                cols.Count > 0 ? cols[0] : "Employees",
                cols.Count > 1 ? cols[1] : string.Empty,
                cols.Count > 2 ? cols[2] : string.Empty,
                cols.Count > 3 ? cols[3] : string.Empty,
                cols.Count > 4 ? cols[4] : string.Empty));
        }

        return list;
    }

    private static void WriteStyledBannerAndHeaders<T>(
        IXLWorksheet ws,
        ColumnSpec[] columns,
        string noteText,
        int rowCount,
        Action<IXLWorksheet, int, T> writeRow,
        IReadOnlyList<T> items)
    {
        var bannerRange = ws.Range(1, 1, 2, columns.Length);
        bannerRange.Merge();
        var bannerCell = ws.Cell(1, 1);
        bannerCell.Value =
            "Fields marked with a red asterisk (*) are required. All columns are verified automatically when uploaded.\n" +
            noteText;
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

        ws.Row(3).Height = 28;
        for (var c = 0; c < columns.Length; c++)
        {
            var col = columns[c];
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
            rt.AddText(col.Label)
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

            ws.Column(c + 1).Width = col.Width;
        }

        const int startRow = 4;
        for (var i = 0; i < Math.Min(rowCount, items.Count); i++)
        {
            writeRow(ws, startRow + i, items[i]);
        }

        ws.SheetView.FreezeRows(3);
    }

    private static void WriteEmployeesSheet(
        IXLWorksheet ws,
        IXLWorksheet lookups,
        IReadOnlyList<RealisticEmployeeSeedRow> sampleRows,
        int deptCount,
        int branchCount)
    {
        WriteStyledBannerAndHeaders(
            ws,
            EmployeeColumns,
            "Notes: Use YYYY-MM-DD for HireDate (cannot be in the future), positive numbers for BaseMonthlySalary, and select Status / Department / Branch from the dropdown lists. Processing runs in the background and notifies you automatically when complete.",
            sampleRows.Count,
            (sheet, excelRow, r) =>
            {
                sheet.Cell(excelRow, 1).Value = r.FullName;
                sheet.Cell(excelRow, 2).Value = r.Email;
                sheet.Cell(excelRow, 3).Value = r.JobTitle;
                sheet.Cell(excelRow, 4).Value = r.Department;
                sheet.Cell(excelRow, 5).Value = r.HireDate.ToDateTime(TimeOnly.MinValue);
                sheet.Cell(excelRow, 5).Style.DateFormat.Format = "yyyy-MM-dd";
                sheet.Cell(excelRow, 6).Value = r.BaseMonthlySalary;
                sheet.Cell(excelRow, 6).Style.NumberFormat.Format = "#,##0.00";
                sheet.Cell(excelRow, 7).Value = r.Status.ToString();
                sheet.Cell(excelRow, 8).Value = r.Branch;
                sheet.Cell(excelRow, 9).Value = r.ManagerEmail;
                sheet.Cell(excelRow, 10).Value = r.BankName;
                sheet.Cell(excelRow, 11).Value = r.Iban;
                sheet.Cell(excelRow, 12).Value = r.BankAccountNumber;
            },
            sampleRows);

        const int startRow = 4;
        var maxValidatedRow = Math.Max(200, startRow + sampleRows.Count + 50);

        var deptValidation = ws.Range(startRow, 4, maxValidatedRow, 4).CreateDataValidation();
        deptValidation.List(lookups.Range(startRow, 2, deptCount + 3, 2), true);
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
        statusValidation.List(lookups.Range(startRow, 1, startRow + 1, 1), true);
        statusValidation.IgnoreBlanks = false;

        var branchValidation = ws.Range(startRow, 8, maxValidatedRow, 8).CreateDataValidation();
        branchValidation.List(lookups.Range(startRow, 3, branchCount + 3, 3), true);
        branchValidation.IgnoreBlanks = true;
    }

    private static List<ParsedImportRow> ParseWorksheetRows(IXLWorksheet ws, ColumnSpec[] expectedColumns)
    {
        var lastRowUsed = ws.LastRowUsed()?.RowNumber() ?? 0;
        var lastColUsed = Math.Max(ws.LastColumnUsed()?.ColumnNumber() ?? 0, expectedColumns.Length);
        var firstRequired = expectedColumns[0].Key;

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

            if (candidateMap.ContainsKey(firstRequired) &&
                expectedColumns.Where(x => x.Required).All(x => candidateMap.ContainsKey(x.Key)))
            {
                headerRowNumber = r;
                colMap = candidateMap;
                break;
            }
        }

        if (headerRowNumber < 0)
        {
            var requiredNames = string.Join(", ", expectedColumns.Where(c => c.Required).Select(c => $"{c.Key} *"));
            throw new BusinessRuleException(
                $"Sheet '{ws.Name}' is missing required header column(s): {requiredNames}.",
                "invalid_import_headers");
        }

        var rows = new List<ParsedImportRow>();
        for (var r = headerRowNumber + 1; r <= lastRowUsed; r++)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            DateOnly? nativeDate = null;
            DateOnly? nativeStart = null;
            DateOnly? nativeEnd = null;
            var hasAnyValue = false;

            foreach (var (headerKey, colIndex) in colMap)
            {
                var cell = ws.Cell(r, colIndex);
                string strVal;

                if ((headerKey.Equals("HireDate", StringComparison.OrdinalIgnoreCase) ||
                     headerKey.Equals("Date", StringComparison.OrdinalIgnoreCase) ||
                     headerKey.Equals("ExpiresOn", StringComparison.OrdinalIgnoreCase)) &&
                    cell.DataType == XLDataType.DateTime)
                {
                    var d = DateOnly.FromDateTime(cell.GetDateTime());
                    nativeDate = d;
                    strVal = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
                else if (headerKey.Equals("StartDate", StringComparison.OrdinalIgnoreCase) && cell.DataType == XLDataType.DateTime)
                {
                    var d = DateOnly.FromDateTime(cell.GetDateTime());
                    nativeStart = d;
                    strVal = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
                else if (headerKey.Equals("EndDate", StringComparison.OrdinalIgnoreCase) && cell.DataType == XLDataType.DateTime)
                {
                    var d = DateOnly.FromDateTime(cell.GetDateTime());
                    nativeEnd = d;
                    strVal = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
                else if ((headerKey.Equals("BaseMonthlySalary", StringComparison.OrdinalIgnoreCase) ||
                          headerKey.Equals("PrincipalAmount", StringComparison.OrdinalIgnoreCase) ||
                          headerKey.Equals("MonthlyInstallment", StringComparison.OrdinalIgnoreCase) ||
                          headerKey.Equals("Amount", StringComparison.OrdinalIgnoreCase)) &&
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
                rows.Add(new ParsedImportRow(r, values, nativeDate, nativeStart, nativeEnd));
            }
        }

        return rows;
    }

    private static List<ParsedImportRow> ParseCsvRows(string csvContent, ColumnSpec[] expectedColumns)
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

        var missingRequiredHeaders = expectedColumns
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

            rows.Add(new ParsedImportRow(r + 1, values, null, null, null));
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

    private static bool TryParseBool(string raw, out bool value)
    {
        if (bool.TryParse(raw, out value)) return true;
        if (raw is "1" or "yes" or "YES" or "Yes") { value = true; return true; }
        if (raw is "0" or "no" or "NO" or "No") { value = false; return true; }
        return false;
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

    [GeneratedRegex("^\\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex PayPeriodRegex();

    private sealed record ParsedImportRow(
        int RowNumber,
        Dictionary<string, string> Values,
        DateOnly? NativeDate,
        DateOnly? NativeStartDate,
        DateOnly? NativeEndDate)
    {
        public string GetValue(string key) =>
            Values.TryGetValue(key, out var val) ? val : string.Empty;
    }
}
