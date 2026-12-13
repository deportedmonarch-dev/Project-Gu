$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$sourcePass3 = $PSScriptRoot
$work = Split-Path -Parent (Split-Path -Parent $sourcePass3)
$natExt = Join-Path $work 'references\native-extracted'
$exp2 = Join-Path $work 'export\pass2'
$exp3 = Join-Path $work 'export\pass3'
$sheetsDir = Join-Path $work 'sheets'
New-Item -ItemType Directory -Force -Path $sheetsDir | Out-Null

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
function DrawTerrain($g, $soilImg, $rockImg, [int]$x, [int]$y, [int]$w, [int]$h, [bool]$dark, [int]$cellPx = 0) {
    $img = if ($dark) { $rockImg } else { $soilImg }
    $src = [System.Drawing.Rectangle]::new(64, 64, [Math]::Min(900, [int]([Math]::Max($w, 200) * 1.4)), [Math]::Min(900, [int]([Math]::Max($h, 150) * 1.4)))
    $dst = [System.Drawing.Rectangle]::new($x, $y, $w, $h)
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
    if ($cellPx -gt 0) {
        $gridColor = if ($dark) { [System.Drawing.Color]::FromArgb(38, 190, 200, 185) } else { [System.Drawing.Color]::FromArgb(35, 35, 30, 25) }
        $pen = [System.Drawing.Pen]::new($gridColor, 1)
        try {
            for ($gx = $x + $cellPx; $gx -lt $x + $w; $gx += $cellPx) { $g.DrawLine($pen, $gx, $y, $gx, $y + $h) }
            for ($gy = $y + $cellPx; $gy -lt $y + $h; $gy += $cellPx) { $g.DrawLine($pen, $x, $gy, $x + $w, $gy) }
        } finally { $pen.Dispose() }
    }
}
function DrawEqualCanvas($g, [string]$path, [int]$boxX, [int]$boxY, [int]$boxW, [int]$boxH, [int]$targetSquare, [int[]]$tintRgb = $null) {
    $img = [System.Drawing.Image]::FromFile($path)
    try {
        $scale = $targetSquare / [double][Math]::Max($img.Width, $img.Height)
        $dw = [int][Math]::Round($img.Width * $scale)
        $dh = [int][Math]::Round($img.Height * $scale)
        $dx = $boxX + [int](($boxW - $dw) / 2)
        $dy = $boxY + [int](($boxH - $dh) / 2)
        $g.InterpolationMode = 'HighQualityBicubic'
        $g.PixelOffsetMode = 'Half'
        if ($null -eq $tintRgb) {
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $dw, $dh))
        } else {
            $cm = [System.Drawing.Imaging.ColorMatrix]::new()
            $cm.Matrix00 = $tintRgb[0] / 255.0; $cm.Matrix11 = $tintRgb[1] / 255.0; $cm.Matrix22 = $tintRgb[2] / 255.0
            $attr = [System.Drawing.Imaging.ImageAttributes]::new()
            $attr.SetColorMatrix($cm)
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $dw, $dh), 0, 0, $img.Width, $img.Height, [System.Drawing.GraphicsUnit]::Pixel, $attr)
            $attr.Dispose()
        }
    } finally { $img.Dispose() }
}
function DrawThing($g, [string]$file, [float]$centerX, [float]$centerY, [double]$drawW, [double]$drawH, [int]$cellPx, [int[]]$tintRgb = $null) {
    $img = [System.Drawing.Image]::FromFile($file)
    try {
        $pw = [int][Math]::Round($drawW * $cellPx)
        $ph = [int][Math]::Round($drawH * $cellPx)
        $dx = [int][Math]::Round($centerX - $pw / 2.0)
        $dy = [int][Math]::Round($centerY - $ph / 2.0)
        $g.InterpolationMode = if ($cellPx -ge 60) { 'HighQualityBicubic' } else { 'HighQualityBilinear' }
        $g.PixelOffsetMode = 'Half'
        if ($null -eq $tintRgb) {
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $pw, $ph))
        } else {
            $cm = [System.Drawing.Imaging.ColorMatrix]::new()
            $cm.Matrix00 = $tintRgb[0] / 255.0; $cm.Matrix11 = $tintRgb[1] / 255.0; $cm.Matrix22 = $tintRgb[2] / 255.0
            $attr = [System.Drawing.Imaging.ImageAttributes]::new()
            $attr.SetColorMatrix($cm)
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $pw, $ph), 0, 0, $img.Width, $img.Height, [System.Drawing.GraphicsUnit]::Pixel, $attr)
            $attr.Dispose()
        }
    } finally { $img.Dispose() }
}

