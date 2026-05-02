using System.Security.Claims;
using ErrorHandlingDemo.Server.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// M3C08: Action filter that enforces order ownership.
/// Users can only access their own orders (unless they have the Admin role).
/// Register by uncommenting [ServiceFilter(typeof(OrderOwnershipFilter))] on OrdersController
/// and adding builder.Services.AddScoped&lt;OrderOwnershipFilter&gt;() in Program.cs.
/// </summary>
public class OrderOwnershipFilter : IAsyncActionFilter
{
    private readonly GlobomanticsDbContext _db;
    private readonly ILogger<OrderOwnershipFilter> _logger;

    public OrderOwnershipFilter(GlobomanticsDbContext db, ILogger<OrderOwnershipFilter> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        // Only check ownership for endpoints that take an order id
        if (!context.ActionArguments.TryGetValue("orderId", out var idValue))
        {
            await next();
            return;
        }

        // Try to parse id as int (it might be string for the SQL injection demo endpoint)
        if (idValue is not int orderId)
        {
            await next();
            return;
        }

        var userEmail = context.HttpContext.User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(userEmail))
        {
            _logger.LogWarning("Unauthenticated access attempt to order {OrderId}", orderId);
            context.Result = new UnauthorizedResult();
            return;
        }

        var order = await _db.Orders.FindAsync(orderId);

        if (order is null)
        {
            context.Result = new NotFoundObjectResult(new ProblemDetails
            {
                Title = "Order not found",
                Status = 404,
                Instance = context.HttpContext.Request.Path
            });
            return;
        }

        if (order.UserId != userEmail && !context.HttpContext.User.IsInRole("Admin"))
        {
            _logger.LogWarning("User {UserEmail} attempted to access order {OrderId} owned by {OwnerId}",
                userEmail, orderId, order.UserId);
            context.Result = new ForbidResult();
            return;
        }

        // Cache the loaded order so the action doesn't need to query again
        context.HttpContext.Items["Order"] = order;

        _logger.LogInformation("User {UserEmail} accessing order {OrderId}", userEmail, orderId);
        await next();
    }
}
