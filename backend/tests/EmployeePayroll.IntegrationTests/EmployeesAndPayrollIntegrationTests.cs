using System.Net;
using System.Net.Http.Json;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.DTOs.Payroll;
using EmployeePayroll.Domain.Common;
using EmployeePayroll.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace EmployeePayroll.IntegrationTests;

[Collection("PayrollIntegration")]
public sealed class EmployeesAndPayrollIntegrationTests : IClassFixture<PayrollApiFactory>
{
    private static readonly Guid InactiveDanielId = Guid.Parse("11111111-1111-1111-1111-111111111110");
    private static readonly Guid MarcusJuneHireId = Guid.Parse("11111111-1111-1111-1111-111111111108");
    private static readonly Guid LiamLowSalaryId = Guid.Parse("11111111-1111-1111-1111-111111111104");

    private readonly PayrollApiFactory _factory;

    public EmployeesAndPayrollIntegrationTests(PayrollApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HrDirectory_PaginationSearchAndFiltering_ShouldReturnSeededEmployees()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");

        var pagedResponse = await hrClient.GetAsync("/api/employees?pageNumber=1&pageSize=5");
        pagedResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var paged = await pagedResponse.Content.ReadFromJsonAsync<PagedResult<EmployeeDto>>(PayrollApiFactory.JsonOptions);
        paged!.Items.Should().HaveCount(5);
        paged.TotalCount.Should().BeGreaterThanOrEqualTo(12);
        paged.HasNextPage.Should().BeTrue();

        var filteredResponse = await hrClient.GetAsync(
            "/api/employees?searchTerm=Maya&department=Engineering&status=Active");
        filteredResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var filtered = await filteredResponse.Content.ReadFromJsonAsync<PagedResult<EmployeeDto>>(PayrollApiFactory.JsonOptions);
        filtered!.Items.Should().ContainSingle(e => e.Email == "maya.lin@payrollpro.local");
    }

    [Fact]
    public async Task EmployeeCrudLifecycle_CreateUpdateAndSoftDelete_ShouldPersistEndToEnd()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");

        var uniqueEmail = $"grace.hopper.{Guid.NewGuid():N}@payrollpro.local";
        var createPayload = new CreateEmployeeRequest(
            FullName: "Grace Hopper",
            Email: uniqueEmail,
            JobTitle: "Systems Architect",
            Department: "Engineering",
            HireDate: new DateOnly(2025, 4, 1),
            BaseMonthlySalary: 4500.00m,
            Status: EmployeeStatus.Active,
            Allowances: [new AllowanceInput("Housing", 500.00m, true)],
            OtherDeductions: [new OtherDeductionInput("Health Plan", 100.00m)]);

        var createResponse = await hrClient.PostAsJsonAsync("/api/employees", createPayload, PayrollApiFactory.JsonOptions);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<EmployeeDto>(PayrollApiFactory.JsonOptions);
        created.Should().NotBeNull();
        created!.Allowances.Should().ContainSingle();
        created.OtherDeductions.Should().ContainSingle();

        // Duplicate email should return 409 Conflict ProblemDetails
        var duplicateResponse = await hrClient.PostAsJsonAsync("/api/employees", createPayload, PayrollApiFactory.JsonOptions);
        duplicateResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var conflictProblem = await duplicateResponse.Content.ReadFromJsonAsync<ProblemDetails>(PayrollApiFactory.JsonOptions);
        conflictProblem!.Extensions["code"]!.ToString().Should().Be("duplicate_email");

        // Update employee salary and allowances
        var updatePayload = new UpdateEmployeeRequest(
            FullName: "Grace Hopper",
            Email: uniqueEmail,
            JobTitle: "Chief Systems Architect",
            Department: "Engineering",
            HireDate: new DateOnly(2025, 4, 1),
            BaseMonthlySalary: 5200.00m,
            Status: EmployeeStatus.Active,
            Allowances: [new AllowanceInput("Housing", 600.00m, true), new AllowanceInput("Transport", 200.00m, true)],
            OtherDeductions: []);

        var updateResponse = await hrClient.PutAsJsonAsync($"/api/employees/{created.Id}", updatePayload, PayrollApiFactory.JsonOptions);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<EmployeeDto>(PayrollApiFactory.JsonOptions);
        updated!.BaseMonthlySalary.Should().Be(5200.00m);
        updated.Allowances.Should().HaveCount(2);
        updated.OtherDeductions.Should().BeEmpty();

