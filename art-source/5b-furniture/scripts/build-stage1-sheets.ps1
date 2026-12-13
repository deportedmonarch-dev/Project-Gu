$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$work = Join-Path $repo 'art-work\5b'
$natExt = Join-Path $work 'references\native-extracted'
$refPack = 'C:\Users\monve\Downloads\Project_GU_5B_Art_References\Project_GU_5B_Art_References'
$kodokuDir = Join-Path $refPack '01_Kodoku_Concept_References'
$wikiDir = Join-Path $refPack '02_RimWorld_Vanilla_PNGs'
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
    try {
        $rect = [System.Drawing.RectangleF]::new($x, $y, $w, $h)
        $g.DrawString($txt, $f, $b, $rect)
    } finally { $f.Dispose(); $b.Dispose() }
}
function DrawContain($g, [string]$path, [int]$x, [int]$y, [int]$w, [int]$h, [bool]$pixelated = $false) {
    $img = [System.Drawing.Image]::FromFile($path)
    try {
        $scale = [Math]::Min($w / [double]$img.Width, $h / [double]$img.Height)
        $dw = [int][Math]::Round($img.Width * $scale)
        $dh = [int][Math]::Round($img.Height * $scale)
        $dx = $x + [int](($w - $dw) / 2)
        $dy = $y + [int](($h - $dh) / 2)
        $g.InterpolationMode = if ($pixelated) { 'NearestNeighbor' } else { 'HighQualityBicubic' }
        $g.PixelOffsetMode = 'Half'
        $g.DrawImage($img, [System.Drawing.Rectangle]::new($dx, $dy, $dw, $dh))
    } finally { $img.Dispose() }
}

# ==============================================================================
# SHEET 1: NATIVE RIMWORLD REFERENCES
# ==============================================================================
$w = 1760; $h = 1320
$bmp = [System.Drawing.Bitmap]::new($w, $h)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear((Ink '#1E231D'))
$g.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g 'Stage 1 · Native RimWorld Reference Sheet (5B Storage & Feeding Structures)' 32 20 1400 40 28 '#F1F2E6' $true
TextAt $g 'LOCAL RIMWORLD 1.7.5028 REV893 EXTRACTED TEXTURES + OWNER REFERENCE PACK PNGS  /  STYLE, PROJECTION, OUTLINE, VALUE & PALETTE AUTHORITY' 34 56 1680 22 13 '#A9BC95' $false

