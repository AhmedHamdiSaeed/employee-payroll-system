using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Auth;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.DTOs.Payroll;
using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Enums;
using FluentAssertions;

namespace EmployeePayroll.IntegrationTests;

[Collection("PayrollIntegration")]
public sealed class EnterpriseIntegrationTests : IClassFixture<PayrollApiFactory>
{
    private static readonly Guid MayaEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private readonly PayrollApiFactory _factory;

    public EnterpriseIntegrationTests(PayrollApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PayrollRun_DraftFinalizePaidCsvAndImmutableSnapshot_ShouldWorkEndToEnd()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");

        const string payPeriod = "2026-10";

        // Add adjustment for Maya in 2026-10
        var adjResponse = await hrClient.PostAsJsonAsync(
            "/api/adjustments",
            new CreatePayrollAdjustmentRequest(MayaEmployeeId, payPeriod, AdjustmentType.Bonus, "Q4 Kickoff Bonus", 500m),
            PayrollApiFactory.JsonOptions);
        adjResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        // Create Draft Payroll Run
        var draftResponse = await hrClient.PostAsJsonAsync(
            "/api/payroll-runs",
            new CreatePayrollRunRequest(payPeriod),
            PayrollApiFactory.JsonOptions);
        draftResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var draft = await draftResponse.Content.ReadFromJsonAsync<PayrollRunDto>(PayrollApiFactory.JsonOptions);
        draft!.Status.Should().Be(PayrollRunStatus.Draft);
        draft.EmployeeCount.Should().BeGreaterThanOrEqualTo(10);
        draft.Snapshots.Should().Contain(s => s.EmployeeId == MayaEmployeeId && s.TotalAdjustmentEarnings == 500.00m);

        // Finalize Run
        var finalizeResponse = await hrClient.PostAsync($"/api/payroll-runs/{draft.Id}/finalize", null);
        finalizeResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var finalized = await finalizeResponse.Content.ReadFromJsonAsync<PayrollRunDto>(PayrollApiFactory.JsonOptions);
        finalized!.Status.Should().Be(PayrollRunStatus.Finalized);

        // Locked run should reject new adjustments with 422
        var lockedAdjResp = await hrClient.PostAsJsonAsync(
            "/api/adjustments",
            new CreatePayrollAdjustmentRequest(MayaEmployeeId, payPeriod, AdjustmentType.Overtime, "Late add", 100m),
            PayrollApiFactory.JsonOptions);
        lockedAdjResp.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        // Mark Paid
        var paidResponse = await hrClient.PostAsync($"/api/payroll-runs/{draft.Id}/mark-paid", null);
        paidResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var paid = await paidResponse.Content.ReadFromJsonAsync<PayrollRunDto>(PayrollApiFactory.JsonOptions);
        paid!.Status.Should().Be(PayrollRunStatus.Paid);

        // Export CSV
        var csvResponse = await hrClient.GetAsync($"/api/payroll-runs/{draft.Id}/export-csv");
        csvResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        csvResponse.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        var csv = await csvResponse.Content.ReadAsStringAsync();
        csv.Should().Contain("Maya Lin");

        // Fetching Maya's payslip for 2026-10 should serve immutable snapshot
        var snapPayslipResp = await hrClient.GetAsync($"/api/employees/{MayaEmployeeId}/payslip?month={payPeriod}");
        snapPayslipResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var snapSlip = await snapPayslipResp.Content.ReadFromJsonAsync<PayslipDto>(PayrollApiFactory.JsonOptions);
        snapSlip!.IsSnapshot.Should().BeTrue();
        snapSlip.TotalAdjustmentEarnings.Should().Be(500.00m);
    }

    [Fact]
    public async Task AnalyticsSettingsAndAuditLogs_ShouldReturnLiveAggregatesAndPersistUpdates()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");

        var analyticsResp = await hrClient.GetAsync("/api/analytics?month=2026-12");
        analyticsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var analytics = await analyticsResp.Content.ReadFromJsonAsync<PayrollAnalyticsDto>(PayrollApiFactory.JsonOptions);
        analytics!.TotalGrossPayroll.Should().BeGreaterThan(0m);
        analytics.Departments.Should().NotBeEmpty();

        var settingsResp = await hrClient.GetAsync("/api/settings/payroll");
        settingsResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var currentSettings = await settingsResp.Content.ReadFromJsonAsync<PayrollConfigurationDto>(PayrollApiFactory.JsonOptions);
        currentSettings!.Currency.Should().Be("USD");

        var updateSettingsResp = await hrClient.PutAsJsonAsync(
            "/api/settings/payroll",
            new UpdatePayrollConfigurationRequest(
                Currency: "USD",
                SocialInsuranceRate: currentSettings.SocialInsuranceRate,
                SocialInsuranceCap: currentSettings.SocialInsuranceCap,
                TaxBrackets: currentSettings.TaxBrackets.ToList()),
            PayrollApiFactory.JsonOptions);
        updateSettingsResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var auditResp = await hrClient.GetAsync("/api/audit-logs?pageNumber=1&pageSize=10");
        auditResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var audit = await auditResp.Content.ReadFromJsonAsync<PagedResult<AuditLogDto>>(PayrollApiFactory.JsonOptions);
        audit!.Items.Should().Contain(a => a.Action == "SettingsUpdated");
    }

    [Fact]
    public async Task ProvisionedEmployeeAccount_ShouldLoginRefreshAndChangePassword()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");

        var email = $"nadia.{Guid.NewGuid():N}@payrollpro.local";
        var createResp = await hrClient.PostAsJsonAsync(
            "/api/employees",
            new CreateEmployeeRequest(
                FullName: "Nadia Mansour",
                Email: email,
                JobTitle: "Payroll Analyst",
                Department: "Finance",
                HireDate: new DateOnly(2026, 1, 10),
                BaseMonthlySalary: 3500m,
                Status: EmployeeStatus.Active,
                Allowances: null,
                OtherDeductions: null,
                CreateLoginAccount: true,
                InitialPassword: "StartPass@2026!"),
            PayrollApiFactory.JsonOptions);
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        using var anonClient = _factory.CreateClient();
        var loginResp = await anonClient.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "StartPass@2026!"),
            PayrollApiFactory.JsonOptions);
        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = await loginResp.Content.ReadFromJsonAsync<LoginResponse>(PayrollApiFactory.JsonOptions);
        login!.RefreshToken.Should().NotBeNullOrWhiteSpace();

        // Refresh Token
        var refreshResp = await anonClient.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequest(login.RefreshToken),
            PayrollApiFactory.JsonOptions);
        refreshResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var refreshed = await refreshResp.Content.ReadFromJsonAsync<LoginResponse>(PayrollApiFactory.JsonOptions);
        refreshed!.AccessToken.Should().NotBeNullOrWhiteSpace();
        refreshed.RefreshToken.Should().NotBe(login.RefreshToken);

        // Change Password
        anonClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
        var changeResp = await anonClient.PostAsJsonAsync(
            "/api/auth/change-password",
            new ChangePasswordRequest("StartPass@2026!", "NewSecure@2026!"),
            PayrollApiFactory.JsonOptions);
        changeResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Login with new password succeeds
        anonClient.DefaultRequestHeaders.Authorization = null;
        var reloginResp = await anonClient.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "NewSecure@2026!"),
            PayrollApiFactory.JsonOptions);
        reloginResp.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

