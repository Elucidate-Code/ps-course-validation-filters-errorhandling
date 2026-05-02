using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Diagnostics;

namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// M3C05: Exception filter that catches unhandled exceptions in controller actions
/// and returns safe ProblemDetails. Only catches exceptions within the controller
/// filter pipeline (not in middleware, routing, or model binding).
/// Register by uncommenting in Program.cs.
/// </summary>
public class ApiExceptionFilter : IExceptionFilter
{
    private readonly ILogger<ApiExceptionFilter> _logger;

    public ApiExceptionFilter(ILogger<ApiExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        _logger.LogError(context.Exception, "Unhandled exception in {Action}",
            context.ActionDescriptor.DisplayName);

        var problemDetails = new ProblemDetails
        {
            Type = "https://api.globomantics.com/errors/internal",
            Title = "An unexpected error occurred",
            Status = 500,
            Instance = context.HttpContext.Request.Path
        };
        problemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
        context.Result = new ObjectResult(problemDetails)
        {
            StatusCode = 500,
            ContentTypes = { "application/problem+json" }
        };

        context.ExceptionHandled = true;
    }
}
