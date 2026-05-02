using System.ComponentModel.DataAnnotations;

namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// M2C08 / M3C08: Generic endpoint filter that validates DTOs using DataAnnotations.
/// Use this when you need custom validation behavior in Minimal APIs,
/// or when you want validation without AddValidation().
/// Apply with .AddEndpointFilter&lt;ValidationFilter&lt;CreateOrderDto&gt;&gt;()
/// </summary>
public class ValidationFilter<T> : IEndpointFilter where T : class
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var argument = context.Arguments.OfType<T>().FirstOrDefault();

        if (argument is null)
            return await next(context);

        var validationResults = new List<ValidationResult>();
        var validationContext = new ValidationContext(argument);

        if (!Validator.TryValidateObject(argument, validationContext, validationResults, validateAllProperties: true))
        {
            var errors = validationResults.ToDictionary(
                r => r.MemberNames.FirstOrDefault() ?? "General",
                r => new[] { r.ErrorMessage ?? "Validation failed" }
            );

            return Results.ValidationProblem(errors);
        }

        return await next(context);
    }
}
