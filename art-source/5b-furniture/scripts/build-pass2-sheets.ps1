$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$sourcePass2 = $PSScriptRoot
$work = Split-Path -Parent (Split-Path -Parent $sourcePass2)
$natExt = Join-Path $work 'references\native-extracted'
$exp1 = Join-Path $work 'export'
$exp2 = Join-Path $work 'export\pass2'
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

# ==============================================================================
# SHEET A: PASS 1 VS PASS 2 + MOST RELEVANT NATIVE SPRITES + GAMEPLAY SCALE
# ==============================================================================
$W = 1960; $H = 1480
$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1E231D'))
$g.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g 'Revision II · Pass 1 vs Pass 2 & Native RimWorld Parity Comparison' 32 20 1600 40 28 '#F1F2E6' $true
TextAt $g 'SIMULATED PREVIEW (NO GAME RUN)  /  OVERHEAD PROJECTION (~70-75 DEG), SIMPLIFIED VALUE GROUPS & RASTER VARIATION  /  GAMEPLAY SCALE = 28 PX/CELL' 34 56 1880 22 12.5 '#A9BC95' $false

$rows = @(
    @{
        Title = 'Asset A · Small Gu Storage Bowl (1x1 · 128x128) — Pass 1 Preserved vs Pass 2 Overhead Raster Revisions vs Native References'
        Y = 94
        Cards = @(
            @{ Name='Pass 1 · Alt A (Preserved)'; Sub='Vector front-heavy SVG · (1.0,1.0)'; File="$exp1\SmallStorageBowlA.png"; DW=1.0; DH=1.0; Tag='P1'; T=$null },
            @{ Name='Pass 1 · Alt B (Preserved)'; Sub='Vector waisted plinth · (1.0,1.0)'; File="$exp1\SmallStorageBowlB.png"; DW=1.0; DH=1.0; Tag='P1'; T=$null },
            @{ Name='Pass 2 · Alt A (Revised)'; Sub='Overhead stone block + shallow dish · (1.0,1.0)'; File="$exp2\SmallStorageBowlA_v2.png"; DW=1.0; DH=1.0; Tag='P2'; T=$null },
            @{ Name='Pass 2 · Alt B (Revised)'; Sub='Chamfered block + thick-lipped dish · (1.0,1.0)'; File="$exp2\SmallStorageBowlB_v2.png"; DW=1.0; DH=1.0; Tag='P2'; T=$null },
            @{ Name='Native · PlantPot (Granite)'; Sub='Core 64x64 · Overhead rim+bowl ratio'; File="$natExt\PlantPot.png"; DW=0.95; DH=0.95; Tag='NAT'; T=$graniteSim },
            @{ Name='Native · Urn (Granite)'; Sub='Core 64x64 · Soft value shading'; File="$natExt\Urn.png"; DW=1.0; DH=1.0; Tag='NAT'; T=$graniteSim }
        )
    },
    @{
        Title = 'Asset B · Large Gu Storage Bowl (2x2 · 256x256) — Cabinet Panels Removed; Broad Top-Down Clan Basin on Solid Stone Dais'
        Y = 546
        Cards = @(
            @{ Name='Pass 1 · Alt A (Preserved)'; Sub='Cabinet-like front panels · (1.9,1.9)'; File="$exp1\LargeStorageBowlA.png"; DW=1.9; DH=1.9; Tag='P1'; T=$null },
            @{ Name='Pass 1 · Alt B (Preserved)'; Sub='Four-pier octagonal SVG · (1.9,1.9)'; File="$exp1\LargeStorageBowlB.png"; DW=1.9; DH=1.9; Tag='P1'; T=$null },
            @{ Name='Pass 2 · Alt A (Revised)'; Sub='Monolithic dais + round wood basin · (1.9,1.9)'; File="$exp2\LargeStorageBowlA_v2.png"; DW=1.9; DH=1.9; Tag='P2'; T=$null },
            @{ Name='Pass 2 · Alt B (Revised)'; Sub='Stepped platform + squircle basin · (1.9,1.9)'; File="$exp2\LargeStorageBowlB_v2.png"; DW=1.9; DH=1.9; Tag='P2'; T=$null },
            @{ Name='Native · RusticTable2x2'; Sub='Ideology 256x256 · Overhead 2x2 massing'; File="$natExt\RusticTable2x2_north.png"; DW=4.0; DH=4.0; Tag='NAT'; T=$woodSim },
            @{ Name='Native · Brazier (Granite)'; Sub='Royalty 64x64 · Open basin proportion'; File="$natExt\Brazier.png"; DW=1.0; DH=1.0; Tag='NAT'; T=$graniteSim }
        )
    },
    @{
        Title = 'Asset C · Gu Feeding Pillar / Offering Altar (1x1 · 128x128) — Grounded Ideology-Style Offering Altar (No Terminal / Birdbath)'
        Y = 998
        Cards = @(
            @{ Name='Pass 1 · Alt A (Preserved)'; Sub='Terminal-like green box · (1.1,1.15)'; File="$exp1\FeedingAltarA.png"; DW=1.1; DH=1.15; Tag='P1'; T=$null },
            @{ Name='Pass 1 · Alt B (Preserved)'; Sub='Birdbath-like pedestal · (1.1,1.15)'; File="$exp1\FeedingAltarB.png"; DW=1.1; DH=1.15; Tag='P1'; T=$null },
            @{ Name='Pass 2 · Alt A (Revised)'; Sub='Stone offering altar + jade collar · (1.05,1.1)'; File="$exp2\FeedingAltarA_v2.png"; DW=1.05; DH=1.1; Tag='P2'; T=$null },
            @{ Name='Pass 2 · Alt B (Revised)'; Sub='Wood+stone shrine altar + jade · (1.05,1.1)'; File="$exp2\FeedingAltarB_v2.png"; DW=1.05; DH=1.1; Tag='P2'; T=$null },
            @{ Name='Native · SmallAltar (Granite)'; Sub='Ideology 128x128 · 80% top / 18% step'; File="$natExt\Altar1x1_south.png"; DW=1.0; DH=1.0; Tag='NAT'; T=$graniteSim },
            @{ Name='Native · IncenseShrine'; Sub='Ideology 128x128 · Baked timber altar'; File="$natExt\IncenseShrine.png"; DW=2.0; DH=2.0; Tag='NAT'; T=$null }
        )
    }
)

