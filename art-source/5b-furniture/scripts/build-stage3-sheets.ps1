$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$work = Join-Path $repo 'art-work\5b'
$natExt = Join-Path $work 'references\native-extracted'
$expDir = Join-Path $work 'export'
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

function DrawTerrain($g, $soilImg, $rockImg, [int]$x, [int]$y, [int]$w, [int]$h, [bool]$dark, [int]$cellPx) {
    $img = if ($dark) { $rockImg } else { $soilImg }
    $tileSpan = 512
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
    # Subtle cell grid overlay so footprint proportions are verifiable
    $gridColor = if ($dark) { [System.Drawing.Color]::FromArgb(38, 190, 200, 185) } else { [System.Drawing.Color]::FromArgb(35, 35, 30, 25) }
    $pen = [System.Drawing.Pen]::new($gridColor, 1)
    try {
        for ($gx = $x + $cellPx; $gx -lt $x + $w; $gx += $cellPx) { $g.DrawLine($pen, $gx, $y, $gx, $y + $h) }
        for ($gy = $y + $cellPx; $gy -lt $y + $h; $gy += $cellPx) { $g.DrawLine($pen, $x, $gy, $x + $w, $gy) }
    } finally { $pen.Dispose() }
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
            # Approximate RimWorld material tint multiply (keep bright rim/outline contrast realistic)
            $cm = [System.Drawing.Imaging.ColorMatrix]::new()
            $cm.Matrix00 = $tintRgb[0] / 255.0
            $cm.Matrix11 = $tintRgb[1] / 255.0
            $cm.Matrix22 = $tintRgb[2] / 255.0
            $attr = [System.Drawing.Imaging.ImageAttributes]::new()
            $attr.SetColorMatrix($cm)
            $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $pw, $ph), 0, 0, $img.Width, $img.Height, [System.Drawing.GraphicsUnit]::Pixel, $attr)
            $attr.Dispose()
        }
    } finally { $img.Dispose() }
}

$soil = [System.Drawing.Image]::FromFile("$natExt\Soil.png")
$rock = [System.Drawing.Image]::FromFile("$natExt\RoughStone.png")

# Core RimWorld Stuff RGBs (brightened slightly to reflect daylight map illumination ~1.25x in simulated preview)
$graniteSim = @(142, 130, 132)
$woodSim = @(156, 114, 79)

# ==============================================================================
# SHEET 3A: LIGHT/DARK TERRAIN + NATIVE FURNITURE + ADJACENT SMALL + REPO LARGE
# ==============================================================================
$W = 1780; $H = 1480
$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1E231D'))
$g.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g 'Stage 3A · Contextual Comparison: Terrain, Native Furniture, Adjacent Rows & Repository' 32 20 1500 40 28 '#F1F2E6' $true
TextAt $g 'SIMULATED PREVIEW (NO GAME RUN)  /  GAMEPLAY SCALE = 28 PX/CELL, CLOSE-UP = 72 PX/CELL  /  NATIVE STUFF SPRITES TINTED TO GRANITE/WOOD FOR REALISTIC SCENE CONTRAST' 34 56 1710 22 12.5 '#A9BC95' $false

# Section 1: Native furniture alongside proposed assets (Light Soil & Dark Rough Stone, 28px & 72px)
$s1y = 92
TextAt $g '1. Native Furniture Alongside Proposed 5B Assets (Light Soil vs Dark Stone · Actual & Proposed Def Draw Sizes)' 32 $s1y 1680 24 16 '#EDF1E4' $true
FillRect $g '#3E463C' 32 ($s1y + 26) 1716 1

