using EmployeePayroll.Application.DTOs.Auth;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Application.Services;
using EmployeePayroll.Application.Validators;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Enums;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;
using FluentAssertions;
using FluentValidation;
using NSubstitute;

namespace EmployeePayroll.UnitTests.Services;

public sealed class AuthServiceTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
    private readonly IJwtTokenGenerator _jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IAuditLogService _auditLogService = Substitute.For<IAuditLogService>();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(
            _userRepository,
            _passwordHasher,
            _jwtTokenGenerator,
            _currentUser,
            _unitOfWork,
            _auditLogService,
            new LoginRequestValidator(),
            new ChangePasswordRequestValidator());
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ShouldReturnTokenAndUserDto()
    {
        var employeeId = Guid.NewGuid();
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Email = "maya.lin@payrollpro.local",
            FullName = "Maya Lin",
            PasswordHash = "hashed",
            Role = UserRole.Employee,
            EmployeeId = employeeId
        };
        var expires = DateTimeOffset.UtcNow.AddHours(8);

        _userRepository.GetByEmailAsync("maya.lin@payrollpro.local", Arg.Any<CancellationToken>())
            .Returns(user);
        _passwordHasher.VerifyPassword("Employee@2026!", "hashed").Returns(true);
        _jwtTokenGenerator.GenerateToken(user).Returns(("jwt-token-value", expires));

        var result = await _sut.LoginAsync(new LoginRequest("  MAYA.LIN@payrollpro.local ", "Employee@2026!"));

        result.AccessToken.Should().Be("jwt-token-value");
        result.ExpiresAtUtc.Should().Be(expires);
        result.User.Role.Should().Be("Employee");
        result.User.EmployeeId.Should().Be(employeeId);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ShouldThrowUnauthorizedException()
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Email = "hr@payrollpro.local",
            FullName = "HR Admin",
            PasswordHash = "hashed",
            Role = UserRole.HR
        };
        _userRepository.GetByEmailAsync("hr@payrollpro.local", Arg.Any<CancellationToken>()).Returns(user);
        _passwordHasher.VerifyPassword("wrong", "hashed").Returns(false);

        var action = () => _sut.LoginAsync(new LoginRequest("hr@payrollpro.local", "wrong"));

        await action.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task LoginAsync_InvalidEmailFormat_ShouldThrowValidationException()
    {
        var action = () => _sut.LoginAsync(new LoginRequest("bad-email", "secret"));

        await action.Should().ThrowAsync<ValidationException>();
    }
}