foreach ($row in $rows) {
    TextAt $g $row.Title 32 $row.Y 1896 26 16.5 '#EDF1E4' $true
    FillRect $g '#3E463C' 32 ($row.Y + 28) 1896 1
    for ($i = 0; $i -lt $row.Cards.Count; $i++) {
        $c = $row.Cards[$i]
        $cx = 32 + $i * 318
        $cy = $row.Y + 38
        $bg = if ($c.Tag -eq 'P2') { '#2B3729' } elseif ($c.Tag -eq 'P1') { '#2E2B2A' } else { '#292E29' }
        $border = if ($c.Tag -eq 'P2') { '#729A63' } elseif ($c.Tag -eq 'P1') { '#685552' } else { '#444C42' }
        $ink = if ($c.Tag -eq 'P2') { '#D8EEBE' } elseif ($c.Tag -eq 'P1') { '#DFC8C3' } else { '#D8DDD2' }
        FillRect $g $bg $cx $cy 304 394
        DrawRect $g $border $cx $cy 304 394 $(if ($c.Tag -eq 'P2') { 2 } else { 1 })

        TextAt $g $c.Name ($cx + 12) ($cy + 10) 280 22 15 $ink $true
        TextAt $g $c.Sub ($cx + 12) ($cy + 34) 280 30 11 '#ACB7A6' $false

        FillRect $g '#757267' ($cx + 12) ($cy + 68) 280 168
        DrawEqualCanvas $g $c.File ($cx + 12) ($cy + 68) 280 168 152 $c.T
        TextAt $g 'EQUAL-CANVAS · SILHOUETTE & SHADING' ($cx + 12) ($cy + 240) 280 16 10.5 '#9AA794' $false

        DrawTerrain $g $soil $rock ($cx + 12) ($cy + 262) 136 102 $false 0
        DrawTerrain $g $soil $rock ($cx + 156) ($cy + 262) 136 102 $true 0
        DrawThing $g $c.File ($cx + 12 + 68) ($cy + 262 + 51) $c.DW $c.DH 28 $c.T
        DrawThing $g $c.File ($cx + 156 + 68) ($cy + 262 + 51) $c.DW $c.DH 28 $c.T
        TextAt $g '28 PX/CELL · SOIL           DARK STONE' ($cx + 12) ($cy + 368) 280 18 11 '#B9C4B3' $false
    }
}

