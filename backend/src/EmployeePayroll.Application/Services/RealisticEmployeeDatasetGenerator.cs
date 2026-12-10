using EmployeePayroll.Domain.Enums;

namespace EmployeePayroll.Application.Services;

internal sealed record RealisticEmployeeSeedRow(
    string FullName,
    string Email,
    string JobTitle,
    string Department,
    DateOnly HireDate,
    decimal BaseMonthlySalary,
    EmployeeStatus Status,
    string Branch,
    string ManagerEmail,
    string BankName,
    string Iban,
    string BankAccountNumber);

internal sealed record RealisticBranchSeedRow(string Code, string Name, string City, string Country);
internal sealed record RealisticDepartmentSeedRow(string Code, string Name, string CostCenter);
internal sealed record RealisticJobTitleSeedRow(string Code, string Title);
internal sealed record RealisticHolidaySeedRow(string Name, DateOnly Date, bool IsRecurring);
internal sealed record RealisticLeaveSeedRow(string EmployeeEmail, LeaveType LeaveType, DateOnly StartDate, DateOnly EndDate, string Reason, LeaveStatus Status);
internal sealed record RealisticLoanSeedRow(string EmployeeEmail, string Title, decimal PrincipalAmount, decimal MonthlyInstallment, string StartPayPeriod);
internal sealed record RealisticAssetSeedRow(string AssetTag, string Name, string Category, string? AssignedEmployeeEmail, AssetStatus Status);
internal sealed record RealisticDocumentSeedRow(string EmployeeEmail, string Title, DocumentCategory Category, string FileName, DateOnly? ExpiresOn);
internal sealed record RealisticAdjustmentSeedRow(string EmployeeEmail, string PayPeriod, AdjustmentType Type, string Description, decimal Amount);

internal sealed record FullSystemSeedDataset(
    IReadOnlyList<RealisticBranchSeedRow> Branches,
    IReadOnlyList<RealisticDepartmentSeedRow> Departments,
    IReadOnlyList<RealisticJobTitleSeedRow> JobTitles,
    IReadOnlyList<RealisticEmployeeSeedRow> Employees,
    IReadOnlyList<RealisticHolidaySeedRow> Holidays,
    IReadOnlyList<RealisticLeaveSeedRow> Leaves,
    IReadOnlyList<RealisticLoanSeedRow> Loans,
    IReadOnlyList<RealisticAssetSeedRow> Assets,
    IReadOnlyList<RealisticDocumentSeedRow> Documents,
    IReadOnlyList<RealisticAdjustmentSeedRow> Adjustments);

internal static class RealisticEmployeeDatasetGenerator
{
    private static readonly string[] FirstNames =
    [
        "Omar", "Layla", "Nadia", "Tariq", "Youssef", "Salma", "Karim", "Huda", "Zainab", "Rami",
        "Farah", "Ibrahim", "Sara", "Mariam", "Khaled", "Yasmin", "Mostafa", "Dina", "Hossam", "Nour",
        "Adam", "Clara", "Ethan", "Hannah", "Lucas", "Mateo", "Chloe", "Liam", "Maya", "Noah",
        "Sofia", "Amira", "Priya", "Daniel", "Elena", "Julian", "Camila", "Henrik", "Ingrid", "Kenji",
        "Haruka", "Chidi", "Amina", "Rafael", "Beatriz", "Samir", "Mona", "Gideon", "Tessa", "Soren"
    ];

    private static readonly string[] LastNames =
    [
        "Mansour", "Haddad", "Hassan", "Darwish", "Nabil", "Farouk", "Soliman", "El-Masri", "Khoury", "Barakat",
        "Ghanem", "Abdelrahman", "Rashid", "Tawfik", "Mahmoud", "Carter", "Brooks", "Patel", "Kim", "Nair",
        "Rivera", "Rossi", "Bergstrom", "Lindqvist", "Dubois", "Sterling", "Morgan", "Bennett", "Sullivan", "Morales",
        "Takahashi", "Watanabe", "Okafor", "Mensah", "Kowalski", "Novak", "Almeida", "Ferreira", "Vance", "O'Connor"
    ];

    private static readonly (string Department, string Code, string CostCenter, string[] JobTitles, decimal MinSalary, decimal MaxSalary)[] DepartmentProfiles =
    [
        ("Engineering", "ENG-GLB", "CC-100", ["Backend Software Engineer", "Senior Frontend Engineer", "Cloud Platform Engineer", "QA Automation Engineer", "Site Reliability Engineer", "Data Engineer", "Mobile Engineer"], 3200m, 8600m),
        ("Product", "PRD-GLB", "CC-400", ["Product Manager", "Technical Product Owner", "Product Operations Lead", "Associate Product Manager"], 3800m, 7800m),
        ("Finance", "FIN-GLB", "CC-200", ["Senior Accountant", "FP&A Analyst", "Treasury Specialist", "Payroll Compliance Specialist", "Cost Controller"], 2800m, 7200m),
        ("Design", "DES-GLB", "CC-500", ["Product Designer", "UX Researcher", "Design Systems Lead", "Visual Brand Designer"], 2900m, 6400m),
        ("Human Resources", "HR-GLB", "CC-300", ["Talent Acquisition Partner", "HR Generalist", "People Operations Coordinator", "Compensation Analyst"], 2500m, 5800m),
        ("Operations", "OPS-GLB", "CC-600", ["Operations Analyst", "Supply Chain Coordinator", "IT Support Specialist", "Workplace Manager"], 2100m, 5200m)
    ];

