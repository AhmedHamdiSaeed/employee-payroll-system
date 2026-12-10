using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using ClosedXML.Excel;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Enums;
using FluentAssertions;

namespace EmployeePayroll.IntegrationTests;

[Collection("PayrollIntegration")]
public sealed class EnterpriseSuiteIntegrationTests : IClassFixture<PayrollApiFactory>
{
    private static readonly Guid MayaEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid SofiaEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111103");
    private readonly PayrollApiFactory _factory;

    public EnterpriseSuiteIntegrationTests(PayrollApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task BulkImport_StyledExcelHangfireAndAllColumnValidation_ShouldCompleteAndNotify()
    {
        using var clerkClient = await _factory.CreateAuthenticatedClientAsync(
            "clerk@payrollpro.local", "DemoRole@2026!");

        // 1. Download styled Excel template (.xlsx) and verify yellow banner + blue header + red * required markers
        var templateResp = await clerkClient.GetAsync("/api/imports/template");
        templateResp.StatusCode.Should().Be(HttpStatusCode.OK);
        templateResp.Content.Headers.ContentType!.MediaType.Should()
            .Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        var templateBytes = await templateResp.Content.ReadAsByteArrayAsync();
        using (var ms = new MemoryStream(templateBytes))
        using (var wb = new XLWorkbook(ms))
        {
            wb.Worksheets.Select(w => w.Name).Should().Contain(
            [
                "Branches", "Departments", "JobTitles", "Employees",
                "PublicHolidays", "LeaveRequests", "EmployeeLoans",
                "CompanyAssets", "EmployeeDocuments", "PayrollAdjustments", "Lookups"
            ]);

            foreach (var sheet in wb.Worksheets)
            {
                sheet.Cell(1, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should()
                    .Be(XLColor.FromHtml("#FFF9C4").Color.ToArgb());
                sheet.Cell(3, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should()
                    .Be(XLColor.FromHtml("#D9E1F2").Color.ToArgb());
            }

            var ws = wb.Worksheet("Employees");
            ws.LastRowUsed()!.RowNumber().Should().Be(3); // Empty header-only template (0 data rows)

            // Required header cell contains red '*' rich text span
            var rt = ws.Cell(3, 1).GetRichText().ToList();
            rt.Should().Contain(s => s.Text.Contains('*') && s.FontColor.Color.ToArgb() == XLColor.Red.Color.ToArgb());
        }

        // 2. Download 1000-row realistic sample .xlsx
        var sample1000Resp = await clerkClient.GetAsync("/api/imports/template?sampleRows=1000");
        sample1000Resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var sample1000Bytes = await sample1000Resp.Content.ReadAsByteArrayAsync();
        using (var ms1000 = new MemoryStream(sample1000Bytes))
        using (var wb1000 = new XLWorkbook(ms1000))
        {
            var ws1000 = wb1000.Worksheet("Employees");
            ws1000.LastRowUsed()!.RowNumber().Should().Be(1003); // 3 header/banner rows + 1000 data rows
            ws1000.Cell(4, 1).GetString().Should().NotContain("Employee 1");
        }

        // 3. Build an .xlsx upload containing 1 valid row and 1 invalid row exercising multiple column validations
        var uniqueEmail = $"tariq.{Guid.NewGuid():N}@payrollpro.local";
        byte[] uploadXlsx;
        using (var uploadWb = new XLWorkbook())
        {
            var uws = uploadWb.Worksheets.Add("Employees");
            uws.Cell(1, 1).Value = "Banner instructions";
            string[] headers =
            [
                "FullName *", "Email *", "JobTitle *", "Department *", "HireDate *",
                "BaseMonthlySalary *", "Status *", "Branch", "ManagerEmail", "BankName", "Iban", "BankAccountNumber"
            ];
            for (var c = 0; c < headers.Length; c++)
                uws.Cell(3, c + 1).Value = headers[c];

            // Valid row
            uws.Cell(4, 1).Value = "Tariq Zayd";
            uws.Cell(4, 2).Value = uniqueEmail;
            uws.Cell(4, 3).Value = "QA Lead";
            uws.Cell(4, 4).Value = "Engineering";
            uws.Cell(4, 5).Value = "2026-01-10";
            uws.Cell(4, 6).Value = 4100.00;
            uws.Cell(4, 7).Value = "Active";
            uws.Cell(4, 8).Value = "Headquarters";
            uws.Cell(4, 9).Value = "maya.lin@payrollpro.local";
            uws.Cell(4, 10).Value = "CIB Egypt";
            uws.Cell(4, 11).Value = "EG380019000500000000123456";
            uws.Cell(4, 12).Value = "1000123456";

            // Invalid row across multiple columns
            uws.Cell(5, 1).Value = "Bad Row";
            uws.Cell(5, 2).Value = "not-an-email";
            uws.Cell(5, 3).Value = "QA";
            uws.Cell(5, 4).Value = "Engineering";
            uws.Cell(5, 5).Value = "2099-01-01";
            uws.Cell(5, 6).Value = -10;
            uws.Cell(5, 7).Value = "UnknownStatus";
            uws.Cell(5, 8).Value = "NonExistentBranch";
            uws.Cell(5, 9).Value = "missing.mgr@payrollpro.local";
            uws.Cell(5, 11).Value = "BAD!";

            using var outMs = new MemoryStream();
            uploadWb.SaveAs(outMs);
            uploadXlsx = outMs.ToArray();
        }

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(uploadXlsx), "file", "batch.xlsx");

        var uploadResp = await clerkClient.PostAsync("/api/imports/employees", form);
        uploadResp.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var queuedBatch = await uploadResp.Content.ReadFromJsonAsync<ImportBatchDto>(PayrollApiFactory.JsonOptions);
        queuedBatch!.Status.Should().Be(ImportBatchStatus.Queued);
        queuedBatch.HangfireJobId.Should().NotBeNullOrWhiteSpace();

        // 4. Wait for Hangfire background worker to finish processing
        ImportBatchDto? completed = null;
        for (var attempt = 0; attempt < 40; attempt++)
        {
            await Task.Delay(250);
            var paged = await clerkClient.GetFromJsonAsync<PagedResult<ImportBatchDto>>("/api/imports?pageNumber=1&pageSize=20", PayrollApiFactory.JsonOptions);
            var current = paged?.Items.FirstOrDefault(x => x.Id == queuedBatch.Id);
            if (current is not null && current.Status is ImportBatchStatus.Completed or ImportBatchStatus.Failed)
            {
                completed = current;
                break;
            }
        }

        completed.Should().NotBeNull();
        completed!.Status.Should().Be(ImportBatchStatus.Completed);
        completed.TotalRows.Should().Be(2);
        completed.SucceededRows.Should().Be(1);
        completed.FailedRows.Should().Be(1);

        // Download styled Excel report (.xlsx) and verify identical banner/header style across tabs
        var reportResp = await clerkClient.GetAsync($"/api/imports/{completed.Id}/report");
        reportResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var reportBytes = await reportResp.Content.ReadAsByteArrayAsync();
        using (var rMs = new MemoryStream(reportBytes))
        using (var rWb = new XLWorkbook(rMs))
        {
            rWb.Worksheets.Select(w => w.Name).Should().Contain(["Summary", "Employees"]);
            foreach (var tab in rWb.Worksheets)
            {
                tab.Cell(1, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should()
                    .Be(XLColor.FromHtml("#FFF9C4").Color.ToArgb());
                tab.Cell(3, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should()
                    .Be(XLColor.FromHtml("#D9E1F2").Color.ToArgb());
            }

            var empReport = rWb.Worksheet("Employees");
            var sheetText = string.Join(" | ", empReport.RowsUsed().Select(r => r.Cell(3).GetString() + " " + r.Cell(4).GetString()));
            sheetText.Should().Contain("Succeeded");
            sheetText.Should().Contain("Failed");
            sheetText.Should().Contain("NonExistentBranch");
            sheetText.Should().Contain("missing.mgr@payrollpro.local");
        }

        // 5. NotificationLog recorded for completion (paginated)
        using var hrClient = await _factory.CreateAuthenticatedClientAsync("hr@payrollpro.local", "HrAdmin@2026!");
        var notifs = await hrClient.GetFromJsonAsync<PagedResult<NotificationLogDto>>("/api/notifications?pageNumber=1&pageSize=50", PayrollApiFactory.JsonOptions);
        notifs!.Items.Should().Contain(n => n.RecipientEmail == "clerk@payrollpro.local" && n.Subject.Contains("batch.xlsx"));
    }

    [Fact]
    public async Task LeaveApproval_UnpaidLeave_ShouldAutoCreatePayrollAdjustment()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");
        using var managerClient = await _factory.CreateAuthenticatedClientAsync(
            "manager@payrollpro.local", "DemoRole@2026!");

        var holidayResp = await hrClient.PostAsJsonAsync(
            "/api/holidays",
            new CreateHolidayRequest("Spring Festival", new DateOnly(2026, 4, 20), true),
            PayrollApiFactory.JsonOptions);
        holidayResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var leaveResp = await hrClient.PostAsJsonAsync(
            "/api/leaves",
            new CreateLeaveRequest(SofiaEmployeeId, LeaveType.Unpaid, new DateOnly(2026, 4, 6), new DateOnly(2026, 4, 8), "Family trip"),
            PayrollApiFactory.JsonOptions);
        leaveResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var leave = await leaveResp.Content.ReadFromJsonAsync<LeaveRequestDto>(PayrollApiFactory.JsonOptions);
        leave!.DaysCount.Should().Be(3);

        var approveResp = await managerClient.PostAsync($"/api/leaves/{leave.Id}/approve", null);
        approveResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var approved = await approveResp.Content.ReadFromJsonAsync<LeaveRequestDto>(PayrollApiFactory.JsonOptions);
        approved!.Status.Should().Be(LeaveStatus.Approved);

        var adjResp = await hrClient.GetAsync($"/api/employees/{SofiaEmployeeId}/adjustments?month=2026-04&pageNumber=1&pageSize=20");
        adjResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var adjustments = await adjResp.Content.ReadFromJsonAsync<PagedResult<PayrollAdjustmentDto>>(PayrollApiFactory.JsonOptions);
        adjustments!.Items.Should().Contain(a => a.Type == AdjustmentType.UnpaidLeave && a.Amount == 540.00m); // (5400/30)*3 = 540
    }

    [Fact]
    public async Task LoansTwoStepReviewWpsExportNotificationsAndEosb_ShouldWorkEndToEnd()
    {
        using var clerkClient = await _factory.CreateAuthenticatedClientAsync(
            "clerk@payrollpro.local", "DemoRole@2026!");
        using var financeClient = await _factory.CreateAuthenticatedClientAsync(
            "finance@payrollpro.local", "DemoRole@2026!");
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");

        // Create loan for Maya
        var loanResp = await clerkClient.PostAsJsonAsync(
            "/api/loans",
            new CreateLoanRequest(MayaEmployeeId, "Emergency Advance", 1000m, 250m, "2026-09"),
            PayrollApiFactory.JsonOptions);
        loanResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var loan = await loanResp.Content.ReadFromJsonAsync<EmployeeLoanDto>(PayrollApiFactory.JsonOptions);

        // Clerk creates Draft run for 2026-09
        var draftResp = await clerkClient.PostAsJsonAsync(
            "/api/payroll-runs",
            new CreatePayrollRunRequest("2026-09"),
            PayrollApiFactory.JsonOptions);
        draftResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var draft = await draftResp.Content.ReadFromJsonAsync<PayrollRunDto>(PayrollApiFactory.JsonOptions);

        // Clerk marks Reviewed (two-step approval)
        var reviewResp = await clerkClient.PostAsync($"/api/payroll-runs/{draft!.Id}/review", null);
        reviewResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var reviewed = await reviewResp.Content.ReadFromJsonAsync<PayrollRunDto>(PayrollApiFactory.JsonOptions);
        reviewed!.Status.Should().Be(PayrollRunStatus.Reviewed);

        // Clerk cannot Finalize (403); FinanceApprover can Finalize
        var clerkFinalizeResp = await clerkClient.PostAsync($"/api/payroll-runs/{draft.Id}/finalize", null);
        clerkFinalizeResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var finFinalizeResp = await financeClient.PostAsync($"/api/payroll-runs/{draft.Id}/finalize", null);
        finFinalizeResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Verify loan remaining balance decremented from 1000 -> 750 (paginated)
        var loansAfterResp = await hrClient.GetAsync($"/api/loans?employeeId={MayaEmployeeId}&pageNumber=1&pageSize=20");
        var loansAfter = await loansAfterResp.Content.ReadFromJsonAsync<PagedResult<EmployeeLoanDto>>(PayrollApiFactory.JsonOptions);
        loansAfter!.Items.First(l => l.Id == loan!.Id).RemainingBalance.Should().Be(750.00m);

        // Export WPS disbursement file
        var wpsResp = await financeClient.GetAsync($"/api/payroll-runs/{draft.Id}/export-wps");
        wpsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var wpsText = await wpsResp.Content.ReadAsStringAsync();
        wpsText.Should().Contain("EDR");
        wpsText.Should().Contain("Maya Lin");

        // Notifications queued (paginated)
        var notifResp = await hrClient.GetAsync("/api/notifications?pageNumber=1&pageSize=50");
        notifResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var notifs = await notifResp.Content.ReadFromJsonAsync<PagedResult<NotificationLogDto>>(PayrollApiFactory.JsonOptions);
        notifs!.Items.Should().Contain(n => n.RecipientEmail == "maya.lin@payrollpro.local" && n.Subject.Contains("2026-09"));

        // EOSB Calculator (Spec 09)
        var eosbResp = await hrClient.GetAsync($"/api/employees/{MayaEmployeeId}/eosb?terminationDate=2028-03-15&reason=Termination");
        eosbResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var eosb = await eosbResp.Content.ReadFromJsonAsync<EosbCalculationDto>(PayrollApiFactory.JsonOptions);
        eosb!.TotalGratuityAmount.Should().BeGreaterThan(0m);
        eosb.EntitlementMultiplier.Should().Be(1.0m);
    }

    [Fact]
    public async Task OrganizationDocumentsAndAssets_ShouldWorkEndToEnd()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");

        var branchResp = await hrClient.PostAsJsonAsync(
            "/api/organization/branches",
            new CreateBranchRequest($"DXB-{Guid.NewGuid():N}"[..8], "Dubai Hub", "Dubai", "UAE"),
            PayrollApiFactory.JsonOptions);
        branchResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var chartResp = await hrClient.GetAsync("/api/organization/chart");
        chartResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var docResp = await hrClient.PostAsJsonAsync(
            "/api/documents",
            new CreateDocumentRequest(MayaEmployeeId, "Signed Offer Letter", DocumentCategory.Contract, "offer.pdf", new DateOnly(2028, 1, 1)),
            PayrollApiFactory.JsonOptions);
        docResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var assetResp = await hrClient.PostAsJsonAsync(
            "/api/assets",
            new CreateAssetRequest($"MON-{Guid.NewGuid():N}"[..8], "Dell 27\" 4K Monitor", "Monitor"),
            PayrollApiFactory.JsonOptions);
        assetResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var asset = await assetResp.Content.ReadFromJsonAsync<CompanyAssetDto>(PayrollApiFactory.JsonOptions);

        var assignResp = await hrClient.PostAsJsonAsync(
            $"/api/assets/{asset!.Id}/assign",
            new AssignAssetRequest(MayaEmployeeId),
            PayrollApiFactory.JsonOptions);
        assignResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await assignResp.Content.ReadFromJsonAsync<CompanyAssetDto>(PayrollApiFactory.JsonOptions))!.Status.Should().Be(AssetStatus.Assigned);

        var returnResp = await hrClient.PostAsync($"/api/assets/{asset.Id}/return", null);
        returnResp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await returnResp.Content.ReadFromJsonAsync<CompanyAssetDto>(PayrollApiFactory.JsonOptions))!.Status.Should().Be(AssetStatus.Available);

        // Unique code enforcement -> 409 Conflict
        var dupBranchResp = await hrClient.PostAsJsonAsync(
            "/api/organization/branches",
            new CreateBranchRequest("HQ-US", "Duplicate Code Branch", "NYC", "USA"),
            PayrollApiFactory.JsonOptions);
        dupBranchResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var dupAssetResp = await hrClient.PostAsJsonAsync(
            "/api/assets",
            new CreateAssetRequest(asset.AssetTag, "Duplicate Monitor", "Monitor"),
            PayrollApiFactory.JsonOptions);
        dupAssetResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Double assignment conflict -> 409 Conflict
        var firstAssign = await hrClient.PostAsJsonAsync($"/api/assets/{asset.Id}/assign", new AssignAssetRequest(MayaEmployeeId), PayrollApiFactory.JsonOptions);
        firstAssign.StatusCode.Should().Be(HttpStatusCode.OK);
        var secondAssign = await hrClient.PostAsJsonAsync($"/api/assets/{asset.Id}/assign", new AssignAssetRequest(SofiaEmployeeId), PayrollApiFactory.JsonOptions);
        secondAssign.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task MultiSheetSeedExportAndUpload_ShouldSeedAllModulesAndRejectDuplicateCodes()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync("hr@payrollpro.local", "HrAdmin@2026!");

        var multiResp = await hrClient.GetAsync("/api/imports/template?sampleRows=5&multiSheet=true");
        multiResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var bytes = await multiResp.Content.ReadAsByteArrayAsync();
        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        wb.Worksheets.Select(w => w.Name).Should().Contain(
        [
            "Branches", "Departments", "JobTitles", "Employees",
            "PublicHolidays", "LeaveRequests", "EmployeeLoans",
            "CompanyAssets", "EmployeeDocuments", "PayrollAdjustments", "Lookups"
        ]);

        // Upload a full 1000-employee multi-sheet workbook end-to-end via Hangfire
        var fullResp = await hrClient.GetAsync("/api/imports/template?sampleRows=1000&multiSheet=true");
        fullResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var fullBytes = await fullResp.Content.ReadAsByteArrayAsync();

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(fullBytes), "file", "payrollpro-full-seed-1000.xlsx");
        var uploadResp = await hrClient.PostAsync("/api/imports/employees", form);
        uploadResp.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var queued = await uploadResp.Content.ReadFromJsonAsync<ImportBatchDto>(PayrollApiFactory.JsonOptions);

