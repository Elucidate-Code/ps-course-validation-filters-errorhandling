# Globomantics Order Management — Course Demo App

This is the companion demo application for the Pluralsight course
**"Implementing Validation, Filters, and Error Handling in ASP.NET Core"** available at https://www.pluralsight.com/courses/implementing-validation-filters-error-handling-asp-dot-net-core-10-web-apis 

It is a Blazor WebAssembly + ASP.NET Core 10 app that starts in a deliberately incomplete
state. You progressively enable features by uncommenting code as each module of the course
progresses.

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (10.0.100 or later)
- A terminal (PowerShell, bash, or the VS Code integrated terminal)

---

## Running the App

```powershell
cd Server
dotnet run
```

Then open your browser at **http://localhost:5035**

> The app runs on HTTP by default. No certificate setup required.

---

## Project Structure

```
ErrorDemo/
├── Client/                     # Blazor WebAssembly frontend
│   ├── Layout/                 # NavMenu, MainLayout
│   ├── Pages/
│   │   ├── Home.razor          # Dashboard
│   │   ├── Orders/             # Place Order, Order History
│   │   └── Errors/             # Validation Errors, Server Errors, All Error Codes
│   └── Services/               # UserService, ProductService
├── Server/                     # ASP.NET Core Web API (hosts the Blazor app)
│   ├── Controllers/            # OrdersController, ErrorsController, ErrorTestController, ...
│   ├── Endpoints/              # MinimalOrderEndpoints (Minimal API style)
│   ├── Filters/                # Action filters, resource filters, endpoint filters
│   ├── Exceptions/             # IExceptionHandler implementations, LogSanitizer
│   ├── Models/                 # CreateOrderDto, Order, OrderResponse
│   └── Program.cs              # Services + middleware pipeline (main focus of course)
├── Tests/                      # xUnit tests (DomainExceptionFilter)
├── Generate-ObservabilityTraffic.ps1
└── ErrorHandlingDemo.sln
```

---

## Start-of-Course State

The app starts with most safety and reliability features **commented out** — it accepts
any data, leaks error details, and has no structured exception handling. This is
intentional. As you work through the course you uncomment code to add each layer.

Look for comments like these throughout `Program.cs`, `OrderModels.cs`, and the filter
and endpoint files:

```csharp
// ---- M2C03: Uncomment to enable server-side validation via data annotations ----
// ---- M3C05: Uncomment to register ApiExceptionFilter ----
// ---- M4C04: Uncomment to add centralized exception handling ----
```

You can also hit `GET /api/config` at any time for a summary of what to uncomment and when.

---

## Demo Users

The app uses cookie-based authentication with pre-seeded users. Switch between them using
the user selector in the top-right corner of the UI.

| Name | Email |
|------|-------|
| Sarah Johnson | sarah.johnson@globomantics.com |
| Michael Williams | michael.williams@globomantics.com |
| Emily Brown | emily.brown@globomantics.com |

No passwords — select a user from the dropdown in the top bar to switch context.

---

## Both API Styles

The app exposes every order endpoint twice:

| Style | Base path |
|-------|-----------|
| Controller-based | `/api/orders` |
| Minimal APIs | `/api/minimal/orders` |

The Place Order page has two submit buttons — one for each style — so you can compare their behavior side by side.
Filters and exception handlers demonstrated in the course are applied to both.

---

## Notable Files

| File | Purpose |
|------|---------|
| `Server/Program.cs` | Service registration + middleware pipeline — most course edits happen here |
| `Server/Models/OrderModels.cs` | `CreateOrderDto` — add data annotations here in Module 2 |
| `Server/Controllers/ErrorsController.cs` | Endpoints that throw real exceptions (for exception handling demos) |
| `Server/Controllers/ErrorTestController.cs` | Endpoints for every HTTP status code (used by the "All Error Codes" UI page) |
| `Server/Exceptions/LogSanitizer.cs` | Regex-based credential scrubbing (Module 4 demo) |
| `Generate-ObservabilityTraffic.ps1` | Sends synthetic traffic to generate Application Insights data (Module 5) |

---

## Note on the Database Connection String

`appsettings.json` contains a `ConnectionStrings.GlobomanticsDb` entry that looks like a
real production SQL Server connection string — complete with a username and password. This
string is **never used at runtime**. The app runs entirely on an in-memory SQLite database.

The connection string exists as a deliberate course prop: in `ErrorsController.cs`, one
endpoint reads it from configuration and throws an exception whose message includes the
full connection string. This demonstrates how unhandled exceptions can leak secrets into
HTTP responses — one of the key problems that structured exception handling solves.

---

## Running the Tests

```powershell
cd Tests
dotnet test
```
