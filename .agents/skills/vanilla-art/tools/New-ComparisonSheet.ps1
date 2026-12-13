<#
.SYNOPSIS
Builds a generic equal-canvas + 28 px/cell light/dark terrain comparison sheet
from a JSON manifest of candidate and native reference entries.
#>
param(
    [Parameter(Mandatory = $true)][string]$SpecJson,
    [Parameter(Mandatory = $true)][string]$OutPath,
    [string]$SoilPath = "$env:USERPROFILE\.projectgu\art-library\5b-furniture\native-extracted\Soil.png",
    [string]$RockPath = "$env:USERPROFILE\.projectgu\art-library\5b-furniture\native-extracted\RoughStone.png",
    [int]$CellPx = 28
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$spec = Get-Content -LiteralPath $SpecJson -Raw | ConvertFrom-Json
$items = @($spec.items)
if ($items.Count -eq 0) { throw "SpecJson has no items: $SpecJson" }

function Ink([string]$hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }
function FillRect($g, [string]$hex, [int]$x, [int]$y, [int]$w, [int]$h) {
    $b = [System.Drawing.SolidBrush]::new((Ink $hex))
    try { $g.FillRectangle($b, $x, $y, $w, $h) } finally { $b.Dispose() }
}
function DrawRect($g, [string]$hex, [int]$x, [int]$y, [int]$w, [int]$h, [float]$lw = 1) {
    $p = [System.Drawing.Pen]::new((Ink $hex), $lw)
    try { $g.DrawRectangle($p, $x, $y, $w, $h) } finally { $p.Dispose() }
}
function TextAt($g, [string]$txt, [float]$x, [float]$y, [float]$w, [float]$h, [float]$size, [string]$hex, [bool]$bold = $false) {
    $style = if ($bold) { [System.Drawing.FontStyle]::Bold } else { [System.Drawing.FontStyle]::Regular }
    $f = [System.Drawing.Font]::new('Segoe UI', $size, $style, [System.Drawing.GraphicsUnit]::Pixel)
    $b = [System.Drawing.SolidBrush]::new((Ink $hex))
    try { $g.DrawString($txt, $f, $b, [System.Drawing.RectangleF]::new($x, $y, $w, $h)) } finally { $f.Dispose(); $b.Dispose() }
}

$soil = if (Test-Path -LiteralPath $SoilPath) { [System.Drawing.Image]::FromFile($SoilPath) } else { $null }
$rock = if (Test-Path -LiteralPath $RockPath) { [System.Drawing.Image]::FromFile($RockPath) } else { $null }

$cols = $items.Count
$cardW = 310; $gap = 14
$W = [Math]::Max(900, 64 + $cols * ($cardW + $gap) - $gap)
$H = 520

$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1E231D'))
$g.TextRenderingHint = 'AntiAliasGridFit'

$title = if ($spec.title) { $spec.title } else { 'Artwork Comparison Sheet' }
$sub = if ($spec.subtitle) { $spec.subtitle } else { "SIMULATED PREVIEW  /  EQUAL-CANVAS + GAMEPLAY SCALE ($CellPx PX/CELL) ON LIGHT SOIL & DARK STONE" }
TextAt $g $title 32 20 ($W - 64) 36 26 '#F1F2E6' $true
TextAt $g $sub 34 54 ($W - 68) 20 12 '#A9BC95' $false

for ($i = 0; $i -lt $cols; $i++) {
    $it = $items[$i]
    $cx = 32 + $i * ($cardW + $gap)
    $cy = 90
    $isCand = [bool]$it.candidate
    $bg = if ($isCand) { '#2B3729' } else { '#292E29' }
    $border = if ($isCand) { '#729A63' } else { '#444C42' }
    $ink = if ($isCand) { '#D8EEBE' } else { '#D8DCD1' }
    FillRect $g $bg $cx $cy $cardW 394
    DrawRect $g $border $cx $cy $cardW 394 $(if ($isCand) { 2 } else { 1 })

    TextAt $g $it.name ($cx + 12) ($cy + 10) ($cardW - 24) 22 15 $ink $true
    TextAt $g $it.caption ($cx + 12) ($cy + 34) ($cardW - 24) 28 11 '#ACB7A6' $false

    FillRect $g '#757267' ($cx + 12) ($cy + 68) ($cardW - 24) 168
    $img = [System.Drawing.Image]::FromFile($it.file)
    try {
        $attr = $null
        if ($it.tintRgb) {
            $cm = [System.Drawing.Imaging.ColorMatrix]::new()
            $cm.Matrix00 = $it.tintRgb[0] / 255.0; $cm.Matrix11 = $it.tintRgb[1] / 255.0; $cm.Matrix22 = $it.tintRgb[2] / 255.0
            $attr = [System.Drawing.Imaging.ImageAttributes]::new()
            $attr.SetColorMatrix($cm)
        }
        # Equal canvas
        $sc = 152.0 / [Math]::Max($img.Width, $img.Height)
        $dw = [int][Math]::Round($img.Width * $sc); $dh = [int][Math]::Round($img.Height * $sc)
        $dx = $cx + 12 + [int](($cardW - 24 - $dw) / 2); $dy = $cy + 68 + [int]((168 - $dh) / 2)
        $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'Half'
        if ($attr) { $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $dw, $dh), 0, 0, $img.Width, $img.Height, [System.Drawing.GraphicsUnit]::Pixel, $attr) }
        else { $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $dw, $dh)) }

        TextAt $g 'EQUAL-CANVAS · SHAPE & OUTLINE' ($cx + 12) ($cy + 240) ($cardW - 24) 16 10.5 '#9AA794' $false

        # Terrain patches
        $pw = [int][Math]::Round(([double]$it.drawW) * $CellPx)
        $ph = [int][Math]::Round(([double]$it.drawH) * $CellPx)
        $boxW = 138; $boxH = 102
        if ($soil) { $g.DrawImage($soil, [System.Drawing.Rectangle]::new($cx + 12, $cy + 262, $boxW, $boxH), [System.Drawing.Rectangle]::new(64, 64, 420, 310), [System.Drawing.GraphicsUnit]::Pixel) }
        else { FillRect $g '#7A6754' ($cx + 12) ($cy + 262) $boxW $boxH }

        if ($rock) {
            $rcm = [System.Drawing.Imaging.ColorMatrix]::new()
            $rcm.Matrix00 = 0.27; $rcm.Matrix11 = 0.29; $rcm.Matrix22 = 0.30; $rcm.Matrix40 = 0.08; $rcm.Matrix41 = 0.08; $rcm.Matrix42 = 0.09
            $rattr = [System.Drawing.Imaging.ImageAttributes]::new(); $rattr.SetColorMatrix($rcm)
            $g.DrawImage($rock, [System.Drawing.Rectangle]::new($cx + 160, $cy + 262, $boxW, $boxH), 64, 64, 420, 310, [System.Drawing.GraphicsUnit]::Pixel, $rattr)
            $rattr.Dispose()
        } else { FillRect $g '#444644' ($cx + 160) ($cy + 262) $boxW $boxH }

        $g.InterpolationMode = 'HighQualityBilinear'
        $sx1 = $cx + 12 + [int](($boxW - $pw) / 2); $sy1 = $cy + 262 + [int](($boxH - $ph) / 2)
        $sx2 = $cx + 160 + [int](($boxW - $pw) / 2); $sy2 = $cy + 262 + [int](($boxH - $ph) / 2)
        if ($attr) {
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($sx1, $sy1, $pw, $ph), 0, 0, $img.Width, $img.Height, [System.Drawing.GraphicsUnit]::Pixel, $attr)
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($sx2, $sy2, $pw, $ph), 0, 0, $img.Width, $img.Height, [System.Drawing.GraphicsUnit]::Pixel, $attr)
            $attr.Dispose()
        } else {
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($sx1, $sy1, $pw, $ph))
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($sx2, $sy2, $pw, $ph))
        }
        TextAt $g "$CellPx PX/CELL · SOIL           DARK STONE" ($cx + 12) ($cy + 368) ($cardW - 24) 18 11 '#B9C4B3' $false
    } finally { $img.Dispose() }
}

$outDir = Split-Path -Parent $OutPath
if ($outDir) { New-Item -ItemType Directory -Force -Path $outDir | Out-Null }
$bmp.Save($OutPath, [System.Drawing.Imaging.ImageFormat]::Png)
if ($soil) { $soil.Dispose() }; if ($rock) { $rock.Dispose() }
$g.Dispose(); $bmp.Dispose()
Write-Host "Wrote $OutPath"
