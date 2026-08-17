# Builds and launches TimeTracker.
# The .NET 8 SDK lives in %USERPROFILE%\.dotnet (user-local, not on PATH).
$ErrorActionPreference = 'Stop'
$env:PATH = "$env:USERPROFILE\.dotnet;$env:PATH"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"

$config = if ($args.Count -gt 0) { $args[0] } else { 'Debug' }

Write-Host "Building TimeTracker ($config)..." -ForegroundColor Cyan
dotnet build "$PSScriptRoot\src\TimeTracker.App\TimeTracker.App.csproj" -c $config -v minimal

Write-Host "Launching..." -ForegroundColor Cyan
dotnet run --project "$PSScriptRoot\src\TimeTracker.App\TimeTracker.App.csproj" -c $config
