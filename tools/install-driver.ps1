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

function Normalize-Path([string]$Path) {
  return [IO.Path]::GetFullPath($Path).TrimEnd([char[]]@('\', '/'))
}

function Get-RegisteredDrivers([string]$Registrar) {
  $output = @(& $Registrar show 2>&1)
  if ($LASTEXITCODE -ne 0) { throw "Could not read SteamVR driver registrations (exit code $LASTEXITCODE)." }
  foreach ($line in $output) {
    if ([string]$line -match '^\s*(?<name>[^:]+?)\s*:\s*(?<path>[A-Za-z]:\\.*)\s*$') {
      [pscustomobject]@{ Name = $Matches.name.Trim(); Path = $Matches.path.Trim() }
    }
  }
}

try {
  $driverRoot = Normalize-Path (Split-Path -Parent $PSScriptRoot)
  $manifestPath = Join-Path $driverRoot 'driver.vrdrivermanifest'
  $runtimePath = Get-SteamVRPath $SteamVRPath
  $registrar = Join-Path $runtimePath 'bin\win64\vrpathreg.exe'
  if (!(Test-Path -LiteralPath $manifestPath)) { throw "Driver package is incomplete: $manifestPath" }
  if (!(Test-Path -LiteralPath $registrar)) { throw "SteamVR vrpathreg.exe not found under: $runtimePath" }

  $driverName = [string](Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json).name
  if ([string]::IsNullOrWhiteSpace($driverName)) { throw "Driver name is missing from: $manifestPath" }
  $registered = @(Get-RegisteredDrivers $registrar | Where-Object { $_.Name -ceq $driverName })
  $sameRoot = @($registered | Where-Object { (Normalize-Path $_.Path) -ieq $driverRoot })

  foreach ($entry in $registered | Where-Object { (Normalize-Path $_.Path) -ine $driverRoot }) {
    Write-Host "Removing outdated registration: $($entry.Path)"
    & $registrar removedriver $entry.Path
    if ($LASTEXITCODE -ne 0) { throw "Could not remove outdated registration '$($entry.Path)' (exit code $LASTEXITCODE)." }
  }

  if ($sameRoot.Count -gt 1) {
    Write-Host "Refreshing duplicate registrations for: $driverRoot"
    & $registrar removedriver $driverRoot
    if ($LASTEXITCODE -ne 0) { throw "Could not refresh duplicate registration (exit code $LASTEXITCODE)." }
    $sameRoot = @()
  }
  if ($sameRoot.Count -eq 0) {
    & $registrar adddriver $driverRoot
    if ($LASTEXITCODE -ne 0) { throw "SteamVR driver registration failed (exit code $LASTEXITCODE)." }
  }
  Write-Host 'Driver registered. Outdated copies of this driver were removed. Restart SteamVR to load the selected copy.'
  exit 0
}
catch {
  Write-Error $_
  exit 1
}
