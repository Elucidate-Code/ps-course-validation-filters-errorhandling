using System.ComponentModel.DataAnnotations;

namespace ErrorHandlingDemo.Server.Models;

/// <summary>
/// DTO for creating orders via POST /api/orders and POST /api/minimal/orders.
/// 
/// DEFAULT STATE ("broken"): No validation attributes active — any data accepted.
/// 
/// ---- M2C03: Uncomment the [Required], [Range], [EmailAddress], [StringLength]
///      attributes below to add server-side validation via data annotations.
///      For controllers, [ApiController] will auto-validate and return 400 ProblemDetails.
///      For minimal APIs, also uncomment AddValidation() in Program.cs (M2C05). ----
/// </summary>
public class CreateOrderDto
{
    // ---- M2C03: Uncomment to enable server-side validation via data annotations ----
    // [Required(ErrorMessage = "Product name is required.")]
    // [StringLength(100, MinimumLength = 2, ErrorMessage = "Product name must be between 2 and 100 characters.")]
    public string ProductName { get; set; } = "";

    // [Range(1, 100, ErrorMessage = "Quantity must be between 1 and 100.")]
    public int Quantity { get; set; }

    // [Required(ErrorMessage = "Email is required.")]
    // [EmailAddress(ErrorMessage = "A valid email address is required.")]
    public string Email { get; set; } = "";

    // [StringLength(500, ErrorMessage = "Notes cannot exceed 500 characters.")]
    public string? Notes { get; set; }
}

/// <summary>
/// Entity stored in SQLite. Used by both controller and minimal API endpoints.
/// </summary>
public class Order
{
    public int Id { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public string Email { get; set; } = "";
    public string? Notes { get; set; }
    public string UserId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "Pending";
}

/// <summary>
/// DTO for API responses — hides internal entity details.
/// </summary>
public class OrderResponse
{
    public int Id { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public string Email { get; set; } = "";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "Pending";

    public static OrderResponse FromEntity(Order order) => new()
    {
        Id = order.Id,
        ProductName = order.ProductName,
        Quantity = order.Quantity,
        Email = order.Email,
        Notes = order.Notes,
        CreatedAt = order.CreatedAt,
        Status = order.Status
    };
}


