using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// M1C06-DEMO (preview) / M3C05: Action filter that logs controller action execution and timing.
/// Register by uncommenting the M1C06-DEMO or M3C05 block in Program.cs.
/// Uses Console.WriteLine with [Filter] prefix for demo visibility.
/// </summary>
public class LoggingActionFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var controller = context.Controller.GetType().Name;
        var action = context.ActionDescriptor.RouteValues.TryGetValue("action", out var a) ? a : "?";
        PipelineDepth.Enter();

        Console.WriteLine($"{PipelineDepth.Indent}[ActionFilter] >>> Before: {controller}.{action}");
        var stopwatch = Stopwatch.StartNew();

        var executed = await next();

        stopwatch.Stop();

        if (executed.Exception != null)
        {
            Console.WriteLine($"{PipelineDepth.Indent}[ActionFilter] !!! {controller}.{action} FAILED after " +
                $"{stopwatch.ElapsedMilliseconds}ms: {executed.Exception.Message}");
        }
        else
        {
            Console.WriteLine($"{PipelineDepth.Indent}[ActionFilter] <<< After: {controller}.{action} " +
                $"({stopwatch.ElapsedMilliseconds}ms)");
        }
        PipelineDepth.Leave();

    }
}
