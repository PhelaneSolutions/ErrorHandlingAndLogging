using System.Text.Json;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using ErrorHandlingSample.Api.Middlewares;
using ErrorHandlingSample.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog from appsettings
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Register in-memory todo repository for CRUD demo
builder.Services.AddSingleton<ErrorHandlingSample.Api.Repositories.ITodoRepository, ErrorHandlingSample.Api.Repositories.InMemoryTodoRepository>();

// Add custom error handling mapping
builder.Services.AddSingleton<ErrorHandlingSample.Api.Services.IExceptionToProblemDetailsMapper, ErrorHandlingSample.Api.Services.ExceptionToProblemDetailsMapper>();

// Export request, dependency, log, and exception telemetry to Azure Application Insights.
// Configure APPLICATIONINSIGHTS_CONNECTION_STRING in the Azure hosting resource.
builder.Services.AddOpenTelemetry().UseAzureMonitor();

var app = builder.Build();

// Use middleware
app.UseMiddleware<ErrorHandlingMiddleware>();

app.MapControllers();

app.Run();

public partial class Program { }
