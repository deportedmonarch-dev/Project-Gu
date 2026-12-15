# Builds visual evidence sheets for the breakthrough art assignment (Windows PowerShell 5.1):
#   1. breakthrough-orb-comparison.png (base orb + existing Cracks.png + 5 fracture stages + 3 shatter frames + wall zoom)
#   2. breakthrough-world-scale.png (built via tools/New-ComparisonSheet.ps1 against native RimWorld motes)
#   3. breakthrough-pawn-context.png (pawn effects composited around native RimWorld pawns on Soil & Dark Stone at 28 & 72 px/cell)
param(
    [string]$ExportDir = (Join-Path $PSScriptRoot 'export'),
    [string]$DeliverDir = (Join-Path $env:USERPROFILE '.projectgu\art-library\breakthrough')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$apertureDir = Join-Path $repoRoot 'Textures\ProjectGU\UI\Aperture'
$nativeDir = Join-Path $DeliverDir 'references\native-extracted'
$sheetsDir = Join-Path $DeliverDir 'sheets'
New-Item -ItemType Directory -Force -Path $sheetsDir | Out-Null

$soilPath = "$env:USERPROFILE\.projectgu\art-library\5b-furniture\native-extracted\Soil.png"
$rockPath = "$env:USERPROFILE\.projectgu\art-library\5b-furniture\native-extracted\RoughStone.png"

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

# ---- Helper: compose a realistic ApertureOrbRenderer-style 256x256 orb + optional overlay ----
function New-CompositedOrb {
    param(
        [string]$OverlayPath = '',
        [double[]]$StageRgb = @(0.30, 0.72, 0.52),   # Rank 1 Initial green
        [double[]]$SeaRgb   = @(0.30, 0.72, 0.52),
        [double]$WallArc    = 0.42,
        [double]$FillFrac   = 0.58,
        [double[]]$TintOverlayRgb = $null,          # Null = draw overlay RGB directly (e.g. cracks), set = tint (e.g. shatter)
        [switch]$LegacyAlphaDarken                  # Mimics ApertureOrbRenderer's legacy CracksA darken behavior
    )
    $size = 256
    $base = [System.Drawing.Bitmap]::new((Join-Path $apertureDir 'Rank1_Base.png'))
    $sea  = [System.Drawing.Bitmap]::new((Join-Path $apertureDir 'Rank1_SeaMask.png'))
    $wall = [System.Drawing.Bitmap]::new((Join-Path $apertureDir 'Rank1_WallMask.png'))
    $high = [System.Drawing.Bitmap]::new((Join-Path $apertureDir 'Rank1_Highlights.png'))
    $ov   = if ($OverlayPath) { [System.Drawing.Bitmap]::new($OverlayPath) } else { $null }

    $out = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $cx = ($size - 1) * 0.5; $cy = ($size - 1) * 0.5
    $sR = 1.0 + (([Math]::Min(1.0, $StageRgb[0] * 1.6)) - 1.0) * 0.4
    $sG = 1.0 + (([Math]::Min(1.0, $StageRgb[1] * 1.6)) - 1.0) * 0.4
    $sB = 1.0 + (([Math]::Min(1.0, $StageRgb[2] * 1.6)) - 1.0) * 0.4
    $surfaceY = 26.0 + (1.0 - $FillFrac) * (229.0 - 26.0)

    try {
        for ($y = 0; $y -lt $size; $y++) {
            for ($x = 0; $x -lt $size; $x++) {
                $bp = $base.GetPixel($x, $y)
                $sp = $sea.GetPixel($x, $y)
                $wp = $wall.GetPixel($x, $y)
                $hp = $high.GetPixel($x, $y)

                $a = $bp.A / 255.0
                $bl = $bp.R / 255.0
                $r = $bl * $sR; $g = $bl * $sG; $b = $bl * $sB

                $seaA = $sp.A / 255.0
                if ($seaA -gt 0.0) {
                    $wave = 1.7 * [Math]::Sin($x * 0.045) * 0.7
                    if ($y -ge ($surfaceY + $wave)) {
                        $sl = $sp.R / 255.0
                        $depth = 1.0 - 0.25 * (($y - $surfaceY) / [Math]::Max(1.0, 229.0 - $surfaceY))
                        $bright = (0.62 + 0.62 * $sl) * $depth
                        $sr = $SeaRgb[0] * $bright; $sg = $SeaRgb[1] * $bright; $sb = $SeaRgb[2] * $bright
                        if (($y - ($surfaceY + $wave)) -lt 2.2) {
                            $k = 0.45 * (1.0 - ($y - ($surfaceY + $wave)) / 2.2)
                            $sr += (1.0 - $sr) * $k; $sg += (1.0 - $sg) * $k; $sb += (1.0 - $sb) * $k
                        }
                        $al = $seaA * 0.94
                        $r = $sr * $al + $r * (1.0 - $al); $g = $sg * $al + $g * (1.0 - $al); $b = $sb * $al + $b * (1.0 - $al)
                        $a = $al + $a * (1.0 - $al)
                    } else {
                        $mist = $seaA * 0.06
                        $r += ($StageRgb[0] - $r) * $mist; $g += ($StageRgb[1] - $g) * $mist; $b += ($StageRgb[2] - $b) * $mist
                    }
                }

                $wallA = $wp.A / 255.0
                if ($wallA -gt 0.0) {
                    $wl = $wp.R / 255.0
                    $ang = [Math]::Atan2($x - $cx, $cy - $y) / (2.0 * [Math]::PI)
                    if ($ang -lt 0.0) { $ang += 1.0 }
                    if ($ang -le $WallArc) {
                        $k = 0.55 + 0.75 * $wl
                        $wr = $StageRgb[0] * $k + 0.08; $wg = $StageRgb[1] * $k + 0.08; $wb = $StageRgb[2] * $k + 0.08; $wa = $wallA * 0.95
                    } else {
                        $k = 0.18 + 0.28 * $wl
                        $wr = $k; $wg = $k * 1.02; $wb = $k * 1.04; $wa = $wallA * 0.75
                    }
                    $r = $wr * $wa + $r * (1.0 - $wa); $g = $wg * $wa + $g * (1.0 - $wa); $b = $wb * $wa + $b * (1.0 - $wa)
                    $a = $wa + $a * (1.0 - $wa)
                }

                $h = ($hp.A / 255.0) * 0.75
                if ($h -gt 0.0) {
                    $r += (1.0 - $r) * $h; $g += (1.0 - $g) * $h; $b += (1.0 - $b) * $h
                    if ($h -gt $a) { $a = $h }
                }

                if ($ov) {
                    $op = $ov.GetPixel($x, $y)
                    $oa = $op.A / 255.0
                    if ($oa -gt 0.0) {
                        if ($LegacyAlphaDarken) {
                            $r += (0.05 - $r) * $oa; $g += (0.045 - $g) * $oa; $b += (0.04 - $b) * $oa
                            if ($oa -gt $a) { $a = $oa }
                        } elseif ($TintOverlayRgb) {
                            $or = ($op.R / 255.0) * $TintOverlayRgb[0]
                            $og = ($op.G / 255.0) * $TintOverlayRgb[1]
                            $ob = ($op.B / 255.0) * $TintOverlayRgb[2]
                            # Soft additive-screen blend for luminous shatter burst
                            $r = [Math]::Min(1.0, $r + $or * $oa)
                            $g = [Math]::Min(1.0, $g + $og * $oa)
                            $b = [Math]::Min(1.0, $b + $ob * $oa)
                            if ($oa -gt $a) { $a = $oa }
                        } else {
                            $or = $op.R / 255.0; $og = $op.G / 255.0; $ob = $op.B / 255.0
                            $r = $or * $oa + $r * (1.0 - $oa)
                            $g = $og * $oa + $g * (1.0 - $oa)
                            $b = $ob * $oa + $b * (1.0 - $oa)
                            $a = $oa + $a * (1.0 - $oa)
                        }
                    }
                }

                $cr = [int][Math]::Max(0, [Math]::Min(255, [Math]::Round($r * 255.0)))
                $cg = [int][Math]::Max(0, [Math]::Min(255, [Math]::Round($g * 255.0)))
                $cb = [int][Math]::Max(0, [Math]::Min(255, [Math]::Round($b * 255.0)))
                $ca = [int][Math]::Max(0, [Math]::Min(255, [Math]::Round($a * 255.0)))
                $out.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($ca, $cr, $cg, $cb))
            }
        }
        return $out
    } finally {
        $base.Dispose(); $sea.Dispose(); $wall.Dispose(); $high.Dispose()
        if ($ov) { $ov.Dispose() }
    }
}