# Lineup specs: (label, file, cellsW, cellsH, drawW, drawH, tint)
$lineup = @(
    @{ L='Urn'; F="$natExt\Urn.png"; CW=1; CH=1; DW=1.0; DH=1.0; T=$graniteSim },
    @{ L='PlantPot'; F="$natExt\PlantPot.png"; CW=1; CH=1; DW=1.0; DH=1.0; T=$graniteSim },
    @{ L='Small A'; F="$expDir\SmallStorageBowlA.png"; CW=1; CH=1; DW=1.0; DH=1.0; T=$null },
    @{ L='Small B'; F="$expDir\SmallStorageBowlB.png"; CW=1; CH=1; DW=1.0; DH=1.0; T=$null },
    @{ L='Shelf 1x1'; F="$natExt\ShelfSmall_south.png"; CW=1; CH=1; DW=2.0; DH=2.0; T=$woodSim },
    @{ L='Large A'; F="$expDir\LargeStorageBowlA.png"; CW=2; CH=2; DW=1.9; DH=1.9; T=$null },
    @{ L='Large B'; F="$expDir\LargeStorageBowlB.png"; CW=2; CH=2; DW=1.9; DH=1.9; T=$null },
    @{ L='SmallAltar'; F="$natExt\Altar1x1_south.png"; CW=1; CH=1; DW=1.0; DH=1.0; T=$graniteSim },
    @{ L='Altar A'; F="$expDir\FeedingAltarA.png"; CW=1; CH=1; DW=1.1; DH=1.15; T=$null },
    @{ L='Altar B'; F="$expDir\FeedingAltarB.png"; CW=1; CH=1; DW=1.1; DH=1.15; T=$null },
    @{ L='Incense'; F="$natExt\IncenseShrine.png"; CW=2; CH=2; DW=2.0; DH=2.0; T=$null },
    @{ L='Brazier'; F="$natExt\Brazier.png"; CW=1; CH=1; DW=1.0; DH=1.0; T=$graniteSim }
)

# Gameplay scale strip (28 px/cell, 24 cells wide x 4 cells tall) -> 672 x 112 each
$gxL = 32; $gxD = 900; $gyPlay = $s1y + 38
TextAt $g 'GAMEPLAY SCALE (28 px/cell) · LIGHT SOIL' $gxL $gyPlay 600 18 12 '#CFE2BA' $true
TextAt $g 'GAMEPLAY SCALE (28 px/cell) · DARK ROUGH STONE' $gxD $gyPlay 600 18 12 '#CFE2BA' $true
DrawTerrain $g $soil $rock $gxL ($gyPlay + 22) 840 112 $false 28
DrawTerrain $g $soil $rock $gxD ($gyPlay + 22) 840 112 $true 28

$colOffsets = @(1.5, 3.0, 5.0, 6.5, 8.5, 11.0, 14.0, 16.5, 18.5, 20.5, 23.5, 26.5) # in 28px cells
for ($i = 0; $i -lt $lineup.Count; $i++) {
    $it = $lineup[$i]
    $cxCell = $colOffsets[$i]
    DrawThing $g $it.F ($gxL + $cxCell * 28) ($gyPlay + 22 + 56) $it.DW $it.DH 28 $it.T
    DrawThing $g $it.F ($gxD + $cxCell * 28) ($gyPlay + 22 + 56) $it.DW $it.DH 28 $it.T
    TextAt $g $it.L ($gxL + $cxCell * 28 - 30) ($gyPlay + 138) 64 16 10.5 '#D5DDD0' $false
    TextAt $g $it.L ($gxD + $cxCell * 28 - 30) ($gyPlay + 138) 64 16 10.5 '#D5DDD0' $false
}

