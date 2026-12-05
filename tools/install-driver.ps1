param(
  [string]$SteamVRPath = 'C:\Program Files (x86)\Steam\steamapps\common\SteamVR'
)
$ErrorActionPreference = 'Stop'
$driverRoot = Split-Path -Parent $PSScriptRoot
$manifest = Join-Path $driverRoot 'driver.vrdrivermanifest'
$registrar = Join-Path $SteamVRPath 'bin\win64\vrpathreg.exe'
if (!(Test-Path -LiteralPath $manifest)) { throw "Driver package is incomplete: $manifest" }
if (!(Test-Path -LiteralPath $registrar)) { throw "SteamVR vrpathreg.exe not found under: $SteamVRPath" }
& $registrar adddriver $driverRoot
if ($LASTEXITCODE -ne 0) { throw "SteamVR driver registration failed with exit code $LASTEXITCODE" }
Write-Host 'Driver registered. Restart SteamVR if the devices do not appear.'