TextAt $g 'Note: Native grayscale textures (PlantPot, Urn, RusticTable2x2, Brazier, SmallAltar) are simulated with Core Granite/WoodLog tint multiply so value contrast matches in-game appearance.' 32 1446 1896 22 12 '#9DA898' $false

$outA = Join-Path $sheetsDir 'pass2-vs-pass1-comparison.png'
$bmp.Save($outA, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
Write-Host "Wrote $outA"

# ==============================================================================
# SHEET B: PASS 2 CONTEXTUAL (LIGHT/DARK TERRAIN, NATIVE LINEUP, ADJACENT, REPO, FULL ROOM)
# ==============================================================================
$W2 = 1800; $H2 = 1480
$bmp2 = [System.Drawing.Bitmap]::new($W2, $H2)
$g2 = [System.Drawing.Graphics]::FromImage($bmp2)
$g2.Clear((Ink '#1E231D'))
$g2.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g2 'Revision II · Pass 2 Contextual Terrain, Native Lineup & Storage-Room Arrangement' 32 20 1600 40 28 '#F1F2E6' $true
TextAt $g2 'SIMULATED PREVIEW (NO GAME RUN)  /  GAMEPLAY SCALE (28 PX/CELL) + CLOSE-UP (72 PX/CELL)  /  GRANITE & WOOD TINTED NATIVE FURNITURE FOR PARITY' 34 56 1730 22 12.5 '#A9BC95' $false

# Section 1: Native furniture alongside Pass 2 on Light Soil & Dark Stone
TextAt $g2 '1. Pass 2 Sprites Beside Native RimWorld Furniture (Light Soil & Dark Rough Stone · 28 px/cell & 72 px/cell Close-Up)' 32 92 1736 24 16 '#EDF1E4' $true
FillRect $g2 '#3E463C' 32 118 1736 1

$lineup = @(
    @{ L='Urn'; F="$natExt\Urn.png"; DW=1.0; DH=1.0; T=$graniteSim; X=1.4 },
    @{ L='PlantPot'; F="$natExt\PlantPot.png"; DW=0.95; DH=0.95; T=$graniteSim; X=2.9 },
    @{ L='Sm R2-A'; F="$exp2\SmallStorageBowlA_v2.png"; DW=1.0; DH=1.0; T=$null; X=4.7 },
    @{ L='Sm R2-B'; F="$exp2\SmallStorageBowlB_v2.png"; DW=1.0; DH=1.0; T=$null; X=6.6 },
    @{ L='Shelf 1x1'; F="$natExt\ShelfSmall_south.png"; DW=2.0; DH=2.0; T=$woodSim; X=8.7 },
    @{ L='Large R2-A'; F="$exp2\LargeStorageBowlA_v2.png"; DW=1.9; DH=1.9; T=$null; X=11.3 },
    @{ L='Large R2-B'; F="$exp2\LargeStorageBowlB_v2.png"; DW=1.9; DH=1.9; T=$null; X=14.2 },
    @{ L='SmallAltar'; F="$natExt\Altar1x1_south.png"; DW=1.0; DH=1.0; T=$graniteSim; X=16.8 },
    @{ L='Altar R2-A'; F="$exp2\FeedingAltarA_v2.png"; DW=1.05; DH=1.1; T=$null; X=18.9 },
    @{ L='Altar R2-B'; F="$exp2\FeedingAltarB_v2.png"; DW=1.05; DH=1.1; T=$null; X=21.2 },
    @{ L='Incense'; F="$natExt\IncenseShrine.png"; DW=2.0; DH=2.0; T=$null; X=24.1 },
    @{ L='Brazier'; F="$natExt\Brazier.png"; DW=1.0; DH=1.0; T=$graniteSim; X=27.0 }
)

TextAt $g2 'GAMEPLAY SCALE (28 px/cell) · LIGHT SOIL' 32 130 600 18 12 '#CFE2BA' $true
TextAt $g2 'GAMEPLAY SCALE (28 px/cell) · DARK ROUGH STONE' 910 130 600 18 12 '#CFE2BA' $true
DrawTerrain $g2 $soil $rock 32 152 858 112 $false 28
DrawTerrain $g2 $soil $rock 910 152 858 112 $true 28
foreach ($it in $lineup) {
    DrawThing $g2 $it.F (32 + $it.X * 28) (152 + 56) $it.DW $it.DH 28 $it.T
    DrawThing $g2 $it.F (910 + $it.X * 28) (152 + 56) $it.DW $it.DH 28 $it.T
    TextAt $g2 $it.L (32 + $it.X * 28 - 30) 268 68 16 10.5 '#D5DDD0' $false
    TextAt $g2 $it.L (910 + $it.X * 28 - 30) 268 68 16 10.5 '#D5DDD0' $false
}

TextAt $g2 'CLOSE-UP (72 px/cell) · LIGHT SOIL (LEFT) & DARK STONE (RIGHT)' 32 292 1500 18 12 '#CFE2BA' $true
DrawTerrain $g2 $soil $rock 32 314 858 192 $false 72
DrawTerrain $g2 $soil $rock 910 314 858 192 $true 72
$closeL = @(
    @{ L='PlantPot'; F="$natExt\PlantPot.png"; DW=0.95; DH=0.95; T=$graniteSim; X=0.8 },
    @{ L='Small R2-A'; F="$exp2\SmallStorageBowlA_v2.png"; DW=1.0; DH=1.0; T=$null; X=2.1 },
    @{ L='Small R2-B'; F="$exp2\SmallStorageBowlB_v2.png"; DW=1.0; DH=1.0; T=$null; X=3.4 },
    @{ L='Large R2-A'; F="$exp2\LargeStorageBowlA_v2.png"; DW=1.9; DH=1.9; T=$null; X=5.3 },
    @{ L='Large R2-B'; F="$exp2\LargeStorageBowlB_v2.png"; DW=1.9; DH=1.9; T=$null; X=7.5 },
    @{ L='SmallAltar'; F="$natExt\Altar1x1_south.png"; DW=1.0; DH=1.0; T=$graniteSim; X=9.3 },
    @{ L='Altar R2-A'; F="$exp2\FeedingAltarA_v2.png"; DW=1.05; DH=1.1; T=$null; X=10.8 }
)
foreach ($ci in $closeL) {
    DrawThing $g2 $ci.F (32 + $ci.X * 72) (314 + 96) $ci.DW $ci.DH 72 $ci.T
    TextAt $g2 $ci.L (32 + $ci.X * 72 - 36) 510 80 16 11 '#D5DDD0' $false
}
$closeR = @(
    @{ L='Urn'; F="$natExt\Urn.png"; DW=1.0; DH=1.0; T=$graniteSim; X=0.8 },
    @{ L='Small R2-A'; F="$exp2\SmallStorageBowlA_v2.png"; DW=1.0; DH=1.0; T=$null; X=2.1 },
    @{ L='Small R2-B'; F="$exp2\SmallStorageBowlB_v2.png"; DW=1.0; DH=1.0; T=$null; X=3.4 },
    @{ L='Large R2-A'; F="$exp2\LargeStorageBowlA_v2.png"; DW=1.9; DH=1.9; T=$null; X=5.3 },
    @{ L='Large R2-B'; F="$exp2\LargeStorageBowlB_v2.png"; DW=1.9; DH=1.9; T=$null; X=7.5 },
    @{ L='Brazier'; F="$natExt\Brazier.png"; DW=1.0; DH=1.0; T=$graniteSim; X=9.3 },
    @{ L='Altar R2-B'; F="$exp2\FeedingAltarB_v2.png"; DW=1.05; DH=1.1; T=$null; X=10.8 }
)
foreach ($ci in $closeR) {
    DrawThing $g2 $ci.F (910 + $ci.X * 72) (314 + 96) $ci.DW $ci.DH 72 $ci.T
    TextAt $g2 $ci.L (910 + $ci.X * 72 - 36) 510 80 16 11 '#D5DDD0' $false
}

# Section 2: Adjacent Small Bowls + Large Bowls Repository
TextAt $g2 '2. Adjacent Small Bowls (4x1 Row) & Clan Large-Bowl Repository (2x2 Grid) — Gameplay (28 px) & Close-Up (72 px)' 32 544 1736 24 16 '#EDF1E4' $true
FillRect $g2 '#3E463C' 32 570 1736 1

# Left block: Small bowl adjacent rows
TextAt $g2 'SMALL BOWLS ADJACENT · R2-A (SOIL & DARK STONE, 28 px/cell + 72 px/cell)' 32 584 620 18 11.5 '#CFE2BA' $true
DrawTerrain $g2 $soil $rock 32 606 196 84 $false 28
DrawTerrain $g2 $soil $rock 240 606 196 84 $true 28
for ($k = 0; $k -lt 4; $k++) {
    DrawThing $g2 "$exp2\SmallStorageBowlA_v2.png" (32 + (2.0 + $k) * 28) (606 + 42) 1.0 1.0 28
    DrawThing $g2 "$exp2\SmallStorageBowlA_v2.png" (240 + (2.0 + $k) * 28) (606 + 42) 1.0 1.0 28
}
DrawTerrain $g2 $soil $rock 452 606 360 198 $false 72
for ($k = 0; $k -lt 4; $k++) {
    DrawThing $g2 "$exp2\SmallStorageBowlA_v2.png" (452 + (1.0 + $k) * 72) (606 + 99) 1.0 1.0 72
}

TextAt $g2 'SMALL BOWLS ADJACENT · R2-B (SOIL & DARK STONE, 28 px/cell)' 32 702 420 18 11.5 '#CFE2BA' $true
DrawTerrain $g2 $soil $rock 32 722 196 84 $false 28
DrawTerrain $g2 $soil $rock 240 722 196 84 $true 28
for ($k = 0; $k -lt 4; $k++) {
    DrawThing $g2 "$exp2\SmallStorageBowlB_v2.png" (32 + (2.0 + $k) * 28) (722 + 42) 1.0 1.0 28
    DrawThing $g2 "$exp2\SmallStorageBowlB_v2.png" (240 + (2.0 + $k) * 28) (722 + 42) 1.0 1.0 28
}

# Right block: Large bowls repository
TextAt $g2 'LARGE BOWLS REPOSITORY · R2-A (SOIL) & R2-B (DARK STONE) — 28 px/cell & 72 px/cell' 846 584 880 18 11.5 '#CFE2BA' $true
DrawTerrain $g2 $soil $rock 846 606 196 196 $false 28
DrawTerrain $g2 $soil $rock 1054 606 196 196 $true 28
foreach ($gx in @(2.0, 5.0)) {
    foreach ($gy in @(2.0, 5.0)) {
        DrawThing $g2 "$exp2\LargeStorageBowlA_v2.png" (846 + $gx * 28) (606 + $gy * 28) 1.9 1.9 28
        DrawThing $g2 "$exp2\LargeStorageBowlB_v2.png" (1054 + $gx * 28) (606 + $gy * 28) 1.9 1.9 28
    }
}
DrawTerrain $g2 $soil $rock 1268 606 244 196 $false 64
DrawTerrain $g2 $soil $rock 1524 606 244 196 $true 64
foreach ($gx in @(1.0, 2.8)) {
    foreach ($gy in @(0.85, 2.25)) {
        DrawThing $g2 "$exp2\LargeStorageBowlA_v2.png" (1268 + $gx * 64) (606 + $gy * 64) 1.9 1.9 64
        DrawThing $g2 "$exp2\LargeStorageBowlB_v2.png" (1524 + $gx * 64) (606 + $gy * 64) 1.9 1.9 64
    }
}

# Section 3: Complete Storage-Room Arrangement with Central Feeding Altar
TextAt $g2 '3. Complete 11x9 Clan Storage-Room Arrangement with Central Feeding Altar (Gameplay Scale 28 px/cell & Close-Up 72 px/cell)' 32 828 1736 24 16 '#EDF1E4' $true
FillRect $g2 '#3E463C' 32 854 1736 1

function DrawRoom($g, $soilImg, $rockImg, [int]$ox, [int]$oy, [int]$cellPx, [bool]$dark, [string]$smallFile, [string]$largeFile, [string]$altarFile) {
    DrawTerrain $g $soilImg $rockImg $ox $oy (11 * $cellPx) (9 * $cellPx) $dark $cellPx
    $ax = $ox + 5.5 * $cellPx; $ay = $oy + 4.5 * $cellPx
    $smallCoords = @(
        @(1.5, 1.5), @(2.5, 1.5), @(3.5, 1.5),
        @(7.5, 1.5), @(8.5, 1.5), @(9.5, 1.5),
        @(1.5, 4.5), @(2.5, 4.5),
        @(8.5, 4.5), @(9.5, 4.5)
    )
    $largeCoords = @(@(3.0, 7.0), @(8.0, 7.0))
    $linkPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(145, 120, 220, 235), 1.3)
    $linkPen.DashPattern = @(4, 3)
    try {
        foreach ($sc in $smallCoords) { $g.DrawLine($linkPen, $ax, $ay, ($ox + $sc[0] * $cellPx), ($oy + $sc[1] * $cellPx)) }
        foreach ($lc in $largeCoords) { $g.DrawLine($linkPen, $ax, $ay, ($ox + $lc[0] * $cellPx), ($oy + $lc[1] * $cellPx)) }
    } finally { $linkPen.Dispose() }
    foreach ($sc in $smallCoords) { DrawThing $g $smallFile ($ox + $sc[0] * $cellPx) ($oy + $sc[1] * $cellPx) 1.0 1.0 $cellPx }
    foreach ($lc in $largeCoords) { DrawThing $g $largeFile ($ox + $lc[0] * $cellPx) ($oy + $lc[1] * $cellPx) 1.9 1.9 $cellPx }
    DrawThing $g $altarFile $ax $ay 1.05 1.1 $cellPx
}