    private static readonly (string Code, string BranchName, string City, string Country, string BankName, string IbanPrefix)[] BranchBanks =
    [
        ("HQ-US", "Headquarters", "New York", "USA", "Chase Bank", "US64CHAS0001"),
        ("NYC-2", "Midtown Operations", "New York", "USA", "Bank of America", "US52BOFA0001"),
        ("SFO-1", "San Francisco Studio", "San Francisco", "USA", "Citibank N.A.", "US33CITI0001"),
        ("MENA-01", "Cairo Hub", "Cairo", "Egypt", "CIB Egypt", "EG3800190005"),
        ("DXB-01", "Dubai Regional Office", "Dubai", "UAE", "Emirates NBD", "AE0703312345"),
        ("UK-01", "London Tech Office", "London", "United Kingdom", "Barclays UK", "GB29BARC2003"),
        ("MAN-01", "Manchester Hub", "Manchester", "United Kingdom", "HSBC UK", "GB82HBUK4005")
    ];

    private static readonly string[] SeededManagers =
    [
        "sofia.patel@payrollpro.local",
        "amira.hassan@payrollpro.local",
        "maya.lin@payrollpro.local"
    ];

    public static IReadOnlyList<RealisticEmployeeSeedRow> Generate(int count, int seed = 202612)
    {
        var rng = new Random(seed);
        var usedEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows = new List<RealisticEmployeeSeedRow>(count);

        var batchManagers = new List<string>(SeededManagers);
        var baseHireEpoch = new DateOnly(2019, 1, 1);
        var maxHireDays = Math.Max(30, new DateOnly(2026, 10, 15).DayNumber - baseHireEpoch.DayNumber);

        for (var i = 0; i < count; i++)
        {
            var first = FirstNames[i % FirstNames.Length];
            var last = LastNames[(i * 7 + rng.Next(LastNames.Length)) % LastNames.Length];
            var fullName = $"{first} {last}";

            var deptProfile = DepartmentProfiles[i % DepartmentProfiles.Length];
            var jobTitle = deptProfile.JobTitles[rng.Next(deptProfile.JobTitles.Length)];

            var slugBase = $"{SanitizeSlug(first)}.{SanitizeSlug(last)}";
            var email = $"{slugBase}@payrollpro.local";
            var suffix = 2;
            while (!usedEmails.Add(email))
            {
                email = $"{slugBase}.{SanitizeSlug(deptProfile.Department[..3])}{suffix}@payrollpro.local";
                suffix++;
            }

            var hireDate = baseHireEpoch.AddDays(rng.Next(0, maxHireDays));

            var stepCount = (int)((deptProfile.MaxSalary - deptProfile.MinSalary) / 50m);
            var salary = deptProfile.MinSalary + rng.Next(0, stepCount + 1) * 50m;

            var status = rng.Next(100) < 94 ? EmployeeStatus.Active : EmployeeStatus.Inactive;
            var branchBank = BranchBanks[rng.Next(BranchBanks.Length)];
            var managerEmail = batchManagers[rng.Next(batchManagers.Count)];

            if (i < 40 && status == EmployeeStatus.Active && salary >= 5500m)
            {
                batchManagers.Add(email);
            }

            var acctNumeric = (1000000000L + (long)i * 7919L + rng.Next(100, 999)).ToString();
            var iban = $"{branchBank.IbanPrefix}{acctNumeric.PadLeft(10, '0')}";

            rows.Add(new RealisticEmployeeSeedRow(
                fullName,
                email,
                jobTitle,
                deptProfile.Department,
                hireDate,
                salary,
                status,
                branchBank.BranchName,
                managerEmail,
                branchBank.BankName,
                iban,
                acctNumeric));
        }

        return rows;
    }