# ==============================================================================
# SHEET 1: Orb Comparison Sheet
# ==============================================================================
Write-Host "Building Sheet 1: Orb comparison..."
$orbCards = @(
    @{ Title = 'Legacy Cracks.png';      Sub = 'REJECTED: crosses sea & rim';  File = (Join-Path $apertureDir 'Cracks.png'); Legacy = $true; Cand = $false }
    @{ Title = 'Healthy Baseline';       Sub = '0% cracks (35% wall lit)';     File = ''; Cand = $false }
    @{ Title = 'Stage 1 (~10%)';         Sub = 'Hairline plate-seam splits';   File = (Join-Path $ExportDir 'ApertureWall_Crack_01_10.png'); Cand = $true }
    @{ Title = 'Stage 2 (~30%)';         Sub = '5 branched ring clusters';     File = (Join-Path $ExportDir 'ApertureWall_Crack_02_30.png'); Cand = $true }
    @{ Title = 'Stage 3 (~50%)';         Sub = 'Deep ring fissures + chips';   File = (Join-Path $ExportDir 'ApertureWall_Crack_03_50.png'); Cand = $true }
    @{ Title = 'Stage 4 (~70%)';         Sub = 'Interlocked + stress glint';   File = (Join-Path $ExportDir 'ApertureWall_Crack_04_70.png'); Cand = $true }
    @{ Title = 'Stage 5 (~90%)';         Sub = 'Critical near-collapse';       File = (Join-Path $ExportDir 'ApertureWall_Crack_05_90.png'); Cand = $true }
    @{ Title = 'Shatter 1 (Flash)';      Sub = 'Tinted Rank 2 Red Steel';      File = (Join-Path $ExportDir 'ApertureWall_Shatter_01_Flash.png'); Tint = @(0.92, 0.36, 0.28); Cand = $true }
    @{ Title = 'Shatter 2 (Ring)';       Sub = 'Expanding shards (R2 tint)';   File = (Join-Path $ExportDir 'ApertureWall_Shatter_02_Ring.png'); Tint = @(0.92, 0.36, 0.28); Cand = $true }
    @{ Title = 'Shatter 3 (Dissipate)';  Sub = 'Residual echo (R2 tint)';      File = (Join-Path $ExportDir 'ApertureWall_Shatter_03_Dissipate.png'); Tint = @(0.92, 0.36, 0.28); Cand = $true }
)

