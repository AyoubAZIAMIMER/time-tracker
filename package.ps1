# Builds the portable exe and packages it into a single ZIP you can send to anyone.
# Output: TimeTracker-portable.zip  (on your Desktop)
$ErrorActionPreference = 'Stop'

# 1) Build the self-contained, compressed single-file exe.
& "$PSScriptRoot\publish.ps1"
$exe = "$PSScriptRoot\publish\TimeTracker.exe"

# 2) Stage the exe + a readme for the recipient.
$stage = Join-Path $env:TEMP "TimeTracker-package"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item $exe (Join-Path $stage "TimeTracker.exe")

$readme = @"
TimeTracker - portable app (no installation needed)
===================================================

HOW TO RUN
  Double-click TimeTracker.exe. That's it. No setup, no .NET to install.
  Works on Windows 10 and 11 (64-bit).

FIRST LAUNCH
  * Windows may show a blue box: "Windows protected your PC".
    Click "More info", then "Run anyway".
    (This appears only because the app isn't code-signed - it is safe.)
  * If Windows blocked the file after download, right-click TimeTracker.exe >
    Properties > tick "Unblock" > OK, then run it.

YOUR DATA
  Everything is stored locally on your own PC at:
      %APPDATA%\TimeTracker
  There is no login and nothing is uploaded anywhere.
  Back up or move your data by copying that folder (Settings > Backup now also helps).

Enjoy!
"@
Set-Content -Path (Join-Path $stage "README.txt") -Value $readme -Encoding UTF8

# 3) Zip it to the Desktop.
$zip = Join-Path ([Environment]::GetFolderPath('Desktop')) "TimeTracker-portable.zip"
Remove-Item $zip -Force -ErrorAction SilentlyContinue
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip

$exeMb = "{0:N0}" -f ((Get-Item $exe).Length / 1MB)
$zipMb = "{0:N0}" -f ((Get-Item $zip).Length / 1MB)
Write-Host ""
Write-Host "exe : $exe ($exeMb MB)" -ForegroundColor Green
Write-Host "ZIP : $zip ($zipMb MB)  <- send this" -ForegroundColor Green
