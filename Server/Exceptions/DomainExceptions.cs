namespace ErrorHandlingDemo.Server.Exceptions;

/// <summary>
/// M4C05: Base class for domain exceptions.
/// Carries the HTTP status code so IExceptionHandler doesn't need switch statements.
/// Domain exceptions are thrown intentionally by business logic.
/// Infrastructure exceptions (SqlException, etc.) remain unhandled → 500.
/// </summary>
public abstract class DomainException : Exception
{
    public int StatusCode { get; }

    protected DomainException(string message, int statusCode)
        : base(message)
    {
        StatusCode = statusCode;
    }

    protected DomainException(string message, int statusCode, Exception innerException)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}

/// <summary>
/// M3C05: Thrown when a requested resource does not exist.
/// DomainExceptionFilter maps this to 404 Not Found.
/// </summary>
public class NotFoundException : DomainException
{
    public NotFoundException(string message) : base(message, 404) { }
    public NotFoundException(string message, Exception innerException) : base(message, 404, innerException) { }
    public NotFoundException(string resource, object id)
        : base($"{resource} with ID {id} was not found", 404) { }
}

/// <summary>
/// M3C05: Thrown when a business rule is violated.
/// DomainExceptionFilter maps this to 422 Unprocessable Entity.
/// </summary>
public class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message) : base(message, 422) { }
    public BusinessRuleException(string message, Exception innerException) : base(message, 422, innerException) { }
}