# Close-up strip (72 px/cell) on light & dark split across 1716px (23.8 cells -> let's show key subset at 72px/cell!)
$gyClose = $gyPlay + 166
TextAt $g 'CLOSE-UP VIEW (72 px/cell) · LIGHT SOIL (LEFT) & DARK ROUGH STONE (RIGHT) — OUTLINE, EDGE TRANSITIONS & MATERIAL COHESION' 32 $gyClose 1500 18 12 '#CFE2BA' $true
DrawTerrain $g $soil $rock 32 ($gyClose + 22) 856 196 $false 72
DrawTerrain $g $soil $rock 892 ($gyClose + 22) 856 196 $true 72
$closeItems = @(
    @{ L='PlantPot (1x1)'; F="$natExt\PlantPot.png"; DW=0.85; DH=0.85; T=$graniteSim; X=0.8 },
    @{ L='Small A (1.0)'; F="$expDir\SmallStorageBowlA.png"; DW=1.0; DH=1.0; T=$null; X=2.1 },
    @{ L='Small B (1.0)'; F="$expDir\SmallStorageBowlB.png"; DW=1.0; DH=1.0; T=$null; X=3.4 },
    @{ L='Large A (1.9)'; F="$expDir\LargeStorageBowlA.png"; DW=1.9; DH=1.9; T=$null; X=5.4 },
    @{ L='Large B (1.9)'; F="$expDir\LargeStorageBowlB.png"; DW=1.9; DH=1.9; T=$null; X=7.6 },
    @{ L='SmallAltar'; F="$natExt\Altar1x1_south.png"; DW=1.0; DH=1.0; T=$graniteSim; X=9.3 },
    @{ L='Altar A (1.1x1.15)'; F="$expDir\FeedingAltarA.png"; DW=1.1; DH=1.15; T=$null; X=10.8 }
)
foreach ($ci in $closeItems) {
    DrawThing $g $ci.F (32 + $ci.X * 72) ($gyClose + 22 + 98) $ci.DW $ci.DH 72 $ci.T
    TextAt $g $ci.L (32 + $ci.X * 72 - 42) ($gyClose + 222) 96 16 11 '#D5DDD0' $false
}
$closeItemsR = @(
    @{ L='Urn (1.0)'; F="$natExt\Urn.png"; DW=1.0; DH=1.0; T=$graniteSim; X=0.8 },
    @{ L='Small A (1.0)'; F="$expDir\SmallStorageBowlA.png"; DW=1.0; DH=1.0; T=$null; X=2.1 },
    @{ L='Small B (1.0)'; F="$expDir\SmallStorageBowlB.png"; DW=1.0; DH=1.0; T=$null; X=3.4 },
    @{ L='Large A (1.9)'; F="$expDir\LargeStorageBowlA.png"; DW=1.9; DH=1.9; T=$null; X=5.4 },
    @{ L='Large B (1.9)'; F="$expDir\LargeStorageBowlB.png"; DW=1.9; DH=1.9; T=$null; X=7.6 },
    @{ L='Brazier (1.0)'; F="$natExt\Brazier.png"; DW=1.0; DH=1.0; T=$graniteSim; X=9.3 },
    @{ L='Altar B (1.1x1.15)'; F="$expDir\FeedingAltarB.png"; DW=1.1; DH=1.15; T=$null; X=10.8 }
)
foreach ($ci in $closeItemsR) {
    DrawThing $g $ci.F (892 + $ci.X * 72) ($gyClose + 22 + 98) $ci.DW $ci.DH 72 $ci.T
    TextAt $g $ci.L (892 + $ci.X * 72 - 42) ($gyClose + 222) 96 16 11 '#D5DDD0' $false
}

# Section 2: Multiple small bowls directly adjacent (Row tiling + Current Def 0.85 vs Proposed 1.0)
$s2y = 556
TextAt $g '2. Multiple Small Bowls Placed Directly Adjacent (4x1 Continuous Row) — Family A vs Family B + Current Def (0.85) Check' 32 $s2y 1680 24 16 '#EDF1E4' $true
FillRect $g '#3E463C' 32 ($s2y + 26) 1716 1

