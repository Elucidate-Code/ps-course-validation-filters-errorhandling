using ErrorHandlingDemo.Server.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Diagnostics;

namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// M3C05: Exception filter that maps domain-specific exceptions to HTTP status codes.
/// - NotFoundException → 404 Not Found
/// - BusinessRuleException → 422 Unprocessable Entity
/// - Others → fall through to middleware/ApiExceptionFilter
/// 
/// Register by uncommenting in Program.cs (M3C05 block).
/// </summary>
public class DomainExceptionFilter : IExceptionFilter
{
    private readonly ILogger<DomainExceptionFilter> _logger;

    public DomainExceptionFilter(ILogger<DomainExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        var (statusCode, title) = context.Exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            BusinessRuleException => (StatusCodes.Status422UnprocessableEntity, "Business rule violation"),
            _ => (0, (string?)null)
        };

        if (statusCode == 0)
            return; // Let other exception filters or middleware handle it

        _logger.LogWarning(context.Exception,
            "Domain exception in {Action}: {ExceptionType}",
            context.ActionDescriptor.DisplayName,
            context.Exception.GetType().Name);

        var problemDetails = new ProblemDetails
        {
            Type = $"https://api.globomantics.com/errors/{title!.Replace(' ', '-').ToLowerInvariant()}",
            Title = title,
            Status = statusCode,
            Detail = context.Exception.Message,
            Instance = context.HttpContext.Request.Path
        };

        problemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;

        context.Result = new ObjectResult(problemDetails)
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" }
        };

        context.ExceptionHandled = true;
    }
}
