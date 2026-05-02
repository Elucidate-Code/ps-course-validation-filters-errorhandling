using ErrorHandlingDemo.Server.Data;
using ErrorHandlingDemo.Server.Endpoints;
using ErrorHandlingDemo.Server.Models;
using ErrorHandlingDemo.Server.Filters;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
// Force Production environment so ASP.NET Core does NOT expose developer exception pages
// or error details by default — intentional for the exception handling demos.
builder.Environment.EnvironmentName = "Production";
// ========================================================================================
// SERVICES
// ========================================================================================
//builder.Logging.ClearProviders(); // removes default logging — Console added back below for pipeline output
//builder.Logging.AddConsole();

var aiConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
if (!string.IsNullOrWhiteSpace(aiConnectionString))
    builder.Services.AddApplicationInsightsTelemetry();

builder.Services.AddScoped<LoggingActionFilter>();
builder.Services.AddScoped<LoggingResourceFilter>();
// ---- M3C05: Uncomment to register ApiExceptionFilter ----
// builder.Services.AddScoped<ApiExceptionFilter>();
// ---- M3C08: Uncomment to register OrderOwnershipFilter for DI ----
// builder.Services.AddScoped<OrderOwnershipFilter>();
builder.Services.AddControllers(options =>
{
    //options.Filters.AddService<LoggingResourceFilter>();
    //options.Filters.AddService<LoggingActionFilter>();
    // ---- M3C05: Uncomment to add ApiExceptionFilter globally ----
    //options.Filters.AddService<ApiExceptionFilter>();
});

// ---- M2C08: Uncomment to customize the validation failure response format ----
/*
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var logger = context.HttpContext.RequestServices
            .GetRequiredService<ILogger<Program>>();
        var errors = string.Join("; ", context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .SelectMany(e => e.Value!.Errors.Select(err => $"{e.Key}: {err.ErrorMessage}")));
        logger.LogWarning("Validation failed. User: {User}, Path: {Path}, Errors: {Errors}",
            context.HttpContext.User.Identity?.Name ?? "anonymous",
            context.HttpContext.Request.Path,
            errors);

        var problemDetails = new ValidationProblemDetails(context.ModelState)
        {
            Type = "https://api.globomantics.com/errors/validation-failed",
            Title = "Validation Failed",
            Status = StatusCodes.Status400BadRequest,
            Instance = context.HttpContext.Request.Path
        };
        problemDetails.Extensions["correlationId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
        problemDetails.Extensions["timestamp"] = DateTime.UtcNow;
        problemDetails.Extensions["documentation"] = "https://api.globomantics.com/docs/validation";
        return new BadRequestObjectResult(problemDetails);
    };
});
*/

// ---- M2C05: Uncomment to enable automatic validation for minimal APIs ----
// builder.Services.AddValidation();

builder.Services.AddProblemDetails();
// ---- M4C03: Uncomment to add traceId and timestamp to all problem details responses ----
/*
builder.Services.Configure<ProblemDetailsOptions>(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
        context.ProblemDetails.Extensions["timestamp"] = DateTime.UtcNow;

        if (context.ProblemDetails is HttpValidationProblemDetails hvpd)
        {
            hvpd.Type = "https://api.globomantics.com/errors/validation-failed";
            hvpd.Title = "Validation Failed";
            hvpd.Extensions["documentation"] = "https://api.globomantics.com/docs/validation";
        }
    };
});
*/

// ---- M4C02: Uncomment to demo DomainExceptionHandler (domain exceptions → structured status codes) ----
//builder.Services.AddExceptionHandler<ErrorHandlingDemo.Server.Exceptions.DomainExceptionHandler>();

// ---- M4C04 Demo 5: Register cancellation guard BEFORE catch-all handler ----
//builder.Services.AddExceptionHandler<ErrorHandlingDemo.Server.Exceptions.CancelledRequestHandler>();

// ---- M4C04 Demo 6: Register catch-all exception handler (logs all unhandled exceptions) ----
//builder.Services.AddExceptionHandler<ErrorHandlingDemo.Server.Exceptions.CatchAllExceptionHandler>();

// --- Authentication (demo cookie auth for user switching) ---
builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options =>
    {
        options.Cookie.Name = ".AspNetCore.Cookies";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.None;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = 403;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

// --- Database (in-memory SQLite for demos) ---
builder.Services.AddSingleton<Microsoft.Data.Sqlite.SqliteConnection>(sp =>
{
    var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
    connection.Open();
    return connection;
});

builder.Services.AddDbContext<GlobomanticsDbContext>((sp, options) =>
{
    var connection = sp.GetRequiredService<Microsoft.Data.Sqlite.SqliteConnection>();
    options.UseSqlite(connection);
});

var app = builder.Build();

// --- Seed demo data ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GlobomanticsDbContext>();
    db.Database.EnsureCreated();
    SeedDemoOrders(db);
}

