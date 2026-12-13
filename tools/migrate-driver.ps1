$ErrorActionPreference = 'Stop'

function Move-DriverSettings([string]$Path) {
  if (![IO.File]::Exists($Path)) { return }
  $original = [IO.File]::ReadAllText($Path)
  $old = 'handtracker_override_bridge'
  if (!$original.Contains($old) -and !$original.Contains('driver_tetoralink_setup')) { return }
  $data = ConvertFrom-Json -InputObject $original
  $text = $original
  foreach ($suffix in @('', '_setup')) {
    $key = "driver_$old$suffix"
    if ($data.PSObject.Properties[$key]) {
      if ($data.PSObject.Properties["driver_tetoralink$suffix"]) { throw 'Conflicting driver settings' }
      $pattern = '"' + $key + '"(?=\s*:)'
      if ([regex]::Matches($text,$pattern).Count -ne 1) { throw 'Ambiguous settings' }
      $text = $text -creplace $pattern, ('"driver_tetoralink' + $suffix + '"')
    }
  }

  # Preserve other mappings in their original order. Append both migrated hands.
  $prefix = "/devices/$old/"
  $entries = [ordered]@{}
  $hands = [ordered]@{}
  if ($null -ne $data.TrackingOverrides) {
    foreach ($item in $data.TrackingOverrides.PSObject.Properties) {
      if ($item.Name -cmatch '^/devices/handtracker_override_bridge/HTOB-(LEFT|RIGHT)-001$') {
        $hands[$item.Name.Replace($prefix,'/devices/tetoralink/')] = $item.Value
      } else { $entries[$item.Name] = $item.Value }
    }
  }
  $setup = $data.driver_tetoralink_setup
  if (!$setup) { $setup = $data.driver_handtracker_override_bridge_setup }
  $saved = [ordered]@{}
  if ($setup.override_managed -eq $true -and !$setup.PSObject.Properties['saved_hand_overrides']) {
    foreach ($key in @($entries.Keys)) {
      if ($key -cmatch '^/devices/tetoralink/HTOB-(LEFT|RIGHT)-001$') { continue }
      if ($entries[$key] -cin @('/user/hand/left','/user/hand/right')) {
        $saved.Add($key,$entries[$key])
        $entries.Remove($key)
      }
    }
    $payload = ConvertTo-Json -InputObject $saved -Compress
    $start = [regex]::Matches($text,'"driver_tetoralink_setup"\s*:\s*\{')
    if ($start.Count -ne 1) { throw 'Ambiguous setup section' }
    $text = $text.Insert($start[0].Index + $start[0].Length,
      ('"saved_hand_overrides":' + (ConvertTo-Json -InputObject $payload -Compress) + ','))
  }
  if ($hands.Count -or $saved.Count) {
    foreach ($key in $hands.Keys) {
      if ($entries.Contains($key)) { throw 'Conflicting overrides' }
      $entries.Add($key,$hands[$key])
    }
    $block = [regex]::Matches($text,'"TrackingOverrides"\s*:\s*(?<obj>\{[^{}]*\})')
    if ($block.Count -ne 1) { throw 'Unsupported overrides' }
    $obj = $block[0].Groups['obj']
    $text = $text.Remove($obj.Index,$obj.Length).Insert($obj.Index,(ConvertTo-Json -InputObject $entries -Depth 10))
  }
  if ($text -ceq $original) { return }
  $null = ConvertFrom-Json -InputObject $text
  $tmp = $Path + '.' + [guid]::NewGuid().ToString('N')
  [IO.File]::WriteAllText($tmp,$text)
  if ([IO.File]::ReadAllText($Path) -cne $original) { throw 'Settings changed during migration' }
  [IO.File]::Replace($tmp,$Path,($tmp + '.tetoralink.bak'))
}

if ($MyInvocation.InvocationName -eq '.') { return }
if (Get-Process -Name bridge_app,bridge_setup,TeToraLink,vrserver,vrmonitor,vrcompositor,vrstartup -ErrorAction SilentlyContinue) { exit 10 }
$paths = Join-Path $env:LOCALAPPDATA 'openvr\openvrpaths.vrpath'
if (Test-Path -LiteralPath $paths) {
  $config = @((ConvertFrom-Json -InputObject ([IO.File]::ReadAllText($paths))).config)[0]
} else {
  $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
  if (!$steam) { exit 0 }
  $config = Join-Path $steam 'config'
}
Move-DriverSettings (Join-Path $config 'steamvr.vrsettings')
