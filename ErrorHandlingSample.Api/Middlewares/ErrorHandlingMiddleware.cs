using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using ErrorHandlingSample.Api.Services;

namespace ErrorHandlingSample.Api.Middlewares;

public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;
    private readonly IExceptionToProblemDetailsMapper _mapper;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger, IExceptionToProblemDetailsMapper mapper)
    {
        _next = next;
        _logger = logger;
        _mapper = mapper;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var traceId = context.TraceIdentifier;
            _logger.LogError(ex, "Unhandled exception (TraceId={TraceId}) while processing request {Method} {Path}", traceId, context.Request?.Method, context.Request?.Path);

            var problem = _mapper.Map(ex, context);
            // include a lightweight trace id for correlation in the response
            problem.Extensions["traceId"] = traceId;

            // ensure ProblemDetails has a status
            var status = problem.Status ?? StatusCodes.Status500InternalServerError;

            // If the response has already started we can't write the problem payload.
            if (context.Response.HasStarted)
            {
                _logger.LogWarning("Response has already started, cannot write error response (TraceId={TraceId}).", traceId);
                return;
            }

            context.Response.ContentType = "application/problem+json";
            context.Response.StatusCode = status;

            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = false };
            var payload = JsonSerializer.Serialize(problem, problem.GetType(), options);

            // Log the payload so it's available in file/centralized logs for support/diagnosis
            _logger.LogError("Returning ProblemDetails payload (TraceId={TraceId}): {ProblemPayload}", traceId, payload);

            await context.Response.WriteAsync(payload);
        }
    }
}