$soil = [System.Drawing.Image]::FromFile("$natExt\Soil.png")
$rock = [System.Drawing.Image]::FromFile("$natExt\RoughStone.png")
$graniteSim = @(148, 136, 138)
$woodSim = @(156, 114, 79)

$W = 1920; $H = 1520
$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1E231D'))
$g.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g 'Pass 3 Correction · Family A Polish & Large Bowl B Basin Revision' 32 20 1600 40 28 '#F1F2E6' $true
TextAt $g 'SIMULATED PREVIEW (NO GAME RUN)  /  PASS 2 BASELINE VS PASS 3 CORRECTED VS NATIVE REFERENCES  /  GAMEPLAY SCALE = 28 PX/CELL ON SOIL & DARK ROUGH STONE' 34 56 1850 22 12.5 '#A9BC95' $false

# 4 rows: Small A, Large A, Large B, Feeding Altar A
$rows = @(
    @{
        Title = '1. SmallStorageBowlA (1x1 · 128x128) — Firmer Granite Planes, Subtle Asymmetry & Natural Carved Rim'
        Y = 90
        Cards = @(
            @{ Name='Pass 2 Baseline'; Sub='SmallStorageBowlA_v2 · (1.0,1.0)'; File="$exp2\SmallStorageBowlA_v2.png"; DW=1.0; DH=1.0; Tag='P2'; T=$null },
            @{ Name='Pass 3 Corrected'; Sub='SmallStorageBowlA_v3 · (1.0,1.0)'; File="$exp3\SmallStorageBowlA_v3.png"; DW=1.0; DH=1.0; Tag='P3'; T=$null },
            @{ Name='Native · PlantPot'; Sub='Core 64x64 (Granite tint)'; File="$natExt\PlantPot.png"; DW=0.95; DH=0.95; Tag='NAT'; T=$graniteSim },
            @{ Name='Native · Urn'; Sub='Core 64x64 (Granite tint)'; File="$natExt\Urn.png"; DW=1.0; DH=1.0; Tag='NAT'; T=$graniteSim }
        )
    },
    @{
        Title = '2. LargeStorageBowlA (2x2 · 256x256) — Chunkier Flat-Top Dais, Subtle Corner Asymmetry & Simple Value Groups'
        Y = 368
        Cards = @(
            @{ Name='Pass 2 Baseline'; Sub='LargeStorageBowlA_v2 · (1.9,1.9)'; File="$exp2\LargeStorageBowlA_v2.png"; DW=1.9; DH=1.9; Tag='P2'; T=$null },
            @{ Name='Pass 3 Corrected'; Sub='LargeStorageBowlA_v3 · (1.9,1.9)'; File="$exp3\LargeStorageBowlA_v3.png"; DW=1.9; DH=1.9; Tag='P3'; T=$null },
            @{ Name='Native · RusticTable2x2'; Sub='Ideology 256x256 (Wood tint)'; File="$natExt\RusticTable2x2_north.png"; DW=4.0; DH=4.0; Tag='NAT'; T=$woodSim },
            @{ Name='Native · Brazier'; Sub='Royalty 64x64 (Granite tint)'; File="$natExt\Brazier.png"; DW=1.0; DH=1.0; Tag='NAT'; T=$graniteSim }
        )
    },
    @{
        Title = '3. LargeStorageBowlB (2x2 · 256x256) — Revised Away from Rounded-Square Tub to Shallower Conventional Oval Dish'
        Y = 646
        Cards = @(
            @{ Name='Pass 2 Baseline'; Sub='LargeStorageBowlB_v2 (tub-like)'; File="$exp2\LargeStorageBowlB_v2.png"; DW=1.9; DH=1.9; Tag='P2'; T=$null },
            @{ Name='Pass 3 Revised B'; Sub='LargeStorageBowlB_v3 · Shallow oval'; File="$exp3\LargeStorageBowlB_v3.png"; DW=1.9; DH=1.9; Tag='P3B'; T=$null },
            @{ Name='Pass 3 Family A Ref'; Sub='LargeStorageBowlA_v3 (for direct eval)'; File="$exp3\LargeStorageBowlA_v3.png"; DW=1.9; DH=1.9; Tag='P3'; T=$null },
            @{ Name='Native · Brazier'; Sub='Royalty 64x64 · Shallow basin ref'; File="$natExt\Brazier.png"; DW=1.0; DH=1.0; Tag='NAT'; T=$graniteSim }
        )
    },
    @{
        Title = '4. FeedingAltarA (1x1 · 128x128) — Light RimWorldification: Broader Usable Offering Tray & Firmer Stone Slab'
        Y = 924
        Cards = @(
            @{ Name='Pass 2 Baseline'; Sub='FeedingAltarA_v2 · (1.05,1.1)'; File="$exp2\FeedingAltarA_v2.png"; DW=1.05; DH=1.1; Tag='P2'; T=$null },
            @{ Name='Pass 3 Corrected'; Sub='FeedingAltarA_v3 · (1.05,1.1)'; File="$exp3\FeedingAltarA_v3.png"; DW=1.05; DH=1.1; Tag='P3'; T=$null },
            @{ Name='Native · SmallAltar'; Sub='Ideology 128x128 (Granite tint)'; File="$natExt\Altar1x1_south.png"; DW=1.0; DH=1.0; Tag='NAT'; T=$graniteSim },
            @{ Name='Native · IncenseShrine'; Sub='Ideology 128x128 (Baked wood)'; File="$natExt\IncenseShrine.png"; DW=2.0; DH=2.0; Tag='NAT'; T=$null }
        )
    }
)

