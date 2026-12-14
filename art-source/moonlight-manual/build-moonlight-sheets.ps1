param(
    [string]$PassLabel = 'Pass 1',
    [string]$ArtifactsDir = 'C:\Users\monve\.ao\data\artifacts\project-gu-agent-foundation-10',
    [switch]$CopyToArtifacts
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$expDir = Join-Path $PSScriptRoot 'export'
$libDir = "$env:USERPROFILE\.projectgu\art-library\moonlight-manual"
$natDir = Join-Path $libDir 'native-extracted'
$sheetDir = Join-Path $libDir 'sheets'
New-Item -ItemType Directory -Force -Path $sheetDir | Out-Null

$soilPath = Join-Path $natDir 'Soil.png'
$rockPath = Join-Path $natDir 'RoughStone.png'

# 1. Native Comparison Sheet via tools/New-ComparisonSheet.ps1
$specPath = Join-Path $env:TEMP 'moonlight-manual-comparison-spec.json'
$compOut = Join-Path $sheetDir 'moonlight-manual-native-comparison.png'

$specObj = @{
    title = "Ancestral Moonlight Manual ($PassLabel) · Native RimWorld Book Comparison"
    subtitle = "SIMULATED PREVIEW (NO GAME RUN)  /  EQUAL-CANVAS + GAMEPLAY SCALE (28 PX/CELL) ON LIGHT SOIL & DARK ROUGH STONE  /  ALL SPRITES 64x64"
    items = @(
        @{ name = 'MoonlightManual (Closed)'; caption = 'Candidate · Baked indigo-slate · drawSize 0.8'; file = (Join-Path $expDir 'MoonlightManual.png'); drawW = 0.8; drawH = 0.8; candidate = $true },
        @{ name = 'Novel (Closed)'; caption = 'Core primary ref · drawSize 0.8'; file = (Join-Path $natDir 'Novel.png'); drawW = 0.8; drawH = 0.8; candidate = $false },
        @{ name = 'Textbook (Closed)'; caption = 'Core secondary ref · drawSize 0.8'; file = (Join-Path $natDir 'Textbook.png'); drawW = 0.8; drawH = 0.8; candidate = $false },
        @{ name = 'Tome (Closed)'; caption = 'Anomaly ref · drawSize 0.8'; file = (Join-Path $natDir 'Tome.png'); drawW = 0.8; drawH = 0.8; candidate = $false },
        @{ name = 'Moonlight Open_south'; caption = 'Candidate · Reading south · drawSize 0.7'; file = (Join-Path $expDir 'MoonlightManual_Open_south.png'); drawW = 0.7; drawH = 0.7; candidate = $true },
        @{ name = 'Novel Open_south'; caption = 'Core Novel_Open_south · drawSize 0.7'; file = (Join-Path $natDir 'Novel_Open_south.png'); drawW = 0.7; drawH = 0.7; candidate = $false },
        @{ name = 'Moonlight Open_north'; caption = 'Candidate · Open pages · drawSize 0.7'; file = (Join-Path $expDir 'MoonlightManual_Open_north.png'); drawW = 0.7; drawH = 0.7; candidate = $true },
        @{ name = 'Novel Open_north'; caption = 'Core Novel_Open_north · drawSize 0.7'; file = (Join-Path $natDir 'Novel_Open_north.png'); drawW = 0.7; drawH = 0.7; candidate = $false },
        @{ name = 'Moonlight Open_east'; caption = 'Candidate · East pose · drawSize 0.7'; file = (Join-Path $expDir 'MoonlightManual_Open_east.png'); drawW = 0.7; drawH = 0.7; candidate = $true },
        @{ name = 'Novel Open_east'; caption = 'Core Novel_Open_east · drawSize 0.7'; file = (Join-Path $natDir 'Novel_Open_east.png'); drawW = 0.7; drawH = 0.7; candidate = $false }
    )
}
$specObj | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $specPath -Encoding UTF8

& (Join-Path $repo '.agents\skills\vanilla-art\tools\New-ComparisonSheet.ps1') `
    -SpecJson $specPath -OutPath $compOut -SoilPath $soilPath -RockPath $rockPath -CellPx 28

# 2. Contextual Gameplay-Scale & Close-Up Sheet (28 px/cell & 72 px/cell)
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

$ctxOut = Join-Path $sheetDir 'moonlight-manual-contextual-preview.png'
$W = 1660; $H = 1220
$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1E231D'))
$g.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g "Ancestral Moonlight Manual ($PassLabel) · Simulated Gameplay & Contextual Previews" 32 18 1400 36 25 '#F1F2E6' $true
TextAt $g "SIMULATED PREVIEW (NO GAME RUN)  /  28 PX/CELL GAMEPLAY SCALE + 72 PX/CELL CLOSE-UP  /  CLOSED (0.8), OPEN (0.7), VERTICAL IN BOOKCASE (1.0)" 34 52 1580 20 12 '#A9BC95' $false

# Panel 1: Closed on Ground (Soil & Dark Rough Stone) + In Storage (ShelfSmall_south)
$p1x = 32; $p1y = 88; $p1w = 780; $p1h = 520
FillRect $g '#262C25' $p1x $p1y $p1w $p1h
DrawRect $g '#444E42' $p1x $p1y $p1w $p1h
TextAt $g '1. Closed on Ground & In Storage (ShelfSmall_south) · 28 px/cell & 72 px/cell' ($p1x + 14) ($p1y + 10) 740 24 15 '#EDF1E4' $true

# 28 px/cell ground & shelf (Soil left, Dark Stone right)
$c28 = 28
DrawTerrain $g $soil $rock ($p1x + 16) ($p1y + 44) (9 * $c28) (4 * $c28) $false $c28
DrawTerrain $g $soil $rock ($p1x + 286) ($p1y + 44) (9 * $c28) (4 * $c28) $true $c28
TextAt $g '28 px/cell · Light Soil (Ground & ShelfSmall)' ($p1x + 16) ($p1y + 160) 260 18 11 '#B9C4B3' $false
TextAt $g '28 px/cell · Dark Rough Stone (Ground & ShelfSmall)' ($p1x + 286) ($p1y + 160) 280 18 11 '#B9C4B3' $false

foreach ($isDark in @($false, $true)) {
    $bx = if ($isDark) { $p1x + 286 } else { $p1x + 16 }
    $by = $p1y + 44
    # Cell (1,1): MoonlightManual on ground; Cell (3,1): Novel on ground; Cell (5,1): Tome on ground
    DrawSprite $g (Join-Path $expDir 'MoonlightManual.png') ($bx + 1.5 * $c28) ($by + 1.5 * $c28) 0.8 0.8 $c28
    DrawSprite $g (Join-Path $natDir 'Novel.png') ($bx + 3.5 * $c28) ($by + 1.5 * $c28) 0.8 0.8 $c28
    DrawSprite $g (Join-Path $natDir 'Tome.png') ($bx + 5.5 * $c28) ($by + 1.5 * $c28) 0.8 0.8 $c28
    # Cell (7.5, 2.5): ShelfSmall_south holding MoonlightManual + Novel
    $scx = $bx + 7.5 * $c28; $scy = $by + 2.2 * $c28
    DrawSprite $g (Join-Path $natDir 'ShelfSmall_south.png') $scx $scy 2.0 2.0 $c28 $woodSim
    DrawSprite $g (Join-Path $expDir 'MoonlightManual.png') ($scx - 0.16 * $c28) ($scy - 0.04 * $c28) 0.8 0.8 $c28
    DrawSprite $g (Join-Path $natDir 'Novel.png') ($scx + 0.16 * $c28) ($scy + 0.04 * $c28) 0.8 0.8 $c28
}

# 72 px/cell close-up (Ground & ShelfSmall)
$c72 = 72
DrawTerrain $g $soil $rock ($p1x + 16) ($p1y + 190) (5 * $c72) (4 * $c72) $false $c72
DrawTerrain $g $soil $rock ($p1x + 394) ($p1y + 190) (5 * $c72) (4 * $c72) $true $c72
TextAt $g '72 px/cell Close-Up · Ground & Storage (MoonlightManual, Novel, MoonOrchidSeeds)' ($p1x + 16) ($p1y + 486) 740 20 11.5 '#B9C4B3' $false

foreach ($isDark in @($false, $true)) {
    $bx = if ($isDark) { $p1x + 394 } else { $p1x + 16 }
    $by = $p1y + 190
    DrawSprite $g (Join-Path $expDir 'MoonlightManual.png') ($bx + 1.0 * $c72) ($by + 1.2 * $c72) 0.8 0.8 $c72
    DrawSprite $g (Join-Path $natDir 'Novel.png') ($bx + 2.2 * $c72) ($by + 1.2 * $c72) 0.8 0.8 $c72
    DrawSprite $g (Join-Path $repo 'Textures\ProjectGU\Items\MoonOrchidSeeds.png') ($bx + 1.0 * $c72) ($by + 2.7 * $c72) 0.85 0.85 $c72
    # ShelfSmall_south at (3.6, 2.2)
    $scx = $bx + 3.6 * $c72; $scy = $by + 2.1 * $c72
    DrawSprite $g (Join-Path $natDir 'ShelfSmall_south.png') $scx $scy 2.0 2.0 $c72 $woodSim
    DrawSprite $g (Join-Path $expDir 'MoonlightManual.png') ($scx - 0.16 * $c72) ($scy - 0.04 * $c72) 0.8 0.8 $c72
    DrawSprite $g (Join-Path $natDir 'Novel.png') ($scx + 0.16 * $c72) ($scy + 0.04 * $c72) 0.8 0.8 $c72
}

# Panel 2: Open While Being Read (South, East, West mirrored, North)
$p2x = 832; $p2y = 88; $p2w = 796; $p2h = 520
FillRect $g '#262C25' $p2x $p2y $p2w $p2h
DrawRect $g '#444E42' $p2x $p2y $p2w $p2h
TextAt $g '2. Open While Being Read (Open_south, Open_east, West Mirrored, Open_north) · drawSize 0.7' ($p2x + 14) ($p2y + 10) 760 24 15 '#EDF1E4' $true

# 28 px/cell reading poses on Soil & Dark Stone
DrawTerrain $g $soil $rock ($p2x + 16) ($p2y + 44) (13 * $c28) (4 * $c28) $false $c28
DrawTerrain $g $soil $rock ($p2x + 398) ($p2y + 44) (13 * $c28) (4 * $c28) $true $c28
TextAt $g '28 px/cell · Light Soil (Reading South, East, West, North)' ($p2x + 16) ($p2y + 160) 360 18 11 '#B9C4B3' $false
TextAt $g '28 px/cell · Dark Rough Stone (Reading South, East, West, North)' ($p2x + 398) ($p2y + 160) 370 18 11 '#B9C4B3' $false

foreach ($isDark in @($false, $true)) {
    $bx = if ($isDark) { $p2x + 398 } else { $p2x + 16 }
    $by = $p2y + 44
    # South-facing reader + Open_south (BaseCarriedOffset z=-0.1 -> screen +0.1y)
    DrawColonist $g 'south' ($bx + 2.0 * $c28) ($by + 2.0 * $c28) $c28
    DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_south.png') ($bx + 2.0 * $c28) ($by + 2.12 * $c28) 0.7 0.7 $c28
    # East-facing reader + Open_east (x=+0.18, y=+0.10)
    DrawColonist $g 'east' ($bx + 5.0 * $c28) ($by + 2.0 * $c28) $c28
    DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_east.png') ($bx + 5.18 * $c28) ($by + 2.12 * $c28) 0.7 0.7 $c28
    # West-facing reader + Open_east mirrored
    DrawColonist $g 'east' ($bx + 8.0 * $c28) ($by + 2.0 * $c28) $c28 $true
    DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_east.png') ($bx + 7.82 * $c28) ($by + 2.12 * $c28) 0.7 0.7 $c28 $null $true
    # North-facing open pages (on reading table / beside reader)
    DrawSprite $g (Join-Path $natDir 'Table2x2_north.png') ($bx + 11.0 * $c28) ($by + 2.0 * $c28) 2.0 2.0 $c28 $woodSim
    DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_north.png') ($bx + 10.6 * $c28) ($by + 1.9 * $c28) 0.7 0.7 $c28
    DrawSprite $g (Join-Path $natDir 'Novel_Open_north.png') ($bx + 11.4 * $c28) ($by + 1.9 * $c28) 0.7 0.7 $c28
}

# 72 px/cell reading close-up
DrawTerrain $g $soil $rock ($p2x + 16) ($p2y + 190) (10 * $c72 + 40) (4 * $c72) $false $c72
TextAt $g '72 px/cell Close-Up · South Reading, East Standing, East Seated, Open_north on Table (beside Novel_Open_north)' ($p2x + 16) ($p2y + 486) 760 20 11.5 '#B9C4B3' $false
$bx = $p2x + 16; $by = $p2y + 190
DrawColonist $g 'south' ($bx + 1.5 * $c72) ($by + 2.0 * $c72) $c72
DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_south.png') ($bx + 1.5 * $c72) ($by + 2.12 * $c72) 0.7 0.7 $c72

DrawColonist $g 'east' ($bx + 3.8 * $c72) ($by + 2.0 * $c72) $c72
DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_east.png') ($bx + 3.98 * $c72) ($by + 2.12 * $c72) 0.7 0.7 $c72

DrawSprite $g (Join-Path $natDir 'DiningChair_east.png') ($bx + 6.0 * $c72) ($by + 2.0 * $c72) 1.0 1.0 $c72 $woodSim
DrawColonist $g 'east' ($bx + 6.0 * $c72) ($by + 1.95 * $c72) $c72
DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_east.png') ($bx + 6.18 * $c72) ($by + 2.07 * $c72) 0.7 0.7 $c72

DrawSprite $g (Join-Path $natDir 'Table2x2_north.png') ($bx + 8.6 * $c72) ($by + 2.0 * $c72) 2.0 2.0 $c72 $woodSim
DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_north.png') ($bx + 8.15 * $c72) ($by + 1.85 * $c72) 0.7 0.7 $c72
DrawSprite $g (Join-Path $natDir 'Novel_Open_north.png') ($bx + 9.05 * $c72) ($by + 1.85 * $c72) 0.7 0.7 $c72

# Panel 3: Upright on a Bookshelf (BookcaseSmall south, north, east) + Project GU Context
$p3x = 32; $p3y = 626; $p3w = 1596; $p3h = 562
FillRect $g '#262C25' $p3x $p3y $p3w $p3h
DrawRect $g '#444E42' $p3x $p3y $p3w $p3h
TextAt $g '3. Upright on a Bookshelf (BookcaseSmall South, North, East · exact Building_Bookcase 0.155/0.16 spacing) & Project GU Family Context' ($p3x + 14) ($p3y + 10) 1500 24 15 '#EDF1E4' $true

function DrawBookcaseScene($g, [float]$cx, [float]$cy, [string]$facing, [int]$cellPx, [string]$manualVert, $woodTint) {
    # BookcaseSmall base drawSize (2,2), RotOffsets from Building_Bookcase.cs
    DrawSprite $g (Join-Path $natDir "BookcaseSmall_$facing.png") $cx $cy 2.0 2.0 $cellPx $woodTint
    $books = @(
        (Join-Path $natDir "Textbook_Vertical_$manualVert.png"),
        (Join-Path $natDir "Novel_Vertical_$manualVert.png"),
        (Join-Path $expDir "MoonlightManual_Vertical_$manualVert.png"),
        (Join-Path $natDir "Tome_Vertical_$manualVert.png"),
        (Join-Path $natDir "Schematic_Vertical_$manualVert.png")
    )
    if ($facing -eq 'south') {
        # Bookcase south uses Vertical_north, spacing dx=0.155, offset=(0.08, -0.08)
        for ($i = 0; $i -lt 5; $i++) {
            $ox = (-2.0 + $i) * 0.155 + 0.08
            DrawSprite $g $books[$i] ($cx + $ox * $cellPx) ($cy - 0.08 * $cellPx) 1.0 1.0 $cellPx
        }
    } elseif ($facing -eq 'north') {
        # Bookcase north uses Vertical_south, spacing dx=-0.155, offset=(-0.081, 0), + bookend_north
        for ($i = 0; $i -lt 5; $i++) {
            $ox = (-2.0 + $i) * 0.155 - 0.06
            DrawSprite $g $books[$i] ($cx + $ox * $cellPx) ($cy + 0.0 * $cellPx) 1.0 1.0 $cellPx
        }
        DrawSprite $g (Join-Path $natDir 'BookcaseSmall_Bookend_north.png') $cx $cy 2.0 2.0 $cellPx $woodTint
    } elseif ($facing -eq 'east') {
        # Bookcase east uses Vertical_east, vertical stack dy=0.14 along shelf cutout
        for ($i = 0; $i -lt 5; $i++) {
            $oy = (-2.0 + $i) * 0.14 + 0.06
            DrawSprite $g $books[$i] ($cx - 0.14 * $cellPx) ($cy + $oy * $cellPx) 1.0 1.0 $cellPx
        }
        DrawSprite $g (Join-Path $natDir 'BookcaseSmall_Bookend_east.png') $cx $cy 2.0 2.0 $cellPx $woodTint
    }
}

# 28 px/cell Bookcases (Soil & Dark Stone)
DrawTerrain $g $soil $rock ($p3x + 16) ($p3y + 44) (11 * $c28) (4 * $c28) $false $c28
DrawTerrain $g $soil $rock ($p3x + 340) ($p3y + 44) (11 * $c28) (4 * $c28) $true $c28
TextAt $g '28 px/cell · BookcaseSmall (South, North, East) · Manual is 3rd book (center slot)' ($p3x + 16) ($p3y + 162) 630 18 11 '#B9C4B3' $false

foreach ($isDark in @($false, $true)) {
    $bx = if ($isDark) { $p3x + 340 } else { $p3x + 16 }
    $by = $p3y + 44
    DrawBookcaseScene $g ($bx + 2.0 * $c28) ($by + 2.0 * $c28) 'south' $c28 'north' $woodSim
    DrawBookcaseScene $g ($bx + 5.5 * $c28) ($by + 2.0 * $c28) 'north' $c28 'south' $woodSim
    DrawBookcaseScene $g ($bx + 9.0 * $c28) ($by + 2.0 * $c28) 'east'  $c28 'east'  $woodSim
}

# 72 px/cell Bookcases close-up
DrawTerrain $g $soil $rock ($p3x + 16) ($p3y + 194) (9 * $c72) (4.5 * $c72) $false $c72
TextAt $g '72 px/cell Close-Up · BookcaseSmall South (MoonlightManual_Vertical_north), North (Vertical_south), East (Vertical_east)' ($p3x + 16) ($p3y + 524) 700 20 11.5 '#B9C4B3' $false
$bx = $p3x + 16; $by = $p3y + 194
DrawBookcaseScene $g ($bx + 1.6 * $c72) ($by + 2.2 * $c72) 'south' $c72 'north' $woodSim
DrawBookcaseScene $g ($bx + 4.5 * $c72) ($by + 2.2 * $c72) 'north' $c72 'south' $woodSim
DrawBookcaseScene $g ($bx + 7.4 * $c72) ($by + 2.2 * $c72) 'east'  $c72 'east'  $woodSim

# Right side of Panel 3: All 7 Manual sprites at 2x + Project GU Family Context
$fx = $p3x + 690; $fy = $p3y + 44
FillRect $g '#202620' $fx $fy 890 494
DrawRect $g '#3E483D' $fx $fy 890 494
TextAt $g 'All 7 MoonlightManual Exports (64x64 shown at 2x = 128 px) & Existing Project GU Family Context' ($fx + 14) ($fy + 10) 860 22 14 '#D8EEBE' $true

$seven = @(
    @{ lbl = 'Closed'; f = 'MoonlightManual.png' },
    @{ lbl = 'Open_south'; f = 'MoonlightManual_Open_south.png' },
    @{ lbl = 'Open_north'; f = 'MoonlightManual_Open_north.png' },
    @{ lbl = 'Open_east'; f = 'MoonlightManual_Open_east.png' },
    @{ lbl = 'Vert_south'; f = 'MoonlightManual_Vertical_south.png' },
    @{ lbl = 'Vert_north'; f = 'MoonlightManual_Vertical_north.png' },
    @{ lbl = 'Vert_east'; f = 'MoonlightManual_Vertical_east.png' }
)
for ($i = 0; $i -lt $seven.Count; $i++) {
    $sx = $fx + 16 + $i * 123
    $sy = $fy + 46
    FillRect $g '#68645B' $sx $sy 112 112
    $im = [System.Drawing.Image]::FromFile((Join-Path $expDir $seven[$i].f))
    $g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
    $g.DrawImage($im, [System.Drawing.Rectangle]::new($sx + 8, $sy + 8, 96, 96))
    $im.Dispose()
    TextAt $g $seven[$i].lbl $sx ($sy + 116) 112 18 11 '#C8D3C2' $false
}

TextAt $g 'Project GU Context (MoonlightGu Dormant, MoonOrchid ColonyA, 5B SmallStorageBowl & FeedingAltar) at 72 px/cell on Dark Stone' ($fx + 14) ($fy + 206) 860 20 13 '#D8DCD1' $true
DrawTerrain $g $soil $rock ($fx + 16) ($fy + 234) 858 242 $true $c72
DrawSprite $g (Join-Path $repo 'Textures\ProjectGU\MoonOrchid\ColonyA.png') ($fx + 110) ($fy + 355) 1.5 1.5 $c72
DrawSprite $g (Join-Path $repo 'Textures\ProjectGU\Gu\MoonlightGu\Dormant.png') ($fx + 230) ($fy + 365) 0.75 0.75 $c72
DrawSprite $g (Join-Path $repo 'art-source\5b-furniture\pass3\export\SmallStorageBowlA_v3.png') ($fx + 355) ($fy + 355) 1.0 1.0 $c72
DrawSprite $g (Join-Path $repo 'art-source\5b-furniture\pass3\export\FeedingAltarA_v3.png') ($fx + 475) ($fy + 355) 1.05 1.1 $c72
DrawSprite $g (Join-Path $expDir 'MoonlightManual.png') ($fx + 595) ($fy + 355) 0.8 0.8 $c72
DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_north.png') ($fx + 695) ($fy + 355) 0.7 0.7 $c72
DrawSprite $g (Join-Path $expDir 'MoonlightManual_Open_east.png') ($fx + 795) ($fy + 355) 0.7 0.7 $c72

$bmp.Save($ctxOut, [System.Drawing.Imaging.ImageFormat]::Png)
$soil.Dispose(); $rock.Dispose(); $g.Dispose(); $bmp.Dispose()
Write-Host "Wrote $ctxOut"

if ($CopyToArtifacts) {
    New-Item -ItemType Directory -Force -Path $ArtifactsDir | Out-Null
    Copy-Item -LiteralPath $compOut -Destination (Join-Path $ArtifactsDir (Split-Path -Leaf $compOut)) -Force
    Copy-Item -LiteralPath $ctxOut -Destination (Join-Path $ArtifactsDir (Split-Path -Leaf $ctxOut)) -Force
    Write-Host "Copied sheets to $ArtifactsDir"
}