# Four adjacent panels: Gameplay Light A/B, Gameplay Dark A/B, Close-up Light A, Close-up Dark B, plus Current 0.85 check
$y2 = $s2y + 38
TextAt $g 'GAMEPLAY SCALE (28 px/cell) · FAMILY A ON SOIL & DARK STONE' 32 $y2 520 18 11.5 '#CFE2BA' $true
DrawTerrain $g $soil $rock 32 ($y2 + 22) 252 84 $false 28
DrawTerrain $g $soil $rock 296 ($y2 + 22) 252 84 $true 28
for ($k = 0; $k -lt 4; $k++) {
    DrawThing $g "$expDir\SmallStorageBowlA.png" (32 + (2.5 + $k) * 28) ($y2 + 22 + 42) 1.0 1.0 28
    DrawThing $g "$expDir\SmallStorageBowlA.png" (296 + (2.5 + $k) * 28) ($y2 + 22 + 42) 1.0 1.0 28
}
TextAt $g 'FAMILY B ON SOIL & DARK STONE (28 px/cell)' 32 ($y2 + 114) 520 18 11.5 '#CFE2BA' $true
DrawTerrain $g $soil $rock 32 ($y2 + 136) 252 84 $false 28
DrawTerrain $g $soil $rock 296 ($y2 + 136) 252 84 $true 28
for ($k = 0; $k -lt 4; $k++) {
    DrawThing $g "$expDir\SmallStorageBowlB.png" (32 + (2.5 + $k) * 28) ($y2 + 136 + 42) 1.0 1.0 28
    DrawThing $g "$expDir\SmallStorageBowlB.png" (296 + (2.5 + $k) * 28) ($y2 + 136 + 42) 1.0 1.0 28
}

# Close-up adjacent rows (72 px/cell, 5 cells wide = 360px)
TextAt $g 'CLOSE-UP ADJACENT ROW · SMALL BOWL A (72 px/cell, Rec 1.0x1.0)' 574 $y2 560 18 11.5 '#CFE2BA' $true
DrawTerrain $g $soil $rock 574 ($y2 + 22) 360 198 $false 72
for ($k = 0; $k -lt 4; $k++) {
    DrawThing $g "$expDir\SmallStorageBowlA.png" (574 + (1.0 + $k) * 72) ($y2 + 22 + 99) 1.0 1.0 72
}

TextAt $g 'CLOSE-UP ADJACENT ROW · SMALL BOWL B (72 px/cell, Rec 1.0x1.0)' 958 $y2 560 18 11.5 '#CFE2BA' $true
DrawTerrain $g $soil $rock 958 ($y2 + 22) 360 198 $true 72
for ($k = 0; $k -lt 4; $k++) {
    DrawThing $g "$expDir\SmallStorageBowlB.png" (958 + (1.0 + $k) * 72) ($y2 + 22 + 99) 1.0 1.0 72
}

# Current Def drawSize (0.85, 0.85) check box on right
TextAt $g 'CURRENT XML DEF (0.85,0.85) CHECK' 1342 $y2 400 18 11.5 '#E2D4A9' $true
DrawTerrain $g $soil $rock 1342 ($y2 + 22) 406 84 $false 28
DrawTerrain $g $soil $rock 1342 ($y2 + 114) 406 106 $true 56
for ($k = 0; $k -lt 4; $k++) {
    DrawThing $g "$expDir\SmallStorageBowlA.png" (1342 + (2.0 + $k) * 28) ($y2 + 22 + 42) 0.85 0.85 28
    DrawThing $g "$expDir\SmallStorageBowlA.png" (1342 + (1.5 + $k) * 56) ($y2 + 114 + 53) 0.85 0.85 56
}
TextAt $g 'Even at unchanged 0.85 drawSize, Small A tiles cleanly without overlap; 1.0x1.0 fills the cell fuller.' 1342 ($y2 + 224) 406 28 10.5 '#B9C4B3' $false

# Section 3: Multiple Large Bowls in a Repository (2x2 grid of 2x2 bowls with 1-cell aisles)
$s3y = 842
TextAt $g '3. Multiple Large Bowls in a Clan Repository (Four 2x2 Bowls with 1-Cell Walkways) — Family A vs Family B' 32 $s3y 1680 24 16 '#EDF1E4' $true
FillRect $g '#3E463C' 32 ($s3y + 26) 1716 1

