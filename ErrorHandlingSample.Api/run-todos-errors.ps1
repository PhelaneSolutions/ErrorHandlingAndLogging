#!/usr/bin/env pwsh
<#
Runs a sequence of requests against the TodosController and related sample endpoints
to produce NotFound/Validation errors and prints responses. Also scans the app logs
for logged ProblemDetails payloads.

Usage:
  ./run-todos-errors.ps1                # defaults to http://localhost:5010
  ./run-todos-errors.ps1 -BaseUrl http://localhost:5000
#>

[param(
    [string]$BaseUrl = 'http://localhost:5010',
    [string]$LogDir = 'ErrorHandlingSample.Api\logs'
)]

Write-Output "Running Todos error sequence against $BaseUrl"

$client = New-Object System.Net.Http.HttpClient
function Show-Response($res) {
    if ($null -eq $res) { Write-Output "<no response>"; return }
    Write-Output "Status: $($res.StatusCode)"
    $body = $res.Content.ReadAsStringAsync().Result
    if ($body) { Write-Output "Body:`n$body" }
}

# 1) GET missing todo -> NotFound
Write-Output "`n--- GET $BaseUrl/api/todos/9999 ---"
try { $res = $client.GetAsync("$BaseUrl/api/todos/9999").Result; Show-Response $res } catch { Write-Output "Request failed: $_" }

# 2) PUT missing todo -> NotFound
Write-Output "`n--- PUT $BaseUrl/api/todos/9999 ---"
$putBody = '{"title":"x","description":"y","isComplete":false}'
$sc = New-Object System.Net.Http.StringContent($putBody,[System.Text.Encoding]::UTF8,'application/json')
try { $res = $client.PutAsync("$BaseUrl/api/todos/9999", $sc).Result; Show-Response $res } catch { Write-Output "PUT failed: $_" }

# 3) DELETE missing todo -> NotFound
Write-Output "`n--- DELETE $BaseUrl/api/todos/9999 ---"
try { $res = $client.DeleteAsync("$BaseUrl/api/todos/9999").Result; Show-Response $res } catch { Write-Output "DELETE failed: $_" }

# 4) Trigger ValidationException via sample controller
Write-Output "`n--- GET $BaseUrl/api/sample/validation ---"
try { $res = $client.GetAsync("$BaseUrl/api/sample/validation").Result; Show-Response $res } catch { Write-Output "Request failed: $_" }

# 5) Create a todo then delete twice to cause NotFound on second delete
Write-Output "`n--- POST $BaseUrl/api/todos (create) ---"
$body = '{"title":"Temp","description":"x","isComplete":false}'
$sc2 = New-Object System.Net.Http.StringContent($body,[System.Text.Encoding]::UTF8,'application/json')
$id = $null
try {
    $res = $client.PostAsync("$BaseUrl/api/todos", $sc2).Result
    Show-Response $res
    $b = $res.Content.ReadAsStringAsync().Result
    if ($b) {
        try { $obj = $b | ConvertFrom-Json -ErrorAction Stop; $id = $obj.id; if (-not $id) { $id = $obj.Id } } catch { }
    }
} catch { Write-Output "POST failed: $_" }

if ($id) {
    Write-Output "`n--- DELETE $BaseUrl/api/todos/$id (first delete) ---"
    try { $res = $client.DeleteAsync("$BaseUrl/api/todos/$id").Result; Show-Response $res } catch { Write-Output "DELETE failed: $_" }

    Write-Output "`n--- DELETE $BaseUrl/api/todos/$id (second delete -> NotFound) ---"
    try { $res = $client.DeleteAsync("$BaseUrl/api/todos/$id").Result; Show-Response $res } catch { Write-Output "Second DELETE failed: $_" }
}

# 6) Scan logs for ProblemDetails payload entries mentioning todos/NotFound
Write-Output "`nSearching logs for ProblemDetails payload entries mentioning /api/todos or NotFound..."
if (-Not (Test-Path $LogDir)) { Write-Output "Log directory not found: $LogDir"; exit 0 }
Get-ChildItem -Path "$LogDir\*.txt" | ForEach-Object {
    Write-Output "`n-- $($_.Name) --"
    Select-String -Path $_.FullName -Pattern '/api/todos','NotFound','Returning ProblemDetails payload','ProblemDetails' -SimpleMatch | ForEach-Object { $_.Line }
}
