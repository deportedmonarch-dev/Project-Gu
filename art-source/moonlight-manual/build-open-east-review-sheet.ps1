param(
    [string]$ArtifactsDir = 'C:\Users\monve\.ao\data\artifacts\project-gu-agent-foundation-10'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$expDir = Join-Path $PSScriptRoot 'export'
$libDir = "$env:USERPROFILE\.projectgu\art-library\moonlight-manual"
$natDir = Join-Path $libDir 'native-extracted'
$befPath = Join-Path $libDir 'before\MoonlightManual_Open_east_8143980_before.png'
$afterPath = Join-Path $expDir 'MoonlightManual_Open_east.png'
$novelPath = Join-Path $natDir 'Novel_Open_east.png'
$textbookPath = Join-Path $natDir 'Textbook_Open_east.png'
$soilPath = Join-Path $natDir 'Soil.png'
$rockPath = Join-Path $natDir 'RoughStone.png'

$sheetDir = Join-Path $libDir 'sheets'
New-Item -ItemType Directory -Force -Path $sheetDir, $ArtifactsDir | Out-Null
$outSheet = Join-Path $sheetDir 'moonlight-manual-open-east-review.png'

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
function DrawTerrain($g, $soilImg, $rockImg, [int]$x, [int]$y, [int]$w, [int]$h, [bool]$dark, [int]$cellPx) {
    $img = if ($dark) { $rockImg } else { $soilImg }
    $dst = [System.Drawing.Rectangle]::new($x, $y, $w, $h)
    $src = [System.Drawing.Rectangle]::new(64, 64, [Math]::Min(900, [int]($w * 1.4)), [Math]::Min(900, [int]($h * 1.4)))
    if (-not $dark) {
        $g.DrawImage($img, $dst, $src, [System.Drawing.GraphicsUnit]::Pixel)
    } else {
        $cm = [System.Drawing.Imaging.ColorMatrix]::new()
        $cm.Matrix00 = 0.27; $cm.Matrix11 = 0.29; $cm.Matrix22 = 0.30
        $cm.Matrix40 = 0.08; $cm.Matrix41 = 0.08; $cm.Matrix42 = 0.09
        $attr = [System.Drawing.Imaging.ImageAttributes]::new()
        $attr.SetColorMatrix($cm)
        $g.DrawImage($img, $dst, $src.X, $src.Y, $src.Width, $src.Height, [System.Drawing.GraphicsUnit]::Pixel, $attr)
        $attr.Dispose()
    }
    $gridColor = if ($dark) { [System.Drawing.Color]::FromArgb(36, 190, 200, 185) } else { [System.Drawing.Color]::FromArgb(32, 35, 30, 25) }
    $pen = [System.Drawing.Pen]::new($gridColor, 1)
    try {
        for ($gx = $x + $cellPx; $gx -lt $x + $w; $gx += $cellPx) { $g.DrawLine($pen, $gx, $y, $gx, $y + $h) }
        for ($gy = $y + $cellPx; $gy -lt $y + $h; $gy += $cellPx) { $g.DrawLine($pen, $x, $gy, $x + $w, $gy) }
    } finally { $pen.Dispose() }
}
function DrawSprite($g, [string]$file, [float]$cx, [float]$cy, [double]$drawW, [double]$drawH, [int]$cellPx, [int[]]$tintRgb = $null, [bool]$mirrorX = $false) {
    $img = [System.Drawing.Image]::FromFile($file)
    try {
        $pw = [int][Math]::Round($drawW * $cellPx)
        $ph = [int][Math]::Round($drawH * $cellPx)
        $dx = [int][Math]::Round($cx - $pw / 2.0)
        $dy = [int][Math]::Round($cy - $ph / 2.0)
        $g.InterpolationMode = if ($cellPx -ge 60) { 'HighQualityBicubic' } else { 'HighQualityBilinear' }
        $g.PixelOffsetMode = 'Half'
        $srcRect = if ($mirrorX) { [System.Drawing.Rectangle]::new($img.Width, 0, -$img.Width, $img.Height) } else { [System.Drawing.Rectangle]::new(0, 0, $img.Width, $img.Height) }
        if ($null -eq $tintRgb) {
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $pw, $ph), $srcRect.X, $srcRect.Y, $srcRect.Width, $srcRect.Height, [System.Drawing.GraphicsUnit]::Pixel)
        } else {
            $cm = [System.Drawing.Imaging.ColorMatrix]::new()
            $cm.Matrix00 = $tintRgb[0] / 255.0; $cm.Matrix11 = $tintRgb[1] / 255.0; $cm.Matrix22 = $tintRgb[2] / 255.0
            $attr = [System.Drawing.Imaging.ImageAttributes]::new(); $attr.SetColorMatrix($cm)
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $pw, $ph), $srcRect.X, $srcRect.Y, $srcRect.Width, $srcRect.Height, [System.Drawing.GraphicsUnit]::Pixel, $attr)
            $attr.Dispose()
        }
    } finally { $img.Dispose() }
}
function DrawColonist($g, [string]$dir, [float]$cx, [float]$cy, [int]$cellPx, [bool]$mirrorX = $false) {
    $body = Join-Path $natDir "Naked_Male_$dir.png"
    $head = Join-Path $natDir "Female_Average_Normal_$dir.png"
    $skin = @(232, 198, 174)
    $tunic = @(118, 134, 150)
    DrawSprite $g $body $cx ($cy + 0.08 * $cellPx) 1.0 1.0 $cellPx $tunic $mirrorX
    DrawSprite $g $head $cx ($cy - 0.22 * $cellPx) 1.0 1.0 $cellPx $skin $mirrorX
}