$roomSpecs = @(
    @{ T='Pass 2 Family A · Light Soil (28 px)'; X=32; Dark=$false; S="$exp2\SmallStorageBowlA_v2.png"; L="$exp2\LargeStorageBowlA_v2.png"; A="$exp2\FeedingAltarA_v2.png"; Hi=$true },
    @{ T='Pass 2 Family A · Dark Stone (28 px)'; X=416; Dark=$true; S="$exp2\SmallStorageBowlA_v2.png"; L="$exp2\LargeStorageBowlA_v2.png"; A="$exp2\FeedingAltarA_v2.png"; Hi=$true },
    @{ T='Hybrid (Small A + Large A + Altar B) · Soil'; X=800; Dark=$false; S="$exp2\SmallStorageBowlA_v2.png"; L="$exp2\LargeStorageBowlA_v2.png"; A="$exp2\FeedingAltarB_v2.png"; Hi=$false },
    @{ T='Pass 2 Family B · Dark Stone (28 px)'; X=1184; Dark=$true; S="$exp2\SmallStorageBowlB_v2.png"; L="$exp2\LargeStorageBowlB_v2.png"; A="$exp2\FeedingAltarB_v2.png"; Hi=$false }
)

foreach ($rs in $roomSpecs) {
    FillRect $g2 '#2A3028' $rs.X 868 368 308
    DrawRect $g2 $(if ($rs.Hi) { '#6B915C' } else { '#444D41' }) $rs.X 868 368 308 $(if ($rs.Hi) { 2 } else { 1 })
    TextAt $g2 $rs.T ($rs.X + 12) 878 344 20 13.5 '#E2EED6' $true
    DrawRoom $g2 $soil $rock ($rs.X + 30) 906 28 $rs.Dark $rs.S $rs.L $rs.A
}

