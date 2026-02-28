# Race Condition Demo Runner
# This script runs 1 CommandSender and 3 Worker instances

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Database Race Condition Demo" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Build both projects first
Write-Host "Building projects..." -ForegroundColor Yellow
dotnet build CommandSender/CommandSender.csproj --configuration Release --nologo --verbosity quiet
dotnet build Worker/Worker.csproj --configuration Release --nologo --verbosity quiet

if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed! Please fix compilation errors first." -ForegroundColor Red
    exit 1
}

Write-Host "Build successful!" -ForegroundColor Green
Write-Host ""

# Start 3 Worker instances in separate windows FIRST
Write-Host "Starting Worker 1..." -ForegroundColor Yellow
Start-Process pwsh -ArgumentList "-NoExit", "-Command", "cd '$PSScriptRoot'; dotnet run --project Worker/Worker.csproj --configuration Release -- Worker-1"

Start-Sleep -Milliseconds 500

Write-Host "Starting Worker 2..." -ForegroundColor Yellow
Start-Process pwsh -ArgumentList "-NoExit", "-Command", "cd '$PSScriptRoot'; dotnet run --project Worker/Worker.csproj --configuration Release -- Worker-2"

Start-Sleep -Milliseconds 500

Write-Host "Starting Worker 3..." -ForegroundColor Yellow
Start-Process pwsh -ArgumentList "-NoExit", "-Command", "cd '$PSScriptRoot'; dotnet run --project Worker/Worker.csproj --configuration Release -- Worker-3"

# Wait a bit for workers to initialize
Start-Sleep -Seconds 2

# Start CommandSender LAST - it will trigger the workers
Write-Host "Starting CommandSender..." -ForegroundColor Yellow
Start-Process pwsh -ArgumentList "-NoExit", "-Command", "cd '$PSScriptRoot'; dotnet run --project CommandSender/CommandSender.csproj --configuration Release"

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "All applications started!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "?? Demo Flow:" -ForegroundColor Cyan
Write-Host "1. Workers are waiting for commands..." -ForegroundColor White
Write-Host "2. CommandSender will initialize DB and send 500 commands" -ForegroundColor White
Write-Host "3. All workers will start processing AT THE SAME TIME" -ForegroundColor White
Write-Host "4. Watch for RACE CONDITION in the worker windows!" -ForegroundColor White
Write-Host ""
Write-Host "Expected result: 125250 (sum of 1..500)" -ForegroundColor Yellow
Write-Host "Race condition = Wrong result!" -ForegroundColor Red
Write-Host ""
