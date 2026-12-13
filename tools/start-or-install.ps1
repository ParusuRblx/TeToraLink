param(
  [switch]$CheckOnly,
  [switch]$Interactive
)

$ErrorActionPreference = 'Stop'

trap {
  [Console]::Error.WriteLine($_.ToString())
  if ($Interactive) { Read-Host 'Enterキーで閉じる' }
  exit 1
}

function Normalize-Path([string]$Path) {
  return [IO.Path]::GetFullPath($Path).TrimEnd([char[]]@('\', '/'))
}

function Get-SteamVRPath {
  $steamRoot = (Get-ItemProperty -Path 'HKCU:\Software\Valve\Steam' -Name SteamPath -ErrorAction SilentlyContinue).SteamPath
  if ([string]::IsNullOrWhiteSpace($steamRoot)) { $steamRoot = 'C:\Program Files (x86)\Steam' }
  return Join-Path $steamRoot 'steamapps\common\SteamVR'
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

  $driverRoot = Normalize-Path (Split-Path -Parent $PSScriptRoot)
  $manifestPath = Join-Path $driverRoot 'driver.vrdrivermanifest'
  $appPath = Join-Path $PSScriptRoot 'bridge_app.exe'
  if (!(Test-Path -LiteralPath $manifestPath)) { throw "Driver package is incomplete: $manifestPath" }
  if (!(Test-Path -LiteralPath $appPath)) { throw "App executable not found: $appPath" }

  $driverName = [string](Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json).name
  if ([string]::IsNullOrWhiteSpace($driverName)) { throw "Driver name is missing from: $manifestPath" }
  $registrar = Join-Path (Get-SteamVRPath) 'bin\win64\vrpathreg.exe'
  if (!(Test-Path -LiteralPath $registrar)) { throw "SteamVR vrpathreg.exe not found: $registrar" }

  $registered = @(Get-RegisteredDrivers $registrar | Where-Object { $_.Name -ceq $driverName -or $_.Name -ceq 'handtracker_override_bridge' })
  $sameRoot = @($registered | Where-Object { (Normalize-Path $_.Path) -ieq $driverRoot })
  if ($CheckOnly) {
    if ($registered.Count -eq 1 -and $sameRoot.Count -eq 1) { exit 0 }
    exit 10
  }

  if ($registered.Count -ne 1 -or $sameRoot.Count -ne 1) {
    Write-Host 'Installing or updating the SteamVR driver registration...'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'install-driver.ps1')
    $installExitCode = $LASTEXITCODE
    if ($installExitCode -ne 0) { throw "Driver installation failed (exit code $installExitCode)." }
    Write-Host ''
    Write-Host ''
    Write-Host 'ドライバーを登録しました。SteamVRを再起動してから、アプリをもう一度起動してください。'
    if ($Interactive) { Read-Host 'Enterキーで閉じる' }
    exit 0
  }

  Start-Process -FilePath $appPath -WorkingDirectory $PSScriptRoot
