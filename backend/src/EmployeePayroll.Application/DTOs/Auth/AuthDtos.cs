namespace EmployeePayroll.Application.DTOs.Auth;

public sealed record LoginRequest(string Email, string Password);

public sealed record UserInfoDto(
    Guid Id,
    string Email,
    string FullName,
    string Role,
    Guid? EmployeeId);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record LoginResponse(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    UserInfoDto User,
    string RefreshToken = "");

