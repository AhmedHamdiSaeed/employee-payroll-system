using System.Net;
using System.Net.Http.Json;
using EmployeePayroll.Application.DTOs.Auth;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.DTOs.Payroll;
using EmployeePayroll.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EmployeePayroll.IntegrationTests;

[Collection("PayrollIntegration")]
public sealed class AuthAndRbacIntegrationTests : IClassFixture<PayrollApiFactory>
{
    private static readonly Guid MayaEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid AlexEmployeeId = Guid.Parse("11111111-1111-1111-1111-111111111102");

    private readonly PayrollApiFactory _factory;

    public AuthAndRbacIntegrationTests(PayrollApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthEndpoint_ShouldReturnHealthy200()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("Healthy");
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ShouldReturn401ProblemDetails()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("hr@payrollpro.local", "WrongPassword!"),
            PayrollApiFactory.JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(PayrollApiFactory.JsonOptions);
        problem.Should().NotBeNull();
        problem!.Status.Should().Be(401);
        problem.Extensions["code"]!.ToString().Should().Be("unauthorized");
    }

    [Fact]
    public async Task EmployeesEndpoint_WithoutToken_ShouldReturn401ProblemDetails()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/employees");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(PayrollApiFactory.JsonOptions);
        problem!.Status.Should().Be(401);
    }

    [Fact]
    public async Task EmployeeRole_AccessingHrDirectoryOrCreatingEmployee_ShouldReturn403Forbidden()
    {
        using var employeeClient = await _factory.CreateAuthenticatedClientAsync(
            "maya.lin@payrollpro.local", "Employee@2026!");

        var listResponse = await employeeClient.GetAsync("/api/employees");
        listResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var createResponse = await employeeClient.PostAsJsonAsync(
            "/api/employees",
            new CreateEmployeeRequest(
                "Unauthorized Attempt",
                "unauth@payrollpro.local",
                "Engineer",
                "Engineering",
                new DateOnly(2025, 1, 1),
                3000m,
                EmployeeStatus.Active,
                null,
                null),
            PayrollApiFactory.JsonOptions);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task EmployeeRole_AccessingOwnPayslipSucceeds_AndOtherEmployeeFailsWith403()
    {
        using var mayaClient = await _factory.CreateAuthenticatedClientAsync(
            "maya.lin@payrollpro.local", "Employee@2026!");

        var ownPayslipResponse = await mayaClient.GetAsync($"/api/employees/{MayaEmployeeId}/payslip?month=2026-03");
        ownPayslipResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var payslip = await ownPayslipResponse.Content.ReadFromJsonAsync<PayslipDto>(PayrollApiFactory.JsonOptions);
        payslip!.EmployeeName.Should().Be("Maya Lin");
        payslip.SocialInsuranceCapApplied.Should().BeTrue();
        payslip.SocialInsurance.Should().Be(400.00m);

        var otherProfileResponse = await mayaClient.GetAsync($"/api/employees/{AlexEmployeeId}");
        otherProfileResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var otherPayslipResponse = await mayaClient.GetAsync($"/api/employees/{AlexEmployeeId}/payslip?month=2026-03");
        otherPayslipResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SwaggerEndpoints_WhenEnabled_ShouldServeUiOpenApiSpecAndRootRedirect()
    {
        using var swaggerFactory = _factory.WithWebHostBuilder(b => b.UseSetting("Swagger:Enabled", "true"));
        using var client = swaggerFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var rootResponse = await client.GetAsync("/");
        rootResponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        rootResponse.Headers.Location?.ToString().Should().Be("/swagger");

        var uiResponse = await client.GetAsync("/swagger/index.html");
        uiResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var uiHtml = await uiResponse.Content.ReadAsStringAsync();
        uiHtml.Should().Contain("Swagger UI");

        var specResponse = await client.GetAsync("/swagger/v1/swagger.json");
        specResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var specJson = await specResponse.Content.ReadAsStringAsync();
        specJson.Should().Contain("Employee Management & Payroll API");
        specJson.Should().Contain("/api/employees/{id}/payslip");
        specJson.Should().Contain("Bearer");
    }
}

