$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$artSrc = Join-Path $repo 'art-source\5b-furniture'
$exDir = Join-Path $repo '.agents\skills\vanilla-art\examples'
New-Item -ItemType Directory -Force -Path $exDir | Out-Null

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
function DrawSpriteBox($g, [string]$file, [int]$x, [int]$y, [int]$w, [int]$h, [int]$target = 136) {
    FillRect $g '#757267' $x $y $w $h
    $img = [System.Drawing.Image]::FromFile($file)
    try {
        $sc = $target / [double][Math]::Max($img.Width, $img.Height)
        $dw = [int][Math]::Round($img.Width * $sc); $dh = [int][Math]::Round($img.Height * $sc)
        $dx = $x + [int](($w - $dw) / 2); $dy = $y + [int](($h - $dh) / 2)
        $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'Half'
        $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $dw, $dh))
    } finally { $img.Dispose() }
}

# ==============================================================================
# 1. 5B FURNITURE PROGRESSION STRIP (Project GU-only PNGs)
# ==============================================================================
$W = 1680; $H = 1340
$bmp = [System.Drawing.Bitmap]::new($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1E231D'))
$g.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g 'Project GU Examples · 5B Storage & Feeding Furniture Progression (Pass 1 → Pass 3)' 32 18 1500 36 26 '#F1F2E6' $true
TextAt $g 'PROJECT GU-ONLY ARTWORK  /  FOR SIDE-BY-SIDE NATIVE COMPARISONS SEE %USERPROFILE%\.projectgu\art-library\5b-furniture\sheets\' 34 54 1600 20 12 '#A9BC95' $false

$strips = @(
    @{
        Title = '1. Small Storage Bowl (128x128) — From Front-Heavy Vector Block to RimWorld Overhead Stone Pedestal'
        Y = 88
        Cards = @(
            @{ Tag='REJECTED · PASS 1'; Name='Pass 1 · Alt A (SVG)'; File="$artSrc\pass1\export\SmallStorageBowlA.png"; Color='#7C5450'; Bg='#2E2726'; Note='Artificial: 50% front wall, dark inner lines, machined rim rings. Avoid: squashed bowl & wireframe strokes.' },
            @{ Tag='POLISH NEEDED · PASS 2'; Name='Pass 2 · Alt A (Raster)'; File="$artSrc\pass2\export\SmallStorageBowlA_v2.png"; Color='#7B7650'; Bg='#2B2C26'; Note='Improved: ~70% overhead top, zero internal strokes. Remaining: stone top slightly soft/pillowy & symmetric.' },
            @{ Tag='ACCEPTED · PASS 3'; Name='Pass 3 · Final Small A'; File="$artSrc\pass3\export\SmallStorageBowlA_v3.png"; Color='#6E9A5E'; Bg='#273225'; Note='Reads native: flat directional granite plane, crisp front lip, slight chamfer/rim asymmetry, clear wood dish.' }
        )
    },
    @{
        Title = '2. Large Storage Bowl (256x256) — Removing Cabinet Panels & Emphasizing Usable Clan Storage Surface'
        Y = 398
        Cards = @(
            @{ Tag='REJECTED · PASS 1'; Name='Pass 1 · Alt A (SVG)'; File="$artSrc\pass1\export\LargeStorageBowlA.png"; Color='#7C5450'; Bg='#2E2726'; Note='Artificial: front cabinet panels, concentric lathe rings, molded concrete look. Avoid: drawer-like recesses.' },
            @{ Tag='POLISH NEEDED · PASS 2'; Name='Pass 2 · Alt A (Raster)'; File="$artSrc\pass2\export\LargeStorageBowlA_v2.png"; Color='#7B7650'; Bg='#2B2C26'; Note='Improved: solid low dais + wide top-down basin + subtle plank tones. Remaining: slightly soft stone dome.' },
            @{ Tag='ACCEPTED · PASS 3'; Name='Pass 3 · Final Large A'; File="$artSrc\pass3\export\LargeStorageBowlA_v3.png"; Color='#6E9A5E'; Bg='#273225'; Note='Reads native: chunky flat-top granite dais, simple course step, natural wide shallow wooden basin.' }
        )
    },
    @{
        Title = '3. Gu Feeding Altar (128x128) — Replacing Terminal & Birdbath Forms with Grounded Offering Altar'
        Y = 708
        Cards = @(
            @{ Tag='REJECTED · PASS 1A'; Name='Pass 1 · Alt A (Terminal)'; File="$artSrc\pass1\export\FeedingAltarA.png"; Color='#7C5450'; Bg='#2E2726'; Note='Artificial: tilted kiosk angle, bright green tech frame & corner studs. Avoid: tech borders & status bars.' },
            @{ Tag='REJECTED · PASS 1B'; Name='Pass 1 · Alt B (Birdbath)'; File="$artSrc\pass1\export\FeedingAltarB.png"; Color='#7C5450'; Bg='#2E2726'; Note='Artificial: tall stem + round bowl reads like a birdbath/storage bowl. Avoid: bowl-on-stem silhouettes.' },
            @{ Tag='POLISH NEEDED · PASS 2'; Name='Pass 2 · Alt A (Altar)'; File="$artSrc\pass2\export\FeedingAltarA_v2.png"; Color='#7B7650'; Bg='#2B2C26'; Note='Improved: SmallAltar ~80% top proportion + muted jade collar. Remaining: platter slightly small at 28 px.' },
            @{ Tag='ACCEPTED · PASS 3'; Name='Pass 3 · Final Altar A'; File="$artSrc\pass3\export\FeedingAltarA_v3.png"; Color='#6E9A5E'; Bg='#273225'; Note='Reads native: flat stone altar slab, wider readable offering tray, subtle mineral jade inlay collar.' }
        )
    },
    @{
        Title = '4. Large Storage Bowl B (256x256) — Correcting Tub Shape, Then Retiring for Family Unity'
        Y = 1018
        Cards = @(
            @{ Tag='REJECTED · PASS 2B'; Name='Pass 2 · Alt B (Tub)'; File="$artSrc\pass2\export\LargeStorageBowlB_v2.png"; Color='#7C5450'; Bg='#2E2726'; Note='Artificial: rounded-square deep tub opening feels un-RimWorld & overly stylized.' },
            @{ Tag='RETIRED · PASS 3B'; Name='Pass 3 · Alt B (Revised)'; File="$artSrc\pass3\export\LargeStorageBowlB_v3.png"; Color='#7A7058'; Bg='#2B2A26'; Note='Fixed vessel shape (shallower oval dish), but retired because Large A matches Small A & Altar A better.' }
        )
    }
)

foreach ($st in $strips) {
    TextAt $g $st.Title 32 $st.Y 1616 24 15.5 '#EDF1E4' $true
    FillRect $g '#3E463C' 32 ($st.Y + 25) 1616 1
    for ($i = 0; $i -lt $st.Cards.Count; $i++) {
        $c = $st.Cards[$i]
        $cw = if ($st.Cards.Count -eq 4) { 392 } else { 526 }
        $cx = 32 + $i * ($cw + 18)
        $cy = $st.Y + 34
        FillRect $g $c.Bg $cx $cy $cw 260
        DrawRect $g $c.Color $cx $cy $cw 260 2
        TextAt $g $c.Tag ($cx + 12) ($cy + 8) ($cw - 24) 16 10.5 $c.Color $true
        TextAt $g $c.Name ($cx + 12) ($cy + 25) ($cw - 24) 20 14.5 '#EEF2E6' $true
        DrawSpriteBox $g $c.File ($cx + 12) ($cy + 50) 156 156 142
        TextAt $g $c.Note ($cx + 180) ($cy + 54) ($cw - 194) 156 12 '#D5DDD0' $false
        TextAt $g 'Project GU Asset' ($cx + 12) ($cy + 214) 156 16 10.5 '#9AA794' $false
    }
}

$out1 = Join-Path $exDir '5b-furniture-progression.png'
$bmp.Save($out1, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
Write-Host "Wrote $out1"

# ==============================================================================
# 2. SPIRIT SPRING ENTRANCE PROGRESSION (bc95bbe vs 26275c7 Project GU-only)
# ==============================================================================
$tmpOld = Join-Path $env:TEMP 'gu-spring-old.png'
if (-not (Test-Path $tmpOld)) {
    cmd /c "git show bc95bbe:Textures/ProjectGU/SpringPitEntrance.png > `"$tmpOld`""
}

$W2 = 1320; $H2 = 430
$bmp2 = [System.Drawing.Bitmap]::new($W2, $H2)
$g2 = [System.Drawing.Graphics]::FromImage($bmp2)
$g2.Clear((Ink '#1E231D'))
$g2.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g2 'Project GU Examples · Spirit Spring Entrance Progression (bc95bbe → 26275c7)' 32 18 1240 36 24 '#F1F2E6' $true
TextAt $g2 'PROJECT GU-ONLY ARTWORK  /  REFERENCE %USERPROFILE%\.projectgu\art-library\ FOR NATIVE PIT GATE / PIT BURROW COMPARISON' 34 52 1240 20 12 '#A9BC95' $false

$pitCards = @(
    @{ Tag='RETIRED · bc95bbe'; Name='Original SpringPitEntrance'; File=$tmpOld; Color='#7C5450'; Bg='#2E2726'; Note='Artificial: broad cool-toned glow/fringe & uniform ring contour; lacks tapered descending geology.' },
    @{ Tag='ACCEPTED · 26275c7'; Name='Collapsed Earth A (Default)'; File="$repo\Textures\ProjectGU\SpringPitEntrance.png"; Color='#6E9A5E'; Bg='#273225'; Note='Reads native: asymmetric warm soil shoulders, broken lip highlights, tapered rock faces fading into deep shadow.' },
    @{ Tag='ACCEPTED · 26275c7'; Name='Slate Fissure B (Reusable)'; File="$repo\Textures\ProjectGU\SlateFissureEntrance.png"; Color='#6E9A5E'; Bg='#273225'; Note='Reads native: oblique throat, varied slate widths, short warm earth transitions without cool-gray alpha halo.' }
)

for ($i = 0; $i -lt $pitCards.Count; $i++) {
    $c = $pitCards[$i]
    $cx = 32 + $i * 424
    $cy = 88
    FillRect $g2 $c.Bg $cx $cy 406 310
    DrawRect $g2 $c.Color $cx $cy 406 310 2
    TextAt $g2 $c.Tag ($cx + 12) ($cy + 10) 382 16 10.5 $c.Color $true
    TextAt $g2 $c.Name ($cx + 12) ($cy + 28) 382 22 15 '#EEF2E6' $true
    DrawSpriteBox $g2 $c.File ($cx + 12) ($cy + 56) 168 168 152
    TextAt $g2 $c.Note ($cx + 192) ($cy + 60) 202 180 12.5 '#D5DDD0' $false
    TextAt $g2 '128x128 · 2.2x2.2 cells' ($cx + 12) ($cy + 234) 168 16 10.5 '#9AA794' $false
}

$out2 = Join-Path $exDir 'spring-passage-progression.png'
$bmp2.Save($out2, [System.Drawing.Imaging.ImageFormat]::Png)
$g2.Dispose(); $bmp2.Dispose()
Write-Host "Wrote $out2"