$cardW = 196; $gap = 12; $cols = 5
$W = 64 + $cols * ($cardW + $gap) - $gap
$H = 870
$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1D211C'))
$g.TextRenderingHint = 'AntiAliasGridFit'
$g.InterpolationMode = 'HighQualityBicubic'

TextAt $g 'Aperture Orb Breakthrough Progression · Fracture & Shatter Sheet' 32 18 ($W - 64) 32 24 '#F1F2E6' $true
TextAt $g 'ROW 1-2: RANK 1 INITIAL (MIXED LIT/DARK WALL)  /  ROW 3: RANK 1 MIDDLE BRIGHT WALL + 2X WALL-RING REGISTRATION CROPS' 34 50 ($W - 68) 20 12 '#A9BC95' $false

for ($i = 0; $i -lt $orbCards.Count; $i++) {
    $c = $orbCards[$i]
    $col = $i % $cols; $row = [int][Math]::Floor($i / $cols)
    $cx = 32 + $col * ($cardW + $gap)
    $cy = 84 + $row * 252
    $bg = if ($c.Cand) { '#283226' } else { '#2E2626' }
    $bd = if ($c.Cand) { '#6D935E' } else { '#87504B' }
    FillRect $g $bg $cx $cy $cardW 240
    DrawRect $g $bd $cx $cy $cardW 240 $(if ($c.Cand) { 2 } else { 1 })

    TextAt $g $c.Title ($cx + 10) ($cy + 8) ($cardW - 20) 20 14 $(if ($c.Cand) { '#D8EEBE' } else { '#E6D6D3' }) $true
    TextAt $g $c.Sub ($cx + 10) ($cy + 28) ($cardW - 20) 18 10.5 '#ACB7A6' $false

    FillRect $g '#191B19' ($cx + 10) ($cy + 52) 176 176
    $orb = New-CompositedOrb -OverlayPath $c.File -WallArc 0.42 -FillFrac 0.65 -TintOverlayRgb $c.Tint -LegacyAlphaDarken:([bool]$c.Legacy)
    try {
        $g.DrawImage($orb, [System.Drawing.Rectangle]::new($cx + 14, $cy + 56, 168, 168))
    } finally { $orb.Dispose() }
}

