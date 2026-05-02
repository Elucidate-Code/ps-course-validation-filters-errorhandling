using Microsoft.AspNetCore.Mvc;

namespace ErrorHandlingDemo.Server.Controllers;

/// <summary>
/// Returns info about the demo app state. No runtime toggles —
/// features are enabled by uncommenting code in the relevant files.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ConfigController : ControllerBase
{
    [HttpGet]
    public IActionResult GetConfiguration()
    {
        return Ok(new
        {
            appName = "Globomantics Error Handling Demo",
            version = "2.0 — Commented-code progression",
            instructions = new
            {
                overview = "This app starts in a deliberately 'broken' state. Enable features by uncommenting code as each module progresses.",
                M2C03_Validation = "Uncomment data annotation attributes in Server/Models/OrderModels.cs (CreateOrderDto)",
                M2C05_MinimalApiValidation = "Uncomment builder.Services.AddValidation() in Server/Program.cs",
                M2C08_CustomResponses = "Uncomment ConfigureApiBehaviorOptions block in Server/Program.cs",
                M3C05_Filters = "Uncomment filter registrations in Server/Program.cs",
                M3C08_Ownership = "Uncomment [ServiceFilter] on OrdersController + registration in Program.cs",
                M4C04_ExceptionHandling = "Uncomment app.UseExceptionHandler block in Server/Program.cs"
            }
        });
    }
}