$y3 = $s3y + 38
# Gameplay scale (28 px/cell, 7x7 cells = 196x196)
TextAt $g 'GAMEPLAY SCALE (28 px/cell) · REPOSITORY A (SOIL & DARK STONE)' 32 $y3 460 18 11.5 '#CFE2BA' $true
DrawTerrain $g $soil $rock 32 ($y3 + 22) 196 196 $false 28
DrawTerrain $g $soil $rock 242 ($y3 + 22) 196 196 $true 28
foreach ($gx in @(2.0, 5.0)) {
    foreach ($gy in @(2.0, 5.0)) {
        DrawThing $g "$expDir\LargeStorageBowlA.png" (32 + $gx * 28) ($y3 + 22 + $gy * 28) 1.9 1.9 28
        DrawThing $g "$expDir\LargeStorageBowlA.png" (242 + $gx * 28) ($y3 + 22 + $gy * 28) 1.9 1.9 28
    }
}
TextAt $g 'GAMEPLAY SCALE (28 px/cell) · REPOSITORY B (SOIL & DARK STONE)' 32 ($y3 + 228) 460 18 11.5 '#CFE2BA' $true
DrawTerrain $g $soil $rock 32 ($y3 + 250) 196 196 $false 28
DrawTerrain $g $soil $rock 242 ($y3 + 250) 196 196 $true 28
foreach ($gx in @(2.0, 5.0)) {
    foreach ($gy in @(2.0, 5.0)) {
        DrawThing $g "$expDir\LargeStorageBowlB.png" (32 + $gx * 28) ($y3 + 250 + $gy * 28) 1.9 1.9 28
        DrawThing $g "$expDir\LargeStorageBowlB.png" (242 + $gx * 28) ($y3 + 250 + $gy * 28) 1.9 1.9 28
    }
}

# Close-up repositories (72 px/cell, 6.2 x 6.2 cells = 446 x 446)
TextAt $g 'CLOSE-UP REPOSITORY · LARGE BOWL A (72 px/cell, Rec 1.9x1.9 / Def 1.85)' 470 $y3 580 18 11.5 '#CFE2BA' $true
DrawTerrain $g $soil $rock 470 ($y3 + 22) 446 424 $false 72
foreach ($gx in @(1.7, 4.5)) {
    foreach ($gy in @(1.5, 4.3)) {
        DrawThing $g "$expDir\LargeStorageBowlA.png" (470 + $gx * 72) ($y3 + 22 + $gy * 72) 1.9 1.9 72
    }
}

TextAt $g 'CLOSE-UP REPOSITORY · LARGE BOWL B (72 px/cell, Rec 1.9x1.9 / Def 1.85)' 942 $y3 580 18 11.5 '#CFE2BA' $true
DrawTerrain $g $soil $rock 942 ($y3 + 22) 446 424 $true 72
foreach ($gx in @(1.7, 4.5)) {
    foreach ($gy in @(1.5, 4.3)) {
        DrawThing $g "$expDir\LargeStorageBowlB.png" (942 + $gx * 72) ($y3 + 22 + $gy * 72) 1.9 1.9 72
    }
}

# Current XML Def note panel on bottom right
FillRect $g '#262C25' 1412 ($y3 + 22) 336 424
DrawRect $g '#444D41' 1412 ($y3 + 22) 336 424 1
TextAt $g 'Def Dimension Notes' 1428 ($y3 + 38) 304 26 16 '#E5ECD9' $true
$defNotes = @(
    'Current GU_FeedingFurniture.xml:',
    '• GU_SmallStorageBowl: size (1,1), PlantPot drawSize (0.85, 0.85), Graphic_Single, rotatable=false.',
    '• GU_LargeStorageBowl: size (2,2), PlantPot drawSize (1.85, 1.85), Graphic_Single, rotatable=false.',
    '• GU_FeedingPillar: size (1,1), Column drawSize (1.1, 1.5), Graphic_Single, rotatable=false.',
    '',
    'Proposed Stage 5 XML drawSize:',
    '• Small Bowl: (1.0, 1.0) — fills 1x1 cell cleanly with ~0.18-cell row breathing gap.',
    '• Large Bowl: (1.9, 1.9) — subtle upgrade over 1.85; keeps clean 1-cell walkways.',
    '• Feeding Altar: (1.1, 1.15) — avoids vertical stretch of 128x128 square canvas under 1.1x1.5.'
)
$ny = $y3 + 74
foreach ($line in $defNotes) {
    $hLine = if ($line -eq '') { 10 } else { 36 }
    if ($line -ne '') { TextAt $g $line 1428 $ny 304 $hLine 12 '#CFD8C9' $false }
    $ny += $hLine
}

