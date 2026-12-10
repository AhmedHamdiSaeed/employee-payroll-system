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

    private static readonly (string Department, string[] JobTitles, decimal MinSalary, decimal MaxSalary)[] DepartmentProfiles =
    [
        ("Engineering", ["Backend Software Engineer", "Senior Frontend Engineer", "Cloud Platform Engineer", "QA Automation Engineer", "Site Reliability Engineer", "Data Engineer", "Mobile Engineer"], 3200m, 8600m),
        ("Product", ["Product Manager", "Technical Product Owner", "Product Operations Lead", "Associate Product Manager"], 3800m, 7800m),
        ("Finance", ["Senior Accountant", "FP&A Analyst", "Treasury Specialist", "Payroll Compliance Specialist", "Cost Controller"], 2800m, 7200m),
        ("Design", ["Product Designer", "UX Researcher", "Design Systems Lead", "Visual Brand Designer"], 2900m, 6400m),
        ("Human Resources", ["Talent Acquisition Partner", "HR Generalist", "People Operations Coordinator", "Compensation Analyst"], 2500m, 5800m),
        ("Operations", ["Operations Analyst", "Supply Chain Coordinator", "IT Support Specialist", "Workplace Manager"], 2100m, 5200m)
    ];

    private static readonly (string BranchName, string BankName, string IbanPrefix)[] BranchBanks =
    [
        ("Headquarters", "Chase Bank", "US64CHAS0001"),
        ("Headquarters", "Bank of America", "US52BOFA0001"),
        ("Headquarters", "Citibank N.A.", "US33CITI0001"),
        ("Cairo Hub", "CIB Egypt", "EG3800190005"),
        ("Cairo Hub", "QNB Alahli", "EG1900370001"),
        ("London Tech Office", "Barclays UK", "GB29BARC2003"),
        ("London Tech Office", "HSBC UK", "GB82HBUK4005")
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

        // Keep track of senior leads created in the batch to act as realistic realistic reporting managers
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

            // Realistic rounded salary step ($50 increments) within department range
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

    private static string SanitizeSlug(string input) =>
        new string(input.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
}

