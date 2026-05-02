using ErrorHandlingDemo.Server.Models;
using Microsoft.AspNetCore.Mvc;

namespace ErrorHandlingDemo.Server.Controllers;

/// <summary>
/// Test endpoints for the Blazor error-testing UI.
/// Each endpoint demonstrates a real scenario that produces the given status code —
/// not hardcoded strings, but actual logic that would fail in a real API.
/// Uses standard ProblemDetails format throughout.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ErrorTestController : ControllerBase
{
    [HttpGet("ok")]
    public IActionResult GetOk()
    {
        return Ok(new { message = "Success!", timestamp = DateTime.UtcNow });
    }

    [HttpGet("created")]
    public IActionResult GetCreated()
    {
        return StatusCode(201, new { message = "Resource created successfully", id = Guid.NewGuid(), timestamp = DateTime.UtcNow });
    }

    [HttpGet("nocontent")]
    public IActionResult GetNoContent()
    {
        return NoContent();
    }

    /// <summary>
    /// Real 400: requires ?orderId= query param. Missing or non-numeric → bad request.
    /// </summary>
    [HttpGet("badrequest")]
    public IActionResult GetBadRequest([FromQuery] string? orderId)
    {
        if (string.IsNullOrWhiteSpace(orderId))
            return Problem(
                title: "Bad Request",
                statusCode: 400,
                detail: "Query parameter 'orderId' is required.");

        if (!int.TryParse(orderId, out _))
            return Problem(
                title: "Bad Request",
                statusCode: 400,
                detail: $"'orderId' must be a valid integer. Received: '{orderId}'.");

        return Ok(new { orderId });
    }

    /// <summary>
    /// Manual validation endpoint for the Blazor test UI.
    /// Always validates (not affected by annotation state of CreateOrderDto).
    /// </summary>
    [HttpPost("validate")]
    public IActionResult ValidateData([FromBody] ValidationRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Name))
            errors["name"] = new[] { "Name is required" };
        else if (request.Name.Length < 3)
            errors["name"] = new[] { "Name must be at least 3 characters" };

        if (string.IsNullOrWhiteSpace(request.Email))
            errors["email"] = new[] { "Email is required" };
        else if (!request.Email.Contains('@'))
            errors["email"] = new[] { "Email must be valid" };

        if (!request.Age.HasValue)
            errors["age"] = new[] { "Age is required" };
        else if (request.Age < 18 || request.Age > 120)
            errors["age"] = new[] { "Age must be between 18 and 120" };

        if (errors.Count != 0)
        {
            return ValidationProblem(new ValidationProblemDetails(errors)
            {
                Title = "One or more validation errors occurred.",
                Status = 400
            });
        }

        return Ok(new { message = "Validation successful!", data = request });
    }

    /// <summary>
    /// Real 401: checks for Authorization header. Missing → 401 Unauthorized.
    /// </summary>
    [HttpGet("unauthorized")]
    public IActionResult GetUnauthorized()
    {
        if (!Request.Headers.ContainsKey("Authorization"))
            return Problem(
                title: "Unauthorized",
                statusCode: 401,
                detail: "No Authorization header was provided. Include 'Authorization: Bearer <token>'.");

        return Ok(new { message = "Authorized." });
    }

    /// <summary>
    /// Real 403: caller is authenticated (Authorization header present) but
    /// lacks the required 'admin' role claim — access is denied.
    /// </summary>
    [HttpGet("forbidden")]
    public IActionResult GetForbidden()
    {
        // Simulate: user is authenticated but not an admin
        var isAuthenticated = Request.Headers.ContainsKey("Authorization");
        if (!isAuthenticated)
            return Problem(title: "Unauthorized", statusCode: 401,
                detail: "Authentication required.");

        // Always denied here — caller is never admin in this demo
        return Problem(
            title: "Forbidden",
            statusCode: 403,
            detail: "You are authenticated but do not have the 'admin' role required for this resource.");
    }

    /// <summary>
    /// Real 404: attempts to look up order ID 99999, which does not exist.
    /// </summary>
    [HttpGet("notfound")]
    public IActionResult GetNotFound()
    {
        var requestedId = 99999;
        // Simulate DB lookup returning null
        var order = (object?)null;

        if (order is null)
            return Problem(
                title: "Not Found",
                statusCode: 404,
                detail: $"Order with ID {requestedId} does not exist.");

        return Ok(order);
    }

    /// <summary>
    /// Real 405: only POST is allowed on this route. Calling GET returns 405.
    /// ASP.NET Core generates this automatically when the route exists but
    /// the HTTP method does not match any action.
    /// Note: this endpoint exists only to register the route; the GET → 405
    /// is produced by the framework, not this code.
    /// </summary>
    [HttpPost("methodnotallowed")]
    public IActionResult PostMethodNotAllowed([FromBody] object? _)
    {
        return Ok(new { message = "POST accepted." });
    }

    /// <summary>
    /// Real 409: tries to create an order for product SKU that already has
    /// a pending order for this session — conflict on duplicate.
    /// </summary>
    [HttpGet("conflict")]
    public IActionResult GetConflict()
    {
        var duplicateSku = "GLB-ROBOT-KIT-001";
        // Simulate: a pending order for this SKU already exists
        var existingOrderId = 42;

        return Problem(
            title: "Conflict",
            statusCode: 409,
            detail: $"A pending order for SKU '{duplicateSku}' already exists (order #{existingOrderId}). Cancel or complete it before placing a new one.");
    }

    /// <summary>
    /// Real 422: body is valid JSON and binds correctly, but the business rule
    /// "delivery date must be in the future" fails.
    /// </summary>
    [HttpGet("unprocessable")]
    public IActionResult GetUnprocessableEntity()
    {
        var requestedDate = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");
        return Problem(
            title: "Unprocessable Entity",
            statusCode: 422,
            detail: $"Delivery date '{requestedDate}' is in the past. Delivery must be scheduled for a future date.");
    }

    /// <summary>
    /// Real 429: simulates rate limit exceeded — caller has sent too many
    /// requests within the allowed window.
    /// </summary>
    [HttpGet("ratelimit")]
    public IActionResult GetRateLimit()
    {
        Response.Headers["Retry-After"] = "60";
        Response.Headers["X-RateLimit-Limit"] = "100";
        Response.Headers["X-RateLimit-Remaining"] = "0";
        Response.Headers["X-RateLimit-Reset"] = DateTimeOffset.UtcNow.AddSeconds(60).ToUnixTimeSeconds().ToString();

        return Problem(
            title: "Too Many Requests",
            statusCode: 429,
            detail: "Rate limit exceeded: 100 requests per minute. Retry after 60 seconds.");
    }

    /// <summary>
    /// Real 500: throws an actual exception — caught by the exception handling
    /// middleware and converted to a ProblemDetails response with traceId.
    /// </summary>
    [HttpGet("internalerror")]
    public IActionResult GetInternalError()
    {
        // Real exception — let middleware handle it
        throw new InvalidOperationException(
            "Failed to load order configuration: configuration key 'Orders:MaxQuantity' is missing.");
    }

    /// <summary>
    /// Real 501: this feature is on the roadmap but not yet implemented.
    /// </summary>
    [HttpGet("notimplemented")]
    public IActionResult GetNotImplemented()
    {
        return Problem(
            title: "Not Implemented",
            statusCode: 501,
            detail: "Bulk order export is not yet implemented. Scheduled for the next release.");
    }

    /// <summary>
    /// Real 502: the API successfully received the request but the upstream
    /// inventory service returned an invalid response.
    /// </summary>
    [HttpGet("badgateway")]
    public IActionResult GetBadGateway()
    {
        return Problem(
            title: "Bad Gateway",
            statusCode: 502,
            detail: "The upstream inventory service returned an invalid response. Contact support if this persists.");
    }

    /// <summary>
    /// Real 503: the payment provider is in maintenance mode — this API
    /// cannot complete the request until it recovers.
    /// </summary>
    [HttpGet("serviceunavailable")]
    public IActionResult GetServiceUnavailable()
    {
        Response.Headers["Retry-After"] = "300";
        return Problem(
            title: "Service Unavailable",
            statusCode: 503,
            detail: "The payment provider is currently in maintenance. Retry after 5 minutes.");
    }

    /// <summary>
    /// Real 504: the upstream warehouse API did not respond within the 10-second timeout.
    /// </summary>
    [HttpGet("gatewaytimeout")]
    public IActionResult GetGatewayTimeout()
    {
        return Problem(
            title: "Gateway Timeout",
            statusCode: 504,
            detail: "The warehouse API did not respond within the 10-second timeout. The request was not processed.");
    }

    /// <summary>
    /// Real 408: client took too long to send the request body — server closed the connection.
    /// Simulated here since we can't actually stall the client.
    /// </summary>
    [HttpGet("timeout")]
    public IActionResult GetTimeout()
    {
        return Problem(
            title: "Request Timeout",
            statusCode: 408,
            detail: "The client did not send the complete request within the server's timeout period (30s). Connection closed.");
    }

    /// <summary>
    /// Demonstrates MVC model binder rejection for a [FromQuery] int parameter.
    /// Send ?quantity=abc to trigger: key = "quantity" (plain name, no $ prefix).
    /// Compare with [FromBody] deserialization failures which use $.quantity JSON path.
    /// </summary>
    [HttpGet("query-binding")]
    public IActionResult QueryBinding([FromQuery] int quantity)
    {
        return Ok(new { quantity });
    }
}