        // Generate payslip for updated employee
        var payslipResponse = await hrClient.GetAsync($"/api/employees/{created.Id}/payslip?month=2026-03");
        payslipResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var payslip = await payslipResponse.Content.ReadFromJsonAsync<PayslipDto>(PayrollApiFactory.JsonOptions);
        // Gross = 5200 + 800 = 6000; Tax = 0 + 250 + 400 = 650; Ins = min(416, 400) = 400; Net = 4950
        payslip!.GrossSalary.Should().Be(6000.00m);
        payslip.IncomeTax.Should().Be(650.00m);
        payslip.SocialInsurance.Should().Be(400.00m);
        payslip.SocialInsuranceCapApplied.Should().BeTrue();
        payslip.NetSalary.Should().Be(4950.00m);

        // Soft delete and verify 404 thereafter
        var deleteResponse = await hrClient.DeleteAsync($"/api/employees/{created.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var afterDeleteResponse = await hrClient.GetAsync($"/api/employees/{created.Id}");
        afterDeleteResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateEmployee_WithInvalidData_ShouldReturn400ValidationProblemDetails()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");

        var invalidRequest = new CreateEmployeeRequest(
            FullName: "",
            Email: "not-valid-email",
            JobTitle: new string('A', 101),
            Department: "",
            HireDate: new DateOnly(2099, 1, 1),
            BaseMonthlySalary: -10m,
            Status: EmployeeStatus.Active,
            Allowances: null,
            OtherDeductions: null);

        var response = await hrClient.PostAsJsonAsync("/api/employees", invalidRequest, PayrollApiFactory.JsonOptions);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(PayrollApiFactory.JsonOptions);
        problem.Should().NotBeNull();
        problem!.Errors.Should().ContainKey("fullName");
        problem.Errors.Should().ContainKey("email");
        problem.Errors.Should().ContainKey("jobTitle");
        problem.Errors.Should().ContainKey("department");
        problem.Errors.Should().ContainKey("hireDate");
        problem.Errors.Should().ContainKey("baseMonthlySalary");
    }

    [Fact]
    public async Task PayslipEndpoint_EdgeCases_InactiveMonthBeforeHireAndUncappedSalary()
    {
        using var hrClient = await _factory.CreateAuthenticatedClientAsync(
            "hr@payrollpro.local", "HrAdmin@2026!");

        // Inactive employee -> 422
        var inactiveResp = await hrClient.GetAsync($"/api/employees/{InactiveDanielId}/payslip?month=2026-03");
        inactiveResp.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var inactiveProblem = await inactiveResp.Content.ReadFromJsonAsync<ProblemDetails>(PayrollApiFactory.JsonOptions);
        inactiveProblem!.Extensions["code"]!.ToString().Should().Be("employee_inactive");

        // Month prior to hire date (Marcus hired 2026-06-01) -> 422
        var priorResp = await hrClient.GetAsync($"/api/employees/{MarcusJuneHireId}/payslip?month=2026-03");
        priorResp.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        var priorProblem = await priorResp.Content.ReadFromJsonAsync<ProblemDetails>(PayrollApiFactory.JsonOptions);
        priorProblem!.Extensions["code"]!.ToString().Should().Be("month_before_hire_date");

        // Invalid month format -> 400
        var invalidMonthResp = await hrClient.GetAsync($"/api/employees/{LiamLowSalaryId}/payslip?month=bad-month");
        invalidMonthResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Low salary in tax-free bracket & under insurance cap -> 200
        var lowSalaryResp = await hrClient.GetAsync($"/api/employees/{LiamLowSalaryId}/payslip?month=2026-03");
        lowSalaryResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var lowSlip = await lowSalaryResp.Content.ReadFromJsonAsync<PayslipDto>(PayrollApiFactory.JsonOptions);
        lowSlip!.IncomeTax.Should().Be(0.00m);
        lowSlip.SocialInsurance.Should().Be(112.00m); // 1400 * 0.08
        lowSlip.SocialInsuranceCapApplied.Should().BeFalse();
        lowSlip.NetSalary.Should().Be(1288.00m);
    }
}

