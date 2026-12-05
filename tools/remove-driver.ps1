param(
  [string]$SteamVRPath = 'C:\Program Files (x86)\Steam\steamapps\common\SteamVR'
)
$ErrorActionPreference = 'Stop'
$driverRoot = Split-Path -Parent $PSScriptRoot
$manifest = Join-Path $driverRoot 'driver.vrdrivermanifest'
$registrar = Join-Path $SteamVRPath 'bin\win64\vrpathreg.exe'
if (!(Test-Path -LiteralPath $registrar)) { throw "SteamVR vrpathreg.exe not found under: $SteamVRPath" }
& $registrar removedriver $driverRoot
if ($LASTEXITCODE -ne 0) { throw "SteamVR driver removal failed with exit code $LASTEXITCODE" }
Write-Host 'Driver registration removed. Restart SteamVR to unload it.'
