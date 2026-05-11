# ErrorHandlingSample.Api

Production-ready minimal .NET 8 Web API demonstrating an Error Handling Middleware as a service, structured logging with Serilog, and Azure Application Insights telemetry.

Quick run:

```powershell
dotnet restore
dotnet run --project src/ErrorHandlingSample.Api/ErrorHandlingSample.Api.csproj
```

Endpoints:
- `GET /api/sample/ok` — returns 200 with JSON
- `GET /api/sample/error` — throws unhandled exception handled by middleware
- `GET /api/sample/result/{id}` — demonstrates Result<T> pattern avoiding try/catch

## Error Handling Strategy

All exceptions are caught by `ErrorHandlingMiddleware` and mapped to `ProblemDetails` (RFC 7807) responses with a `traceId` correlation ID.

### Response Format

**Production Environment** (default):
```json
{
  "title": "An unexpected error occurred",
  "status": 500,
  "detail": "An internal server error occurred.",
  "traceId": "0HNLATFFJF73R:00000001"
}
```
- ✅ No sensitive exception details exposed to client
- ✅ `traceId` lets users reference errors when contacting support
- ✅ Server-side logs contain full exception + stack trace for debugging

**Development Environment** (when `ASPNETCORE_ENVIRONMENT=Development`):
```json
{
  "title": "An unexpected error occurred",
  "status": 500,
  "detail": "This is an example unhandled exception",
  "traceId": "0HNLATFFJF73R:00000001"
}
```
- ✅ Full exception message for fast local debugging

### Running in Development

```powershell
pwsh .\run-dev.ps1
```

This sets `ASPNETCORE_ENVIRONMENT=Development` and starts the server on `http://localhost:5010`.

### Logging

All exceptions are logged to `logs/log-*.txt` with:
- Full stack trace at Error level
- Serialized `ProblemDetails` payload for audit trail
- Correlation ID (`traceId`) for request tracking

Example log entry:
```
[Error] Unhandled exception (TraceId=0HNLATFFJF73R:00000001) while processing request GET /api/sample/error
[Error] Returning ProblemDetails payload (TraceId=0HNLATFFJF73R:00000001): {"title":"An unexpected error occurred","status":500,"detail":"This is an example unhandled exception","traceId":"0HNLATFFJF73R:00000001"}
```

### Azure Application Insights Telemetry

The API is wired for Azure Monitor OpenTelemetry. When hosting in Azure, create an Application Insights resource and configure this environment variable on the hosting resource:

```text
APPLICATIONINSIGHTS_CONNECTION_STRING={your_application_insights_connection_string}
```

Do not commit the connection string to source control.

### Testing Errors

Use the provided test script:

```powershell
pwsh .\ErrorHandlingSample.Api\run-todos-errors.ps1
```

This triggers:
- 404 NotFound on missing resources
- Validation errors
- Unhandled exceptions
- Then scans logs for all ProblemDetails entries
