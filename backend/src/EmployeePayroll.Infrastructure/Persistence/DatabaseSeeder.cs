using System.Text.Json;
using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmployeePayroll.Infrastructure.Persistence;

public sealed class DatabaseSeeder
{
    private static readonly Guid MayaEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid AlexEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly Guid SofiaEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111103");
    private static readonly Guid LiamEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111104");
    private static readonly Guid AmiraEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111105");
    private static readonly Guid NoahEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111106");
    private static readonly Guid ChloeEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111107");
    private static readonly Guid MarcusEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111108");
    private static readonly Guid HannahEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111109");
    private static readonly Guid DanielEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111110");
    private static readonly Guid PriyaEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid VictorEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111112");

    private static readonly Guid HqBranchId = Guid.Parse("66666666-6666-6666-6666-666666666601");
    private static readonly Guid CairoBranchId = Guid.Parse("66666666-6666-6666-6666-666666666602");
    private static readonly Guid LondonBranchId = Guid.Parse("66666666-6666-6666-6666-666666666603");

    private static readonly Guid EngDeptId = Guid.Parse("77777777-7777-7777-7777-777777777701");
    private static readonly Guid FinDeptId = Guid.Parse("77777777-7777-7777-7777-777777777702");
    private static readonly Guid HrDeptId = Guid.Parse("77777777-7777-7777-7777-777777777703");
    private static readonly Guid ProductDeptId = Guid.Parse("77777777-7777-7777-7777-777777777704");
    private static readonly Guid DesignDeptId = Guid.Parse("77777777-7777-7777-7777-777777777705");
    private static readonly Guid OpsDeptId = Guid.Parse("77777777-7777-7777-7777-777777777706");