    public static FullSystemSeedDataset GenerateFullSystemDataset(int employeeCount = 1000, int seed = 202612)
    {
        var branches = BranchBanks
            .DistinctBy(b => b.BranchName)
            .Select(b => new RealisticBranchSeedRow(b.Code, b.BranchName, b.City, b.Country))
            .ToList();

        var departments = DepartmentProfiles
            .Select(d => new RealisticDepartmentSeedRow(d.Code, d.Department, d.CostCenter))
            .ToList();

        var titleList = DepartmentProfiles.SelectMany(d => d.JobTitles).Distinct().ToList();
        var jobTitles = titleList
            .Select((title, idx) => new RealisticJobTitleSeedRow($"ROLE-{idx + 1:D2}", title))
            .ToList();

        var employees = Generate(employeeCount, seed);
        var activeEmployees = employees.Where(e => e.Status == EmployeeStatus.Active).ToList();

        var holidays = new List<RealisticHolidaySeedRow>
        {
            new("New Year's Day", new DateOnly(2026, 1, 1), true),
            new("Spring Solidarity Day", new DateOnly(2026, 5, 1), true),
            new("Annual Founders Celebration", new DateOnly(2026, 7, 15), true),
            new("National Unity Day", new DateOnly(2026, 10, 6), true),
            new("Year-End Company Holiday", new DateOnly(2026, 12, 25), true)
        };

        string[] leaveReasons =
        [
            "Annual family vacation",
            "Medical dental recovery",
            "Personal relocation paperwork",
            "Attending sister graduation ceremony",
            "Short seasonal flu recovery"
        ];
        var leaves = new List<RealisticLeaveSeedRow>();
        for (var i = 0; i < Math.Min(25, activeEmployees.Count); i++)
        {
            var emp = activeEmployees[i];
            var leaveType = i % 5 == 0 ? LeaveType.Unpaid : (i % 3 == 0 ? LeaveType.Sick : LeaveType.Annual);
            var status = i % 4 == 0 ? LeaveStatus.Pending : (i % 7 == 0 ? LeaveStatus.Rejected : LeaveStatus.Approved);
            var start = new DateOnly(2026, 11, (i % 20) + 1);
            leaves.Add(new RealisticLeaveSeedRow(
                emp.Email,
                leaveType,
                start,
                start.AddDays((i % 3) + 1),
                leaveReasons[i % leaveReasons.Length],
                status));
        }

        string[] loanTitles =
        [
            "Home Relocation Advance",
            "Tuition & Professional Certification Loan",
            "Emergency Medical Advance",
            "Family Housing Deposit Support"
        ];
        var loans = new List<RealisticLoanSeedRow>();
        for (var i = 0; i < Math.Min(20, activeEmployees.Count); i++)
        {
            var emp = activeEmployees[(i * 7) % activeEmployees.Count];
            loans.Add(new RealisticLoanSeedRow(
                emp.Email,
                loanTitles[i % loanTitles.Length],
                1200m + (i % 5) * 400m,
                200m + (i % 3) * 50m,
                "2026-12"));
        }

        (string Name, string Category)[] assetCatalog =
        [
            ("MacBook Pro 16\" M4", "Laptop"),
            ("ThinkPad X1 Carbon Gen 12", "Laptop"),
            ("Dell UltraSharp 27\" 4K Monitor", "Monitor"),
            ("iPhone 16 Corporate Test Device", "Mobile Device"),
            ("Logitech MX Master Workstation Kit", "Accessories")
        ];
        var assets = new List<RealisticAssetSeedRow>();
        for (var i = 0; i < 30; i++)
        {
            var catalog = assetCatalog[i % assetCatalog.Length];
            var isAssigned = i % 4 != 3 && i < activeEmployees.Count;
            var status = isAssigned
                ? AssetStatus.Assigned
                : (i % 8 == 7 ? AssetStatus.Maintenance : AssetStatus.Available);
            assets.Add(new RealisticAssetSeedRow(
                $"AST-{202600 + i + 1}",
                catalog.Name,
                catalog.Category,
                isAssigned ? activeEmployees[i].Email : null,
                status));
        }

        var documents = new List<RealisticDocumentSeedRow>();
        for (var i = 0; i < Math.Min(30, activeEmployees.Count); i++)
        {
            var emp = activeEmployees[i];
            var cat = (DocumentCategory)((i % 4) + 1);
            var slug = SanitizeSlug(emp.FullName);
            documents.Add(new RealisticDocumentSeedRow(
                emp.Email,
                $"{cat} Verification Record",
                cat,
                $"{slug}-{cat.ToString().ToLowerInvariant()}.pdf",
                cat == DocumentCategory.Other ? null : new DateOnly(2028, (i % 12) + 1, 15)));
        }

        var adjustments = new List<RealisticAdjustmentSeedRow>();
        for (var i = 0; i < Math.Min(25, activeEmployees.Count); i++)
        {
            var emp = activeEmployees[(i * 3) % activeEmployees.Count];
            var adjType = i % 4 == 0 ? AdjustmentType.Bonus : (i % 5 == 0 ? AdjustmentType.UnpaidLeave : AdjustmentType.Overtime);
            var desc = adjType switch
            {
                AdjustmentType.Bonus => "Quarterly Excellence Performance Bonus",
                AdjustmentType.UnpaidLeave => "Unpaid Absence Adjustment",
                _ => "Weekend Project Delivery Overtime"
            };
            adjustments.Add(new RealisticAdjustmentSeedRow(
                emp.Email,
                "2026-12",
                adjType,
                desc,
                adjType == AdjustmentType.Bonus ? 450m : 180m + (i % 4) * 40m));
        }

        return new FullSystemSeedDataset(
            branches,
            departments,
            jobTitles,
            employees,
            holidays,
            leaves,
            loans,
            assets,
            documents,
            adjustments);
    }

    private static string SanitizeSlug(string input) =>
        new string(input.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}