$soil = [System.Drawing.Image]::FromFile($soilPath)
$rock = [System.Drawing.Image]::FromFile($rockPath)
$woodSim = @(156, 114, 79)

$W = 1480; $H = 1180
$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1E231D'))
$g.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g 'Ancestral Moonlight Manual · Open_east Top-Shape Correction Review (Before vs. After vs. Native)' 32 18 1400 34 24 '#F1F2E6' $true
TextAt $g 'SIMULATED PREVIEW (NO GAME RUN)  /  ONLY Open_east TOP PAGE SILHOUETTE MODIFIED; OTHER 6 ACCEPTED SPRITES PRESERVED BYTE-IDENTICAL TO CHECKPOINT' 34 52 1420 20 12 '#A9BC95' $false

$cards = @(
    @{ title = 'Before (8143980)'; sub = 'Flat cover top, bloated right tent'; path = $befPath; accent = '#9E5F55'; bg = '#322625' },
    @{ title = 'After (Corrected Top)'; sub = 'Broad left hump, sharp V-notch, taller right wing'; path = $afterPath; accent = '#729A63'; bg = '#283627' },
    @{ title = 'Native: Novel_Open_east'; sub = 'Primary model (14.0% pages, 64x64, drawSize 0.7)'; path = $novelPath; accent = '#4B5449'; bg = '#272C27' },
    @{ title = 'Native: Textbook_Open_east'; sub = 'Secondary ref (14.1% pages, 64x64, drawSize 0.7)'; path = $textbookPath; accent = '#4B5449'; bg = '#272C27' }
)