# Close-up cluster (72 px/cell) at bottom left + center + Revision notes at right
function DrawCluster72($g, $soilImg, $rockImg, [int]$ox, [int]$oy, [bool]$dark, [string]$sFile, [string]$lFile, [string]$aFile) {
    DrawTerrain $g $soilImg $rockImg $ox $oy 432 252 $dark 72
    for ($i = 0; $i -lt 3; $i++) { DrawThing $g $sFile ($ox + (1.0 + $i) * 72) ($oy + 0.75 * 72) 1.0 1.0 72 }
    DrawThing $g $aFile ($ox + 1.5 * 72) ($oy + 2.4 * 72) 1.05 1.1 72
    DrawThing $g $lFile ($ox + 4.3 * 72) ($oy + 2.1 * 72) 1.9 1.9 72
    DrawThing $g "$natExt\Altar1x1_south.png" ($ox + 5.1 * 72) ($oy + 0.75 * 72) 1.0 1.0 72 $graniteSim
}
TextAt $g2 'CLOSE-UP CLUSTER (72 px/cell) · FAMILY A + NATIVE ALTAR REF (SOIL)' 32 1192 480 18 11.5 '#CFE2BA' $true
DrawCluster72 $g2 $soil $rock 32 1212 $false "$exp2\SmallStorageBowlA_v2.png" "$exp2\LargeStorageBowlA_v2.png" "$exp2\FeedingAltarA_v2.png"

