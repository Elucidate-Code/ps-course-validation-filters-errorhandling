using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ErrorHandlingDemo.Server.Exceptions;

/// <summary>
/// M4C02/M4C05: Maps domain exceptions to appropriate HTTP status codes.
/// Uses the DomainException base class StatusCode property — no switch statement needed.
/// Unrecognized exceptions fall through to the default 500 handler.
/// </summary>
public class DomainExceptionHandler : IExceptionHandler
{
    private readonly ILogger<DomainExceptionHandler> _logger;

    public DomainExceptionHandler(ILogger<DomainExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
            return false;  // Not a domain exception — let default handler produce 500

        _logger.LogWarning(exception, "Domain exception: {Title}", domainException.Message);

        httpContext.Response.StatusCode = domainException.StatusCode;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Title = domainException.Message,
            Status = domainException.StatusCode,
            Instance = httpContext.Request.Path
        }, cancellationToken);

        return true;
    }
}