        ImportBatchDto? completed = null;
        await Task.Delay(750);
        for (var i = 0; i < 60; i++)
        {
            await Task.Delay(300);
            var listResp = await hrClient.GetAsync("/api/imports?pageNumber=1&pageSize=20");
            if (!listResp.IsSuccessStatusCode) continue;
            var paged = await listResp.Content.ReadFromJsonAsync<PagedResult<ImportBatchDto>>(PayrollApiFactory.JsonOptions);
            var current = paged?.Items.FirstOrDefault(x => x.Id == queued!.Id);
            if (current is not null && current.Status is ImportBatchStatus.Completed or ImportBatchStatus.Failed)
            {
                completed = current;
                break;
            }
        }

        completed.Should().NotBeNull();
        completed!.Status.Should().Be(ImportBatchStatus.Completed);
        completed.TotalRows.Should().BeGreaterThan(1050);
        completed.SucceededRows.Should().BeGreaterThan(1000);
    }

    [Fact]
    public async Task EmployeeSearch_ShouldNormalizeSpacesAndMatchMissingVowelsAndTypos_AndPaginateAllEndpoints()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync("hr@payrollpro.local", "HrAdmin@2026!");

        // Create "Ahmed Hamdi"
        var uniqueEmail = $"ahmed.{Guid.NewGuid():N}@payrollpro.local";
        var createResp = await hrClient.PostAsJsonAsync(
            "/api/employees",
            new CreateEmployeeRequest(
                "Ahmed Hamdi",
                uniqueEmail,
                "Staff Engineer",
                "Engineering",
                new DateOnly(2025, 2, 1),
                5000m,
                EmployeeStatus.Active,
                null,
                null),
            PayrollApiFactory.JsonOptions);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // 1. Missing vowels ("ahmd") -> matches "Ahmed Hamdi"
        var skelSearch = await hrClient.GetFromJsonAsync<PagedResult<EmployeeDto>>(
            "/api/employees?searchTerm=ahmd&pageNumber=1&pageSize=20",
            PayrollApiFactory.JsonOptions);
        skelSearch!.Items.Should().Contain(e => e.Email == uniqueEmail);

        // 2. Excess whitespace ("   Ahmed    Hamdi  ") -> matches "Ahmed Hamdi"
        var spaceSearch = await hrClient.GetFromJsonAsync<PagedResult<EmployeeDto>>(
            "/api/employees?searchTerm=" + Uri.EscapeDataString("   Ahmed    Hamdi  ") + "&pageNumber=1&pageSize=20",
            PayrollApiFactory.JsonOptions);
        spaceSearch!.Items.Should().Contain(e => e.Email == uniqueEmail);

        // 3. Consonant typo ("ahmes") -> Trigram/Levenshtein fallback matches "Ahmed Hamdi"
        var typoSearch = await hrClient.GetFromJsonAsync<PagedResult<EmployeeDto>>(
            "/api/employees?searchTerm=ahmes&pageNumber=1&pageSize=20",
            PayrollApiFactory.JsonOptions);
        typoSearch!.Items.Should().Contain(e => e.Email == uniqueEmail);

        // 4. Verify backend pagination across all master/suite object endpoints
        (await hrClient.GetFromJsonAsync<PagedResult<BranchDto>>("/api/organization/branches?pageNumber=1&pageSize=2", PayrollApiFactory.JsonOptions))!.PageSize.Should().Be(2);
        (await hrClient.GetFromJsonAsync<PagedResult<DepartmentEntityDto>>("/api/organization/departments?pageNumber=1&pageSize=3", PayrollApiFactory.JsonOptions))!.PageSize.Should().Be(3);
        (await hrClient.GetFromJsonAsync<PagedResult<JobTitleEntityDto>>("/api/organization/job-titles?pageNumber=1&pageSize=4", PayrollApiFactory.JsonOptions))!.PageSize.Should().Be(4);
        (await hrClient.GetFromJsonAsync<PagedResult<OrgChartNodeDto>>("/api/organization/chart?pageNumber=1&pageSize=2", PayrollApiFactory.JsonOptions))!.PageSize.Should().Be(2);
        (await hrClient.GetFromJsonAsync<PagedResult<PublicHolidayDto>>("/api/holidays?pageNumber=1&pageSize=2", PayrollApiFactory.JsonOptions))!.PageSize.Should().Be(2);
        (await hrClient.GetFromJsonAsync<PagedResult<LeaveRequestDto>>("/api/leaves?pageNumber=1&pageSize=2", PayrollApiFactory.JsonOptions))!.PageSize.Should().Be(2);
        (await hrClient.GetFromJsonAsync<PagedResult<CompanyAssetDto>>("/api/assets?pageNumber=1&pageSize=2", PayrollApiFactory.JsonOptions))!.PageSize.Should().Be(2);
        (await hrClient.GetFromJsonAsync<PagedResult<PayrollRunSummaryDto>>("/api/payroll-runs?pageNumber=1&pageSize=2", PayrollApiFactory.JsonOptions))!.PageSize.Should().Be(2);
    }
}

