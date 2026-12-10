using System.Text.Json;
using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmployeePayroll.Infrastructure.Persistence;

public sealed class DatabaseSeeder
{
    private static readonly Guid MayaEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid AlexEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly PayrollSettings _payrollSettings;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        ApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        IOptions<PayrollSettings> payrollOptions,
        ILogger<DatabaseSeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _payrollSettings = payrollOptions.Value;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        if (!await _dbContext.Employees.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            var employees = CreateSeedEmployees(now);
            await _dbContext.Employees.AddRangeAsync(employees, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded {Count} sample employees.", employees.Count);
        }

        if (!await _dbContext.Users.AnyAsync(cancellationToken))
        {
            var users = CreateSeedUsers();
            await _dbContext.Users.AddRangeAsync(users, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded {Count} default application users.", users.Count);
        }

        if (!await _dbContext.Branches.AnyAsync(cancellationToken))
        {
            await _dbContext.Branches.AddRangeAsync(
            [
                new Branch { Id = Guid.Parse("66666666-6666-6666-6666-666666666601"), Code = "HQ-US", Name = "Headquarters", City = "New York", Country = "USA" },
                new Branch { Id = Guid.Parse("66666666-6666-6666-6666-666666666602"), Code = "MENA-01", Name = "Cairo Hub", City = "Cairo", Country = "Egypt" }
            ], cancellationToken);
            await _dbContext.Departments.AddRangeAsync(
            [
                new DepartmentEntity { Id = Guid.Parse("77777777-7777-7777-7777-777777777701"), Code = "ENG", Name = "Engineering", CostCenter = "CC-100" },
                new DepartmentEntity { Id = Guid.Parse("77777777-7777-7777-7777-777777777702"), Code = "FIN", Name = "Finance", CostCenter = "CC-200" },
                new DepartmentEntity { Id = Guid.Parse("77777777-7777-7777-7777-777777777703"), Code = "HR", Name = "Human Resources", CostCenter = "CC-300" }
            ], cancellationToken);
            await _dbContext.JobTitles.AddRangeAsync(
            [
                new JobTitleEntity { Id = Guid.Parse("88888888-8888-8888-8888-888888888801"), Code = "SWE-P", Title = "Principal Backend Engineer" },
                new JobTitleEntity { Id = Guid.Parse("88888888-8888-8888-8888-888888888802"), Code = "FE-A", Title = "Frontend Architect" },
                new JobTitleEntity { Id = Guid.Parse("88888888-8888-8888-8888-888888888803"), Code = "FIN-C", Title = "Financial Controller" }
            ], cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await _dbContext.PublicHolidays.AnyAsync(cancellationToken))
        {
            await _dbContext.PublicHolidays.AddRangeAsync(
            [
                new PublicHoliday { Id = Guid.Parse("99999999-9999-9999-9999-999999999901"), Name = "New Year's Day", Date = new DateOnly(now.Year, 1, 1), IsRecurring = true },
                new PublicHoliday { Id = Guid.Parse("99999999-9999-9999-9999-999999999902"), Name = "Annual Founders Day", Date = new DateOnly(now.Year, 7, 15), IsRecurring = true }
            ], cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await _dbContext.CompanyAssets.AnyAsync(cancellationToken))
        {
            await _dbContext.CompanyAssets.AddRangeAsync(
            [
                new CompanyAsset
                {
                    Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01"),
                    AssetTag = "LAP-001",
                    Name = "MacBook Pro 16\"",
                    Category = "Laptop",
                    AssignedEmployeeId = MayaEmployeeId,
                    AssignedAtUtc = now,
                    Status = AssetStatus.Assigned
                },
                new CompanyAsset
                {
                    Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa02"),
                    AssetTag = "LAP-002",
                    Name = "ThinkPad X1 Carbon",
                    Category = "Laptop",
                    Status = AssetStatus.Available
                }
            ], cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await _dbContext.EmployeeLoans.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            await _dbContext.EmployeeLoans.AddAsync(new EmployeeLoan
            {
                Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbb01"),
                EmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111106"), // Noah Kim
                Title = "Home Office Relocation Advance",
                PrincipalAmount = 1200.00m,
                MonthlyInstallment = 200.00m,
                RemainingBalance = 1000.00m,
                StartPayPeriod = $"{now.Year:D4}-{now.Month:D2}",
                Status = LoanStatus.Active,
                CreatedAtUtc = now
            }, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await _dbContext.PayrollConfigurations.AnyAsync(cancellationToken))
        {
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

        if (!await _dbContext.PayrollAdjustments.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            await _dbContext.PayrollAdjustments.AddAsync(new PayrollAdjustment
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444401"),
                EmployeeId = AlexEmployeeId,
                PayPeriod = $"{now.Year:D4}-{now.Month:D2}",
                Type = AdjustmentType.Overtime,
                Description = "Release Weekend On-Call (8 hrs)",
                Amount = 320.00m,
                CreatedAtUtc = now
            }, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!await _dbContext.AuditLogs.AnyAsync(cancellationToken))
        {
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555501"),
                ActorEmail = "system@payrollpro.local",
                Action = "DatabaseSeeded",
                EntityType = "System",
                EntityId = "seed",
                Summary = "Initialized sample employees, demo users, and baseline payroll configuration.",
                OccurredAtUtc = now
            }, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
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
            EmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111105")
        },
        new AppUser
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222206"),
            Email = "manager@payrollpro.local",
            FullName = "Sofia Patel (Dept Manager)",
            PasswordHash = _passwordHasher.HashPassword("DemoRole@2026!"),
            Role = UserRole.DepartmentManager,
            EmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111103")
        }
    ];

    private static List<Employee> CreateSeedEmployees(DateTimeOffset now)
    {
        return
        [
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
                allowances: [("Remote Work Stipend", 200.00m, true)],
                deductions: [("Parking Fee", 60.00m)]),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111103"),
                "Sofia Patel",
                "sofia.patel@payrollpro.local",
                "Product Manager",
                "Product",
                new DateOnly(2022, 8, 1),
                5400.00m,
                EmployeeStatus.Active,
                now,
                allowances: [("Housing Allowance", 500.00m, true)],
                deductions: [("Union Contribution", 45.00m), ("Life Insurance", 35.00m)]),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111104"),
                "Liam O'Connor",
                "liam.oconnor@payrollpro.local",
                "Junior QA Analyst",
                "Engineering",
                new DateOnly(2025, 9, 1),
                1400.00m,
                EmployeeStatus.Active,
                now,
                allowances: [],
                deductions: []),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111105"),
                "Amira Hassan",
                "amira.hassan@payrollpro.local",
                "Financial Controller",
                "Finance",
                new DateOnly(2021, 5, 17),
                7500.00m,
                EmployeeStatus.Active,
                now,
                allowances: [("Executive Allowance", 800.00m, true), ("Transport Allowance", 300.00m, true)],
                deductions: [("Supplemental Pension", 220.00m)]),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111106"),
                "Noah Kim",
                "noah.kim@payrollpro.local",
                "UX Designer",
                "Design",
                new DateOnly(2024, 11, 4),
                3200.00m,
                EmployeeStatus.Active,
                now,
                allowances: [("Equipment Stipend", 150.00m, false)],
                deductions: [("Health Plan Premium", 75.00m)]),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111107"),
                "Chloe Dubois",
                "chloe.dubois@payrollpro.local",
                "People Operations Specialist",
                "Human Resources",
                new DateOnly(2023, 7, 12),
                2900.00m,
                EmployeeStatus.Active,
                now,
                allowances: [("Transport Allowance", 150.00m, true)],
                deductions: []),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111108"),
                "Marcus Sterling",
                "marcus.sterling@payrollpro.local",
                "DevOps Engineer",
                "Engineering",
                new DateOnly(2026, 6, 1),
                4000.00m,
                EmployeeStatus.Active,
                now,
                allowances: [],
                deductions: [("Gym Membership", 40.00m)]),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111109"),
                "Hannah Bergstrom",
                "hannah.bergstrom@payrollpro.local",
                "Operations Coordinator",
                "Operations",
                new DateOnly(2024, 4, 22),
                2400.00m,
                EmployeeStatus.Active,
                now,
                allowances: [("Meal Allowance", 180.00m, true)],
                deductions: []),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111110"),
                "Daniel Brooks",
                "daniel.brooks@payrollpro.local",
                "Systems Administrator",
                "Operations",
                new DateOnly(2020, 2, 10),
                3800.00m,
                EmployeeStatus.Inactive,
                now,
                allowances: [("Transport Allowance", 120.00m, true)],
                deductions: []),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111111"),
                "Priya Nair",
                "priya.nair@payrollpro.local",
                "Data Scientist",
                "Engineering",
                new DateOnly(2025, 2, 3),
                5000.00m,
                EmployeeStatus.Active,
                now,
                allowances: [("Housing Allowance", 400.00m, true)],
                deductions: [("Health Plan Premium", 95.00m)]),

            BuildEmployee(
                Guid.Parse("11111111-1111-1111-1111-111111111112"),
                "Victor Rossi",
                "victor.rossi@payrollpro.local",
                "Accountant",
                "Finance",
                new DateOnly(2022, 10, 14),
                3100.00m,
                EmployeeStatus.Inactive,
                now,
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

