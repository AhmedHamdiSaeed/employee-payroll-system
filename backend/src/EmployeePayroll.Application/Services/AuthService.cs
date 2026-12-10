using System.Security.Cryptography;
using EmployeePayroll.Application.DTOs.Auth;
using EmployeePayroll.Application.DTOs.Enterprise;
using EmployeePayroll.Application.Interfaces;
using EmployeePayroll.Domain.Entities;
using EmployeePayroll.Domain.Exceptions;
using EmployeePayroll.Domain.Interfaces;
using FluentValidation;

namespace EmployeePayroll.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLogService;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<ChangePasswordRequest> _changePasswordValidator;
    private readonly TimeProvider _timeProvider;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        ICurrentUserService currentUser,
        IUnitOfWork unitOfWork,
        IAuditLogService auditLogService,
        IValidator<LoginRequest> loginValidator,
        IValidator<ChangePasswordRequest> changePasswordValidator,
        TimeProvider? timeProvider = null)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _auditLogService = auditLogService;
        _loginValidator = loginValidator;
        _changePasswordValidator = changePasswordValidator;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        await _loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Invalid email or password.");
        }

        return await IssueSessionAsync(user, cancellationToken);
    }

    public async Task<LoginResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new UnauthorizedException("Refresh token is required.");
        }

        var user = await _userRepository.GetByRefreshTokenAsync(request.RefreshToken.Trim(), cancellationToken);
        if (user is null
            || !user.RefreshTokenExpiresAtUtc.HasValue
            || user.RefreshTokenExpiresAtUtc.Value <= _timeProvider.GetUtcNow())
        {
            throw new UnauthorizedException("Invalid or expired refresh token.");
        }

        return await IssueSessionAsync(user, cancellationToken);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
        {
            throw new UnauthorizedException("Authentication is required.");
        }

        await _changePasswordValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await _userRepository.GetByIdAsync(_currentUser.UserId.Value, cancellationToken)
            ?? throw new NotFoundException("User account was not found.", "user_not_found");

        if (!_passwordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            throw new BusinessRuleException("Current password is incorrect.", "invalid_current_password");
        }

        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        _userRepository.Update(user);

        await _auditLogService.RecordAsync(
            "PasswordChanged",
            "AppUser",
            user.Id.ToString(),
            $"User '{user.Email}' updated their password.",
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<LoginResponse> IssueSessionAsync(AppUser user, CancellationToken cancellationToken)
    {
        var (token, expiresAtUtc) = _jwtTokenGenerator.GenerateToken(user);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiresAtUtc = _timeProvider.GetUtcNow().AddDays(7);
        _userRepository.Update(user);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new LoginResponse(
            AccessToken: token,
            ExpiresAtUtc: expiresAtUtc,
            User: new UserInfoDto(
                Id: user.Id,
                Email: user.Email,
                FullName: user.FullName,
                Role: user.Role.ToString(),
                EmployeeId: user.EmployeeId),
            RefreshToken: refreshToken);
    }
}
