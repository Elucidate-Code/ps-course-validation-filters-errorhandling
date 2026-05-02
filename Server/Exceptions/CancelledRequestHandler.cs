using Microsoft.AspNetCore.Diagnostics;

namespace ErrorHandlingDemo.Server.Exceptions;

/// <summary>
/// M4C02/M4C04: Handles OperationCanceledException (client disconnects).
/// Logs at Debug level and returns 499 (Client Closed Request) instead of 500.
/// Register before other handlers — first registered, first tried.
/// </summary>
public class CancelledRequestHandler : IExceptionHandler
{
    private readonly ILogger<CancelledRequestHandler> _logger;

    public CancelledRequestHandler(ILogger<CancelledRequestHandler> logger)
    {
        _logger = logger;
    }

    public ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Only intercept genuine client disconnects — RequestAborted is set by Kestrel when
        // the TCP connection closes. Internal timeouts (e.g. HttpClient.Timeout) do NOT set
        // RequestAborted and should flow through as real errors.
        if (exception is not OperationCanceledException || 
            !httpContext.RequestAborted.IsCancellationRequested)
            return ValueTask.FromResult(false);

        _logger.LogInformation("Request cancelled: {Method} {Path}",
            httpContext.Request.Method, httpContext.Request.Path);

        httpContext.Response.StatusCode = 499;  // Client Closed Request
        return ValueTask.FromResult(true);
    }
}
