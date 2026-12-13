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
function DrawTerrainPatch($g, $groundImg, [int]$x, [int]$y, [int]$w, [int]$h, [bool]$dark) {
    $src = [System.Drawing.Rectangle]::new(120, 176, 520, 260)
    $dst = [System.Drawing.Rectangle]::new($x, $y, $w, $h)
    if (-not $dark) {
        $g.DrawImage($groundImg, $dst, $src, [System.Drawing.GraphicsUnit]::Pixel)
        return
    }
    $cm = [System.Drawing.Imaging.ColorMatrix]::new()
    $cm.Matrix00 = 0.28; $cm.Matrix11 = 0.30; $cm.Matrix22 = 0.31
    $cm.Matrix40 = 0.09; $cm.Matrix41 = 0.09; $cm.Matrix42 = 0.10
    $attr = [System.Drawing.Imaging.ImageAttributes]::new()
    $attr.SetColorMatrix($cm)
    $g.DrawImage($groundImg, $dst, $src.X, $src.Y, $src.Width, $src.Height, [System.Drawing.GraphicsUnit]::Pixel, $attr)
    $attr.Dispose()
}
function DrawEqualCanvas($g, [string]$path, [int]$boxX, [int]$boxY, [int]$boxW, [int]$boxH, [int]$targetSquare) {
    $img = [System.Drawing.Image]::FromFile($path)
    try {
        # Equal canvas scale: square textures fill $targetSquare x $targetSquare; non-square keeps exact aspect inside $targetSquare
        $scale = $targetSquare / [double][Math]::Max($img.Width, $img.Height)
        $dw = [int][Math]::Round($img.Width * $scale)
        $dh = [int][Math]::Round($img.Height * $scale)
        $dx = $boxX + [int](($boxW - $dw) / 2)
        $dy = $boxY + [int](($boxH - $dh) / 2)
        $g.InterpolationMode = 'HighQualityBicubic'
        $g.PixelOffsetMode = 'Half'
        $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $dw, $dh))
    } finally { $img.Dispose() }
}
function DrawGameScale($g, [string]$path, [int]$boxX, [int]$boxY, [int]$boxW, [int]$boxH, [double]$drawW, [double]$drawH, [int]$pxPerCell = 28) {
    $img = [System.Drawing.Image]::FromFile($path)
    try {
        $pw = [int][Math]::Round($drawW * $pxPerCell)
        $ph = [int][Math]::Round($drawH * $pxPerCell)
        $dx = $boxX + [int](($boxW - $pw) / 2)
        $dy = $boxY + [int](($boxH - $ph) / 2)
        $g.InterpolationMode = 'HighQualityBilinear'
        $g.PixelOffsetMode = 'Half'
        $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $pw, $ph))
    } finally { $img.Dispose() }
}

$soil = [System.Drawing.Image]::FromFile("$natExt\Soil.png")
$rock = [System.Drawing.Image]::FromFile("$natExt\RoughStone.png")

$W = 1660; $H = 1480
$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1E231D'))
$g.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g 'Stage 2 · Equal-Canvas & Gameplay-Scale Comparison Sheet' 32 20 1400 40 28 '#F1F2E6' $true
TextAt $g 'SIMULATED PREVIEW (NO GAME RUN)  /  EQUAL-CANVAS SILHOUETTE CHECK (160 PX BOX) + GAMEPLAY SCALE AT 28 PX PER CELL ON SOIL & DARK ROUGH STONE' 34 56 1580 22 13 '#A9BC95' $false