foreach ($row in $rows) {
    TextAt $g $row.Title 32 $row.Y 1856 24 15.5 '#EDF1E4' $true
    FillRect $g '#3E463C' 32 ($row.Y + 25) 1856 1
    for ($i = 0; $i -lt $row.Cards.Count; $i++) {
        $c = $row.Cards[$i]
        $cx = 32 + $i * 468
        $cy = $row.Y + 34
        $bg = if ($c.Tag -eq 'P3') { '#2B3729' } elseif ($c.Tag -eq 'P3B') { '#2E342A' } elseif ($c.Tag -eq 'P2') { '#2C2B29' } else { '#282D28' }
        $border = if ($c.Tag -eq 'P3') { '#76A266' } elseif ($c.Tag -eq 'P3B') { '#8A8B5C' } elseif ($c.Tag -eq 'P2') { '#5E5B54' } else { '#424940' }
        $ink = if ($c.Tag -eq 'P3') { '#D8EEBE' } elseif ($c.Tag -eq 'P3B') { '#E5E3BC' } else { '#D8DCD1' }
        FillRect $g $bg $cx $cy 452 230
        DrawRect $g $border $cx $cy 452 230 $(if ($c.Tag -eq 'P3') { 2 } else { 1 })

        TextAt $g $c.Name ($cx + 12) ($cy + 8) 428 20 14.5 $ink $true
        TextAt $g $c.Sub ($cx + 12) ($cy + 29) 428 18 11 '#ACB7A6' $false

        # Left inside card: Equal-canvas view
        FillRect $g '#757267' ($cx + 12) ($cy + 52) 156 156
        DrawEqualCanvas $g $c.File ($cx + 12) ($cy + 52) 156 156 142 $c.T
        TextAt $g 'EQUAL-CANVAS' ($cx + 12) ($cy + 211) 156 14 10 '#9AA794' $false

        # Right inside card: Soil & Dark Stone at 28 px/cell
        DrawTerrain $g $soil $rock ($cx + 178) ($cy + 52) 128 156 $false 0
        DrawTerrain $g $soil $rock ($cx + 314) ($cy + 52) 128 156 $true 0
        DrawThing $g $c.File ($cx + 178 + 64) ($cy + 52 + 78) $c.DW $c.DH 28 $c.T
        DrawThing $g $c.File ($cx + 314 + 64) ($cy + 52 + 78) $c.DW $c.DH 28 $c.T
        TextAt $g 'SOIL (28 px)             DARK STONE (28 px)' ($cx + 178) ($cy + 211) 264 14 10 '#B9C4B3' $false
    }
}

# Bottom contextual strip: Gameplay-scale Soil & Dark Stone room + Close-up cluster of Final Family A
$by = 1204
TextAt $g '5. Pass 3 Final Family A Contextual Preview — Gameplay Scale (28 px/cell) on Light Soil & Dark Stone + Close-Up (72 px/cell)' 32 $by 1856 24 15.5 '#EDF1E4' $true
FillRect $g '#3E463C' 32 ($by + 25) 1856 1

