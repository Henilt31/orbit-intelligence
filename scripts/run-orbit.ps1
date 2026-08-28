# Orbit Intelligence — clean launch
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root "src\Orbit.Shell\bin\Release\net8.0-windows\OrbitIntelligence.exe"

Write-Host "Stopping old Orbit processes..."
Get-Process OrbitIntelligence -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

Write-Host "Building..."
dotnet build (Join-Path $root "OrbitIntelligence.sln") -c Release -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Starting Orbit..."
Start-Process $exe
Write-Host ""
Write-Host "Orbit is running."
Write-Host "  Spotlight search : Ctrl+Alt+Space  or  Ctrl+Shift+Space"
Write-Host "  Voice assistant  : Ctrl+Alt+V  or  say Hey Orbit"
Write-Host "  Tray icon        : double-click for search"