$groups = @(
    @{
        Title = 'Asset A · Small Storage Bowl (1x1, proposed 128x128)  —  Primary: PlantPot + Full-Res Column  |  Secondary: Urn, EndTable, BonsaiPot'
        Y = 92
        Items = @(
            @{ Name='PlantPot (Primary)'; Sub='Core · 64x64 · Current placeholder @0.85'; File="$natExt\PlantPot.png"; Note='Thick black outline, rim+soil depth' },
            @{ Name='Column (Full-Res)'; Sub='Core · 64x128 · Extracted local'; File="$natExt\Column.png"; Note='Pedestal cap/waist/plinth silhouette' },
            @{ Name='Urn (Secondary)'; Sub='Core · 64x64 · Stepped base'; File="$natExt\Urn.png"; Note='Smooth horizontal shading, dark rim' },
            @{ Name='EndTable (Secondary)'; Sub='Core · 64x64 · 1x1 height'; File=(Join-Path $wikiDir 'Core\End_table.png'); Note='Oblique top-front height proportion' },
            @{ Name='BonsaiPot (Secondary)'; Sub='Ideology · 64x64 · Vessel'; File=(Join-Path $wikiDir 'Ideology\Bonsai_pot.png'); Note='Rounded squat bowl & warm wood/clay' }
        )
    },
    @{
        Title = 'Asset B · Large Storage Bowl (2x2, proposed 256x256)  —  Primary: ShelfSmall + RusticTable2x2  |  Secondary: Shelf, Table2x2, Brazier'
        Y = 432
        Items = @(
            @{ Name='ShelfSmall (Primary)'; Sub='Core · 128x128 · drawSize (2,2)'; File="$natExt\ShelfSmall_south.png"; Note='Storage geometry & padding margin' },
            @{ Name='RusticTable2x2 (Prim.)'; Sub='Ideology · 256x256 · drawSize (4,4)'; File="$natExt\RusticTable2x2_north.png"; Note='2x2 plank construction & low crossbar' },
            @{ Name='Shelf South (Sec.)'; Sub='Core · 192x128 · drawSize (3,2)'; File="$natExt\Shelf_south.png"; Note='Adjacent storage tiling & front lip' },
            @{ Name='Table2x2 (Secondary)'; Sub='Core · 256x256 · drawSize (4,4)'; File="$natExt\Table2x2_north.png"; Note='Broad 2x2 bevel & crisp corner outline' },
            @{ Name='Brazier (Secondary)'; Sub='Royalty · 64x64 · Wide basin'; File="$natExt\Brazier.png"; Note='Wide open rim & stubby corner feet' }
        )
    },
    @{
        Title = 'Asset C · Gu Feeding Pillar / Offering Altar (1x1, proposed 128x128)  —  Primary: SmallAltar + IncenseShrine  |  Secondary: MediumAltar, Reliquary, Brazier'
        Y = 772
        Items = @(
            @{ Name='SmallAltar (Primary)'; Sub='Ideology · 128x128 · drawSize (1,1)'; File="$natExt\Altar1x1_south.png"; Note='Slab top + front step + subtle inlay' },
            @{ Name='IncenseShrine (Prim.)'; Sub='Ideology · 128x128 · Baked wood'; File="$natExt\IncenseShrine.png"; Note='Warm dark wood, corner posts, ritual tone' },
            @{ Name='MediumAltar (Sec.)'; Sub='Ideology · 512x128 · Proportions'; File=(Join-Path $wikiDir 'Ideology\Medium_altar.png'); Note='Altar front plinth & stepped elevation' },
            @{ Name='Reliquary (Secondary)'; Sub='Ideology · 220x168 · Material sep.'; File="$natExt\Reliquary_south.png"; Note='Stone/metal separation (avoid gold clutter)' },
            @{ Name='MorbidAltar (Ref only)'; Sub='Ideology · 64x64 · Exclude skulls'; File=(Join-Path $wikiDir 'Ideology\Morbid_small_altar_south.png'); Note='Compact 1x1 ritual slab silhouette' }
        )
    }
)

foreach ($grp in $groups) {
    TextAt $g $grp.Title 32 $grp.Y 1696 26 16 '#E5ECD9' $true
    FillRect $g '#3B4239' 32 ($grp.Y + 28) 1696 1
    for ($i = 0; $i -lt $grp.Items.Count; $i++) {
        $item = $grp.Items[$i]
        $cx = 32 + $i * 342
        $cy = $grp.Y + 38
        FillRect $g '#2A3028' $cx $cy 328 282
        DrawRect $g '#444D41' $cx $cy 328 282 1
        TextAt $g $item.Name ($cx + 12) ($cy + 10) 304 24 16 '#EEF2E6' $true
        TextAt $g $item.Sub ($cx + 12) ($cy + 34) 304 18 12 '#9FB098' $false
        FillRect $g '#757267' ($cx + 12) ($cy + 58) 304 184
        DrawContain $g $item.File ($cx + 22) ($cy + 66) 284 168 $true
        TextAt $g $item.Note ($cx + 12) ($cy + 250) 304 22 12 '#D6DDD0' $false
    }
}

# Bottom palette & Project GU consistency bar
$by = 1112
FillRect $g '#262C25' 32 $by 1696 184
DrawRect $g '#444D41' 32 $by 1696 184 1
TextAt $g 'Native Material & Project GU Palette Grounding (Baked into non-stuffed 5B textures per GU_FeedingFurniture.xml)' 48 ($by + 12) 1100 24 15 '#E5ECD9' $true

