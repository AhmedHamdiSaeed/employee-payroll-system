using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Domain.Enums;
using FluentAssertions;

namespace EmployeePayroll.IntegrationTests;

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
    public async Task BulkImport_MixedValidAndInvalidRows_ShouldSaveValidAndGenerateReport()
    {
        using var clerkClient = await _factory.CreateAuthenticatedClientAsync(
            "clerk@payrollpro.local", "DemoRole@2026!");

        var templateResp = await clerkClient.GetAsync("/api/imports/template");
        templateResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var uniqueEmail = $"imported.{Guid.NewGuid():N}@payrollpro.local";
        var csv = new StringBuilder()
            .AppendLine("FullName,Email,JobTitle,Department,HireDate,BaseMonthlySalary,Status,BankName,Iban")
            .AppendLine($"Tariq Zayd,{uniqueEmail},QA Lead,Engineering,2026-01-10,4100.00,Active,Nile Bank,EG001234")
            .AppendLine("Bad Row,not-an-email,QA,Engineering,2099-01-01,-10,Active,,")
            .ToString();

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), "file", "batch.csv");

        var uploadResp = await clerkClient.PostAsync("/api/imports/employees", form);
        uploadResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var batch = await uploadResp.Content.ReadFromJsonAsync<ImportBatchDto>(PayrollApiFactory.JsonOptions);
        batch!.TotalRows.Should().Be(2);
        batch.SucceededRows.Should().Be(1);
        batch.FailedRows.Should().Be(1);

        var reportResp = await clerkClient.GetAsync($"/api/imports/{batch.Id}/report");
        reportResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var reportCsv = await reportResp.Content.ReadAsStringAsync();
        reportCsv.Should().Contain("Succeeded");
        reportCsv.Should().Contain("Failed");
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

        var adjResp = await hrClient.GetAsync($"/api/employees/{SofiaEmployeeId}/adjustments?month=2026-04");
        adjResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var adjustments = await adjResp.Content.ReadFromJsonAsync<List<PayrollAdjustmentDto>>(PayrollApiFactory.JsonOptions);
        adjustments.Should().Contain(a => a.Type == AdjustmentType.UnpaidLeave && a.Amount == 540.00m); // (5400/30)*3 = 540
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

        // Verify loan remaining balance decremented from 1000 -> 750
        var loansAfterResp = await hrClient.GetAsync($"/api/loans?employeeId={MayaEmployeeId}");
        var loansAfter = await loansAfterResp.Content.ReadFromJsonAsync<List<EmployeeLoanDto>>(PayrollApiFactory.JsonOptions);
        loansAfter!.First(l => l.Id == loan!.Id).RemainingBalance.Should().Be(750.00m);

        // Export WPS disbursement file
        var wpsResp = await financeClient.GetAsync($"/api/payroll-runs/{draft.Id}/export-wps");
        wpsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var wpsText = await wpsResp.Content.ReadAsStringAsync();
        wpsText.Should().Contain("EDR");
        wpsText.Should().Contain("Maya Lin");

        // Notifications queued
        var notifResp = await hrClient.GetAsync("/api/notifications");
        notifResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var notifs = await notifResp.Content.ReadFromJsonAsync<List<NotificationLogDto>>(PayrollApiFactory.JsonOptions);
        notifs.Should().Contain(n => n.RecipientEmail == "maya.lin@payrollpro.local" && n.Subject.Contains("2026-09"));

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
    }
}