    private static readonly Guid PrincipalEngTitleId = Guid.Parse("88888888-8888-8888-8888-888888888801");
    private static readonly Guid FrontendArchTitleId = Guid.Parse("88888888-8888-8888-8888-888888888802");
    private static readonly Guid FinControllerTitleId = Guid.Parse("88888888-8888-8888-8888-888888888803");
    private static readonly Guid ProductMgrTitleId = Guid.Parse("88888888-8888-8888-8888-888888888804");
    private static readonly Guid QaAnalystTitleId = Guid.Parse("88888888-8888-8888-8888-888888888805");
    private static readonly Guid UxDesignerTitleId = Guid.Parse("88888888-8888-8888-8888-888888888806");
    private static readonly Guid PeopleOpsTitleId = Guid.Parse("88888888-8888-8888-8888-888888888807");
    private static readonly Guid DevOpsTitleId = Guid.Parse("88888888-8888-8888-8888-888888888808");
    private static readonly Guid OpsCoordTitleId = Guid.Parse("88888888-8888-8888-8888-888888888809");
    private static readonly Guid SysAdminTitleId = Guid.Parse("88888888-8888-8888-8888-888888888810");
    private static readonly Guid DataSciTitleId = Guid.Parse("88888888-8888-8888-8888-888888888811");
    private static readonly Guid AccountantTitleId = Guid.Parse("88888888-8888-8888-8888-888888888812");

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IPayrollCalculator _payrollCalculator;
    private readonly PayrollSettings _payrollSettings;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        ApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        IPayrollCalculator payrollCalculator,
        IOptions<PayrollSettings> payrollOptions,
        ILogger<DatabaseSeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _payrollCalculator = payrollCalculator;
        _payrollSettings = payrollOptions.Value;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        await SeedOrganizationMasterAsync(cancellationToken);
        await SeedEmployeesAsync(now, cancellationToken);
        await SeedUsersAsync(cancellationToken);
        await SeedPayrollConfigurationsAsync(now, cancellationToken);
        await SeedPublicHolidaysAsync(now, cancellationToken);
        await SeedLeaveRequestsAsync(now, cancellationToken);
        await SeedPayrollAdjustmentsAsync(now, cancellationToken);
        await SeedEmployeeLoansAsync(now, cancellationToken);
        await SeedPayrollRunsAsync(now, cancellationToken);
        await SeedNotificationLogsAsync(now, cancellationToken);
        await SeedEmployeeDocumentsAsync(now, cancellationToken);
        await SeedCompanyAssetsAsync(now, cancellationToken);
        await SeedImportBatchesAsync(now, cancellationToken);
        await SeedAuditLogsAsync(now, cancellationToken);
    }

    private async Task SeedOrganizationMasterAsync(CancellationToken cancellationToken)
    {
        var changed = false;

        if (!await _dbContext.Branches.AnyAsync(cancellationToken))
        {
            await _dbContext.Branches.AddRangeAsync(
            [
                new Branch { Id = HqBranchId, Code = "HQ-US", Name = "Headquarters", City = "New York", Country = "USA" },
                new Branch { Id = CairoBranchId, Code = "MENA-01", Name = "Cairo Hub", City = "Cairo", Country = "Egypt" },
                new Branch { Id = LondonBranchId, Code = "UK-01", Name = "London Tech Office", City = "London", Country = "United Kingdom" }
            ], cancellationToken);
            changed = true;
        }

        if (!await _dbContext.Departments.AnyAsync(cancellationToken))
        {
            await _dbContext.Departments.AddRangeAsync(
            [
                new DepartmentEntity { Id = EngDeptId, Code = "ENG", Name = "Engineering", CostCenter = "CC-100" },
                new DepartmentEntity { Id = FinDeptId, Code = "FIN", Name = "Finance", CostCenter = "CC-200" },
                new DepartmentEntity { Id = HrDeptId, Code = "HR", Name = "Human Resources", CostCenter = "CC-300" },
                new DepartmentEntity { Id = ProductDeptId, Code = "PRD", Name = "Product", CostCenter = "CC-400" },
                new DepartmentEntity { Id = DesignDeptId, Code = "DES", Name = "Design", CostCenter = "CC-500" },
                new DepartmentEntity { Id = OpsDeptId, Code = "OPS", Name = "Operations", CostCenter = "CC-600" }
            ], cancellationToken);
            changed = true;
        }

        if (!await _dbContext.JobTitles.AnyAsync(cancellationToken))
        {
            await _dbContext.JobTitles.AddRangeAsync(
            [
                new JobTitleEntity { Id = PrincipalEngTitleId, Code = "SWE-P", Title = "Principal Backend Engineer" },
                new JobTitleEntity { Id = FrontendArchTitleId, Code = "FE-A", Title = "Frontend Architect" },
                new JobTitleEntity { Id = FinControllerTitleId, Code = "FIN-C", Title = "Financial Controller" },
                new JobTitleEntity { Id = ProductMgrTitleId, Code = "PM-1", Title = "Product Manager" },
                new JobTitleEntity { Id = QaAnalystTitleId, Code = "QA-1", Title = "Junior QA Analyst" },
                new JobTitleEntity { Id = UxDesignerTitleId, Code = "UX-1", Title = "UX Designer" },
                new JobTitleEntity { Id = PeopleOpsTitleId, Code = "HR-P", Title = "People Operations Specialist" },
                new JobTitleEntity { Id = DevOpsTitleId, Code = "SRE-1", Title = "DevOps Engineer" },
                new JobTitleEntity { Id = OpsCoordTitleId, Code = "OPS-C", Title = "Operations Coordinator" },
                new JobTitleEntity { Id = SysAdminTitleId, Code = "SYS-A", Title = "Systems Administrator" },
                new JobTitleEntity { Id = DataSciTitleId, Code = "DS-1", Title = "Data Scientist" },
                new JobTitleEntity { Id = AccountantTitleId, Code = "ACC-1", Title = "Accountant" }
            ], cancellationToken);
            changed = true;
        }

        if (changed)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded organization master tables (Branches, Departments, JobTitles).");
        }
    }

    private async Task SeedEmployeesAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.Employees.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            var missingKeys = await _dbContext.Employees
                .IgnoreQueryFilters()
                .Where(e => e.NormalizedSearchKey == "")
                .ToListAsync(cancellationToken);

            if (missingKeys.Count > 0)
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            return;
        }

        var employees = CreateSeedEmployees(now);
        await _dbContext.Employees.AddRangeAsync(employees, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} sample employees with bank & org links.", employees.Count);
    }

    private async Task SeedUsersAsync(CancellationToken cancellationToken)
    {
        if (await _dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var users = CreateSeedUsers();
        await _dbContext.Users.AddRangeAsync(users, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} default application users across 5 RBAC roles.", users.Count);
    }

    private async Task SeedPayrollConfigurationsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.PayrollConfigurations.AnyAsync(cancellationToken))
        {
            return;
        }

        await _dbContext.PayrollConfigurations.AddAsync(new PayrollConfiguration
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333301"),
            Currency = _payrollSettings.Currency,
            SocialInsuranceRate = _payrollSettings.SocialInsuranceRate,
            SocialInsuranceCap = _payrollSettings.SocialInsuranceCap,
            TaxBracketsJson = JsonSerializer.Serialize(_payrollSettings.TaxBrackets, JsonOptions),
            EffectiveFromUtc = now,
            UpdatedAtUtc = now,
            UpdatedByEmail = "system@payrollpro.local"
        }, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedPublicHolidaysAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.PublicHolidays.AnyAsync(cancellationToken))
        {
            return;
        }

        await _dbContext.PublicHolidays.AddRangeAsync(
        [
            new PublicHoliday
            {
                Id = Guid.Parse("99999999-9999-9999-9999-999999999901"),
                Name = "New Year's Day",
                Date = new DateOnly(now.Year, 1, 1),
                IsRecurring = true
            },
            new PublicHoliday
            {
                Id = Guid.Parse("99999999-9999-9999-9999-999999999902"),
                Name = "Annual Founders Day",
                Date = new DateOnly(now.Year, 7, 15),
                IsRecurring = true
            },
            new PublicHoliday
            {
                Id = Guid.Parse("99999999-9999-9999-9999-999999999903"),
                Name = "Armed Forces National Holiday",
                Date = new DateOnly(now.Year, 10, 6),
                IsRecurring = true
            }
        ], cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedLeaveRequestsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.LeaveRequests.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var today = DateOnly.FromDateTime(now.UtcDateTime);
        await _dbContext.LeaveRequests.AddRangeAsync(
        [
            new LeaveRequest
            {
                Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc01"),
                EmployeeId = MayaEmployeeId,
                LeaveType = LeaveType.Annual,
                StartDate = today.AddDays(10),
                EndDate = today.AddDays(12),
                DaysCount = 3,
                Reason = "Family winter vacation",
                Status = LeaveStatus.Pending,
                CreatedAtUtc = now.AddDays(-1)
            },
            new LeaveRequest
            {
                Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc02"),
                EmployeeId = AlexEmployeeId,
                LeaveType = LeaveType.Sick,
                StartDate = new DateOnly(now.Year, now.Month, 2),
                EndDate = new DateOnly(now.Year, now.Month, 3),
                DaysCount = 2,
                Reason = "Seasonal flu recovery",
                Status = LeaveStatus.Approved,
                ReviewedByEmail = "manager@payrollpro.local",
                ReviewedAtUtc = now.AddDays(-4),
                CreatedAtUtc = now.AddDays(-5)
            },
            new LeaveRequest
            {
                Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc03"),
                EmployeeId = NoahEmployeeId,
                LeaveType = LeaveType.Unpaid,
                StartDate = new DateOnly(now.Year, now.Month, 4),
                EndDate = new DateOnly(now.Year, now.Month, 5),
                DaysCount = 2,
                Reason = "Personal relocation errands (auto-synced to payroll adjustment)",
                Status = LeaveStatus.Approved,
                ReviewedByEmail = "hr@payrollpro.local",
                ReviewedAtUtc = now.AddDays(-3),
                CreatedAtUtc = now.AddDays(-4)
            },
            new LeaveRequest
            {
                Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccc04"),
                EmployeeId = LiamEmployeeId,
                LeaveType = LeaveType.Annual,
                StartDate = today.AddDays(1),
                EndDate = today.AddDays(2),
                DaysCount = 2,
                Reason = "Short notice time off during release freeze",
                Status = LeaveStatus.Rejected,
                ReviewedByEmail = "manager@payrollpro.local",
                ReviewedAtUtc = now.AddDays(-2),
                CreatedAtUtc = now.AddDays(-3)
            }
        ], cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedPayrollAdjustmentsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.PayrollAdjustments.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var currentPayPeriod = $"{now.Year:D4}-{now.Month:D2}";
        var noahUnpaidDailyDeduction = Money.Round((3200.00m / 30m) * 2);

        await _dbContext.PayrollAdjustments.AddRangeAsync(
        [
            new PayrollAdjustment
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444401"),
                EmployeeId = AlexEmployeeId,
                PayPeriod = currentPayPeriod,
                Type = AdjustmentType.Overtime,
                Description = "Release Weekend On-Call (8 hrs)",
                Amount = 320.00m,
                CreatedAtUtc = now.AddDays(-2)
            },
            new PayrollAdjustment
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444402"),
                EmployeeId = MayaEmployeeId,
                PayPeriod = currentPayPeriod,
                Type = AdjustmentType.Bonus,
                Description = "Architecture Delivery Recognition Bonus",
                Amount = 450.00m,
                CreatedAtUtc = now.AddDays(-1)
            },
            new PayrollAdjustment
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444403"),
                EmployeeId = NoahEmployeeId,
                PayPeriod = currentPayPeriod,
                Type = AdjustmentType.UnpaidLeave,
                Description = "Unpaid Leave (2 day(s))",
                Amount = noahUnpaidDailyDeduction,
                CreatedAtUtc = now.AddDays(-3)
            }
        ], cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedEmployeeLoansAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.EmployeeLoans.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        await _dbContext.EmployeeLoans.AddRangeAsync(
        [
            new EmployeeLoan
            {
                Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb01"),
                EmployeeId = NoahEmployeeId,
                Title = "Home Office Relocation Advance",
                PrincipalAmount = 1200.00m,
                MonthlyInstallment = 200.00m,
                RemainingBalance = 1000.00m,
                StartPayPeriod = $"{now.Year:D4}-{now.Month:D2}",
                Status = LoanStatus.Active,
                CreatedAtUtc = now.AddDays(-10)
            },
            new EmployeeLoan
            {
                Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb02"),
                EmployeeId = SofiaEmployeeId,
                Title = "Executive Certification Tuition Advance",
                PrincipalAmount = 600.00m,
                MonthlyInstallment = 200.00m,
                RemainingBalance = 0.00m,
                StartPayPeriod = "2026-01",
                Status = LoanStatus.PaidOff,
                CreatedAtUtc = new DateTimeOffset(2026, 1, 5, 9, 0, 0, TimeSpan.Zero)
            }
        ], cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedPayrollRunsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.PayrollRuns.AnyAsync(cancellationToken))
        {
            return;
        }

        // Seed a completed historical Paid run (2026-08) without locking periods used by tests
        const int year = 2026;
        const int month = 8;
        const string payPeriod = "2026-08";
        var cutoffMonth = new DateOnly(year, month, 1);

        var eligibleEmployees = await _dbContext.Employees
            .Include(e => e.Allowances)
            .Include(e => e.OtherDeductions)
            .Where(e => e.Status == EmployeeStatus.Active)
            .ToListAsync(cancellationToken);

        eligibleEmployees = eligibleEmployees
            .Where(e => new DateOnly(e.HireDate.Year, e.HireDate.Month, 1) <= cutoffMonth)
            .OrderBy(e => e.FullName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (eligibleEmployees.Count == 0)
        {
            return;
        }

        var runId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddd01");
        var generatedAt = now.AddMonths(-3);
        var run = new PayrollRun
        {
            Id = runId,
            PayPeriod = payPeriod,
            Status = PayrollRunStatus.Paid,
            CreatedByEmail = "clerk@payrollpro.local",
            CreatedAtUtc = generatedAt.AddDays(-2),
            FinalizedAtUtc = generatedAt.AddDays(-1),
            PaidAtUtc = generatedAt
        };

        foreach (var emp in eligibleEmployees)
        {
            var slip = _payrollCalculator.CalculatePayslip(
                emp,
                year,
                month,
                adjustments: null,
                overrideSettings: _payrollSettings,
                activeLoans: null);

            var snapshotSlip = slip with { IsSnapshot = true };
            run.Snapshots.Add(new PayslipSnapshot
            {
                Id = Guid.NewGuid(),
                PayrollRunId = runId,
                EmployeeId = emp.Id,
                EmployeeName = slip.EmployeeName,
                EmployeeEmail = slip.EmployeeEmail,
                Department = slip.Department,
                JobTitle = slip.JobTitle,
                PayPeriod = payPeriod,
                Currency = slip.Currency,
                BaseMonthlySalary = slip.BaseMonthlySalary,
                ProratedBaseSalary = slip.ProratedBaseSalary,
                IsProrated = slip.IsProrated,
                TotalAllowances = slip.TotalAllowances,
                TotalAdjustmentEarnings = slip.TotalAdjustmentEarnings,
                GrossSalary = slip.GrossSalary,
                IncomeTax = slip.IncomeTax,
                SocialInsurance = slip.SocialInsurance,
                TotalOtherDeductions = slip.TotalOtherDeductions,
                NetSalary = slip.NetSalary,
                PayslipJson = JsonSerializer.Serialize(snapshotSlip, JsonOptions),
                GeneratedAtUtc = generatedAt
            });
        }

        run.EmployeeCount = run.Snapshots.Count;
        run.TotalGross = Money.Round(run.Snapshots.Sum(s => s.GrossSalary));
        run.TotalIncomeTax = Money.Round(run.Snapshots.Sum(s => s.IncomeTax));
        run.TotalSocialInsurance = Money.Round(run.Snapshots.Sum(s => s.SocialInsurance));
        run.TotalOtherDeductions = Money.Round(run.Snapshots.Sum(s => s.TotalOtherDeductions));
        run.TotalNet = Money.Round(run.Snapshots.Sum(s => s.NetSalary));

        await _dbContext.PayrollRuns.AddAsync(run, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded historical Paid payroll run {PayPeriod} with {Count} snapshots.", payPeriod, run.EmployeeCount);
    }

    private async Task SeedNotificationLogsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.NotificationLogs.AnyAsync(cancellationToken))
        {
            return;
        }

        await _dbContext.NotificationLogs.AddRangeAsync(
        [
            new NotificationLog
            {
                Id = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeee01"),
                EmployeeId = MayaEmployeeId,
                RecipientEmail = "maya.lin@payrollpro.local",
                Subject = "Payslip Disbursed — 2026-08",
                BodyPreview = "Your August 2026 salary transfer has been disbursed to Chase Bank (IBAN ...9001).",
                Status = "Queued",
                CreatedAtUtc = now.AddDays(-7)
            },
            new NotificationLog
            {
                Id = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeee02"),
                EmployeeId = AlexEmployeeId,
                RecipientEmail = "alex.rivera@payrollpro.local",
                Subject = "Payslip Disbursed — 2026-08",
                BodyPreview = "Your August 2026 salary transfer has been disbursed to Bank of America (IBAN ...9002).",
                Status = "Queued",
                CreatedAtUtc = now.AddDays(-7)
            },
            new NotificationLog
            {
                Id = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeee03"),
                EmployeeId = AmiraEmployeeId,
                RecipientEmail = "amira.hassan@payrollpro.local",
                Subject = "Payslip Disbursed — 2026-08",
                BodyPreview = "Your August 2026 salary transfer has been disbursed to CIB Egypt (IBAN ...9005).",
                Status = "Queued",
                CreatedAtUtc = now.AddDays(-7)
            }
        ], cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedEmployeeDocumentsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.EmployeeDocuments.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            return;
        }

        var today = DateOnly.FromDateTime(now.UtcDateTime);
        await _dbContext.EmployeeDocuments.AddRangeAsync(
        [
            new EmployeeDocument
            {
                Id = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffff01"),
                EmployeeId = MayaEmployeeId,
                Title = "Signed Employment Contract",
                Category = DocumentCategory.Contract,
                FileName = "maya-lin-employment-contract.pdf",
                ExpiresOn = new DateOnly(2028, 3, 15),
                UploadedAtUtc = now.AddDays(-30)
            },
            new EmployeeDocument
            {
                Id = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffff02"),
                EmployeeId = AlexEmployeeId,
                Title = "National ID / Work Permit (Expiring Soon)",
                Category = DocumentCategory.NationalId,
                FileName = "alex-rivera-national-id.pdf",
                ExpiresOn = today.AddDays(20),
                UploadedAtUtc = now.AddDays(-25)
            },
            new EmployeeDocument
            {
                Id = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffff03"),
                EmployeeId = AmiraEmployeeId,
                Title = "CPA & Financial Leadership Certificate",
                Category = DocumentCategory.Certificate,
                FileName = "amira-hassan-cpa.pdf",
                ExpiresOn = new DateOnly(2029, 6, 30),
                UploadedAtUtc = now.AddDays(-20)
            },
            new EmployeeDocument
            {
                Id = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffff04"),
                EmployeeId = SofiaEmployeeId,
                Title = "NDA & Executive Confidentiality Addendum",
                Category = DocumentCategory.Other,
                FileName = "sofia-patel-nda.pdf",
                ExpiresOn = null,
                UploadedAtUtc = now.AddDays(-15)
            }
        ], cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedCompanyAssetsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.CompanyAssets.AnyAsync(cancellationToken))
        {
            return;
        }

        await _dbContext.CompanyAssets.AddRangeAsync(
        [
            new CompanyAsset
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01"),
                AssetTag = "LAP-001",
                Name = "MacBook Pro 16\"",
                Category = "Laptop",
                AssignedEmployeeId = MayaEmployeeId,
                AssignedAtUtc = now.AddDays(-30),
                Status = AssetStatus.Assigned
            },
            new CompanyAsset
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa02"),
                AssetTag = "LAP-002",
                Name = "ThinkPad X1 Carbon",
                Category = "Laptop",
                Status = AssetStatus.Available
            },
            new CompanyAsset
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa03"),
                AssetTag = "MON-003",
                Name = "Dell UltraSharp 27\" 4K",
                Category = "Monitor",
                AssignedEmployeeId = AlexEmployeeId,
                AssignedAtUtc = now.AddDays(-18),
                Status = AssetStatus.Assigned
            },
            new CompanyAsset
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa04"),
                AssetTag = "PHN-004",
                Name = "Corporate Test iPhone 15 Pro",
                Category = "Mobile Device",
                Status = AssetStatus.Maintenance
            }
        ], cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedImportBatchesAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.ImportBatches.AnyAsync(cancellationToken))
        {
            return;
        }

        const string sampleReport =
            "RowNumber,FullName,Email,Outcome,Message\n" +
            "2,Priya Nair,priya.nair@payrollpro.local,Succeeded,Imported active employee\n" +
            "3,Hannah Bergstrom,hannah.bergstrom@payrollpro.local,Succeeded,Imported active employee\n" +
            "4,Duplicate Check,maya.lin@payrollpro.local,Failed,Email already exists in directory\n";

        await _dbContext.ImportBatches.AddAsync(new ImportBatch
        {
            Id = Guid.Parse("12121212-1212-1212-1212-121212121201"),
            EntityType = "Employees",
            FileName = "onboarding-wave-2026.csv",
            Status = ImportBatchStatus.Completed,
            HangfireJobId = "seed-import-01",
            TotalRows = 3,
            SucceededRows = 2,
            FailedRows = 1,
            UploadedByEmail = "clerk@payrollpro.local",
            ResultReportCsv = sampleReport,
            CreatedAtUtc = now.AddDays(-12),
            CompletedAtUtc = now.AddDays(-12).AddSeconds(2)
        }, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedAuditLogsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await _dbContext.AuditLogs.AnyAsync(cancellationToken))
        {
            return;
        }

        await _dbContext.AuditLogs.AddRangeAsync(
        [
            new AuditLog
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555501"),
                ActorEmail = "system@payrollpro.local",
                Action = "DatabaseSeeded",
                EntityType = "System",
                EntityId = "seed",
                Summary = "Initialized sample employees, org master hierarchy, leaves, loans, assets, documents, payroll history, and demo users.",
                OccurredAtUtc = now.AddDays(-14)
            },
            new AuditLog
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555502"),
                ActorEmail = "finance@payrollpro.local",
                Action = "PayrollRunPaid",
                EntityType = "PayrollRun",
                EntityId = "dddddddd-dddd-dddd-dddd-dddddddddd01",
                Summary = "Marked August 2026 payroll run (2026-08) as Paid and queued disbursement notifications.",
                OccurredAtUtc = now.AddDays(-7)
            },
            new AuditLog
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555503"),
                ActorEmail = "hr@payrollpro.local",
                Action = "LeaveApproved",
                EntityType = "LeaveRequest",
                EntityId = "cccccccc-cccc-cccc-cccc-cccccccccc03",
                Summary = "Approved Unpaid Leave for Noah Kim (2 days) and synced UnpaidLeave payroll adjustment.",
                OccurredAtUtc = now.AddDays(-3)
            }
        ], cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private List<AppUser> CreateSeedUsers() =>
    [
        new AppUser
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
            Email = "hr@payrollpro.local",
            FullName = "Elena Vance (HR Director)",
            PasswordHash = _passwordHasher.HashPassword("HrAdmin@2026!"),
            Role = UserRole.HR,
            EmployeeId = null
        },
        new AppUser
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222202"),
            Email = "maya.lin@payrollpro.local",
            FullName = "Maya Lin",
            PasswordHash = _passwordHasher.HashPassword("Employee@2026!"),
            Role = UserRole.Employee,
            EmployeeId = MayaEmployeeId
        },
        new AppUser
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222203"),
            Email = "alex.rivera@payrollpro.local",
            FullName = "Alex Rivera",
            PasswordHash = _passwordHasher.HashPassword("Employee@2026!"),
            Role = UserRole.Employee,
            EmployeeId = AlexEmployeeId
        },
        new AppUser
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222204"),
            Email = "clerk@payrollpro.local",
            FullName = "Samir Nabil (Payroll Clerk)",
            PasswordHash = _passwordHasher.HashPassword("DemoRole@2026!"),
            Role = UserRole.PayrollClerk,
            EmployeeId = null
        },
        new AppUser
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222205"),
            Email = "finance@payrollpro.local",
            FullName = "Amira Hassan (Finance Approver)",
            PasswordHash = _passwordHasher.HashPassword("DemoRole@2026!"),
            Role = UserRole.FinanceApprover,
            EmployeeId = AmiraEmployeeId
        },
        new AppUser
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222206"),
            Email = "manager@payrollpro.local",
            FullName = "Sofia Patel (Dept Manager)",
            PasswordHash = _passwordHasher.HashPassword("DemoRole@2026!"),
            Role = UserRole.DepartmentManager,
            EmployeeId = SofiaEmployeeId
        }
    ];

    private static List<Employee> CreateSeedEmployees(DateTimeOffset now)
    {
        // Managers come first cleanly so ManagerId self-references stay valid in order
        return
        [
            BuildEmployee(
                SofiaEmployeeId,
                "Sofia Patel",
                "sofia.patel@payrollpro.local",
                "Product Manager",
                "Product",
                new DateOnly(2022, 8, 1),
                5400.00m,
                EmployeeStatus.Active,
                now,
                HqBranchId,
                ProductDeptId,
                ProductMgrTitleId,
                managerId: null,
                bankName: "Citibank N.A.",
                iban: "US33CITI000100009003",
                accountNumber: "9003001122",
                allowances: [("Housing Allowance", 500.00m, true)],
                deductions: [("Union Contribution", 45.00m), ("Life Insurance", 35.00m)]),

            BuildEmployee(
                AmiraEmployeeId,
                "Amira Hassan",
                "amira.hassan@payrollpro.local",
                "Financial Controller",
                "Finance",
                new DateOnly(2021, 5, 17),
                7500.00m,
                EmployeeStatus.Active,
                now,
                CairoBranchId,
                FinDeptId,
                FinControllerTitleId,
                managerId: null,
                bankName: "CIB Egypt",
                iban: "EG380019000500000000263189005",
                accountNumber: "100026319005",
                allowances: [("Executive Allowance", 800.00m, true), ("Transport Allowance", 300.00m, true)],
                deductions: [("Supplemental Pension", 220.00m)]),

            BuildEmployee(
                MayaEmployeeId,
                "Maya Lin",
                "maya.lin@payrollpro.local",
                "Principal Backend Engineer",
                "Engineering",
                new DateOnly(2023, 3, 15),
                6200.00m,
                EmployeeStatus.Active,
                now,
                HqBranchId,
                EngDeptId,
                PrincipalEngTitleId,
                managerId: SofiaEmployeeId,
                bankName: "Chase Bank",
                iban: "US64CHAS000100009001",
                accountNumber: "9001004455",
                allowances: [("Housing Allowance", 600.00m, true), ("Transport Allowance", 250.00m, true)],
                deductions: [("Health Plan Premium", 120.00m)]),

            BuildEmployee(
                AlexEmployeeId,
                "Alex Rivera",
                "alex.rivera@payrollpro.local",
                "Frontend Architect",
                "Engineering",
                new DateOnly(2024, 1, 10),
                4800.00m,
                EmployeeStatus.Active,
                now,
                HqBranchId,
                EngDeptId,
                FrontendArchTitleId,
                managerId: MayaEmployeeId,
                bankName: "Bank of America",
                iban: "US52BOFA000100009002",
                accountNumber: "9002007788",
                allowances: [("Remote Work Stipend", 200.00m, true)],
                deductions: [("Parking Fee", 60.00m)]),

            BuildEmployee(
                LiamEmployeeId,
                "Liam O'Connor",
                "liam.oconnor@payrollpro.local",
                "Junior QA Analyst",
                "Engineering",
                new DateOnly(2025, 9, 1),
                1400.00m,
                EmployeeStatus.Active,
                now,
                LondonBranchId,
                EngDeptId,
                QaAnalystTitleId,
                managerId: MayaEmployeeId,
                bankName: "Barclays UK",
                iban: "GB29BARC20035300009004",
                accountNumber: "33009004",
                allowances: [],
                deductions: []),

            BuildEmployee(
                NoahEmployeeId,
                "Noah Kim",
                "noah.kim@payrollpro.local",
                "UX Designer",
                "Design",
                new DateOnly(2024, 11, 4),
                3200.00m,
                EmployeeStatus.Active,
                now,
                HqBranchId,
                DesignDeptId,
                UxDesignerTitleId,
                managerId: SofiaEmployeeId,
                bankName: "Wells Fargo",
                iban: "US18WELL000100009006",
                accountNumber: "9006003344",
                allowances: [("Equipment Stipend", 150.00m, false)],
                deductions: [("Health Plan Premium", 75.00m)]),

            BuildEmployee(
                ChloeEmployeeId,
                "Chloe Dubois",
                "chloe.dubois@payrollpro.local",
                "People Operations Specialist",
                "Human Resources",
                new DateOnly(2023, 7, 12),
                2900.00m,
                EmployeeStatus.Active,
                now,
                LondonBranchId,
                HrDeptId,
                PeopleOpsTitleId,
                managerId: AmiraEmployeeId,
                bankName: "HSBC UK",
                iban: "GB82HBUK40051500009007",
                accountNumber: "55009007",
                allowances: [("Transport Allowance", 150.00m, true)],
                deductions: []),

            BuildEmployee(
                MarcusEmployeeId,
                "Marcus Sterling",
                "marcus.sterling@payrollpro.local",
                "DevOps Engineer",
                "Engineering",
                new DateOnly(2026, 6, 1),
                4000.00m,
                EmployeeStatus.Active,
                now,
                HqBranchId,
                EngDeptId,
                DevOpsTitleId,
                managerId: MayaEmployeeId,
                bankName: "Chase Bank",
                iban: "US64CHAS000100009008",
                accountNumber: "9008005566",
                allowances: [],
                deductions: [("Gym Membership", 40.00m)]),

            BuildEmployee(
                HannahEmployeeId,
                "Hannah Bergstrom",
                "hannah.bergstrom@payrollpro.local",
                "Operations Coordinator",
                "Operations",
                new DateOnly(2024, 4, 22),
                2400.00m,
                EmployeeStatus.Active,
                now,
                CairoBranchId,
                OpsDeptId,
                OpsCoordTitleId,
                managerId: AmiraEmployeeId,
                bankName: "QNB Alahli",
                iban: "EG19003700010000000011229009",
                accountNumber: "11229009",
                allowances: [("Meal Allowance", 180.00m, true)],
                deductions: []),

            BuildEmployee(
                DanielEmployeeId,
                "Daniel Brooks",
                "daniel.brooks@payrollpro.local",
                "Systems Administrator",
                "Operations",
                new DateOnly(2020, 2, 10),
                3800.00m,
                EmployeeStatus.Inactive,
                now,
                HqBranchId,
                OpsDeptId,
                SysAdminTitleId,
                managerId: AmiraEmployeeId,
                bankName: "Chase Bank",
                iban: "US64CHAS000100009010",
                accountNumber: "9010008811",
                allowances: [("Transport Allowance", 120.00m, true)],
                deductions: []),

            BuildEmployee(
                PriyaEmployeeId,
                "Priya Nair",
                "priya.nair@payrollpro.local",
                "Data Scientist",
                "Engineering",
                new DateOnly(2025, 2, 3),
                5000.00m,
                EmployeeStatus.Active,
                now,
                LondonBranchId,
                EngDeptId,
                DataSciTitleId,
                managerId: MayaEmployeeId,
                bankName: "Lloyds Bank",
                iban: "GB33LOYD30963400009011",
                accountNumber: "66009011",
                allowances: [("Housing Allowance", 400.00m, true)],
                deductions: [("Health Plan Premium", 95.00m)]),

            BuildEmployee(
                VictorEmployeeId,
                "Victor Rossi",
                "victor.rossi@payrollpro.local",
                "Accountant",
                "Finance",
                new DateOnly(2022, 10, 14),
                3100.00m,
                EmployeeStatus.Inactive,
                now,
                CairoBranchId,
                FinDeptId,
                AccountantTitleId,
                managerId: AmiraEmployeeId,
                bankName: "CIB Egypt",
                iban: "EG38001900050000000026319012",
                accountNumber: "100026319012",
                allowances: [],
                deductions: [])
        ];
    }

    private static Employee BuildEmployee(
        Guid id,
        string fullName,
        string email,
        string jobTitle,
        string department,
        DateOnly hireDate,
        decimal baseMonthlySalary,
        EmployeeStatus status,
        DateTimeOffset createdAtUtc,
        Guid? branchId,
        Guid? departmentId,
        Guid? jobTitleId,
        Guid? managerId,
        string bankName,
        string iban,
        string accountNumber,
        (string Name, decimal Amount, bool IsTaxable)[] allowances,
        (string Name, decimal Amount)[] deductions)
    {
        return new Employee
        {
            Id = id,
            FullName = fullName,
            Email = email,
            JobTitle = jobTitle,
            Department = department,
            HireDate = hireDate,
            BaseMonthlySalary = baseMonthlySalary,
            Status = status,
            CreatedAtUtc = createdAtUtc,
            BranchId = branchId,
            DepartmentId = departmentId,
            JobTitleId = jobTitleId,
            ManagerId = managerId,
            BankName = bankName,
            Iban = iban,
            BankAccountNumber = accountNumber,
            Allowances = allowances.Select(a => new Allowance
            {
                Id = Guid.NewGuid(),
                EmployeeId = id,
                Name = a.Name,
                Amount = a.Amount,
                IsTaxable = a.IsTaxable
            }).ToList(),
            OtherDeductions = deductions.Select(d => new OtherDeduction
            {
                Id = Guid.NewGuid(),
                EmployeeId = id,
                Name = d.Name,
                Amount = d.Amount
            }).ToList()
        };
    }
}