$swatches = @(
    @{ Hex='#171513'; Name='Outline'; Sub='171513 (crisp RimWorld border)' },
    @{ Hex='#968B8C'; Name='Granite Light'; Sub='Lit top face (Granite 105,95,97)' },
    @{ Hex='#695F61'; Name='Granite Body'; Sub='Core Granite stuffProps.color' },
    @{ Hex='#4B4446'; Name='Granite Shadow'; Sub='Front skirt / stepped plinth' },
    @{ Hex='#75563D'; Name='Wood Body'; Sub='WorkbenchA / WoodLog baked' },
    @{ Hex='#583B26'; Name='Wood Basin'; Sub='Shallow inner dish / Incense' },
    @{ Hex='#3B2415'; Name='Wood Deep'; Sub='Bowl interior recess' },
    @{ Hex='#557645'; Name='Jade Core'; Sub='Core Jade stuffProps (85,118,69)' },
    @{ Hex='#7AA167'; Name='Jade Highlight'; Sub='Restrained altar rim inlay' }
)
for ($i = 0; $i -lt $swatches.Count; $i++) {
    $sw = $swatches[$i]
    $sx = 48 + $i * 150
    $sy = $by + 48
    FillRect $g $sw.Hex $sx $sy 136 42
    DrawRect $g '#8C9685' $sx $sy 136 42 1
    TextAt $g $sw.Name $sx ($sy + 48) 136 20 13 '#F0F2E8' $true
    TextAt $g $sw.Sub $sx ($sy + 68) 140 34 11 '#AEB7A7' $false
}

# Project GU existing consistency thumbnails on right
TextAt $g 'Existing Project GU Context' 1412 ($by + 14) 300 20 13 '#BFD4AA' $true
FillRect $g '#757267' 1412 ($by + 42) 86 86
DrawContain $g (Join-Path $repo 'Textures\ProjectGU\Gu\MoonlightGu\Dormant.png') 1418 ($by + 48) 74 74 $true
TextAt $g 'Dormant Gu' 1412 ($by + 132) 90 18 11 '#D8DFD2' $false

FillRect $g '#757267' 1510 ($by + 42) 86 86
DrawContain $g (Join-Path $repo 'Textures\ProjectGU\PrimevalStone.png') 1516 ($by + 48) 74 74 $true
TextAt $g 'Primeval Stone' 1510 ($by + 132) 92 18 11 '#D8DFD2' $false

FillRect $g '#757267' 1608 ($by + 42) 104 86
DrawContain $g (Join-Path $repo 'Textures\ProjectGU\Buildings\GuHuntingWorkbench\WorkbenchA_south.png') 1612 ($by + 48) 96 74 $true
TextAt $g 'Hunting Bench A' 1608 ($by + 132) 104 18 11 '#D8DFD2' $false

TextAt $g 'Note: Native RimWorld textures are neutral grayscale when stuff-tinted; GU_FeedingFurniture.xml uses fixed Granite/PrimevalStone/Jade costList with no stuffCategories, so stone, wood and jade tones are baked.' 48 ($by + 156) 1660 20 12 '#9DA898' $false

