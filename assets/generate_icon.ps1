$ErrorActionPreference = 'Stop'
$magick = Get-Command magick -ErrorAction SilentlyContinue
if (-not $magick) {
    throw 'ImageMagick (magick.exe) is required to generate TeToraLink.png and TeToraLink.ico.'
}

$svg = Join-Path $PSScriptRoot 'TeToraLink.svg'
$preview = Join-Path $PSScriptRoot 'TeToraLink.png'
$icon = Join-Path $PSScriptRoot 'TeToraLink.ico'

& $magick.Source -background none -density 384 $svg -resize 512x512 $preview
if ($LASTEXITCODE -ne 0) { throw 'ImageMagick failed to render the PNG preview.' }

& $magick.Source -background none -density 384 $svg -define 'icon:auto-resize=256,128,64,48,32,24,16' $icon
if ($LASTEXITCODE -ne 0) { throw 'ImageMagick failed to render the ICO file.' }