$rows = @(
    @{
        Title = 'Asset A · Small Gu Storage Bowl (1x1 footprint, 128x128 transparent PNG)'
        Y = 96
        Cards = @(
            @{ Name='Current Temporary'; Sub='Core PlantPot · 64x64 · Def (0.85,0.85)'; File="$natExt\PlantPot.png"; DW=0.85; DH=0.85; Cand=$false },
            @{ Name='Alternative A (Family A)'; Sub='Segmented Block & Dish · 128x128 · Rec (1.0,1.0)'; File="$expDir\SmallStorageBowlA.png"; DW=1.0; DH=1.0; Cand=$true },
            @{ Name='Alternative B (Family B)'; Sub='Waisted Plinth & Flared Bowl · 128x128 · Rec (1.0,1.0)'; File="$expDir\SmallStorageBowlB.png"; DW=1.0; DH=1.0; Cand=$true },
            @{ Name='Native Reference'; Sub='Core Column (64x128) · Def (0.5,1.25)'; File="$natExt\Column.png"; DW=0.5; DH=1.25; Cand=$false },
            @{ Name='Native Reference'; Sub='Core Urn (64x64) · Def (1.0,1.0)'; File="$natExt\Urn.png"; DW=1.0; DH=1.0; Cand=$false }
        )
    },
    @{
        Title = 'Asset B · Large Gu Storage Bowl (2x2 footprint, 256x256 transparent PNG)'
        Y = 548
        Cards = @(
            @{ Name='Current Temporary'; Sub='Core PlantPot · 64x64 · Def (1.85,1.85)'; File="$natExt\PlantPot.png"; DW=1.85; DH=1.85; Cand=$false },
            @{ Name='Alternative A (Family A)'; Sub='Stepped Dais & Oval Basin · 256x256 · Rec (1.9,1.9)'; File="$expDir\LargeStorageBowlA.png"; DW=1.9; DH=1.9; Cand=$true },
            @{ Name='Alternative B (Family B)'; Sub='Four-Pier Cradle & Octagonal · 256x256 · Rec (1.9,1.9)'; File="$expDir\LargeStorageBowlB.png"; DW=1.9; DH=1.9; Cand=$true },
            @{ Name='Native Reference'; Sub='Ideology RusticTable2x2 (256x256) · (4.0,4.0)'; File="$natExt\RusticTable2x2_north.png"; DW=4.0; DH=4.0; Cand=$false },
            @{ Name='Native Reference'; Sub='Royalty Brazier (64x64) · Def (1.0,1.0)'; File="$natExt\Brazier.png"; DW=1.0; DH=1.0; Cand=$false }
        )
    },
    @{
        Title = 'Asset C · Gu Feeding Pillar / Offering Altar (1x1 footprint, 128x128 transparent PNG)'
        Y = 1000
        Cards = @(
            @{ Name='Current Temporary'; Sub='Core Column · 64x128 · Def (1.1,1.5)'; File="$natExt\Column.png"; DW=1.1; DH=1.5; Cand=$false },
            @{ Name='Alternative A (Family A)'; Sub='Tiered Square Altar & Jade Tray · 128x128 · Rec (1.1,1.15)'; File="$expDir\FeedingAltarA.png"; DW=1.1; DH=1.15; Cand=$true },
            @{ Name='Alternative B (Family B)'; Sub='Circular Pedestal Basin & Jade · 128x128 · Rec (1.1,1.15)'; File="$expDir\FeedingAltarB.png"; DW=1.1; DH=1.15; Cand=$true },
            @{ Name='Native Reference'; Sub='Ideology SmallAltar (128x128) · (1.0,1.0)'; File="$natExt\Altar1x1_south.png"; DW=1.0; DH=1.0; Cand=$false },
            @{ Name='Native Reference'; Sub='Ideology IncenseShrine (128x128) · (2.0,2.0)'; File="$natExt\IncenseShrine.png"; DW=2.0; DH=2.0; Cand=$false }
        )
    }
)

foreach ($row in $rows) {
    TextAt $g $row.Title 32 $row.Y 1596 26 17 '#EDF1E4' $true
    FillRect $g '#3E463C' 32 ($row.Y + 28) 1596 1
    for ($i = 0; $i -lt $row.Cards.Count; $i++) {
        $c = $row.Cards[$i]
        $cx = 32 + $i * 322
        $cy = $row.Y + 38
        $bg = if ($c.Cand) { '#2B3529' } else { '#292E28' }
        $border = if ($c.Cand) { '#64815B' } else { '#424940' }
        $titleInk = if ($c.Cand) { '#CFE6B8' } else { '#D8DCD1' }
        FillRect $g $bg $cx $cy 308 394
        DrawRect $g $border $cx $cy 308 394 $(if ($c.Cand) { 2 } else { 1 })

        TextAt $g $c.Name ($cx + 12) ($cy + 10) 284 24 16 $titleInk $true
        TextAt $g $c.Sub ($cx + 12) ($cy + 34) 284 32 11.5 '#A8B5A2' $false

        # Equal canvas box
        FillRect $g '#757267' ($cx + 12) ($cy + 70) 284 168
        DrawEqualCanvas $g $c.File ($cx + 12) ($cy + 70) 284 168 152
        TextAt $g 'EQUAL-CANVAS · SHAPE & OUTLINE' ($cx + 12) ($cy + 242) 284 16 11 '#9AA794' $false

        # Play scale boxes (Soil / Dark Stone)
        DrawTerrainPatch $g $soil ($cx + 12) ($cy + 264) 138 100 $false
        DrawTerrainPatch $g $rock ($cx + 158) ($cy + 264) 138 100 $true
        DrawGameScale $g $c.File ($cx + 12) ($cy + 264) 138 100 $c.DW $c.DH 28
        DrawGameScale $g $c.File ($cx + 158) ($cy + 264) 138 100 $c.DW $c.DH 28
        TextAt $g '28 PX/CELL · SOIL           DARK STONE' ($cx + 12) ($cy + 368) 284 18 11 '#B9C4B3' $false
    }
}

TextAt $g 'Note: Native grayscale fixtures (PlantPot, Column, Urn, RusticTable2x2, SmallAltar) are shown untinted before stuffProps/material tint; 5B candidates have baked Granite/Wood/Jade palettes per GU_FeedingFurniture.xml.' 32 1446 1596 22 12 '#9DA898' $false

$out = Join-Path $sheetsDir 'stage2-equal-canvas-comparison.png'
$bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
$soil.Dispose(); $rock.Dispose(); $g.Dispose(); $bmp.Dispose()
Write-Host "Wrote $out"
