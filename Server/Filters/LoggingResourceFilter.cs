using Microsoft.AspNetCore.Mvc.Filters;

namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// M1C06-DEMO: Resource filter that logs before and after model binding.
/// Resource filters are the first controller-level filters to run (after authorization filters)
/// and importantly run BEFORE model binding and validation.
/// This lets the demo show: resource filter → binding/validation → action filter → action.
/// </summary>
public class LoggingResourceFilter : IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(
        ResourceExecutingContext context,
        ResourceExecutionDelegate next)
    {
        PipelineDepth.Enter();

        var action = context.ActionDescriptor.RouteValues.TryGetValue("action", out var a) 
            ? a : "?";
        Console.WriteLine($"{PipelineDepth.Indent}[ResourceFilter] >>> Before binding: " +
            $"{action}");

        var result = await next();

        Console.WriteLine($"{PipelineDepth.Indent}[ResourceFilter] <<< After result: " +
            $"{action}");
        PipelineDepth.Leave();

    }
}