TextAt $g 'Simulated preview note: Native sprites are shown before live RimWorld shader lighting/shadows; no game binary was run for Stage 3A.' 32 1446 1716 20 12 '#9DA898' $false

$out3A = Join-Path $sheetsDir 'stage3-context-terrain-and-native.png'
$bmp.Save($out3A, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
Write-Host "Wrote $out3A"

# ==============================================================================
# SHEET 3B: COMPLETE STORAGE ARRANGEMENT WITH CENTRAL FEEDING ALTAR
# ==============================================================================
$W2 = 1760; $H2 = 1340
$bmp2 = [System.Drawing.Bitmap]::new($W2, $H2)
$g2 = [System.Drawing.Graphics]::FromImage($bmp2)
$g2.Clear((Ink '#1E231D'))
$g2.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g2 'Stage 3B · Complete Storage & Feeding Arrangement with Central Altar' 32 20 1500 40 28 '#F1F2E6' $true
TextAt $g2 'SIMULATED PREVIEW (NO GAME RUN)  /  11x9 CLAN STORAGE CHAMBER WITH CENTRAL FEEDING ALTAR (6-CELL FACILITY RANGE) + SMALL ROWS & LARGE BOWLS' 34 56 1690 22 12.5 '#A9BC95' $false

function DrawArrangement($g, $soilImg, $rockImg, [int]$ox, [int]$oy, [int]$cellPx, [bool]$dark, [string]$smallFile, [string]$largeFile, [string]$altarFile, [bool]$showLinks = $true) {
    # 11 cols x 9 rows
    $wPx = 11 * $cellPx; $hPx = 9 * $cellPx
    DrawTerrain $g $soilImg $rockImg $ox $oy $wPx $hPx $dark $cellPx

    # Central Feeding Altar at cell (5.5, 4.5)
    $ax = $ox + 5.5 * $cellPx; $ay = $oy + 4.5 * $cellPx

    # Small bowl row west & east + north row (Kodoku row placement, within 6-cell facility radius)
    $smallCoords = @(
        @(1.5, 1.5), @(2.5, 1.5), @(3.5, 1.5),
        @(7.5, 1.5), @(8.5, 1.5), @(9.5, 1.5),
        @(1.5, 4.5), @(2.5, 4.5),
        @(8.5, 4.5), @(9.5, 4.5)
    )
    # Two Large Bowls flanking south of the altar at (3.0, 7.0) and (8.0, 7.0) (2x2 footprint)
    $largeCoords = @(@(3.0, 7.0), @(8.0, 7.0))

    if ($showLinks) {
        $linkPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(145, 120, 220, 235), [Math]::Max(1.2, $cellPx * 0.04))
        $linkPen.DashPattern = @(4, 3)
        try {
            foreach ($sc in $smallCoords) {
                $g.DrawLine($linkPen, $ax, $ay, ($ox + $sc[0] * $cellPx), ($oy + $sc[1] * $cellPx))
            }
            foreach ($lc in $largeCoords) {
                $g.DrawLine($linkPen, $ax, $ay, ($ox + $lc[0] * $cellPx), ($oy + $lc[1] * $cellPx))
            }
        } finally { $linkPen.Dispose() }
    }

    foreach ($sc in $smallCoords) {
        DrawThing $g $smallFile ($ox + $sc[0] * $cellPx) ($oy + $sc[1] * $cellPx) 1.0 1.0 $cellPx
    }
    foreach ($lc in $largeCoords) {
        DrawThing $g $largeFile ($ox + $lc[0] * $cellPx) ($oy + $lc[1] * $cellPx) 1.9 1.9 $cellPx
    }
    DrawThing $g $altarFile $ax $ay 1.1 1.15 $cellPx
}

