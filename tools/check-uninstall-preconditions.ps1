$ErrorActionPreference = 'Stop'

$blockingNames = @(
  'bridge_app',
  'bridge_setup',
  'TeToraLink',
  'vrserver',
  'vrmonitor',
  'vrcompositor',
  'vrstartup'
)

$running = @(Get-Process -Name $blockingNames -ErrorAction SilentlyContinue)
if ($running.Count -gt 0) {
  $running | ForEach-Object { [Console]::Error.WriteLine("Close the running process before uninstalling: $($_.ProcessName)") }
  exit 1
}

exit 0