function DrawRoom28($g, $soilImg, $rockImg, [int]$ox, [int]$oy, [bool]$dark) {
    $c = 28
    DrawTerrain $g $soilImg $rockImg $ox $oy (11 * $c) (9 * $c) $dark $c
    $ax = $ox + 5.5 * $c; $ay = $oy + 4.5 * $c
    $smalls = @(@(1.5,1.5),@(2.5,1.5),@(3.5,1.5),@(7.5,1.5),@(8.5,1.5),@(9.5,1.5),@(1.5,4.5),@(2.5,4.5),@(8.5,4.5),@(9.5,4.5))
    $larges = @(@(3.0,7.0),@(8.0,7.0))
    $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(145, 120, 220, 235), 1.3)
    $pen.DashPattern = @(4,3)
    try {
        foreach ($sc in $smalls) { $g.DrawLine($pen, $ax, $ay, ($ox + $sc[0] * $c), ($oy + $sc[1] * $c)) }
        foreach ($lc in $larges) { $g.DrawLine($pen, $ax, $ay, ($ox + $lc[0] * $c), ($oy + $lc[1] * $c)) }
    } finally { $pen.Dispose() }
    foreach ($sc in $smalls) { DrawThing $g "$exp3\SmallStorageBowlA_v3.png" ($ox + $sc[0] * $c) ($oy + $sc[1] * $c) 1.0 1.0 $c }
    foreach ($lc in $larges) { DrawThing $g "$exp3\LargeStorageBowlA_v3.png" ($ox + $lc[0] * $c) ($oy + $lc[1] * $c) 1.9 1.9 $c }
    DrawThing $g "$exp3\FeedingAltarA_v3.png" $ax $ay 1.05 1.1 $c
}

TextAt $g 'LIGHT SOIL · 11x9 STORAGE ROOM (28 px/cell)' 32 ($by + 36) 320 16 11 '#CFE2BA' $true
DrawRoom28 $g $soil $rock 32 ($by + 54) $false

TextAt $g 'DARK STONE · 11x9 STORAGE ROOM (28 px/cell)' 360 ($by + 36) 320 16 11 '#CFE2BA' $true
DrawRoom28 $g $soil $rock 360 ($by + 54) $true

TextAt $g 'CLOSE-UP · FAMILY A + NATIVE SMALLALTAR & URN (72 px/cell)' 692 ($by + 36) 500 16 11 '#CFE2BA' $true
DrawTerrain $g $soil $rock 692 ($by + 54) 504 252 $false 72
for ($i = 0; $i -lt 3; $i++) { DrawThing $g "$exp3\SmallStorageBowlA_v3.png" (692 + (0.8 + $i) * 72) ($by + 54 + 0.75 * 72) 1.0 1.0 72 }
DrawThing $g "$exp3\FeedingAltarA_v3.png" (692 + 1.5 * 72) ($by + 54 + 2.4 * 72) 1.05 1.1 72
DrawThing $g "$exp3\LargeStorageBowlA_v3.png" (692 + 4.3 * 72) ($by + 54 + 2.1 * 72) 1.9 1.9 72
DrawThing $g "$natExt\Altar1x1_south.png" (692 + 4.7 * 72) ($by + 54 + 0.72 * 72) 1.0 1.0 72 $graniteSim
DrawThing $g "$natExt\Urn.png" (692 + 6.0 * 72) ($by + 54 + 0.72 * 72) 1.0 1.0 72 $graniteSim

# Written summary card on bottom right
FillRect $g '#262C25' 1218 ($by + 36) 670 270
DrawRect $g '#444D41' 1218 ($by + 36) 670 270 1
TextAt $g 'Pass 3 Correction Summary' 1236 ($by + 48) 630 22 15 '#E5ECD9' $true
$notes = @(
    '• Family A Polish: Removed pillowy radial stone domes in favor of crisp flat directional granite planes, slight left/right chamfer asymmetry, and natural wooden rim thickness drift.',
    '• FeedingAltarA_v3: Enlarged & flattened the stone offering tray inside a thinner muted-jade collar so it reads immediately as a usable food-offering surface at 28 px/cell.',
    '• LargeStorageBowlB_v3: Rebuilt from the rounded-square tub into a shallower wide oval dish on a chamfered stone platform. Viable as a standalone alternate, though LargeStorageBowlA_v3 aligns better with SmallStorageBowlA_v3 and FeedingAltarA_v3.',
    '• Recommended Final Set: SmallStorageBowlA_v3 + LargeStorageBowlA_v3 + FeedingAltarA_v3.'
)
$ny = $by + 78
foreach ($n in $notes) {
    TextAt $g $n 1236 $ny 636 48 11.5 '#D0D9C9' $false
    $ny += 50
}

$out = Join-Path $sheetsDir 'pass3-correction-comparison.png'
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
$soil.Dispose(); $rock.Dispose()
Write-Host "Wrote $out"