# Row 1: Gameplay Scale (28 px/cell -> 11*28 = 308 x 252) x 4 scenes
TextAt $g2 '1. Gameplay Scale (28 px/cell) — Complete 11x9 Storage Chamber (Cyan dashed lines illustrate native Facility links from Feeding Altar)' 32 92 1696 24 16 '#EDF1E4' $true
FillRect $g2 '#3E463C' 32 118 1696 1

$scenes = @(
    @{ Title='Family A · Light Soil'; X=32; Dark=$false; S="$expDir\SmallStorageBowlA.png"; L="$expDir\LargeStorageBowlA.png"; A="$expDir\FeedingAltarA.png" },
    @{ Title='Family A · Dark Stone'; X=460; Dark=$true; S="$expDir\SmallStorageBowlA.png"; L="$expDir\LargeStorageBowlA.png"; A="$expDir\FeedingAltarA.png" },
    @{ Title='Family B · Light Soil'; X=888; Dark=$false; S="$expDir\SmallStorageBowlB.png"; L="$expDir\LargeStorageBowlB.png"; A="$expDir\FeedingAltarB.png" },
    @{ Title='Family B · Dark Stone'; X=1316; Dark=$true; S="$expDir\SmallStorageBowlB.png"; L="$expDir\LargeStorageBowlB.png"; A="$expDir\FeedingAltarB.png" }
)
foreach ($sc in $scenes) {
    FillRect $g2 '#2A3028' $sc.X 130 412 316
    DrawRect $g2 '#444D41' $sc.X 130 412 316 1
    TextAt $g2 $sc.Title ($sc.X + 14) 140 384 22 15 '#DFE9D5' $true
    DrawArrangement $g2 $soil $rock ($sc.X + 52) 170 28 $sc.Dark $sc.S $sc.L $sc.A $true
    TextAt $g2 '10x Small Bowls + 2x Large Bowls + Central Altar' ($sc.X + 14) 426 384 16 11 '#A8B5A2' $false
}

# Row 2: Close-Up (72 px/cell) of Central Altar flanked by Small Row + Large Bowl (5x5 crop = 360x360? Let's do 7x6 = 504x432)
TextAt $g2 '2. Close-Up View (72 px/cell) — Central Altar Flanked by Adjacent Small Bowls & Large Repository Bowl' 32 470 1696 24 16 '#EDF1E4' $true
FillRect $g2 '#3E463C' 32 496 1696 1

function DrawCloseCluster($g, $soilImg, $rockImg, [int]$ox, [int]$oy, [bool]$dark, [string]$smallFile, [string]$largeFile, [string]$altarFile) {
    $c = 72
    # 7 cols x 6 rows = 504 x 432
    DrawTerrain $g $soilImg $rockImg $ox $oy (7 * $c) (6 * $c) $dark $c
    # Top row of 3 adjacent small bowls at y=1.0
    for ($i = 0; $i -lt 3; $i++) {
        DrawThing $g $smallFile ($ox + (1.0 + $i) * $c) ($oy + 1.0 * $c) 1.0 1.0 $c
    }
    # Large bowl on lower right at (5.0, 4.0)
    DrawThing $g $largeFile ($ox + 5.0 * $c) ($oy + 4.0 * $c) 1.9 1.9 $c
    # Feeding Altar on lower left-center at (2.0, 4.0)
    DrawThing $g $altarFile ($ox + 2.0 * $c) ($oy + 4.0 * $c) 1.1 1.15 $c
    # Native Urn on far right (5.5, 1.2) for native silhouette & outline parity check
    DrawThing $g "$natExt\Urn.png" ($ox + 5.5 * $c) ($oy + 1.1 * $c) 1.0 1.0 $c $graniteSim
}

