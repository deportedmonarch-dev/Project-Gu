<#
.SYNOPSIS
Validates exported Project GU PNG sprites for dimensions, transparency, margins,
cool-fringe alpha bias, and emits a SHA-256 export manifest.
#>
param(
    [Parameter(Mandatory = $true)][string]$Path,
    [int]$ExpectedWidth = 0,
    [int]$ExpectedHeight = 0,
    [int]$MinMargin = 1,
    [switch]$CheckCoolFringe,
    [string]$ManifestCsv = ''
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$files = if (Test-Path -LiteralPath $Path -PathType Container) {
    Get-ChildItem -LiteralPath $Path -Filter '*.png' | Sort-Object Name
} else {
    @(Get-Item -LiteralPath $Path)
}
if ($files.Count -eq 0) { throw "No PNG files found at $Path" }

$results = foreach ($f in $files) {
    $bmp = [System.Drawing.Bitmap]::new($f.FullName)
    try {
        $w = $bmp.Width; $h = $bmp.Height
        if ($ExpectedWidth -gt 0 -and $w -ne $ExpectedWidth) { throw "Width $w != $ExpectedWidth for $($f.Name)" }
        if ($ExpectedHeight -gt 0 -and $h -ne $ExpectedHeight) { throw "Height $h != $ExpectedHeight for $($f.Name)" }
        $transparent = 0; $translucent = 0; $opaque = 0; $coolFringe = 0
        $left = $w; $top = $h; $right = -1; $bottom = -1
        for ($y = 0; $y -lt $h; $y++) {
            for ($x = 0; $x -lt $w; $x++) {
                $p = $bmp.GetPixel($x, $y)
                if ($p.A -eq 0) { $transparent++; continue }
                if ($p.A -eq 255) { $opaque++ } else {
                    $translucent++
                    if ($CheckCoolFringe -and $p.B -gt $p.R) { $coolFringe++ }
                }
                if ($x -lt $left) { $left = $x }
                if ($y -lt $top) { $top = $y }
                if ($x -gt $right) { $right = $x }
                if ($y -gt $bottom) { $bottom = $y }
            }
        }
        if ($transparent -eq 0 -or $opaque -eq 0) {
            throw "Invalid transparency distribution for $($f.FullName): transparent=$transparent opaque=$opaque"
        }
        if ($left -lt $MinMargin -or $top -lt $MinMargin -or $right -ge ($w - $MinMargin) -or $bottom -ge ($h - $MinMargin)) {
            throw "Silhouette violates MinMargin=$MinMargin for $($f.FullName): bounds=($left,$top..$right,$bottom)"
        }
        [pscustomobject]@{
            File        = $f.Name
            Width       = $w
            Height      = $h
            AlphaBounds = "$left,$top..$right,$bottom"
            Transparent = $transparent
            Translucent = $translucent
            Opaque      = $opaque
            CoolFringe  = $coolFringe
            SHA256      = (Get-FileHash -LiteralPath $f.FullName).Hash
        }
    } finally { $bmp.Dispose() }
}

if ($ManifestCsv) {
    $dir = Split-Path -Parent $ManifestCsv
    if ($dir) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    $results | Export-Csv -NoTypeInformation -Encoding UTF8 -LiteralPath $ManifestCsv
}
$results | Format-Table File, Width, Height, AlphaBounds, Translucent, Opaque, CoolFringe -AutoSize
