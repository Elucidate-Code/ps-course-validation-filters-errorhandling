using System.Security.Claims;
using ErrorHandlingDemo.Server.Data;
using ErrorHandlingDemo.Server.Models;
using Microsoft.EntityFrameworkCore;

namespace ErrorHandlingDemo.Server.Endpoints;

/// <summary>
/// Minimal API order endpoints at /api/minimal/orders.
/// These mirror the OrdersController functionality but use Minimal API style.
/// Used in demos: M1C06, M2C05, M2C08, M3C05, M3C08.
/// 
/// DEFAULT STATE: No validation — any data is accepted.
/// After M2C05: Uncomment builder.Services.AddValidation() in Program.cs to validate automatically.
/// After M3C05: Uncomment filter registrations below to add logging.
/// After M3C08: Uncomment ownership filter below.
/// </summary>
public static class MinimalOrderEndpoints
{
    public static void MapMinimalOrderEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/minimal/orders");

        // ---- M3C05: Uncomment to add logging filter to minimal API orders ----
        // group.AddEndpointFilter<Filters.LoggingEndpointFilter>();

        // ---- M3C08: Uncomment to enforce order ownership on minimal API endpoints ----
        // group.AddEndpointFilter<Filters.OrderOwnershipEndpointFilter>();

        group.MapGet("/", async (GlobomanticsDbContext db, string? userId) =>
        {
            var query = db.Orders.AsQueryable();
            if (!string.IsNullOrWhiteSpace(userId))
                query = query.Where(o => o.UserId == userId);

            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => OrderResponse.FromEntity(o))
                .ToListAsync();

            return Results.Ok(orders);
        });

        group.MapGet("/{orderId}", async (int orderId, GlobomanticsDbContext db) =>
        {
            var order = await db.Orders.FindAsync(orderId);
            return order is null
                ? Results.NotFound()
                : Results.Ok(OrderResponse.FromEntity(order));
        });

        group.MapPost("/", async (CreateOrderDto dto, GlobomanticsDbContext db, HttpContext httpContext) =>
        {
            // Without AddValidation() in Program.cs (default "broken" state),
            // this accepts ANY data with no validation.
            // After M2C05: uncommenting builder.Services.AddValidation() makes
            // this endpoint validate automatically using data annotations.

            var userId = httpContext.User.FindFirst(ClaimTypes.Email)?.Value ?? "anonymous";

            var order = new Order
            {
                ProductName = dto.ProductName,
                Quantity = dto.Quantity,
                Email = dto.Email,
                Notes = dto.Notes,
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                Status = "Confirmed"
            };

            db.Orders.Add(order);
            await db.SaveChangesAsync();

            return Results.Created($"/api/minimal/orders/{order.Id}", OrderResponse.FromEntity(order));
        });

        group.MapDelete("/{orderId}", async (int orderId, GlobomanticsDbContext db) =>
        {
            var order = await db.Orders.FindAsync(orderId);
            if (order is null) return Results.NotFound();

            db.Orders.Remove(order);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // ---- M3C05: 3-filter short-circuit demo endpoint ----
        // Demonstrates filter execution order and short-circuiting.
        // Filter A: logs before/after (wraps the whole chain)
        // Filter B: short-circuits with 403 (never calls next)
        // Filter C: never runs (downstream of B)
        app.MapGet("/api/minimal/orders/trace", () => Results.Ok("Handler reached"))
            .AddEndpointFilter(async (context, next) =>
            {
                Console.WriteLine("  [Filter A] >>> Before");
                var result = await next(context);
                Console.WriteLine("  [Filter A] <<< After");
                return result;
            })
            .AddEndpointFilter(async (context, next) =>
            {
                Console.WriteLine("  [Filter B] >>> Short-circuiting with 403");
                return Results.Problem(
                    title: "Blocked by Filter B",
                    statusCode: StatusCodes.Status403Forbidden);
                // next() is never called
            })
            .AddEndpointFilter(async (context, next) =>
            {
                Console.WriteLine("  [Filter C] >>> This should never appear");
                var result = await next(context);
                Console.WriteLine("  [Filter C] <<< After");
                return result;
            });

        // ---- M4C04: Minimal API error endpoint for exception handling demo ----
        // Throws the same kind of exception as ErrorsController to verify
        // that UseExceptionHandler covers both controllers and minimal APIs.
        app.MapGet("/api/minimal/errors/throw", () =>
        {
            throw new InvalidOperationException(
                "Minimal API: Failed to connect to Globomantics order database");
        });

        // ---- M4C04: Long-running endpoint for cancellation demo ----
        // Cancel this request mid-flight to trigger OperationCanceledException.
        app.MapGet("/api/minimal/errors/slow", async (CancellationToken cancellationToken) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
            return Results.Ok("Completed");
        });
    }
}
