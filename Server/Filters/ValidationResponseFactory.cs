using System.Diagnostics;

namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// M2C08: Shared factory for creating contract-aligned validation responses.
/// Used by both InvalidModelStateResponseFactory (controllers) and custom filters (minimal APIs).
/// </summary>
public static class ValidationResponseFactory
{
    public static object CreateResponse(HttpContext context, IDictionary<string, string[]> validationErrors)
    {
        var errors = validationErrors
            .SelectMany(e => e.Value.Select(msg => new
            {
                Field = ToCamelCase(e.Key),
                Message = msg
            }))
            .ToList();

        return new
        {
            Type = "https://api.globomantics.com/errors/validation-failed",
            Title = "Validation Failed",
            Status = 400,
            Instance = context.Request.Path.ToString(),
            Errors = errors,
            CorrelationId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier,
            Timestamp = DateTime.UtcNow,
            Documentation = "https://docs.globomantics.com/api/errors#validation"
        };
    }

    private static string ToCamelCase(string str) =>
        string.IsNullOrEmpty(str) ? str :
        char.ToLowerInvariant(str[0]) + str[1..];
}
