using EmployeePayroll.Application.Common;
using EmployeePayroll.Application.DTOs.Employees;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Application.Services;
using EmployeePayroll.Application.Validators;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace EmployeePayroll.UnitTests.Services;

public sealed class EmployeeServiceTests
{
    private readonly IEmployeeRepository _repo = Substitute.For<IEmployeeRepository>();
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IPayrollRunRepository _runRepo = Substitute.For<IPayrollRunRepository>();
    private readonly IPayrollAdjustmentRepository _adjRepo = Substitute.For<IPayrollAdjustmentRepository>();
    private readonly ILoanRepository _loanRepo = Substitute.For<ILoanRepository>();
    private readonly IAssetRepository _assetRepo = Substitute.For<IAssetRepository>();
    private readonly IPayrollSettingsProvider _settingsProvider = Substitute.For<IPayrollSettingsProvider>();
    private readonly IAuditLogService _auditLogService = Substitute.For<IAuditLogService>();
    private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly PayrollCalculator _calculator = new(Options.Create(new PayrollSettings
    {
        Currency = "USD",
        SocialInsuranceRate = 0.08m,
        SocialInsuranceCap = 400m,
        TaxBrackets = [new TaxBracketSetting { Label = "0%", UpTo = 1500m, Rate = 0m }]
    }));

    public EmployeeServiceTests()
    {
        _settingsProvider.GetEffectiveSettingsAsync(Arg.Any<CancellationToken>())
            .Returns(new PayrollSettings
            {
                Currency = "USD",
                SocialInsuranceRate = 0.08m,
                SocialInsuranceCap = 400m,
                TaxBrackets = [new TaxBracketSetting { Label = "0%", UpTo = 1500m, Rate = 0m }]
            });
        _adjRepo.GetForEmployeePeriodAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<PayrollAdjustment>());
        _loanRepo.GetActiveForPeriodAsync(Arg.Any<Guid?>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<EmployeeLoan>());
        _assetRepo.GetAllAsync(Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<CompanyAsset>());
    }

    private EmployeeService CreateService() => new(
        _repo,
        _userRepo,
        _runRepo,
        _adjRepo,
        _loanRepo,
        _assetRepo,
        _settingsProvider,
        _auditLogService,
        _passwordHasher,
        _unitOfWork,
        _calculator,
        _currentUser,
        new CreateEmployeeRequestValidator(),
        new UpdateEmployeeRequestValidator(),
        new EmployeeQueryParametersValidator());

    [Fact]
    public async Task GetByIdAsync_EmployeeAccessingAnotherEmployeesProfile_ShouldThrowForbiddenException()
    {
        var ownId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        _currentUser.IsHr.Returns(false);
        _currentUser.EmployeeId.Returns(ownId);

        var service = CreateService();

        var action = () => service.GetByIdAsync(otherId);

        await action.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task GeneratePayslipAsync_EmployeeAccessingOwnPayslip_ShouldReturnPayslip()
    {
        var ownId = Guid.NewGuid();
        _currentUser.IsHr.Returns(false);
        _currentUser.EmployeeId.Returns(ownId);

        var employee = new Employee
        {
            Id = ownId,
            FullName = "Maya Lin",
            Email = "maya@example.com",
            JobTitle = "Engineer",
            Department = "Engineering",
            HireDate = new DateOnly(2024, 1, 1),
            BaseMonthlySalary = 1200m,
            Status = EmployeeStatus.Active
        };
        _repo.GetByIdAsync(ownId, true, Arg.Any<CancellationToken>()).Returns(employee);

        var service = CreateService();
        var payslip = await service.GeneratePayslipAsync(ownId, "2026-03");

        payslip.EmployeeId.Should().Be(ownId);
        payslip.NetSalary.Should().Be(1104.00m);
    }

    [Fact]
    public async Task GeneratePayslipAsync_InvalidMonthFormat_ShouldThrowValidationException()
    {
        var id = Guid.NewGuid();
        _currentUser.IsHr.Returns(true);

        var service = CreateService();
        var action = () => service.GeneratePayslipAsync(id, "03-2026");

        await action.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ShouldThrowConflictException()
    {
        _currentUser.IsHr.Returns(true);
        _repo.ExistsByEmailAsync("dup@example.com", null, Arg.Any<CancellationToken>()).Returns(true);

        var service = CreateService();
        var request = new CreateEmployeeRequest(
            "Test User",
            "dup@example.com",
            "Developer",
            "Engineering",
            new DateOnly(2025, 1, 1),
            3000m,
            EmployeeStatus.Active,
            null,
            null);

        var action = () => service.CreateAsync(request);

        await action.Should().ThrowAsync<ConflictException>();
    }
}