// Middleware pipeline

// ---- M4C04: Uncomment to add centralized exception handling ----
// app.UseExceptionHandler();
// app.UseStatusCodePages();

// --- M4C04: Naive handler — DON'T do this in production ---
// Uncomment this INSTEAD of the above to demonstrate the exception.Message leak.
// Then replace with the parameterless UseExceptionHandler() above.
/*
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandler = async context =>
    {
        var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Title = "Internal Server Error",
            Status = 500,
            Detail = exception?.Message  // <-- THE MISTAKE: leaks secrets
        });
    }
});*/


// Note: environment is forced to Production above, so IsDevelopment() is always false.
// UseWebAssemblyDebugging() is only meaningful when running under a Blazor DevServer profile.
app.UseWebAssemblyDebugging();
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.UseHttpsRedirection();
                                 
app.Use(async (context, next) =>
{

        PipelineDepth.Reset();
        Console.WriteLine($"--------------- New request! --------------- ");
        PipelineDepth.Enter();
        Console.WriteLine($"{PipelineDepth.Indent}[BeforeAuthMiddleware] >>> " +
            $"Entering: {context.Request.Method} {context.Request.Path}");
        Console.WriteLine($"{PipelineDepth.Indent}[BeforeAuthMiddleware]     " +
            $"User.IsAuthenticated = {context.User?.Identity?.IsAuthenticated}");

        await next();

        Console.WriteLine($"{PipelineDepth.Indent}[BeforeAuthMiddleware] <<< " +
            $"Leaving: {context.Response.StatusCode} ");
        Console.WriteLine($"{PipelineDepth.Indent}[BeforeAuthMiddleware]     " +
        $"User.IsAuthenticated = {context.User?.Identity?.IsAuthenticated}");
    PipelineDepth.Leave();
});


/*
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        Console.WriteLine($"[Short-Circuit] Blocked: {context.Request.Method} " +
            $"{context.Request.Path} -> 503");
        context.Response.StatusCode = 503;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new
        {
            type = "https://api.globomantics.com/errors/maintenance",
            title = "Service Unavailable",
            status = 503,
            detail = "Globomantics API is under maintenance."
        });
        return; // <-- next() is never called. Everything downstream is skipped.
    }
    await next();
});*/
app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
        PipelineDepth.Enter();
        var identity = context.User?.Identity;
        var email = context.User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        Console.WriteLine($"{PipelineDepth.Indent}[AfterAuthMiddleware] >>> " +
            $"Entering: {context.Request.Method} {context.Request.Path}");
        Console.WriteLine($"{PipelineDepth.Indent}[AfterAuthMiddleware]     " +
            $"User.IsAuthenticated = {identity?.IsAuthenticated}");
        Console.WriteLine($"{PipelineDepth.Indent}[AfterAuthMiddleware]     " +
            $"User: {identity?.Name ?? "(anonymous)"} ({email ?? "no email"})");

        await next();

        Console.WriteLine($"{PipelineDepth.Indent}[AfterAuthMiddleware] <<< " +
            $"Leaving: {context.Response.StatusCode}");
        PipelineDepth.Leave();
});

// --- Map endpoints ---
app.MapControllers();
app.MapMinimalOrderEndpoints();
app.MapFallbackToFile("index.html");

app.Run();

// ========================================================================================
// SEED DATA
// ========================================================================================

void SeedDemoOrders(GlobomanticsDbContext db)
{
    if (db.Orders.Any()) return;

    var random = new Random(42); // Fixed seed for reproducible demo data
    var baseDate = DateTime.Now.AddDays(-30);

    var sampleNotes = new[]
    {
        "Rush delivery requested", "Standard shipping", "Gift wrap please",
        "Leave at reception", "Call before delivery", null, null, null
    };

    var statuses = new[] { "Pending", "Processing", "Shipped", "Delivered", "Completed" };

    foreach (var user in DemoData.Users)
    {
        var orderCount = random.Next(3, 6);
        for (int i = 0; i < orderCount; i++)
        {
            var product = DemoData.Products[random.Next(DemoData.Products.Count)];
            var daysAgo = random.Next(1, 30);

            var order = new Order
            {
                ProductName = product.Name,
                Quantity = random.Next(1, 10),
                Email = user.Email,
                Notes = sampleNotes[random.Next(sampleNotes.Length)],
                UserId = user.Email,
                CreatedAt = baseDate.AddDays(daysAgo).AddHours(random.Next(8, 18)),
                Status = statuses[random.Next(statuses.Length)]
            };

            db.Orders.Add(order);
        }
    }

    db.SaveChanges();
    Console.WriteLine($">>> Seeded {db.Orders.Count()} demo orders for {DemoData.Users.Count} users <<<");
}