# Row 3: Bright-wall test (Rank 1 Middle pale green, full wall arc) + 2x zoomed crops of wall ring
$zoomItems = @(
    @{ Title = 'Bright Wall · Stage 3 (50%)'; Sub = 'Rank 1 Middle (0.68,0.92,0.70)'; File = (Join-Path $ExportDir 'ApertureWall_Crack_03_50.png'); StageRgb = @(0.68, 0.92, 0.70); WallArc = 1.0; Crop = $false }
    @{ Title = 'Bright Wall · Stage 5 (90%)'; Sub = 'Rank 1 Middle full nourished';  File = (Join-Path $ExportDir 'ApertureWall_Crack_05_90.png'); StageRgb = @(0.68, 0.92, 0.70); WallArc = 1.0; Crop = $false }
    @{ Title = '2x Crop · Stage 1 (10%)';     Sub = 'Zero sea leak check (r>=0.80)'; File = (Join-Path $ExportDir 'ApertureWall_Crack_01_10.png'); StageRgb = @(0.30, 0.72, 0.52); WallArc = 0.42; Crop = $true }
    @{ Title = '2x Crop · Stage 5 (90%)';     Sub = 'Confined to wall/shell ring';   File = (Join-Path $ExportDir 'ApertureWall_Crack_05_90.png'); StageRgb = @(0.30, 0.72, 0.52); WallArc = 0.42; Crop = $true }
    @{ Title = '2x Crop · Shatter 2 (Ring)';  Sub = 'Wall shards over R2 Red Steel'; File = (Join-Path $ExportDir 'ApertureWall_Shatter_02_Ring.png'); StageRgb = @(0.70, 0.22, 0.18); WallArc = 1.0; Tint = @(0.92, 0.36, 0.28); Crop = $true }
)

for ($i = 0; $i -lt $zoomItems.Count; $i++) {
    $z = $zoomItems[$i]
    $cx = 32 + $i * ($cardW + $gap)
    $cy = 592
    FillRect $g '#262C25' $cx $cy $cardW 246
    DrawRect $g '#5B7453' $cx $cy $cardW 246 1
    TextAt $g $z.Title ($cx + 10) ($cy + 8) ($cardW - 20) 20 13.5 '#D8EEBE' $true
    TextAt $g $z.Sub ($cx + 10) ($cy + 28) ($cardW - 20) 18 10.5 '#ACB7A6' $false
    FillRect $g '#191B19' ($cx + 10) ($cy + 52) 176 176
    $orb = New-CompositedOrb -OverlayPath $z.File -StageRgb $z.StageRgb -SeaRgb $z.StageRgb -WallArc $z.WallArc -FillFrac 0.65 -TintOverlayRgb $z.Tint
    try {
        if ($z.Crop) {
            # Top-right quadrant crop (0..136, 0..136 -> top-right of wall ring)
            $g.DrawImage($orb, [System.Drawing.Rectangle]::new($cx + 10, $cy + 52, 176, 176), [System.Drawing.Rectangle]::new(124, 4, 128, 128), [System.Drawing.GraphicsUnit]::Pixel)
        } else {
            $g.DrawImage($orb, [System.Drawing.Rectangle]::new($cx + 14, $cy + 56, 168, 168))
        }
    } finally { $orb.Dispose() }
}