# Row 1: Top-silhouette crops side by side at large 7x scale (y=2..30, x=18..62 -> 45x29 * 7 = 315x203)
$cw = 340; $gap = 18; $cy = 88
for ($i = 0; $i -lt $cards.Count; $i++) {
    $c = $cards[$i]
    $cx = 32 + $i * ($cw + $gap)
    FillRect $g $c.bg $cx $cy $cw 646
    DrawRect $g $c.accent $cx $cy $cw 646 2
    TextAt $g $c.title ($cx + 12) ($cy + 10) ($cw - 24) 22 15 '#F1F2E6' $true
    TextAt $g $c.sub ($cx + 12) ($cy + 34) ($cw - 24) 20 11 '#B9C4B3' $false

    # Large-scale top silhouette crop (7x nearest)
    FillRect $g '#6E6A60' ($cx + 12) ($cy + 60) 316 204
    $im = [System.Drawing.Image]::FromFile($c.path)
    $g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
    $g.DrawImage($im, [System.Drawing.Rectangle]::new($cx + 13, $cy + 61, 315, 203), 18, 2, 45, 29, [System.Drawing.GraphicsUnit]::Pixel)
    TextAt $g 'TOP-SILHOUETTE CROP (7x NEAREST · y=2..30, x=18..62)' ($cx + 12) ($cy + 268) ($cw - 24) 16 10 '#9AA794' $false

    # Equal-canvas 3x (192x192)
    FillRect $g '#6E6A60' ($cx + 12) ($cy + 290) ($cw - 24) 200
    $g.DrawImage($im, [System.Drawing.Rectangle]::new($cx + 74, $cy + 294, 192, 192))
    $im.Dispose()
    TextAt $g 'EQUAL-CANVAS FULL SPRITE (3x NEAREST · EAST)' ($cx + 12) ($cy + 494) ($cw - 24) 16 10 '#9AA794' $false

    # 28 px/cell on Light Soil & Dark Stone
    DrawTerrain $g $soil $rock ($cx + 12) ($cy + 516) 152 100 $false 28
    DrawTerrain $g $soil $rock ($cx + 176) ($cy + 516) 152 100 $true 28
    DrawSprite $g $c.path ($cx + 12 + 76) ($cy + 516 + 50) 0.7 0.7 28
    DrawSprite $g $c.path ($cx + 176 + 76) ($cy + 516 + 50) 0.7 0.7 28
    TextAt $g '28 PX/CELL · SOIL        DARK STONE' ($cx + 12) ($cy + 622) ($cw - 24) 18 10.5 '#B9C4B3' $false
}

# Bottom row: Reading context (East & Mirrored West at 28 px/cell and 72 px/cell)
$by = 754
FillRect $g '#262C25' 32 $by 1414 396
DrawRect $g '#444E42' 32 $by 1414 396
TextAt $g 'Reading Context Verification: Corrected East & Mirrored West (drawSize 0.7, BaseCarriedOffset +/-0.18x, -0.10z) vs. Native Novel' 46 ($by + 10) 1360 24 15 '#EDF1E4' $true

$c28 = 28; $c72 = 72
DrawTerrain $g $soil $rock 46 ($by + 44) (11 * $c28) (4 * $c28) $false $c28
DrawTerrain $g $soil $rock 374 ($by + 44) (11 * $c28) (4 * $c28) $true $c28
TextAt $g '28 px/cell Soil · Before E / After E / After W (Mirrored) / Novel E' 46 ($by + 162) 320 18 10.5 '#B9C4B3' $false
TextAt $g '28 px/cell Dark Stone · Before E / After E / After W (Mirrored) / Novel E' 374 ($by + 162) 340 18 10.5 '#B9C4B3' $false

foreach ($isDark in @($false, $true)) {
    $sx = if ($isDark) { 374 } else { 46 }
    $sy = $by + 44
    DrawColonist $g 'east' ($sx + 1.5 * $c28) ($sy + 2.0 * $c28) $c28
    DrawSprite $g $befPath ($sx + 1.68 * $c28) ($sy + 2.12 * $c28) 0.7 0.7 $c28
    DrawColonist $g 'east' ($sx + 4.0 * $c28) ($sy + 2.0 * $c28) $c28
    DrawSprite $g $afterPath ($sx + 4.18 * $c28) ($sy + 2.12 * $c28) 0.7 0.7 $c28
    DrawColonist $g 'east' ($sx + 6.7 * $c28) ($sy + 2.0 * $c28) $c28 $true
    DrawSprite $g $afterPath ($sx + 6.52 * $c28) ($sy + 2.12 * $c28) 0.7 0.7 $c28 $null $true
    DrawColonist $g 'east' ($sx + 9.2 * $c28) ($sy + 2.0 * $c28) $c28
    DrawSprite $g $novelPath ($sx + 9.38 * $c28) ($sy + 2.12 * $c28) 0.7 0.7 $c28
}

