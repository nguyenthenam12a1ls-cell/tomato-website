namespace Tomato.Domain.Exceptions;

/// <summary>
/// Base exception thuần Domain/Business Rule — hoàn toàn không phụ thuộc HTTP Status Code hay ASP.NET Core.
/// </summary>
public abstract class DomainException : Exception
{
    public string ErrorCode { get; }

    protected DomainException(string message, string errorCode = "DOMAIN_ERROR")
        : base(message)
    {
        ErrorCode = errorCode;
    }
}

public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message, string errorCode = "BUSINESS_RULE_VIOLATION")
        : base(message, errorCode) { }
}

public sealed class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string message, string errorCode = "NOT_FOUND")
        : base(message, errorCode) { }
}

public sealed class UnauthorizedDomainException : DomainException
{
    public UnauthorizedDomainException(string message, string errorCode = "UNAUTHORIZED")
        : base(message, errorCode) { }
}

public sealed class ForbiddenAccessException : DomainException
{
    public ForbiddenAccessException(string message, string errorCode = "FORBIDDEN")
        : base(message, errorCode) { }
}

public sealed class ConflictException : DomainException
{
    public ConflictException(string message, string errorCode = "CONFLICT")
        : base(message, errorCode) { }
}
