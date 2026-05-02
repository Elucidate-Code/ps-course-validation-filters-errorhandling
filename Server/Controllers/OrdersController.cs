using ErrorHandlingDemo.Server.Data;
using ErrorHandlingDemo.Server.Filters;
using ErrorHandlingDemo.Server.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ErrorHandlingDemo.Server.Controllers;

/// <summary>
/// Controller-based order endpoints at /api/orders.
/// Uses [ApiController] which auto-validates when data annotations are present.
/// 
/// DEFAULT STATE ("broken"): CreateOrderDto has no annotations, so any data is accepted.
/// After M2C03: Uncommenting annotations on CreateOrderDto enables auto-validation.
/// After M3C08: Uncommenting [ServiceFilter] below enforces ownership checks.
/// </summary>
[ApiController]
[Route("api/[controller]")]
// ---- M3C08: Uncomment to enforce order ownership on all actions ----
// [ServiceFilter(typeof(Filters.OrderOwnershipFilter))]
public class OrdersController : ControllerBase
{
    private readonly GlobomanticsDbContext _db;

    public OrdersController(GlobomanticsDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders([FromQuery] string? userId = null)
    {
        var query = _db.Orders.AsQueryable();

        if (!string.IsNullOrWhiteSpace(userId))
            query = query.Where(o => o.UserId == userId);

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => OrderResponse.FromEntity(o))
            .ToListAsync();

        return Ok(orders);
    }

    [HttpGet("{orderId}")]
    public async Task<IActionResult> GetOrder(int orderId)
    {
        var order = await _db.Orders.FindAsync(orderId);
        if (order == null)
            return NotFound();

        return Ok(OrderResponse.FromEntity(order));
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto dto)
    {
        // With [ApiController], if CreateOrderDto has data annotation attributes,
        // validation runs BEFORE this method — invalid requests get 400 automatically.
        // Without annotations (default "broken" state), everything passes through.
        PipelineDepth.Enter();

        Console.WriteLine($"{ErrorHandlingDemo.Server.Filters.PipelineDepth.Indent}[Action] " +
            $"CreateOrder executing");
        PipelineDepth.Leave();

        var userId = User.FindFirst(ClaimTypes.Email)?.Value ?? "anonymous";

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

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOrder), new { orderId = order.Id }, OrderResponse.FromEntity(order));
    }

    /// <summary>
    /// VULNERABLE: Raw SQL concatenation — DO NOT DO THIS IN PRODUCTION!
    /// Demonstrates why parameterized queries are essential (M2C02).
    /// Try: DELETE /api/orders/1 OR 1=1  (deletes ALL orders!)
    /// </summary>
    [HttpDelete("{orderId}")]
    public async Task<IActionResult> DeleteOrder(string orderId)
    {
        var sql = $"DELETE FROM Orders WHERE Id = {orderId}";

        try
        {
            var rowsAffected = await _db.Database.ExecuteSqlRawAsync(sql);
            if (rowsAffected == 0)
                return NotFound();
            return Ok(new { message = $"Deleted {rowsAffected} order(s)", rowsAffected });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Delete Error", details = ex.Message });
        }
    }

    [HttpDelete]
    public async Task<IActionResult> ClearOrders([FromQuery] string? userId = null)
    {
        if (!string.IsNullOrWhiteSpace(userId))
            await _db.Orders.Where(o => o.UserId == userId).ExecuteDeleteAsync();
        else
            await _db.Orders.ExecuteDeleteAsync();
        return NoContent();
    }

    /// <summary>
    /// VULNERABLE: Raw SQL concatenation — DO NOT DO THIS IN PRODUCTION!
    /// Demonstrates SQL injection risk (M2C02).
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> SearchOrders([FromQuery] string? notes)
    {
        if (string.IsNullOrEmpty(notes))
            return Ok(await _db.Orders.Select(o => OrderResponse.FromEntity(o)).ToListAsync());

        var sql = $"SELECT * FROM Orders WHERE Notes LIKE '%{notes}%'";

        try
        {
            var orders = await _db.Orders
                .FromSqlRaw(sql)
                .Select(o => OrderResponse.FromEntity(o))
                .ToListAsync();
            return Ok(orders);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = "Query Error", details = ex.Message });
        }
    }
}