$orbSheetOut = Join-Path $sheetsDir 'breakthrough-orb-comparison.png'
$bmp.Save($orbSheetOut, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
Write-Host "Wrote $orbSheetOut"

# ==============================================================================
# SHEET 2: Standard World-Scale Comparison Sheet via tools/New-ComparisonSheet.ps1
# ==============================================================================
Write-Host "Building Sheet 2: World-scale sheet via New-ComparisonSheet.ps1..."
$spec = @{
    title    = 'Breakthrough Pawn Effects · Native RimWorld Mote Comparison'
    subtitle = 'SIMULATED PREVIEW (NO GAME RUN)  /  EQUAL-CANVAS + 28 PX/CELL ON LIGHT SOIL & DARK STONE  /  TINTED GRAYSCALE CANDIDATES'
    items    = @(
        @{ name = 'PawnFx_AssaultAura';       caption = 'Candidate · drawSize (1.8,1.8) · Rank 1 green tint';   file = (Join-Path $ExportDir 'PawnFx_AssaultAura.png');       drawW = 1.8; drawH = 1.8; candidate = $true;  tintRgb = @(110, 215, 160) }
        @{ name = 'PawnFx_Instability';       caption = 'Candidate · drawSize (1.6,1.6) · High cracks jitter'; file = (Join-Path $ExportDir 'PawnFx_InstabilityOverlay.png'); drawW = 1.6; drawH = 1.6; candidate = $true;  tintRgb = @(220, 245, 225) }
        @{ name = 'PawnFx_BreakthroughBurst'; caption = 'Candidate · drawSize (2.6,2.6) · Rank 2 red tint';    file = (Join-Path $ExportDir 'PawnFx_BreakthroughBurst.png');  drawW = 2.6; drawH = 2.6; candidate = $true;  tintRgb = @(235, 115, 95) }
        @{ name = 'BestowField (Royalty)';    caption = 'Native ref · Soft noisy aura ring';                   file = (Join-Path $nativeDir 'BestowField.png');               drawW = 2.0; drawH = 2.0; candidate = $false }
        @{ name = 'PsychicCurrents (Core)';   caption = 'Native ref · Diffused psychic aura';                  file = (Join-Path $nativeDir 'PsychicDistortionCurrents.png'); drawW = 2.0; drawH = 2.0; candidate = $false }
        @{ name = 'PawnHighlight (Ideology)'; caption = 'Native ref · Crisp-soft ring around pawn';            file = (Join-Path $nativeDir 'PawnHighlight.png');             drawW = 1.6; drawH = 1.6; candidate = $false }
        @{ name = 'BrokenFlash (Core)';       caption = 'Native ref · Shield shatter ring';                    file = (Join-Path $nativeDir 'ShieldBubble_BrokenFlash.png');  drawW = 2.4; drawH = 2.4; candidate = $false }
    )
}
$specPath = Join-Path $env:TEMP 'breakthrough-world-spec.json'
$spec | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $specPath -Encoding UTF8
$worldSheetOut = Join-Path $sheetsDir 'breakthrough-world-scale.png'
$newSheetTool = Join-Path $repoRoot '.agents\skills\vanilla-art\tools\New-ComparisonSheet.ps1'
& $newSheetTool -SpecJson $specPath -OutPath $worldSheetOut -SoilPath $soilPath -RockPath $rockPath -CellPx 28

# ==============================================================================
# SHEET 3: World-Scale Pawn Context Sheet (Effects over native pawns at 28 & 72 px/cell)
# ==============================================================================
Write-Host "Building Sheet 3: Pawn context preview..."
function New-NativePawnComposite {
    param([int[]]$ShirtRgb = @(88, 116, 98), [int[]]$SkinRgb = @(232, 198, 172), [int[]]$HairRgb = @(64, 48, 38))
    $w = 128; $h = 128
    $res = [System.Drawing.Bitmap]::new($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($res)
    $g.InterpolationMode = 'HighQualityBilinear'

    function DrawTinted($g, [string]$file, [int[]]$rgb, [int]$dy) {
        if (-not (Test-Path -LiteralPath $file)) { return }
        $im = [System.Drawing.Image]::FromFile($file)
        $cm = [System.Drawing.Imaging.ColorMatrix]::new()
        $cm.Matrix00 = $rgb[0]/255.0; $cm.Matrix11 = $rgb[1]/255.0; $cm.Matrix22 = $rgb[2]/255.0
        $at = [System.Drawing.Imaging.ImageAttributes]::new(); $at.SetColorMatrix($cm)
        $g.DrawImage($im, [System.Drawing.Rectangle]::new(0, $dy, 128, 128), 0, 0, $im.Width, $im.Height, [System.Drawing.GraphicsUnit]::Pixel, $at)
        $at.Dispose(); $im.Dispose()
    }
    DrawTinted $g (Join-Path $nativeDir 'Naked_Male_south.png') $SkinRgb 10
    DrawTinted $g (Join-Path $nativeDir 'ShirtBasic_Male_south.png') $ShirtRgb 10
    DrawTinted $g (Join-Path $nativeDir 'Female_Average_Normal_south.png') $SkinRgb -18
    DrawTinted $g (Join-Path $nativeDir 'Decent_south.png') $HairRgb -18
    $g.Dispose()
    return $res
}

$pawn = New-NativePawnComposite
$soilImg = [System.Drawing.Image]::FromFile($soilPath)
$rockImg = [System.Drawing.Image]::FromFile($rockPath)

$pCards = @(
    @{ Title = 'Control: Native Pawn';          Sub = 'No effect (reference scale)';   Fx = @() }
    @{ Title = '(a) Assault Aura (R1 Green)';   Sub = 'drawSize 1.8 · MoteLow';        Fx = @(@{ Path = (Join-Path $ExportDir 'PawnFx_AssaultAura.png'); Size = 1.8; Rgb = @(95, 210, 150); Alpha = 0.85; Over = $false }) }
    @{ Title = '(a+b) High Cracks + Jitter';    Sub = 'Aura + Instability (NO skin)';  Fx = @(
        @{ Path = (Join-Path $ExportDir 'PawnFx_AssaultAura.png'); Size = 1.8; Rgb = @(95, 210, 150); Alpha = 0.78; Over = $false },
        @{ Path = (Join-Path $ExportDir 'PawnFx_InstabilityOverlay.png'); Size = 1.6; Rgb = @(230, 250, 235); Alpha = 0.90; Over = $true }
    ) }
    @{ Title = '(c) Breakthrough (R2 Red)';     Sub = 'drawSize 2.6 · MoteOverhead';   Fx = @(@{ Path = (Join-Path $ExportDir 'PawnFx_BreakthroughBurst.png'); Size = 2.6; Rgb = @(228, 96, 80); Alpha = 0.92; Over = $true }) }
    @{ Title = 'Ref: WillSuppressionField';     Sub = 'Existing Project GU (2.3)';     Fx = @(@{ Path = (Join-Path $repoRoot 'Textures\ProjectGU\Effects\WillEnforcement\SuppressionField.png'); Size = 2.3; Rgb = @(255, 255, 255); Alpha = 0.75; Over = $false }) }
)

$pcW = 240; $pcGap = 14
$pW = 64 + $pCards.Count * ($pcW + $pcGap) - $pcGap
$pH = 560
$pbmp = [System.Drawing.Bitmap]::new($pW, $pH)
$pg = [System.Drawing.Graphics]::FromImage($pbmp)
$pg.Clear((Ink '#1D211C'))
$pg.TextRenderingHint = 'AntiAliasGridFit'
TextAt $pg 'Pawn-Side Breakthrough Effects · Native Pawn Context (Default 28 px/cell & Close 72 px/cell)' 32 18 ($pW - 64) 32 23 '#F1F2E6' $true
TextAt $pg 'TOP ROW: 28 PX/CELL DEFAULT ZOOM ON SOIL & DARK STONE (PAIR OF PAWNS)  /  BOTTOM ROW: 72 PX/CELL CLOSE INSPECTION (NO SKIN CRACKS)' 34 50 ($pW - 68) 20 12 '#A9BC95' $false

function Draw-FxLayer($g, $fx, [int]$cx, [int]$cy, [int]$cellPx) {
    $im = [System.Drawing.Image]::FromFile($fx.Path)
    $px = [int][Math]::Round($fx.Size * $cellPx)
    $cm = [System.Drawing.Imaging.ColorMatrix]::new()
    $cm.Matrix00 = $fx.Rgb[0]/255.0; $cm.Matrix11 = $fx.Rgb[1]/255.0; $cm.Matrix22 = $fx.Rgb[2]/255.0; $cm.Matrix33 = $fx.Alpha
    $at = [System.Drawing.Imaging.ImageAttributes]::new(); $at.SetColorMatrix($cm)
    $g.DrawImage($im, [System.Drawing.Rectangle]::new($cx - [int]($px/2), $cy - [int]($px/2), $px, $px), 0, 0, $im.Width, $im.Height, [System.Drawing.GraphicsUnit]::Pixel, $at)
    $at.Dispose(); $im.Dispose()
}

for ($i = 0; $i -lt $pCards.Count; $i++) {
    $pc = $pCards[$i]
    $cx = 32 + $i * ($pcW + $pcGap)
    $cy = 84
    $isCand = ($i -ge 1 -and $i -le 3)
    FillRect $pg $(if ($isCand) { '#283226' } else { '#282C28' }) $cx $cy $pcW 444
    DrawRect $pg $(if ($isCand) { '#6D935E' } else { '#464E44' }) $cx $cy $pcW 444 $(if ($isCand) { 2 } else { 1 })
    TextAt $pg $pc.Title ($cx + 10) ($cy + 8) ($pcW - 20) 20 14 $(if ($isCand) { '#D8EEBE' } else { '#D8DCD1' }) $true
    TextAt $pg $pc.Sub ($cx + 10) ($cy + 28) ($pcW - 20) 18 10.5 '#ACB7A6' $false

    # 28 px/cell soil + dark stone strips (showing affected pawn beside unaffected neighbor)
    $boxW = 220; $boxH = 92
    $pg.DrawImage($soilImg, [System.Drawing.Rectangle]::new($cx + 10, $cy + 54, $boxW, $boxH), [System.Drawing.Rectangle]::new(40, 40, 360, 150), [System.Drawing.GraphicsUnit]::Pixel)
    $rcm = [System.Drawing.Imaging.ColorMatrix]::new()
    $rcm.Matrix00 = 0.27; $rcm.Matrix11 = 0.29; $rcm.Matrix22 = 0.30; $rcm.Matrix40 = 0.08; $rcm.Matrix41 = 0.08; $rcm.Matrix42 = 0.09
    $rattr = [System.Drawing.Imaging.ImageAttributes]::new(); $rattr.SetColorMatrix($rcm)
    $pg.DrawImage($rockImg, [System.Drawing.Rectangle]::new($cx + 10, $cy + 154, $boxW, $boxH), 40, 40, 360, 150, [System.Drawing.GraphicsUnit]::Pixel, $rattr)
    $rattr.Dispose()

    $pg.InterpolationMode = 'HighQualityBilinear'
    foreach ($rowY in @(($cy + 100), ($cy + 200))) {
        $ax = $cx + 84; $nx = $cx + 172
        foreach ($fx in $pc.Fx) { if (-not $fx.Over) { Draw-FxLayer $pg $fx $ax $rowY 28 } }
        $pg.DrawImage($pawn, [System.Drawing.Rectangle]::new($ax - 17, $rowY - 17, 34, 34))
        $pg.DrawImage($pawn, [System.Drawing.Rectangle]::new($nx - 17, $rowY - 17, 34, 34))
        foreach ($fx in $pc.Fx) { if ($fx.Over) { Draw-FxLayer $pg $fx $ax $rowY 28 } }
    }
    TextAt $pg '28 PX/CELL · CULTIVATOR VS NEIGHBOR' ($cx + 10) ($cy + 250) $boxW 16 10 '#9EB09A' $false

    # 72 px/cell close-up on dark stone
    $closeH = 152
    $rattr2 = [System.Drawing.Imaging.ImageAttributes]::new(); $rattr2.SetColorMatrix($rcm)
    $pg.DrawImage($rockImg, [System.Drawing.Rectangle]::new($cx + 10, $cy + 270, $boxW, $closeH), 80, 80, 260, 180, [System.Drawing.GraphicsUnit]::Pixel, $rattr2)
    $rattr2.Dispose()
    $zx = $cx + 120; $zy = $cy + 346
    foreach ($fx in $pc.Fx) { if (-not $fx.Over) { Draw-FxLayer $pg $fx $zx $zy 72 } }
    $pg.DrawImage($pawn, [System.Drawing.Rectangle]::new($zx - 44, $zy - 44, 88, 88))
    foreach ($fx in $pc.Fx) { if ($fx.Over) { Draw-FxLayer $pg $fx $zx $zy 72 } }
    TextAt $pg '72 PX/CELL CLOSE ZOOM · DARK STONE' ($cx + 10) ($cy + 425) $boxW 16 10 '#9EB09A' $false
}

$pawnSheetOut = Join-Path $sheetsDir 'breakthrough-pawn-context.png'
$pbmp.Save($pawnSheetOut, [System.Drawing.Imaging.ImageFormat]::Png)
$pg.Dispose(); $pbmp.Dispose(); $pawn.Dispose(); $soilImg.Dispose(); $rockImg.Dispose()
Write-Host "Wrote $pawnSheetOut"
