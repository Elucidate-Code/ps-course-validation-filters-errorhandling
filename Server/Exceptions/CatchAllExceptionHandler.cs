using Microsoft.AspNetCore.Diagnostics;

namespace ErrorHandlingDemo.Server.Exceptions;

/// <summary>
/// M4C04 Demo 5: Represents a typical centralized logging handler that logs ALL exceptions
/// at Error level. Without CancelledRequestHandler registered first, genuine client
/// disconnects (OperationCanceledException) hit this handler and produce noisy error logs.
/// </summary>
public class CatchAllExceptionHandler : IExceptionHandler
{
    private readonly ILogger<CatchAllExceptionHandler> _logger;

    public CatchAllExceptionHandler(ILogger<CatchAllExceptionHandler> logger)
    {
        _logger = logger;
    }

    public ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Log everything at Error — intended for centralized monitoring.
        // Problem: without a cancellation guard registered first, genuine client
        // disconnects land here as noisy error-level entries.
        _logger.LogError(exception, "Unhandled exception: {Method} {Path}",
            httpContext.Request.Method, httpContext.Request.Path);

        return ValueTask.FromResult(false); // let AddProblemDetails write the response
    }
}
