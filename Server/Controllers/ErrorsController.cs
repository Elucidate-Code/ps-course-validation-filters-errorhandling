using ErrorHandlingDemo.Server.Data;
using ErrorHandlingDemo.Server.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ErrorHandlingDemo.Server.Controllers;

/// <summary>
/// Endpoints that throw REAL exceptions. These are not caught internally.
///
/// DEFAULT STATE ("broken"): Exceptions propagate unhandled.
///   - In Development mode: DeveloperExceptionPage shows full stack trace + secrets.
///   - In Production mode: Generic 500 with no useful info.
///
/// After M4C04: Uncommenting UseExceptionHandler in Program.cs converts all
/// unhandled exceptions into safe ProblemDetails responses with traceId.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ErrorsController(GlobomanticsDbContext db, IConfiguration config, ILogger<ErrorsController> logger) : ControllerBase
{
    private readonly GlobomanticsDbContext _db = db;
    private readonly ILogger<ErrorsController> _logger = logger;
    private readonly IConfiguration _config = config;

    /// <summary>
    /// M4C04: Attempts a real SQL Server connection that fails (no server running).
    /// Catches SqlException and rethrows wrapping the connection string in the message —
    /// exactly the pattern that causes real-world credential leaks. Note: SqlException
    /// itself does NOT include credentials; the developer's rethrow is what leaks them.
    /// Connect Timeout=2 in appsettings.json keeps the failure fast for demos.
    /// </summary>
    [HttpGet("throw")]
    public async Task<IActionResult> ThrowException()
    {
        var connectionString = _config.GetConnectionString("GlobomanticsDb");
        try
        {
            await using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync(); // fails — no SQL Server at globomantics-db-prod.internal
        }
        catch (SqlException ex)
        {
            // Common pattern: developer wraps SqlException with connection string for context.
            // This is where the credential leak actually happens.
            throw new InvalidOperationException(
                $"Failed to connect to Globomantics order database: {connectionString}", ex);
        }
        return Ok();
    }

    /// <summary>
    /// Dereferences a null value returned from a real LINQ query.
    /// SingleOrDefault returns null when no order with ID -1 exists.
    /// Accessing .ProductName on null throws NullReferenceException.
    /// </summary>
    [HttpGet("null-reference")]
    public async Task<IActionResult> ThrowNullReference()
    {
        // No order with ID -1 exists — SingleOrDefault returns null.
        var order = await _db.Orders.SingleOrDefaultAsync(o => o.Id == -1);
        return Ok(order!.ProductName);  // NullReferenceException
    }

    /// <summary>
    /// Attempts to cancel an order that is already confirmed.
    /// Fetches the first Confirmed order from the database (or uses a
    /// synthetic one if none exist) and throws InvalidOperationException
    /// exactly as real business logic would.
    /// </summary>
    [HttpGet("invalid-operation")]
    public async Task<IActionResult> ThrowInvalidOperation()
    {
        // Find any confirmed order, or simulate one if the DB is empty.
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Status == "Confirmed")
            ?? new Models.Order { Id = 42, Status = "Confirmed", ProductName = "Robot Kit Pro" };

        if (order.Status == "Confirmed")
            throw new InvalidOperationException(
                $"Cannot cancel order #{order.Id} ('{order.ProductName}'): " +
                $"order has already been confirmed and dispatched to the warehouse.");

        return Ok(order);
    }

    /// <summary>
    /// Accepts an orderId query parameter and passes it to a real lookup.
    /// A negative value violates the domain invariant and throws
    /// ArgumentOutOfRangeException exactly as a service layer would.
    /// </summary>
    [HttpGet("argument")]
    public async Task<IActionResult> ThrowArgument([FromQuery] int orderId = -99)
    {
        if (orderId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(orderId),
                orderId,
                $"Order ID must be a positive integer. Received: {orderId}.");

        var order = await _db.Orders.FindAsync(orderId);
        return order is null ? NotFound() : Ok(order);
    }

    /// <summary>
    /// Calls a slow endpoint with an HttpClient timeout of 1 second.
    /// The slow endpoint waits 30 seconds; the client cuts it off after 1 s
    /// and throws TaskCanceledException — exactly as a real upstream timeout would.
    /// </summary>
    [HttpGet("timeout")]
    public async Task<IActionResult> SimulateTimeout()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(1) };

        // /api/errors/slow waits 30 s — the client timeout fires first.
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        await client.GetAsync($"{baseUrl}/api/errors/slow");

        return Ok();
    }

    /// <summary>
    /// M4C04: Long-running endpoint for Demo 5 (cancellation guard demo).
    /// Passes the request CancellationToken to Task.Delay so it throws
    /// OperationCanceledException when the client disconnects (RequestAborted fires).
    /// Also used internally by SimulateTimeout (which has its own 1s HttpClient timeout).
    /// </summary>
    [HttpGet("slow")]
    public async Task<IActionResult> Slow(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
        return Ok();
    }

    [HttpGet("conflict")]
    public IActionResult GetConflict()
    {
        return Conflict(new ProblemDetails
        {
            Title = "Conflict",
            Status = 409,
            Detail = "A resource with the same identifier already exists."
        });
    }

    [HttpGet("forbidden")]
    public IActionResult GetForbidden()
    {
        return StatusCode(403, new ProblemDetails
        {
            Title = "Forbidden",
            Status = 403,
            Detail = "You do not have permission to access this resource."
        });
    }

    /// <summary>
    /// M4C04: Demonstrates log sanitization. Throws the same exception as
    /// /api/errors/throw (connection string with credentials), but logs a
    /// sanitized version — Password=*** — instead of the raw message.
    ///
    /// Compare server-side log output between this and /api/errors/throw to
    /// see the difference. The client response is identical (safe ProblemDetails);
    /// the difference is what lands in the log aggregator.
    /// </summary>
    [HttpGet("throw-sanitized")]
    public async Task<IActionResult> ThrowSanitizedLog()
    {
        var connectionString = _config.GetConnectionString("GlobomanticsDb");
        InvalidOperationException exception;
        try
        {
            await using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync();
            return Ok();
        }
        catch (SqlException ex)
        {
            exception = new InvalidOperationException(
                $"Failed to connect to Globomantics order database: {connectionString}", ex);
        }

        // Log the sanitized message — Password=*** in the log, not the real value.
        // The client still gets a generic ProblemDetails response via the exception handler.
        _logger.LogError(
            "{ExceptionType}: {Message} [path: {Path}]",
            exception.GetType().Name,
            LogSanitizer.Sanitize(exception.Message),
            HttpContext.Request.Path);

        // Throw a new exception with the sanitized message so the middleware's re-log
        // also shows Password=*** — not the raw credential from the original exception.
        throw new InvalidOperationException(LogSanitizer.Sanitize(exception.Message));
    }
}