TextAt $g2 'CLOSE-UP CLUSTER (72 px) · HYBRID (ALTAR B, DARK STONE)' 486 1192 440 18 11.5 '#CFE2BA' $true
DrawCluster72 $g2 $soil $rock 486 1212 $true "$exp2\SmallStorageBowlA_v2.png" "$exp2\LargeStorageBowlA_v2.png" "$exp2\FeedingAltarB_v2.png"

FillRect $g2 '#262C25' 942 1192 826 272
DrawRect $g2 '#444D41' 942 1192 826 272 1
TextAt $g2 'Revision II Improvements Summary (Simulated Preview)' 960 1206 780 24 15 '#E5ECD9' $true
$revNotes = @(
    '1. Perspective: Shifted all three assets from ~50% front-cabinet height to RimWorld ~70-75° overhead projection (68-80% top surface / 18-30% front plinth), matching SmallAltar, PlantPot and RusticTable2x2.',
    '2. Geometry & Shading: Replaced SVG wireframe boxes, nested bevels, rectangular cabinet recesses and concentric rings with 2x supersampled raster SDFs, gentle organic stone/wood wobble, zero internal strokes, and broad directional value groups.',
    '3. Feeding Altar Redesign: Replaced Pass 1 terminal/birdbath silhouettes with grounded Ideology-inspired offering altars — R2-A (stone slab + raised back crest + carved offering dish with subtle jade collar) and R2-B (warm timber + granite corner bosses + jade-rimmed stone offering dish).',
    '4. Recommendation: Pass 2 Family A (Small R2-A + Large R2-A + Altar R2-A) for crispest stone+wood architectural unity, or Hybrid (Small R2-A + Large R2-A + Altar R2-B) if warmer wood on the central altar is preferred.'
)
$ny = 1238
foreach ($rn in $revNotes) {
    TextAt $g2 $rn 960 $ny 790 54 12 '#D0D9C9' $false
    $ny += 56
}

$outB = Join-Path $sheetsDir 'pass2-contextual-and-arrangement.png'
$bmp2.Save($outB, [System.Drawing.Imaging.ImageFormat]::Png)
$g2.Dispose(); $bmp2.Dispose()
$soil.Dispose(); $rock.Dispose()
Write-Host "Wrote $outB"
