# Startup Script for School Admin System

Write-Host "Checking for MongoDB..." -ForegroundColor Cyan

# Check if mongod is in PATH or specific location
$mongoPath = "mongod"
if (-not (Get-Command mongod -ErrorAction SilentlyContinue)) {
    $potentialPath = "C:\Program Files\MongoDB\Server\8.2\bin\mongod.exe"
    if (Test-Path $potentialPath) {
        $mongoPath = $potentialPath
        Write-Host "MongoDB executable found at $mongoPath" -ForegroundColor Green
    }
}

# Check Service
$service = Get-Service "MongoDB" -ErrorAction SilentlyContinue
if ($service -and $service.Status -eq 'Running') {
    Write-Host "MongoDB Service is RUNNING." -ForegroundColor Green
}
elseif ($mongoPath -ne "mongod" -or (Get-Command mongod -ErrorAction SilentlyContinue)) {
    Write-Host "MongoDB Service not running. Attempting to start process..." -ForegroundColor Yellow
    Start-Process $mongoPath -ArgumentList "--dbpath C:\data\db" -NoNewWindow
    Start-Sleep -Seconds 5
}
else {
    Write-Host "WARNING: MongoDB not found." -ForegroundColor Red
}

Write-Host "Starting Backend API..." -ForegroundColor Cyan
Set-Location backend

# Run the backend
dotnet run
