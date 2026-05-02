using System.Diagnostics;

namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// M3C05: Endpoint filter that logs request start/end and timing for Minimal APIs.
/// Register by uncommenting in Program.cs or MinimalOrderEndpoints.cs.
/// </summary>
public class LoggingEndpointFilter : IEndpointFilter
{
    private readonly ILogger<LoggingEndpointFilter> _logger;

    public LoggingEndpointFilter(ILogger<LoggingEndpointFilter> logger)
    {
        _logger = logger;
    }

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var path = context.HttpContext.Request.Path;
        var method = context.HttpContext.Request.Method;

        _logger.LogInformation("-> {Method} {Path} starting", method, path);
        var stopwatch = Stopwatch.StartNew();

        var result = await next(context);

        stopwatch.Stop();
        _logger.LogInformation("<- {Method} {Path} completed in {ElapsedMs}ms",
            method, path, stopwatch.ElapsedMilliseconds);

        return result;
    }
}
