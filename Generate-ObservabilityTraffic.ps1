# Generate-ObservabilityTraffic.ps1
# Used in Module 5, Clip 4 — Observability demo.
# Generates a realistic mix of 200s, 400s, and 500s so Application Insights
# has data to display on the Failures blade, metrics chart, and alert rule.
#
# Run with: .\Generate-ObservabilityTraffic.ps1
# App must be running on http://localhost:5035

$baseUrl = "http://localhost:5035"

# ── Step 0: Authenticate ───────────────────────────────────────────────────────
# Gets an auth cookie into $session so order requests are properly authenticated.
# DemoAuthController issues real cookies — no actual security, just demo scaffolding.

Write-Host "Authenticating..." -ForegroundColor Cyan
$authBody = @{
    email = "sarah.johnson@globomantics.com"
    name  = "Sarah Johnson"
} | ConvertTo-Json

Invoke-RestMethod "$baseUrl/api/demo-auth/switch-user" `
    -Method POST `
    -Body $authBody `
    -ContentType "application/json" `
    -SessionVariable session | Out-Null

Write-Host "Authenticated as Sarah Johnson" -ForegroundColor Green

# ── Step 1: Good requests (200) ────────────────────────────────────────────────
Write-Host "`nSending 50 successful GET requests..." -ForegroundColor Cyan

1..50 | ForEach-Object {
    Invoke-RestMethod "$baseUrl/api/orders" `
        -Method GET `
        -WebSession $session | Out-Null
}

Write-Host "Done — 50 x 200 OK" -ForegroundColor Green

# ── Step 2: Validation errors (400) ────────────────────────────────────────────
Write-Host "`nSending 10 invalid POST requests (validation errors)..." -ForegroundColor Cyan

1..10 | ForEach-Object {
    Invoke-RestMethod "$baseUrl/api/orders" `
        -Method POST `
        -Body '{}' `
        -ContentType "application/json" `
        -WebSession $session `
        -SkipHttpErrorCheck | Out-Null
}

Write-Host "Done — 10 x 400 Bad Request" -ForegroundColor Green

# ── Step 3: Server errors (500) ────────────────────────────────────────────────
# ErrorsController has no auth requirement — no session needed.
Write-Host "`nSending 5 server error requests..." -ForegroundColor Cyan

1..5 | ForEach-Object {
    Invoke-RestMethod "$baseUrl/api/errors/throw" `
        -SkipHttpErrorCheck | Out-Null
}

Write-Host "Done — 5 x 500 Internal Server Error" -ForegroundColor Green

Write-Host "`nTraffic generation complete. Switch to Azure Portal — data should appear within ~30 seconds." -ForegroundColor Yellow
