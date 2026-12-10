using System.Security.Claims;
using EmployeePayroll.Application.Interfaces;

namespace EmployeePayroll.API.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Principal?.FindFirstValue("sub");
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? Email => Principal?.FindFirstValue(ClaimTypes.Email)
                           ?? Principal?.FindFirstValue("email");

    public string? Role => Principal?.FindFirstValue(ClaimTypes.Role)
                          ?? Principal?.FindFirstValue("role");

    public Guid? EmployeeId
    {
        get
        {
            var raw = Principal?.FindFirstValue("employee_id");
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public bool IsHr => HasRole("HR");

    public bool IsPayrollOperator => IsHr || HasRole("PayrollClerk");

    public bool IsPayrollApprover => IsHr || HasRole("FinanceApprover");

    public bool IsLeaveApprover => IsHr || HasRole("DepartmentManager");

    private bool HasRole(string role) =>
        Principal?.IsInRole(role) == true
        || string.Equals(Role, role, StringComparison.OrdinalIgnoreCase);
}
