param(
  [string]$SteamVRPath
)

$ErrorActionPreference = 'Stop'

function Get-SteamVRPath([string]$RequestedPath) {
  if (-not [string]::IsNullOrWhiteSpace($RequestedPath)) { return $RequestedPath }
  $steamRoot = (Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction SilentlyContinue).SteamPath
  if ([string]::IsNullOrWhiteSpace($steamRoot)) { $steamRoot = 'C:\Program Files (x86)\Steam' }
  return Join-Path $steamRoot 'steamapps\common\SteamVR'
}

try {
  $driverRoot = Split-Path -Parent $PSScriptRoot
  $manifestPath = Join-Path $driverRoot 'driver.vrdrivermanifest'
  $runtimePath = Get-SteamVRPath $SteamVRPath
  $registrar = Join-Path $runtimePath 'bin\win64\vrpathreg.exe'
  if (!(Test-Path -LiteralPath $manifestPath)) { throw "Driver package is incomplete: $manifestPath" }
  if (!(Test-Path -LiteralPath $registrar)) { throw "SteamVR vrpathreg.exe not found under: $runtimePath" }

  $driverName = [string](Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json).name
  if ([string]::IsNullOrWhiteSpace($driverName)) { throw "Driver name is missing from: $manifestPath" }
  $output = @(& $registrar show 2>&1)
  if ($LASTEXITCODE -ne 0) { throw "Could not read SteamVR driver registrations (exit code $LASTEXITCODE)." }
  $paths = @($output | ForEach-Object {
    if ([string]$_ -match '^\s*(?<name>[^:]+?)\s*:\s*(?<path>[A-Za-z]:\\.*)\s*$' -and $Matches.name.Trim() -ceq $driverName) {
      $Matches.path.Trim()
    }
  } | Select-Object -Unique)

  foreach ($path in $paths) {
    Write-Host "Removing registration: $path"
    & $registrar removedriver $path
    if ($LASTEXITCODE -ne 0) { throw "SteamVR driver removal failed for '$path' (exit code $LASTEXITCODE)." }
  }
  if ($paths.Count -eq 0) { Write-Host 'No registration for this driver was found.' }
  else { Write-Host 'All registrations for this driver were removed. Restart SteamVR to unload it.' }
  exit 0
}
catch {
  Write-Error $_
  exit 1
}
