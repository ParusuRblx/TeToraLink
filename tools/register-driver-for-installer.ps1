$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms

$installScript = Join-Path $PSScriptRoot 'install-driver.ps1'
$output = ''
$errorOutput = ''
$exitCode = 1
$tempBase = Join-Path $env:TEMP ('TeToraLink-driver-registration-' + [Guid]::NewGuid().ToString('N'))
$stdoutPath = $tempBase + '.out'
$stderrPath = $tempBase + '.err'

try {
  if (!(Test-Path -LiteralPath $installScript -PathType Leaf)) { throw "Driver installer is missing: $installScript" }
  $arguments = '-NoProfile -ExecutionPolicy Bypass -File "' + $installScript + '"'
  $child = Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -ArgumentList $arguments `
    -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -Wait -PassThru `
    -RedirectStandardOutput $stdoutPath -RedirectStandardError $stderrPath
  $exitCode = $child.ExitCode
  if (Test-Path -LiteralPath $stdoutPath) { $output = [System.IO.File]::ReadAllText($stdoutPath) }
  if (Test-Path -LiteralPath $stderrPath) { $errorOutput = [System.IO.File]::ReadAllText($stderrPath) }
}
catch {
  $errorOutput += $_.ToString()
  $exitCode = 1
}
finally {
  foreach ($tempFile in @($stdoutPath, $stderrPath)) {
    if (Test-Path -LiteralPath $tempFile) { Remove-Item -LiteralPath $tempFile -Force }
  }
}

$details = (@($output, $errorOutput) | Where-Object { ![string]::IsNullOrWhiteSpace($_) }) -join [Environment]::NewLine
if ($details.Length -gt 1200) { $details = $details.Substring(0, 1200) + '...' }

if ($exitCode -eq 0) {
  exit 0
}
else {
  $message = "SteamVRドライバーを登録できませんでした。SteamVRのインストール状態を確認してください。アプリはインストール済みです。問題を解消した後、スタートメニューのTeToraLinkから再試行できます。"
  $owner = New-Object System.Windows.Forms.Form
  $owner.Text = 'TeToraLink Setup'
  $owner.TopMost = $true
  $owner.ShowInTaskbar = $false
  $owner.Opacity = 0
  $owner.Size = New-Object System.Drawing.Size(1, 1)
  $owner.StartPosition = 'CenterScreen'
  $owner.Show()
  $owner.Activate()
  [void][System.Windows.Forms.MessageBox]::Show($owner, $message, 'TeToraLink Setup', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Error)
  $owner.Dispose()
}

exit $exitCode
