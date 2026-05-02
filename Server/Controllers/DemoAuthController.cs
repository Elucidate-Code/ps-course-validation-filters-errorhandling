using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ErrorHandlingDemo.Server.Controllers;

/// <summary>
/// Fake authentication controller for demo purposes.
/// Issues real auth cookies to make DevTools network requests look realistic.
/// No actual security - just demo scaffolding.
/// </summary>
[ApiController]
[Route("api/demo-auth")]
public class DemoAuthController : ControllerBase
{
    // Fixed GUIDs for consistent demo experience
    private static readonly string TenantId = "72f988bf-86f1-41af-91ab-2d7cd011db47"; // Looks like an Entra tenant
    
    private static readonly Dictionary<string, string> UserObjectIds = new()
    {
        { "sarah.johnson@globomantics.com", "a1b2c3d4-e5f6-7890-abcd-ef1234567890" },
        { "michael.williams@globomantics.com", "b2c3d4e5-f6a7-8901-bcde-f12345678901" },
        { "emily.brown@globomantics.com", "c3d4e5f6-a7b8-9012-cdef-123456789012" }
    };

    [HttpPost("switch-user")]
    public async Task<IActionResult> SwitchUser([FromBody] SwitchUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest("Email is required");
        }

        var objectId = UserObjectIds.GetValueOrDefault(request.Email, Guid.NewGuid().ToString());
        
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, request.Name ?? "Demo User"),
            new Claim(ClaimTypes.Email, request.Email),
            new Claim("preferred_username", request.Email),
            new Claim("oid", objectId), // Object ID - looks Entra-ish
            new Claim("tid", TenantId), // Tenant ID - consistent across users
            new Claim("aud", "api://globomantics-internal-portal"),
            new Claim("iss", $"https://sts.windows.net/{TenantId}/"),
            new Claim(ClaimTypes.Role, request.Email.Contains("admin") ? "Admin" : "User")
        };

        var identity = new ClaimsIdentity(claims, "Cookies");
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync("Cookies", principal, new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        });

        return Ok(new { 
            message = "Signed in", 
            user = request.Name,
            email = request.Email 
        });
    }

    [HttpPost("sign-out")]
    public new async Task<IActionResult> SignOut()
    {
        await HttpContext.SignOutAsync("Cookies");
        return Ok(new { message = "Signed out" });
    }

    [HttpGet("me")]
    public IActionResult GetCurrentUser()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Ok(new { authenticated = false });
        }

        return Ok(new
        {
            authenticated = true,
            name = User.Identity.Name,
            email = User.FindFirst(ClaimTypes.Email)?.Value,
            oid = User.FindFirst("oid")?.Value,
            tid = User.FindFirst("tid")?.Value,
            roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray()
        });
    }
}

public class SwitchUserRequest
{
    public string? Name { get; set; }
    public string Email { get; set; } = "";
}
