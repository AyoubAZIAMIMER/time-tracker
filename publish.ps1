# Publishes a self-contained, single-file TimeTracker.exe you can copy anywhere.
# Output: publish\TimeTracker.exe  (no .NET install needed on the target machine)
$ErrorActionPreference = 'Stop'
$env:PATH = "$env:USERPROFILE\.dotnet;$env:PATH"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_NOLOGO = "1"

$out = "$PSScriptRoot\publish"
dotnet publish "$PSScriptRoot\src\TimeTracker.App\TimeTracker.App.csproj" `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=none `
    -o $out

# Keep only the exe in the publish folder (drop leftover pdb/config).
Get-ChildItem $out -Exclude "TimeTracker.exe" | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue

$mb = "{0:N0}" -f ((Get-Item "$out\TimeTracker.exe").Length / 1MB)
Write-Host "Published to $out\TimeTracker.exe ($mb MB)" -ForegroundColor Green
