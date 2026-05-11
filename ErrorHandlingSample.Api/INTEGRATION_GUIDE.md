# Integration Guide: Centralized Error Handling

This guide explains how to integrate the error handling solution from this sample into an existing ASP.NET Core Web API project.

## What This Solution Adds

The solution adds:

- A custom `ErrorHandlingMiddleware` that catches unhandled exceptions.
- An `IExceptionToProblemDetailsMapper` service that converts exceptions into RFC 7807 `ProblemDetails` responses.
- Optional custom exception types such as `NotFoundException`, `ValidationException`, and `ConflictException`.
- Serilog-based structured logging with a `traceId` correlation value.
- Production-safe error responses that avoid exposing sensitive exception details.

## Step 1: Install Required NuGet Packages

If your existing project does not already use Serilog, add these packages:

```powershell
dotnet add package Serilog.AspNetCore
dotnet add package Serilog.Sinks.File
dotnet add package Serilog.Settings.Configuration
```

If your project already has a logging setup, you can keep it and only integrate the middleware and mapper.

## Step 2: Copy the Error Handling Files

Copy these folders and files into your existing API project:

```text
Middlewares/ErrorHandlingMiddleware.cs
Services/ExceptionToProblemDetailsMapper.cs
Exceptions/BadRequestException.cs
Exceptions/ConflictException.cs
Exceptions/ForbiddenException.cs
Exceptions/NotFoundException.cs
Exceptions/TooManyRequestsException.cs
Exceptions/UnauthorizedException.cs
Exceptions/ValidationException.cs
```

You can skip exception files you do not need, but remove or update their mappings in `ExceptionToProblemDetailsMapper.cs` if you do.

## Step 3: Update Namespaces

After copying the files, update their namespaces to match your project.

For example, change:

```csharp
namespace ErrorHandlingSample.Api.Middlewares;
```

to:

```csharp
namespace YourProject.Api.Middlewares;
```

Do the same for:

- `YourProject.Api.Services`
- `YourProject.Api.Exceptions`

Also update any `using ErrorHandlingSample.Api...` statements so they point to your project namespaces.

## Step 4: Register the Mapper in Dependency Injection

Open your existing `Program.cs` and register the exception mapper before `builder.Build()`:

```csharp
builder.Services.AddSingleton<IExceptionToProblemDetailsMapper, ExceptionToProblemDetailsMapper>();
```

Make sure `Program.cs` imports the services namespace:

```csharp
using YourProject.Api.Services;
```

## Step 5: Add the Middleware to the Request Pipeline

In `Program.cs`, add the middleware immediately after `var app = builder.Build();` and before endpoint mapping.

```csharp
var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();

app.MapControllers();

app.Run();
```

Add the middleware namespace:

```csharp
using YourProject.Api.Middlewares;
```

Place this middleware early in the pipeline so it can catch exceptions from controllers and later middleware.

## Step 6: Configure Serilog

If your project already uses Serilog, merge the settings below into your existing `appsettings.json`.

```json
{
  "Serilog": {
    "Using": [ "Serilog.Sinks.File" ],
    "MinimumLevel": "Information",
    "WriteTo": [
      {
        "Name": "File",
        "Args": {
          "path": "logs/log-.txt",
          "rollingInterval": "Day",
          "outputTemplate": "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level}] {Message:lj}{NewLine}{Exception}"
        }
      }
    ],
    "Enrich": [ "FromLogContext" ]
  }
}
```

Then configure Serilog in `Program.cs` before registering services:

```csharp
using Serilog;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();
```

If your existing project uses another logging provider, the middleware will still work because it depends on `ILogger<ErrorHandlingMiddleware>`.

## Step 7: Throw Domain Exceptions from Your Application

Replace repeated controller-level `try/catch` blocks with clear domain exceptions.

Example:

```csharp
var item = repository.Get(id);

if (item == null)
{
    throw new NotFoundException($"Item {id} was not found");
}

return Ok(item);
```

Validation example:

```csharp
throw new ValidationException(new Dictionary<string, string[]>
{
    ["Name"] = new[] { "Name is required" },
    ["Email"] = new[] { "Email is invalid" }
});
```

The middleware will convert these exceptions into consistent JSON responses.

## Step 8: Customize Exception Mapping

Open `Services/ExceptionToProblemDetailsMapper.cs` and adjust mappings for your application.

Common mappings:

```text
ValidationException       -> 400 Bad Request
BadRequestException       -> 400 Bad Request
UnauthorizedException     -> 401 Unauthorized
ForbiddenException        -> 403 Forbidden
NotFoundException         -> 404 Not Found
ConflictException         -> 409 Conflict
TooManyRequestsException  -> 429 Too Many Requests
Unhandled Exception       -> 500 Internal Server Error
```

Add new exception mappings when your application has specific error cases.