DrawTerrain $g $soil $rock 712 ($by + 44) (10 * $c72) (4.4 * $c72) $false $c72
TextAt $g '72 px/cell Close-Up · 1) Before East  2) Corrected East  3) Corrected West (Mirrored in Chair)  4) Native Novel East' 712 ($by + 368) 720 18 11 '#B9C4B3' $false

$zx = 712; $zy = $by + 44
DrawColonist $g 'east' ($zx + 1.3 * $c72) ($zy + 2.2 * $c72) $c72
DrawSprite $g $befPath ($zx + 1.48 * $c72) ($zy + 2.32 * $c72) 0.7 0.7 $c72

DrawColonist $g 'east' ($zx + 3.7 * $c72) ($zy + 2.2 * $c72) $c72
DrawSprite $g $afterPath ($zx + 3.88 * $c72) ($zy + 2.32 * $c72) 0.7 0.7 $c72

DrawSprite $g (Join-Path $natDir 'DiningChair_east.png') ($zx + 6.2 * $c72) ($zy + 2.2 * $c72) 1.0 1.0 $c72 $woodSim $true
DrawColonist $g 'east' ($zx + 6.2 * $c72) ($zy + 2.15 * $c72) $c72 $true
DrawSprite $g $afterPath ($zx + 6.02 * $c72) ($zy + 2.27 * $c72) 0.7 0.7 $c72 $null $true

DrawColonist $g 'east' ($zx + 8.6 * $c72) ($zy + 2.2 * $c72) $c72
DrawSprite $g $novelPath ($zx + 8.78 * $c72) ($zy + 2.32 * $c72) 0.7 0.7 $c72

# Lower-left Mirrored West Equal-Canvas check
FillRect $g '#202620' 46 ($by + 190) 636 188
DrawRect $g '#3E483D' 46 ($by + 190) 636 188
TextAt $g 'Equal-Canvas Mirrored West Check (Graphic_Multi auto-flips Open_east)' 58 ($by + 198) 610 20 12.5 '#D8EEBE' $true
FillRect $g '#6E6A60' 62 ($by + 226) 136 136
FillRect $g '#6E6A60' 214 ($by + 226) 136 136
FillRect $g '#6E6A60' 366 ($by + 226) 136 136
FillRect $g '#6E6A60' 518 ($by + 226) 136 136
$g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
foreach ($pair in @(
    @{ x = 62;  p = $afterPath; m = $false; l = 'Manual East' },
    @{ x = 214; p = $afterPath; m = $true;  l = 'Manual West (Mirror)' },
    @{ x = 366; p = $novelPath; m = $true;  l = 'Novel West (Mirror)' },
    @{ x = 518; p = $textbookPath; m = $true; l = 'Textbook West (Mirror)' }
)) {
    $im = [System.Drawing.Image]::FromFile($pair.p)
    $sr = if ($pair.m) { [System.Drawing.Rectangle]::new($im.Width, 0, -$im.Width, $im.Height) } else { [System.Drawing.Rectangle]::new(0, 0, $im.Width, $im.Height) }
    $g.DrawImage($im, [System.Drawing.Rectangle]::new($pair.x + 4, $by + 230, 128, 128), $sr.X, $sr.Y, $sr.Width, $sr.Height, [System.Drawing.GraphicsUnit]::Pixel)
    $im.Dispose()
    TextAt $g $pair.l $pair.x ($by + 364) 136 14 10 '#C8D3C2' $false
}

$bmp.Save($outSheet, [System.Drawing.Imaging.ImageFormat]::Png)
$soil.Dispose(); $rock.Dispose(); $g.Dispose(); $bmp.Dispose()
Copy-Item -LiteralPath $outSheet -Destination (Join-Path $ArtifactsDir (Split-Path -Leaf $outSheet)) -Force
Write-Host "Wrote $outSheet and copied to $ArtifactsDir"
