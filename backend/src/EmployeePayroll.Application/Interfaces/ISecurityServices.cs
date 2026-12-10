using EmployeePayroll.Domain.Entities;

namespace EmployeePayroll.Application.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, DateTimeOffset ExpiresAtUtc) GenerateToken(AppUser user);
}

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}

public interface ICurrentUserService
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    string? Email { get; }
    string? Role { get; }
    Guid? EmployeeId { get; }
    bool IsHr { get; }
    bool IsPayrollOperator { get; }   // HR or PayrollClerk
    bool IsPayrollApprover { get; }   // HR or FinanceApprover
    bool IsLeaveApprover { get; }     // HR or DepartmentManager
}