FillRect $g2 '#2A3028' 32 508 552 496
DrawRect $g2 '#5A7652' 32 508 552 496 2
TextAt $g2 'Family A Close-Up (Light Soil) + Native Urn Ref' 48 520 520 22 15 '#CFE6B8' $true
DrawCloseCluster $g2 $soil $rock 56 552 $false "$expDir\SmallStorageBowlA.png" "$expDir\LargeStorageBowlA.png" "$expDir\FeedingAltarA.png"

FillRect $g2 '#2A3028' 604 508 552 496
DrawRect $g2 '#444D41' 604 508 552 496 1
TextAt $g2 'Family B Close-Up (Dark Stone) + Native Urn Ref' 620 520 520 22 15 '#D8E3CF' $true
DrawCloseCluster $g2 $soil $rock 628 552 $true "$expDir\SmallStorageBowlB.png" "$expDir\LargeStorageBowlB.png" "$expDir\FeedingAltarB.png"

# Recommended Hybrid Combination preview (Small A + Large A + Altar A vs Small A + Large B + Altar A — let's show Hybrid: Small A + Large A + Altar B vs Full A!)
FillRect $g2 '#263026' 1176 508 552 496
DrawRect $g2 '#769B62' 1176 508 552 496 2
TextAt $g2 'Cross-Family Check (Small A + Large B + Altar A)' 1192 520 520 22 15 '#DCECC9' $true
DrawCloseCluster $g2 $soil $rock 1200 552 $false "$expDir\SmallStorageBowlA.png" "$expDir\LargeStorageBowlB.png" "$expDir\FeedingAltarA.png"

# Bottom recommendation summary box
$by = 1026
FillRect $g2 '#252B24' 32 $by 1696 276
DrawRect $g2 '#444D41' 32 $by 1696 276 1
TextAt $g2 'Stage 4 Design Evaluation & Visual Cohesion Summary' 52 ($by + 16) 900 26 17 '#EDF1E4' $true
$summary = @(
    '• Family A (Small A + Large A + Altar A) delivers the strongest architectural unity: rectilinear segmented granite pedestals with stepped plinths pair cleanly with warm round shallow wood dishes (Small A, Large A) and a formal square offering altar (Altar A).',
    '• Small Bowl A vs B: Small A reads immediately as the Kodoku stacked stone block + flat wooden saucer in compact 1x1 rows; Small B is a softer waisted plinth with a deeper flared bowl (reads slightly closer to a decorative cup/urn).',
    '• Large Bowl A vs B: Large A gives a solid monolithic 2x2 stepped stone dais with twin recessed bays; Large B uses four stout corner piers and an octagonal planked vessel. Both avoid looking like an enlarged Small Bowl.',
    '• Feeding Altar A vs B: Altar A clearly reads as a ceremonial Ideology-style offering table with restrained jade tray and collar; Altar B is a circular pedestal offering basin (very distinct from storage bowls, slightly closer in roundness to a bowl).',
    '• Simulated preview only: actual in-game RimWorld lighting, floor shadows and dynamic stored Gu/feed overlays are not rendered here.'
)
for ($i = 0; $i -lt $summary.Count; $i++) {
    TextAt $g2 $summary[$i] 52 ($by + 54 + $i * 42) 1656 38 13.5 '#D5DDD0' $false
}

$out3B = Join-Path $sheetsDir 'stage3-context-storage-arrangement.png'
$bmp2.Save($out3B, [System.Drawing.Imaging.ImageFormat]::Png)
$g2.Dispose(); $bmp2.Dispose()
$soil.Dispose(); $rock.Dispose()
Write-Host "Wrote $out3B"
