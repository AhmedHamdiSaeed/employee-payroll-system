namespace EmployeePayroll.Domain.Exceptions;

public abstract class DomainException : Exception
{
    public string Code { get; }

    protected DomainException(string message, string code) : base(message)
    {
        Code = code;
    }
}

public sealed class NotFoundException : DomainException
{
    public NotFoundException(string message, string code = "resource_not_found")
        : base(message, code)
    {
    }
}

public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message, string code = "business_rule_violation")
        : base(message, code)
    {
    }
}

public sealed class ConflictException : DomainException
{
    public ConflictException(string message, string code = "resource_conflict")
        : base(message, code)
    {
    }
}

public sealed class ForbiddenException : DomainException
{
    public ForbiddenException(string message = "You do not have permission to access this resource.", string code = "forbidden")
        : base(message, code)
    {
    }
}

public sealed class UnauthorizedException : DomainException
{
    public UnauthorizedException(string message = "Invalid authentication credentials.", string code = "unauthorized")
        : base(message, code)
    {
    }
}