Example:

```csharp
if (ex is PaymentDeclinedException pde)
{
    return new ProblemDetails
    {
        Title = "Payment declined",
        Status = StatusCodes.Status402PaymentRequired,
        Detail = includeDetails ? pde.Message : null
    };
}
```

## Step 9: Confirm Development and Production Behavior

The mapper checks the hosting environment:

```csharp
var includeDetails = context?.RequestServices?.GetService<IWebHostEnvironment>()?.IsDevelopment() == true;
```

In `Development`, responses include exception details to speed up debugging.

In non-development environments, responses hide sensitive details and include a `traceId` that can be matched to logs.

Example production response:

```json
{
  "title": "An unexpected error occurred",
  "status": 500,
  "detail": "An internal server error occurred.",
  "traceId": "0HNLATFFJF73R:00000001"
}
```

## Step 10: Test the Integration

Add a temporary test endpoint to one of your controllers:

```csharp
[HttpGet("test-error")]
public IActionResult TestError()
{
    throw new InvalidOperationException("Test exception");
}
```

Run your API:

```powershell
dotnet run
```

Call the endpoint:

```powershell
Invoke-RestMethod http://localhost:5000/api/sample/test-error
```

Confirm that:

- The response has content type `application/problem+json`.
- The response contains `title`, `status`, `detail`, and `traceId`.
- The log file contains the full exception and matching `traceId`.
- Production responses do not expose stack traces or sensitive exception details.

## Step 11: Remove Temporary Test Code

After testing, remove the temporary error endpoint.

Keep real application exceptions and mappings in place.

## Optional: Add Azure Application Insights Telemetry

Yes, this solution pairs well with Azure Application Insights. The middleware already adds a `traceId` to error responses and logs, and Application Insights can collect request telemetry, dependency telemetry, exceptions, performance data, and logs in Azure.

Use this when the existing project will run in Azure App Service, Azure Container Apps, AKS, or another Azure-hosted environment.

### Install the Azure Monitor OpenTelemetry Package

```powershell
dotnet add package Azure.Monitor.OpenTelemetry.AspNetCore
```

### Register Azure Monitor Telemetry

In `Program.cs`, add this namespace:

```csharp
using Azure.Monitor.OpenTelemetry.AspNetCore;
```

Then register Azure Monitor before `builder.Build()`:

```csharp
builder.Services.AddOpenTelemetry().UseAzureMonitor();
```

Example placement:

```csharp
builder.Services.AddControllers();
builder.Services.AddSingleton<IExceptionToProblemDetailsMapper, ExceptionToProblemDetailsMapper>();
builder.Services.AddOpenTelemetry().UseAzureMonitor();
```

### Configure the Application Insights Connection String

Create an Application Insights resource in Azure and set the connection string as an environment variable on the hosted app:

```text
APPLICATIONINSIGHTS_CONNECTION_STRING={your_application_insights_connection_string}
```

Do not hard-code the connection string in source code.

For Azure-hosted apps, configure the environment variable in the hosting resource:

- Azure App Service: add it under Application settings.
- Azure Container Apps: add it as an environment variable or secret reference.
- AKS: add it as a Kubernetes secret and expose it to the deployment.
- Infrastructure as Code: add it to your Bicep, Terraform, or deployment template.

### Verify Telemetry

After deployment, confirm that Application Insights receives:

- Request telemetry for API calls.
- Exception telemetry for unhandled exceptions.
- Logs that include the same `traceId` returned in the API error response.
- Dependency telemetry if the API calls databases, queues, HTTP services, or storage.

### Important Hosting Note

If the app is hosted on Azure App Service, auto-instrumentation may also be available from the Azure Portal. For code-first consistency across App Service, Container Apps, and AKS, the OpenTelemetry package approach above is usually the most portable option.

## Minimal Program.cs Example

This is the minimal shape your `Program.cs` should have after integration:

```csharp
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Serilog;
using YourProject.Api.Middlewares;
using YourProject.Api.Services;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers();
builder.Services.AddSingleton<IExceptionToProblemDetailsMapper, ExceptionToProblemDetailsMapper>();
builder.Services.AddOpenTelemetry().UseAzureMonitor();

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();

app.MapControllers();

app.Run();
```

## Integration Checklist

- NuGet packages are installed if using Serilog.
- Middleware, mapper, and exception files are copied.
- Namespaces match the target project.
- `IExceptionToProblemDetailsMapper` is registered in DI.
- `ErrorHandlingMiddleware` is added before `MapControllers()`.
- Logging is configured.
- Controllers throw domain exceptions instead of returning inconsistent error payloads.
- Error responses are tested in Development and Production-like environments.
- Logs include full exception details and the response `traceId`.
- Azure Application Insights telemetry is configured if the API runs in Azure.
