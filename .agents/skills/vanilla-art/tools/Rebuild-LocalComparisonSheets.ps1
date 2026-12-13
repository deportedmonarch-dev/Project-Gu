<#
.SYNOPSIS
Rebuilds the 5B furniture native-comparison sheets in the local durable art-library
from art-source/5b-furniture/ and the local RimWorld 1.7 installation (keeping
proprietary native PNGs and comparison sheets out of Git).
#>
param(
    [string]$RimWorldPath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
    [string]$LibraryRoot = "$env:USERPROFILE\.projectgu\art-library\5b-furniture"
)
$ErrorActionPreference = 'Stop'

$skillTools = $PSScriptRoot
$repoRoot = (Resolve-Path (Join-Path $skillTools '..\..\..\..')).Path
$artSource = Join-Path $repoRoot 'art-source\5b-furniture'
$natDir = Join-Path $LibraryRoot 'native-extracted'
$sheetsDir = Join-Path $LibraryRoot 'sheets'
New-Item -ItemType Directory -Force -Path $natDir, $sheetsDir | Out-Null

# 1. Extract required native RimWorld furniture + terrain textures locally
& (Join-Path $skillTools 'Extract-NativeSprites.ps1') `
    -RimWorldPath $RimWorldPath `
    -OutDir $natDir `
    -CoreEntries @(
        'Resources/Textures/Things/Building/Furniture/Column.png.dds.split',
        'Resources/Textures/Things/Building/Furniture/PlantPot.psd.dds.split',
        'Resources/Textures/Things/Building/Misc/Urn.png.dds.split',
        'Resources/Textures/Things/Building/Furniture/ShelfSmall_south.psd.dds.split',
        'Resources/Textures/Things/Building/Furniture/Table2x2_north.psd.dds.split',
        'Resources/Textures/Terrain/Surfaces/Soil.psd.dds.split',
        'Resources/Textures/Terrain/Surfaces/RoughStone.psd.dds.split'
    ) `
    -IdeologyEntries @(
        'Textures/Things/Building/Misc/Altars/Altar1x1_south.png.dds.split',
        'Textures/Things/Building/Misc/IncenseShrine/IncenseShrine.png.dds.split',
        'Textures/Things/Building/BuildingStyles/Rustic/Tables/RusticTable2x2_north.png.dds.split'
    ) `
    -RoyaltyEntries @(
        'Textures/Things/Building/Misc/Brazier.psd.dds.split'
    )

# 2. Rebuild the Pass 3 comparison sheet directly via generic New-ComparisonSheet.ps1 + custom staging
$specTmp = Join-Path $env:TEMP 'gu5b-rebuild-spec.json'
@{
    title = '5B Furniture · Pass 3 Accepted Baseline vs Native RimWorld (Local Rebuild)'
    subtitle = 'SIMULATED PREVIEW  /  REBUILT FROM ART-SOURCE/5B-FURNITURE + LOCAL RIMWORLD INSTALL  /  28 PX/CELL'
    items = @(
        @{ name='Small Bowl (Accepted)'; caption='SmallStorageBowlA_v3 · 128x128 · (1.0,1.0)'; file=(Join-Path $artSource 'pass3\export\SmallStorageBowlA_v3.png'); drawW=1.0; drawH=1.0; candidate=$true },
        @{ name='Native · PlantPot'; caption='Core 64x64 (Granite tint)'; file=(Join-Path $natDir 'PlantPot.png'); drawW=0.95; drawH=0.95; candidate=$false; tintRgb=@(148,136,138) },
        @{ name='Large Bowl (Accepted)'; caption='LargeStorageBowlA_v3 · 256x256 · (1.9,1.9)'; file=(Join-Path $artSource 'pass3\export\LargeStorageBowlA_v3.png'); drawW=1.9; drawH=1.9; candidate=$true },
        @{ name='Native · Brazier'; caption='Royalty 64x64 (Granite tint)'; file=(Join-Path $natDir 'Brazier.png'); drawW=1.0; drawH=1.0; candidate=$false; tintRgb=@(148,136,138) },
        @{ name='Feeding Altar (Accepted)'; caption='FeedingAltarA_v3 · 128x128 · (1.05,1.1)'; file=(Join-Path $artSource 'pass3\export\FeedingAltarA_v3.png'); drawW=1.05; drawH=1.1; candidate=$true },
        @{ name='Native · SmallAltar'; caption='Ideology 128x128 (Granite tint)'; file=(Join-Path $natDir 'Altar1x1_south.png'); drawW=1.0; drawH=1.0; candidate=$false; tintRgb=@(148,136,138) }
    )
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $specTmp -Encoding UTF8

& (Join-Path $skillTools 'New-ComparisonSheet.ps1') `
    -SpecJson $specTmp `
    -OutPath (Join-Path $sheetsDir 'pass3-accepted-vs-native-rebuilt.png') `
    -SoilPath (Join-Path $natDir 'Soil.png') `
    -RockPath (Join-Path $natDir 'RoughStone.png')

Remove-Item -Force $specTmp -ErrorAction SilentlyContinue
Write-Host "Rebuilt local comparison assets under $LibraryRoot"
