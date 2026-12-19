param(
    [Parameter(Mandatory)][string]$RunFolder,
    [Parameter(Mandatory)][string]$ProfileName,
    [switch]$WithSocietyCore,
    [switch]$WithBreakthroughChecks,
    [switch]$WithAutonomousChecks
)
$ErrorActionPreference = 'Stop'
if (!$WithSocietyCore) { throw 'CultivationFoundation requires -SocietyCore for its historical saves.' }
$archive = Join-Path $env:USERPROFILE '.projectgu/fixtures/c6-migration'
$expectedNames = @(
    'legacy-665312bd-SpringVisitLegacySave.rws'
    'playtest-NewArrivals21-20261213.rws'
    'playtest-NewArrivals18-20261127.rws'
    'baseline-GU-A6-S2-20261128.rws'
)
$manifest = @{}
foreach ($line in Get-Content -LiteralPath (Join-Path $archive 'SHA256-MANIFEST.txt')) {
    if ($line -notmatch '^([A-Fa-f0-9]{64})  ([^/\\]+\.rws)  ' -or $Matches[2] -notin $expectedNames) {
        throw 'Unexpected cultivation foundation manifest row.'
    }
    $manifest.Add($Matches[2], $Matches[1])
}
if ($manifest.Count -ne $expectedNames.Count) { throw 'The cultivation foundation manifest must include all four fixtures.' }

foreach ($fixture in $expectedNames) {
    $label = "$ProfileName-$([IO.Path]::GetFileNameWithoutExtension($fixture))"
    $data = Join-Path $RunFolder $label
    $saveFolder = Join-Path $data 'Saves'
    $inputCopy = Join-Path $data 'cultivation-input.rws'
    $workingSave = Join-Path $saveFolder 'autostart.rws'
    New-ProfileConfig $data $ProfileName
    New-Item -ItemType Directory -Path $saveFolder | Out-Null

    $sourcePath = Join-Path $archive $fixture
    $source = [IO.File]::Open($sourcePath, 'Open', 'Read', 'Read')
    try {
        $hash = (Get-FileHash -InputStream $source).Hash
        if ($hash -ne $manifest[$fixture]) { throw "Cultivation fixture SHA-256 mismatch: $fixture" }
        $source.Position = 0
        $destination = [IO.File]::Open($inputCopy, 'CreateNew', 'Write', 'None')
        try { $source.CopyTo($destination) }
        finally { $destination.Dispose() }
    }
    finally { $source.Dispose() }

    Copy-Item -LiteralPath $inputCopy -Destination $workingSave
    foreach ($copy in @($inputCopy, $workingSave)) {
        if ((Get-FileHash -LiteralPath $copy).Hash -ne $hash) { throw "Cultivation copy failed SHA-256 verification: $copy" }
    }
    ([IO.FileInfo]$inputCopy).IsReadOnly = $true
    [ordered]@{ Fixture = $fixture; SHA256 = $hash } |
        ConvertTo-Json | Set-Content -LiteralPath (Join-Path $data 'cultivation-fixture-provenance.json') -Encoding UTF8
    Write-Output "Verified cultivation fixture and both copies: $fixture ($hash)"

    $unit = New-Unit $label $data "PASS $label migration and fresh-process reload. Evidence in $data"
    $extraCheck = if ($WithBreakthroughChecks) { ' -guc6breakthroughmigration' } else { '' }
    if ($WithAutonomousChecks) { $extraCheck += ' -guc6autonomymigration' }
    Add-Launch $unit 'migration' $false $false "-gucultivationfoundation=migration$extraCheck"
    Add-Launch $unit 'reload' $false $false "-gucultivationfoundation=reload$extraCheck"
}
