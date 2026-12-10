using System.Globalization;
using System.Text;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;
using EmployeePayroll.Domain.ValueObjects;
using FluentValidation;

namespace EmployeePayroll.Application.Services;

public sealed class ImportService : IImportService
{
    private readonly IImportBatchRepository _importRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IValidator<CreateEmployeeRequest> _employeeValidator;
    private readonly TimeProvider _timeProvider;

    public ImportService(
        IImportBatchRepository importRepository,
        IEmployeeRepository employeeRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser,
        IAuditLogService auditLogService,
        IValidator<CreateEmployeeRequest> employeeValidator,
        TimeProvider? timeProvider = null)
    {
        _importRepository = importRepository;
        _employeeRepository = employeeRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _employeeValidator = employeeValidator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public (string FileName, byte[] Content) GetEmployeesTemplate()
    {
        var csv = new StringBuilder();
        csv.AppendLine("FullName,Email,JobTitle,Department,HireDate,BaseMonthlySalary,Status,BankName,Iban");
        csv.AppendLine("Layla Mansour,layla.mansour@payrollpro.local,Product Designer,Design,2026-01-15,4200.00,Active,Global Trust Bank,US64GTBK000012345678");
        return ("employees-import-template.csv", Encoding.UTF8.GetBytes(csv.ToString()));
    }

    public async Task<ImportBatchDto> ImportEmployeesCsvAsync(
        string fileName,
        string csvContent,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsPayrollOperator)
        {
            throw new ForbiddenException("Only HR or PayrollClerk users can import employee data.");
        }

        if (string.IsNullOrWhiteSpace(csvContent))
        {
            throw new BusinessRuleException("Uploaded CSV file is empty.", "empty_import_file");
        }

        var lines = csvContent
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        if (lines.Count <= 1)
        {
            throw new BusinessRuleException("CSV file must include a header row and at least one data row.", "no_import_rows");
        }

        var now = _timeProvider.GetUtcNow();
        var seenEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var report = new StringBuilder();
        report.AppendLine("RowNumber,Email,Result,Details");

        var totalRows = 0;
        var succeeded = 0;
        var failed = 0;

        for (var i = 1; i < lines.Count; i++)
        {
            totalRows++;
            var rowNum = i + 1;
            var cols = ParseCsvLine(lines[i]);

            if (cols.Count < 7)
            {
                failed++;
                report.AppendLine($"{rowNum},\"\",Failed,\"Expected at least 7 columns (FullName,Email,JobTitle,Department,HireDate,BaseMonthlySalary,Status).\"");
                continue;
            }

            var fullName = cols[0];
            var email = cols[1].Trim().ToLowerInvariant();
            var jobTitle = cols[2];
            var department = cols[3];

            if (!DateOnly.TryParseExact(cols[4].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var hireDate))
            {
                failed++;
                report.AppendLine($"{rowNum},\"{email}\",Failed,\"Invalid HireDate '{cols[4]}'. Expected yyyy-MM-dd.\"");
                continue;
            }

            if (!decimal.TryParse(cols[5].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var salary))
            {
                failed++;
                report.AppendLine($"{rowNum},\"{email}\",Failed,\"Invalid BaseMonthlySalary '{cols[5]}'.\"");
                continue;
            }

            if (!Enum.TryParse<EmployeeStatus>(cols[6].Trim(), ignoreCase: true, out var status))
            {
                failed++;
                report.AppendLine($"{rowNum},\"{email}\",Failed,\"Invalid Status '{cols[6]}'. Use Active or Inactive.\"");
                continue;
            }

            var bankName = cols.Count > 7 ? cols[7] : null;
            var iban = cols.Count > 8 ? cols[8] : null;

            var candidate = new CreateEmployeeRequest(
                fullName,
                email,
                jobTitle,
                department,
                hireDate,
                salary,
                status,
                null,
                null,
                BankName: string.IsNullOrWhiteSpace(bankName) ? null : bankName.Trim(),
                Iban: string.IsNullOrWhiteSpace(iban) ? null : iban.Trim());

            var validation = await _employeeValidator.ValidateAsync(candidate, cancellationToken);
            if (!validation.IsValid)
            {
                failed++;
                var errMsg = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage)).Replace("\"", "'");
                report.AppendLine($"{rowNum},\"{email}\",Failed,\"{errMsg}\"");
                continue;
            }

            if (!seenEmails.Add(email) || await _employeeRepository.ExistsByEmailAsync(email, null, cancellationToken))
            {
                failed++;
                report.AppendLine($"{rowNum},\"{email}\",Skipped,\"Duplicate email address.\"");
                continue;
            }

            await _employeeRepository.AddAsync(new Employee
            {
                Id = Guid.NewGuid(),
                FullName = fullName.Trim(),
                Email = email,
                JobTitle = jobTitle.Trim(),
                Department = department.Trim(),
                HireDate = hireDate,
                BaseMonthlySalary = Money.Round(salary),
                Status = status,
                BankName = candidate.BankName,
                Iban = candidate.Iban,
                CreatedAtUtc = now
            }, cancellationToken);

            succeeded++;
            report.AppendLine($"{rowNum},\"{email}\",Succeeded,\"Imported successfully.\"");
        }

        var batch = new ImportBatch
        {
            Id = Guid.NewGuid(),
            EntityType = "Employees",
            FileName = string.IsNullOrWhiteSpace(fileName) ? "import.csv" : Path.GetFileName(fileName),
            TotalRows = totalRows,
            SucceededRows = succeeded,
            FailedRows = failed,
            UploadedByEmail = _currentUser.Email ?? "hr@payrollpro.local",
            ResultReportCsv = report.ToString(),
            CreatedAtUtc = now
        };

        await _importRepository.AddAsync(batch, cancellationToken);
        await _auditLogService.RecordAsync(
            "EmployeesImported",
            "ImportBatch",
            batch.Id.ToString(),
            $"Imported {succeeded}/{totalRows} employees from '{batch.FileName}' ({failed} failed/skipped).",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapToDto(batch);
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
        b.TotalRows,
        b.SucceededRows,
        b.FailedRows,
        b.UploadedByEmail,
        b.CreatedAtUtc);
}

