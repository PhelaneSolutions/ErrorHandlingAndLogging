#!/usr/bin/env pwsh
# Starts the API with ASPNETCORE_ENVIRONMENT=Development on localhost:5010
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project ErrorHandlingSample.Api --urls http://localhost:5010