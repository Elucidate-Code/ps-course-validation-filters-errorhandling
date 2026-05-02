using System.Security.Claims;
using ErrorHandlingDemo.Server.Data;

namespace ErrorHandlingDemo.Server.Filters;

/// <summary>
/// M3C08: Endpoint filter that enforces order ownership for Minimal APIs.
/// Users can only access their own orders (unless they have the Admin role).
/// Mirrors OrderOwnershipFilter behavior for the Minimal API pipeline.
/// Register by uncommenting in MinimalOrderEndpoints.cs (M3C08 block).
/// </summary>
public class OrderOwnershipEndpointFilter : IEndpointFilter
{
    private readonly GlobomanticsDbContext _db;
    private readonly ILogger<OrderOwnershipEndpointFilter> _logger;

    public OrderOwnershipEndpointFilter(
        GlobomanticsDbContext db,
        ILogger<OrderOwnershipEndpointFilter> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        // Only check ownership for endpoints that take an order id
        var idArgument = context.Arguments.OfType<int>().FirstOrDefault();
        var routeId = context.HttpContext.Request.RouteValues["orderId"];

        if (routeId is null)
            return await next(context);

        if (!int.TryParse(routeId.ToString(), out var orderId))
            return await next(context);

        var userEmail = context.HttpContext.User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(userEmail))
        {
            _logger.LogWarning("Unauthenticated access attempt to order {OrderId}", orderId);
            return Results.Unauthorized();
        }

        var order = await _db.Orders.FindAsync(orderId);

        if (order is null)
        {
            return Results.Problem(
                title: "Order not found",
                statusCode: StatusCodes.Status404NotFound,
                instance: context.HttpContext.Request.Path);
        }

        if (order.UserId != userEmail && !context.HttpContext.User.IsInRole("Admin"))
        {
            _logger.LogWarning(
                "User {UserEmail} attempted to access order {OrderId} owned by {OwnerId}",
                userEmail, orderId, order.UserId);
            return Results.Forbid();
        }

        // Cache the loaded order so the handler doesn't need to query again
        context.HttpContext.Items["Order"] = order;

        _logger.LogInformation("User {UserEmail} accessing order {OrderId}", userEmail, orderId);
        return await next(context);
    }
}