$outNative = Join-Path $sheetsDir 'stage1-native-references.png'
$bmp.Save($outNative, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
Write-Host "Wrote $outNative"

# ==============================================================================
# SHEET 2: OWNER MANHUA REFERENCES (ADAPTED VS EXCLUDED)
# ==============================================================================
$w2 = 1660; $h2 = 1040
$bmp2 = [System.Drawing.Bitmap]::new($w2, $h2)
$g2 = [System.Drawing.Graphics]::FromImage($bmp2)
$g2.Clear((Ink '#1E231D'))
$g2.TextRenderingHint = 'AntiAliasGridFit'

TextAt $g2 'Stage 1 · Owner Manhua Reference Sheet (Kodoku Studio Panels)' 32 20 1400 40 28 '#F1F2E6' $true
TextAt $g2 'SOURCE: OWNER-SUPPLIED KODOKU STUDIO FAN MANHUA PANELS  /  FUNCTION, FORM & ARRANGEMENT ONLY  —  DO NOT TRACE OR COPY 3D DAMAGE' 34 56 1580 22 13 '#A9BC95' $false

$panels = @(
    @{ Title='01 · Clan Storage Room Overview'; Sub='Mood & room layout only'; File="$kodokuDir\01_Clan_storage_room_overview.png"; Note='Shows lined storage chambers & central walkway; not sprite style.' },
    @{ Title='02 · Pedestals & Wooden Bowls (Primary)'; Sub='Primary shape & material separation'; File="$kodokuDir\02_Stone_pedestals_wooden_Gu_bowls_closeup.png"; Note='Segmented stone pedestal + flat shallow dark-wood dish on top.' },
    @{ Title='03 · Adjacent Storage Rows (Primary)'; Sub='Primary arrangement reference'; File="$kodokuDir\03_Adjacent_storage_bowls_in_rows.png"; Note='Identical fixtures placed directly beside one another in tidy rows.' },
    @{ Title='04 · Recessed Storage Wall (DEFERRED)'; Sub='Excluded from 5B scope'; File="$kodokuDir\04_Recessed_storage_wall_DEFERRED.png"; Note='Deferred future wall-niche concept; do not merge into 5B.' }
)

for ($i = 0; $i -lt $panels.Count; $i++) {
    $p = $panels[$i]
    $px = 32 + $i * 404
    $py = 96
    FillRect $g2 '#2A3028' $px $py 388 560
    DrawRect $g2 '#444D41' $px $py 388 560 1
    TextAt $g2 $p.Title ($px + 14) ($py + 12) 360 24 16 '#EEF2E6' $true
    TextAt $g2 $p.Sub ($px + 14) ($py + 38) 360 20 12 '#9FB098' $false
    FillRect $g2 '#141714' ($px + 14) ($py + 64) 360 430
    DrawContain $g2 $p.File ($px + 18) ($py + 68) 352 422 $false
    TextAt $g2 $p.Note ($px + 14) ($py + 504) 360 44 12 '#D6DDD0' $false
}

# Adapted vs Excluded columns
$cy = 682
FillRect $g2 '#253024' 32 $cy 784 326
DrawRect $g2 '#5A7652' 32 $cy 784 326 2
TextAt $g2 'ADAPTED ELEMENTS (Preserved into Vanilla RimWorld Redesign)' 50 ($cy + 14) 740 28 17 '#CFE3BA' $true
$adapted = @(
    '1. Two-material hierarchy: cool granite stone pedestal supporting a warm dark-brown shallow wooden dish/bowl.',
    '2. Segmented block architecture: stepped plinth + horizontal block seam/collar (simplified to crisp vanilla value bands).',
    '3. Compact square footprint & clean silhouette for direct side-by-side row tiling in clan storage rooms.',
    '4. Family progression: 1x1 modest small pedestal-bowl -> 2x2 broad heavy repository pedestal-bowl -> ceremonial 1x1 feeding altar.',
    '5. Empty open receptacle profile that reads clearly as Gu containment (wider & shallower than a deep flower pot).'
)
for ($i = 0; $i -lt $adapted.Count; $i++) {
    TextAt $g2 $adapted[$i] 50 ($cy + 56 + $i * 48) 748 44 14 '#E6ECE0' $false
}

FillRect $g2 '#332524' 844 $cy 784 326
DrawRect $g2 '#7C5450' 844 $cy 784 326 2
TextAt $g2 'DELIBERATELY EXCLUDED ELEMENTS (Rejected for Vanilla Style)' 862 ($cy + 14) 740 28 17 '#EABAB5' $true
$excluded = @(
    '1. Repeated identical 3D-asset damage patterns, deep diagonal surface cracks and chipped corner gouges.',
    '2. Steep three-point / tall manhua column perspective (replaced by RimWorld oblique top-front furniture elevation).',
    '3. Heavy ink crosshatching, noisy stone speckle and dramatic directional spot lighting / cast shadows.',
    '4. Permanent Gu creatures, scrolls or food items drawn inside the base receptacle (contents are dynamic at runtime).',
    '5. Recessed storage wall niches (Panel 04 — explicitly deferred out of Alpha 6 Slice 5B scope).'
)
for ($i = 0; $i -lt $excluded.Count; $i++) {
    TextAt $g2 $excluded[$i] 862 ($cy + 56 + $i * 48) 748 44 14 '#F0DFDD' $false
}

$outOwner = Join-Path $sheetsDir 'stage1-owner-references.png'
$bmp2.Save($outOwner, [System.Drawing.Imaging.ImageFormat]::Png)
$g2.Dispose(); $bmp2.Dispose()
Write-Host "Wrote $outOwner"
