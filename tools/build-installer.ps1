param(
  [string]$AppVersion = '1.0.0',
  [string]$PackageDirectory = (Join-Path $PSScriptRoot '..\build\package\handtracker_override_bridge'),
  [string]$CompilerPath
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$buildDirectory = Join-Path $repoRoot 'build'
$cmake = Get-Command cmake -ErrorAction SilentlyContinue
if (-not $cmake) { throw 'CMake is required to build TeToraLink before packaging.' }
foreach ($target in @('bridge_launcher', 'bridge_setup', 'driver_handtracker_override_bridge', 'bridge_app')) {
  & $cmake.Source --build $buildDirectory --config Release --target $target --parallel 4
  if ($LASTEXITCODE -ne 0) { throw "TeToraLink Release target '$target' failed with exit code $LASTEXITCODE." }
}

$package = (Resolve-Path $PackageDirectory).Path
$installerScript = Join-Path $repoRoot 'installer\TeToraLink.iss'
$outputDirectory = Join-Path $repoRoot 'dist'

foreach ($required in @(
  'TeToraLink.exe',
  'LICENSE',
  'THIRD_PARTY_NOTICES.md',
  'assets\TeToraLink.svg',
  'docs\images\dashboard.png',
  'docs\images\setup.png',
  'docs\images\calibration.png',
  'docs\images\tracker-mount.png',
  'driver.vrdrivermanifest',
  'tools\bridge_app.exe',
  'tools\bridge_setup.exe',
  'tools\install-driver.ps1',
  'tools\remove-driver.ps1',
  'tools\check-uninstall-preconditions.ps1',
  'tools\register-driver-for-installer.ps1'
)) {
  $path = Join-Path $package $required
  if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Release package is missing: $path" }
}

if ([string]::IsNullOrWhiteSpace($CompilerPath)) {
  if ($env:INNO_SETUP_COMPILER) { $CompilerPath = $env:INNO_SETUP_COMPILER }
  else {
    $command = Get-Command ISCC.exe, ISCC -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($command) { $CompilerPath = $command.Source }
    else {
      $candidates = @(
        (Join-Path $env:USERPROFILE 'AppData\Local\Programs\Inno Setup 6\ISCC.exe'),
        (Join-Path ([Environment]::GetFolderPath([Environment+SpecialFolder]::LocalApplicationData)) 'Programs\Inno Setup 6\ISCC.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
      ) | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) }
      if ($candidates) { $CompilerPath = $candidates | Select-Object -First 1 }
    }
  }
}
if ([string]::IsNullOrWhiteSpace($CompilerPath) -or !(Test-Path -LiteralPath $CompilerPath -PathType Leaf)) {
  throw 'Inno Setup 6 compiler (ISCC.exe) was not found. Install Inno Setup 6, add ISCC.exe to PATH, or pass -CompilerPath.'
}

New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
& $CompilerPath "/DAppVersion=$AppVersion" "/DPackageDir=$package" "/DOutputDir=$outputDirectory" $installerScript
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed with exit code $LASTEXITCODE." }

$result = Join-Path $outputDirectory 'TeToraLink-Setup.exe'
if (!(Test-Path -LiteralPath $result -PathType Leaf)) { throw "Installer output was not created: $result" }
Get-Item -LiteralPath $result | Select-Object FullName, Length
Get-FileHash -Algorithm SHA256 -LiteralPath $result
