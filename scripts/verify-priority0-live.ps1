param(
    [string]$RimWorldPath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
    [string]$HarmonyPath = '',
    [string]$InstalledProjectGuPath = '',
    [switch]$SkipProjectGuBuild,
    [ValidateSet('Core', 'Fr01b', 'Fr01bCore', 'SpringCultivation', 'SpringCultivationUpgrade', 'CultivationWorkMigration', 'ManagedProduction', 'FeedingArt', 'IdeologyOdyssey', 'IdeologyReset', 'Awakening', 'Botanical', 'CargoPrototype', 'AutomaticHauling', 'Slice3A', 'Slice3B1', 'Slice3B2', 'Slice3B3A', 'Slice3B3B', 'Slice3B3C', 'Slice3B4', 'Slice3B5A', 'Slice3B5B', 'Slice3B5BPerf', 'VanillaGuInventory', 'V2EngineProbe', 'V1Migration', 'Phase2Lifecycle', 'DormantHauling', 'ManifestationProbe', 'CultivatorLifecycle', 'CultivatorMigration', 'ClanStart', 'GuGeneration', 'ClanSession', 'Alpha1', 'Alpha2', 'Alpha2Visual', 'Alpha3', 'Alpha3Visual', 'Alpha4A', 'Alpha4AVisual', 'Alpha4APerf', 'Alpha5A', 'Alpha5AVisual', 'Alpha5B', 'Alpha5BVisual', 'Alpha5BLogistics', 'Bodily', 'WhiteBoar', 'StoneSkin', 'SpringDiversity', 'EncounterReturn', 'SiteContinuity', 'SurfaceManifestation', 'Hunting', 'HuntingZones', 'Hunters', 'RegionalEcology', 'Slice0', 'Slice0Wildlife', 'Slice1A', 'RankOne', 'Both', 'Regression', 'Both', 'ImmortalGate', 'ImmortalGatePerf', 'CultivationFoundation', 'StoneAbsorption', 'MortalBreakthrough', 'ImmortalFoundation', 'AutonomousCultivation', 'CultivationTab', 'CultivationAlerts', 'CultivationFeeding', 'SpringOrders')][string[]]$Profile = @('Both'),
    [switch]$Rendered,
    [string]$Alpha5BLogisticsSave = '',
    [string]$Alpha5BStartSave = '',
    [string]$SpringDiversityLegacySave = '',
    [string]$SpringCultivationUpgradeSave = '',
    [string]$SpringCultivationExistingSave = '',
    [string]$SpringVisitLegacySave = '',
    [switch]$SpringCultivationVisual,
    [switch]$SpringCultivationSocietyCore,
    [switch]$SocietyCore,
    [string]$MortalBreakthroughReplayData = '',
    [string]$AutonomousCultivationVisualSave = '',
    # CM-1 S4: a save written by the Slice 3 candidate (30 cultivators, policy schema 1, old feeding switches).
    [string]$CultivationFeedingSave = '',
    [switch]$ImmortalFoundationLegacy,
    [switch]$ImmortalFoundationEnvironment,
    [switch]$ImmortalFoundationEconomy,
    [switch]$ImmortalFoundationDaylight,
    [switch]$ImmortalFoundationDeath,
    [switch]$ImmortalFoundationReadiness,
    [switch]$ImmortalFoundationAscension,
    [switch]$ImmortalFoundationAscensionSuccess,
    [switch]$ImmortalFoundationAscensionOutcomes,
    [switch]$ImmortalFoundationAscensionFailureVisual,
    [string[]]$AscensionUnits = @(),
    [string]$AscensionLegacySave,
    [string]$AscensionLegacySha256,
    [switch]$ImmortalFoundationUsability,
    [switch]$ImmortalFoundationUsabilityVisual,
    [switch]$IntegrationAbc,
    [switch]$OwnerTestSave,
    [switch]$AbcCorrections,
    [switch]$AbcTechprint,
    [switch]$Abc14Abilities,
    [switch]$AbcEcology,
    [string]$CultivationWorkHistoricalSave = '',
    [string]$Legacy31Save = '',
    [string]$Legacy39Save = '',
    # Saves written by the v0.2.5 Schema V1 build. Each is copied, never modified, and checked by SHA-256.
    [string[]]$V1Saves = @(),
    [string]$V1Manifest = '',
    [string]$V1Phase2Evidence = '',
    [hashtable]$CultivatorV2Saves = @{},
    [string]$CultivatorVariantsSource = '',
    # CM-1 S1 / CM1-5 compatibility: a save without Project GU data, and an older valid Project GU save (also corrupted into an invalid copy).
    [string]$CompatAbsentSave = '',
    [string]$CompatValidSave = '',
    # CM-1 final: colonies already saved with shared cultivation policies.
    [string[]]$CompatCurrentSaves = @(),
    [string[]]$CultivatorFixtures = @(),
    [switch]$PlanOnly,
    # Keep the disposable game copy after the run for debugging. It is removed by default.
    [switch]$KeepGameCopy,
    # Extra official expansions for any profile, for example royalty, biotech, anomaly, odyssey.
    [ValidateSet('royalty', 'ideology', 'biotech', 'anomaly', 'odyssey')][string[]]$Expansions = @(),
    # Independent test units run at once. 1 runs them one after another through the same scheduler.
    [ValidateRange(1, 8)][int]$Parallel = 1,
    # Development only. Stops launching new processes after the first failure. Running processes finish and keep their evidence.
    # By default every independent unit runs and the campaign reports complete results.
    [switch]$FailFast,
    [ValidateRange(30, 3600)][int]$StageTimeoutSeconds = 180,
    [ValidateRange(250, 10000)][int]$SampleIntervalMs = 1000,
    # Shared: one game copy for all workers, made read-only by an access rule while games run.
    # PerWorker: an independently writable copy for each worker slot. Use it only if the game must write to its folder.
    [ValidateSet('Shared', 'PerWorker')][string]$GameCopyMode = 'Shared',
    # The engine's full file log (Logs\Player.log) has no per-instance location: it always goes to the shared user data
    # folder. Test processes run with -NoFileLog so no instance writes outside its own folder; standard output is captured.
    # This switch, for sequential runs only, keeps the file log and copies it into each stage's evidence.
    [switch]$CaptureFileLog,
    # On a stage timeout, record bounded local stall evidence (threads, CPU, small minidump) before the kill.
    [switch]$StallDiagnostics
)
$ErrorActionPreference = 'Stop'
$allowedCultivatorFixtures = @('aperture-conflicts', 'legacy-evidence', 'duplicate-identities',
    'valid-committed', 'valid-empty', 'partial-failure', 'failed-rollback',
    'V1-Slice3B1', 'V1-Slice3B2', 'V1-Slice3B3B', 'V1-Slice3B4', 'V1-Slice3B5A',
    'V1-V2EngineProbe', 'V1-VanillaGuInventory', 'V2-Phase2Lifecycle', 'V2-Slice3B3B',
    'V2-V2EngineProbe', 'Legacy31-derivative', 'Legacy39-derivative')
if ($CultivatorFixtures) {
    $unknownFixtures = @($CultivatorFixtures | Where-Object { $_ -notin $allowedCultivatorFixtures })
    if ($unknownFixtures) { throw "Unknown cultivator fixture selection: $($unknownFixtures -join ', ')" }
    if ('aperture-conflicts' -in $CultivatorFixtures -and !$CultivatorV2Saves['Phase2Lifecycle']) {
        throw 'The aperture-conflicts fixture requires CultivatorV2Saves.Phase2Lifecycle.'
    }
}
$historical = @{ Legacy31 = $Legacy31Save; Legacy39 = $Legacy39Save }
$profiles = @(switch ($Profile) {
    'Both' { 'Core', 'IdeologyOdyssey' }
    'Regression' { 'IdeologyOdyssey', 'IdeologyReset', 'Awakening', 'Botanical', 'CargoPrototype', 'AutomaticHauling' }
    default { $_ }
})
foreach ($legacy in @('Legacy31', 'Legacy39')) { if ($historical[$legacy]) { $profiles += $legacy } }
$profiles = @($profiles | Select-Object -Unique)
if ($AutonomousCultivationVisualSave -and ('AutonomousCultivation' -notin $profiles -or
        !(Test-Path -LiteralPath $AutonomousCultivationVisualSave -PathType Leaf))) {
    throw 'Pass an existing exercise save with -Profile AutonomousCultivation.'
}
if ($profiles -contains 'Fr01bCore' -and $profiles.Count -ne 1) {
    throw 'Fr01bCore must run alone because its disposable game copy excludes DLC directories.'
}
if ($Alpha5BLogisticsSave -and ($profiles -notcontains 'Alpha5BLogistics' -or !(Test-Path -LiteralPath $Alpha5BLogisticsSave -PathType Leaf))) {
    throw 'Pass an existing save copy with -Profile Alpha5BLogistics.'
}
$alpha5BStartState = $null
if ($Alpha5BStartSave) {
    if (!($profiles -contains 'Alpha5B' -or $profiles -contains 'Alpha5BVisual')) {
        throw 'Alpha5BStartSave requires the Alpha5B or Alpha5BVisual profile.'
    }
    $Alpha5BStartSave = (Resolve-Path -LiteralPath $Alpha5BStartSave).Path
    $alpha5BStartState = (Resolve-Path -LiteralPath (Join-Path (Split-Path (Split-Path $Alpha5BStartSave)) 'alpha3-state.json')).Path
}
if ($profiles -contains 'SpringCultivationUpgrade' -and !$SpringCultivationUpgradeSave) {
    throw 'Pass an Alpha 5B spring save with -Profile SpringCultivationUpgrade.'
}
if ($SpringCultivationUpgradeSave) {
    if ($profiles -notcontains 'SpringCultivationUpgrade') { throw 'SpringCultivationUpgradeSave requires the SpringCultivationUpgrade profile.' }
    $SpringCultivationUpgradeSave = (Resolve-Path -LiteralPath $SpringCultivationUpgradeSave).Path
}
if ($SpringCultivationExistingSave) {
    if ($profiles -notcontains 'SpringCultivation') { throw 'SpringCultivationExistingSave requires -Profile SpringCultivation.' }
    $SpringCultivationExistingSave = (Resolve-Path -LiteralPath $SpringCultivationExistingSave).Path
}
if ($SpringVisitLegacySave) {
    if ($profiles -notcontains 'ManagedProduction') { throw 'SpringVisitLegacySave requires -Profile ManagedProduction.' }
    $SpringVisitLegacySave = (Resolve-Path -LiteralPath $SpringVisitLegacySave).Path
}
if ($CultivationWorkHistoricalSave) {
    if ($profiles -notcontains 'CultivationWorkMigration') { throw 'CultivationWorkHistoricalSave requires -Profile CultivationWorkMigration.' }
    $CultivationWorkHistoricalSave = (Resolve-Path -LiteralPath $CultivationWorkHistoricalSave).Path
}
if ($SocietyCore -and $Parallel -ne 1) { throw 'SocietyCore verification requires -Parallel 1.' }
if ($profiles -contains 'ImmortalFoundation') {
    if ($Parallel -ne 1 -or $profiles.Count -ne 1) { throw 'ImmortalFoundation must run alone with -Parallel 1.' }
    # ABC-8: the techprint stage also verifies the non-Royalty configuration, so it alone may run without Royalty.
    $requiredDlc = if ($AbcTechprint) { @('ideology', 'biotech', 'anomaly', 'odyssey') } else { @('royalty', 'ideology', 'biotech', 'anomaly', 'odyssey') }
    if (@($requiredDlc | Where-Object { $_ -notin $Expansions }).Count) {
        throw 'ImmortalFoundation requires all five DLCs (AbcTechprint: all but Royalty).'
    }
}
if ($ImmortalFoundationLegacy -and ($profiles -notcontains 'ImmortalFoundation' -or !$SocietyCore)) {
    throw 'ImmortalFoundationLegacy requires -Profile ImmortalFoundation and -SocietyCore.'
}
if ($ImmortalFoundationEnvironment -and ($profiles -notcontains 'ImmortalFoundation' -or $ImmortalFoundationLegacy)) {
    throw 'ImmortalFoundationEnvironment requires its own ImmortalFoundation run.'
}
if ($ImmortalFoundationEconomy -and ($profiles -notcontains 'ImmortalFoundation' -or $ImmortalFoundationLegacy -or $ImmortalFoundationEnvironment)) {
    throw 'ImmortalFoundationEconomy requires its own ImmortalFoundation run.'
}
if ($ImmortalFoundationDaylight -and ($profiles -notcontains 'ImmortalFoundation' -or $ImmortalFoundationLegacy -or $ImmortalFoundationEnvironment -or $ImmortalFoundationEconomy)) {
    throw 'ImmortalFoundationDaylight requires its own ImmortalFoundation run.'
}
if ($ImmortalFoundationDeath -and ($profiles -notcontains 'ImmortalFoundation' -or $ImmortalFoundationLegacy -or $ImmortalFoundationEnvironment -or $ImmortalFoundationEconomy -or $ImmortalFoundationDaylight)) {
    throw 'ImmortalFoundationDeath requires its own ImmortalFoundation run.'
}
if ($ImmortalFoundationReadiness -and ($profiles -notcontains 'ImmortalFoundation' -or !$Rendered -or
    $ImmortalFoundationLegacy -or $ImmortalFoundationEnvironment -or $ImmortalFoundationEconomy -or
    $ImmortalFoundationDaylight -or $ImmortalFoundationDeath)) {
    throw 'ImmortalFoundationReadiness requires its own rendered ImmortalFoundation run.'
}
if ($ImmortalFoundationAscension -and ($profiles.Count -ne 1 -or $profiles[0] -ne 'ImmortalFoundation' -or !$Rendered -or
    $ImmortalFoundationLegacy -or $ImmortalFoundationEnvironment -or $ImmortalFoundationEconomy -or
    $ImmortalFoundationDaylight -or $ImmortalFoundationDeath -or $ImmortalFoundationReadiness)) {
    throw 'ImmortalFoundationAscension requires its own rendered ImmortalFoundation run.'
}
if ($ImmortalFoundationAscensionSuccess -and ($profiles.Count -ne 1 -or $profiles[0] -ne 'ImmortalFoundation' -or !$Rendered -or
    $ImmortalFoundationLegacy -or $ImmortalFoundationEnvironment -or $ImmortalFoundationEconomy -or $ImmortalFoundationDaylight -or
    $ImmortalFoundationDeath -or $ImmortalFoundationReadiness -or $ImmortalFoundationAscension -or !$AscensionLegacySave -or
    $AscensionLegacySha256 -notmatch '^[A-Fa-f0-9]{64}$')) {
    throw 'ImmortalFoundationAscensionSuccess requires its own rendered ImmortalFoundation run and a SHA-256 pinned pre-I-1b land save.'
}
if ($ImmortalFoundationAscensionOutcomes -or $ImmortalFoundationAscensionFailureVisual) {
    if ($profiles -notcontains 'ImmortalFoundation' -or $ImmortalFoundationLegacy -or $ImmortalFoundationEnvironment -or
        $ImmortalFoundationEconomy -or $ImmortalFoundationDaylight -or $ImmortalFoundationDeath -or
        $ImmortalFoundationReadiness -or $ImmortalFoundationAscension -or $ImmortalFoundationAscensionSuccess -or
        ($ImmortalFoundationAscensionOutcomes -and ($Rendered -or $ImmortalFoundationAscensionFailureVisual)) -or
        ($ImmortalFoundationAscensionFailureVisual -and !$Rendered)) {
        throw 'Use the headless ascension outcomes campaign or the separate rendered failure stage.'
    }
    if ($ImmortalFoundationAscensionOutcomes -and (!$AscensionLegacySave -or $AscensionLegacySha256 -notmatch '^[A-Fa-f0-9]{64}$')) {
        throw 'The outcomes campaign requires a SHA-256 pinned pre-I-1b land save.'
    }
}
if ($AscensionUnits -and !$ImmortalFoundationAscensionOutcomes) { throw 'AscensionUnits selects retries within the outcomes campaign.' }
if (($ImmortalFoundationUsability -or $ImmortalFoundationUsabilityVisual) -and
    ($profiles -notcontains 'ImmortalFoundation' -or !$Rendered -or $ImmortalFoundationLegacy -or $ImmortalFoundationEnvironment -or
        $ImmortalFoundationEconomy -or $ImmortalFoundationDaylight -or $ImmortalFoundationDeath -or $ImmortalFoundationReadiness -or
        $ImmortalFoundationAscension -or $ImmortalFoundationAscensionSuccess -or $ImmortalFoundationAscensionOutcomes -or
        $ImmortalFoundationAscensionFailureVisual -or
        ($ImmortalFoundationUsability -and $ImmortalFoundationUsabilityVisual))) {
    throw 'Select one usability mode for a rendered ImmortalFoundation run.'
}
if (($IntegrationAbc -and $OwnerTestSave) -or ($OwnerTestSave -and ($profiles.Count -ne 1 -or $profiles[0] -ne 'ImmortalFoundation' -or $Rendered))) {
    throw 'OwnerTestSave requires its own headless ImmortalFoundation run.'
}
if ($IntegrationAbc -and ($profiles.Count -ne 1 -or $profiles[0] -ne 'ImmortalFoundation' -or $Rendered -or $ImmortalFoundationLegacy -or
    $ImmortalFoundationEnvironment -or $ImmortalFoundationEconomy -or $ImmortalFoundationDaylight -or $ImmortalFoundationDeath -or
    $ImmortalFoundationReadiness -or $ImmortalFoundationAscension -or $ImmortalFoundationAscensionSuccess -or
    $ImmortalFoundationAscensionOutcomes -or $ImmortalFoundationAscensionFailureVisual -or $ImmortalFoundationUsability -or $ImmortalFoundationUsabilityVisual)) {
    throw 'IntegrationAbc requires its own headless ImmortalFoundation run.'
}
if ($AbcTechprint -and ($profiles.Count -ne 1 -or $profiles[0] -ne 'ImmortalFoundation' -or $AbcCorrections -or $IntegrationAbc -or $OwnerTestSave)) {
    throw 'AbcTechprint requires its own ImmortalFoundation run.'
}
if ($AbcCorrections -and ($profiles.Count -ne 1 -or $profiles[0] -ne 'ImmortalFoundation' -or $IntegrationAbc -or $OwnerTestSave -or $ImmortalFoundationDaylight)) {
    throw 'AbcCorrections requires its own ImmortalFoundation run.'
}
if ($Abc14Abilities -and ($profiles.Count -ne 1 -or $profiles[0] -ne 'ImmortalFoundation' -or $AbcCorrections -or $AbcTechprint -or $IntegrationAbc -or $OwnerTestSave)) {
    throw 'Abc14Abilities requires its own ImmortalFoundation run.'
}
if ($SpringCultivationSocietyCore -and ($profiles.Count -ne 1 -or $profiles[0] -ne 'SpringCultivation' -or $Expansions.Count)) {
    throw 'SpringCultivationSocietyCore requires the SpringCultivation profile by itself with no DLC.'
}
if ($SpringDiversityLegacySave) {
    if ($profiles -notcontains 'SpringDiversity') { throw 'SpringDiversityLegacySave requires the SpringDiversity profile.' }
    $SpringDiversityLegacySave = (Resolve-Path -LiteralPath $SpringDiversityLegacySave).Path
}
if ($CultivatorFixtures -and $profiles -notcontains 'CultivatorMigration') {
    throw 'CultivatorFixtures requires -Profile CultivatorMigration.'
}
if ($SkipProjectGuBuild -and !$InstalledProjectGuPath) {
    throw 'SkipProjectGuBuild requires -InstalledProjectGuPath.'
}
if ($PlanOnly) {
    if ($Rendered -and $Parallel -gt 1) { throw 'Rendered runs require -Parallel 1.' }
    if ($CaptureFileLog -and $Parallel -gt 1) { throw '-CaptureFileLog requires -Parallel 1.' }
    if ($profiles -contains 'CultivatorMigration' -and !$CultivatorFixtures -and
        (!$V1Saves -or !$V1Manifest -or !$V1Phase2Evidence -or !$CultivatorV2Saves['Phase2Lifecycle'] -or !$CultivatorVariantsSource)) {
        throw 'CultivatorMigration requires all V1 and V2 fixture sources and the manifest.'
    }
    $selected = if ($CultivatorFixtures) { @($CultivatorFixtures) } else { @($allowedCultivatorFixtures) }
    foreach ($fixture in $selected) {
        $stages = if ($fixture -in @('partial-failure', 'failed-rollback')) {
            'blocked, restore pristine input, migrate, reload1, reload2'
        } else { 'migrate, reload1, reload2' }
        Write-Output "C3-$($fixture): $stages"
    }
    if ($Profile -ne 'CultivatorMigration') { Write-Output "Profiles: $($profiles -join ', ')" }
    return
}
$root = Split-Path -Parent $PSScriptRoot
$campaignTimer = [Diagnostics.Stopwatch]::StartNew()
foreach ($path in $historical.Values) {
    if ($path -and !(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Historical save not found: $path" }
}
if (!$HarmonyPath) {
    $HarmonyPath = Join-Path $RimWorldPath '../../workshop/content/294100/2009463077/1.7/Assemblies/0Harmony.dll'
}
$HarmonyPath = (Resolve-Path -LiteralPath $HarmonyPath).Path
$harmonyMod = Split-Path (Split-Path (Split-Path $HarmonyPath))
if ($InstalledProjectGuPath) {
    $InstalledProjectGuPath = (Resolve-Path -LiteralPath $InstalledProjectGuPath).Path
    $installedAbout = [xml](Get-Content -LiteralPath (Join-Path $InstalledProjectGuPath 'About/About.xml') -Raw)
    if ($installedAbout.ModMetaData.packageId -ne 'projectgu.livingcultivation' -or
        !(Test-Path -LiteralPath (Join-Path $InstalledProjectGuPath '1.7/Assemblies/ProjectGu.dll') -PathType Leaf)) {
        throw 'InstalledProjectGuPath must name a deployed Project GU 1.7 mod.'
    }
}
$objRoot = [IO.Path]::GetFullPath((Join-Path $root 'tests/obj'))

# ---------------------------------------------------------------------------------------------------------------------
# Profile planning and argument checks happen before any resource is created.
if ($profiles -contains 'CultivatorMigration' -and !$CultivatorFixtures -and !$CompatAbsentSave -and !$CompatValidSave -and !$CompatCurrentSaves -and
    (!$V1Saves -or !$V1Manifest -or !$V1Phase2Evidence -or !$CultivatorV2Saves['Phase2Lifecycle'] -or !$CultivatorVariantsSource)) {
    throw 'CultivatorMigration requires the V1 saves, manifest and Phase 2 result directory, a named Phase2Lifecycle V2 save and a legacy evidence source.'
}
if ($CultivatorFixtures -and !$CultivatorV2Saves['Phase2Lifecycle']) {
    throw 'Targeted cultivator fixtures require the Phase2Lifecycle source save.'
}
if ($Rendered -and $Parallel -gt 1) { throw 'Rendered runs open game windows and must use -Parallel 1.' }
if ($CaptureFileLog -and $Parallel -gt 1) { throw '-CaptureFileLog uses the shared engine log file and must use -Parallel 1.' }
if ($profiles -contains 'Slice3B5BPerf') {
    # The benchmark measures save, load and registry cost. Any concurrent game process would distort it.
    if ($profiles.Count -gt 1 -or $Parallel -gt 1) { throw 'Slice3B5BPerf must run alone: one profile and -Parallel 1.' }
    $running = @(Get-Process -Name RimWorld -ErrorAction SilentlyContinue)
    if ($running) { throw "Slice3B5BPerf must run alone, but $($running.Count) RimWorld process(es) are running." }
}
if ($profiles -contains 'V1Migration' -and !$V1Saves) { Write-Warning 'V1Migration selected without -V1Saves. It has nothing to run.' }

# ---------------------------------------------------------------------------------------------------------------------
# Run ownership. Each run holds an exclusive handle on run.lock for its whole lifetime. The operating system releases the
# handle when the runner exits or is killed, so an openable lock means the owner is gone. Another run's resources are
# removed only when its lock is free AND no process runs from its folder, which also covers the gaps between stages.
$userSid = [Security.Principal.WindowsIdentity]::GetCurrent().User
$denyRights = [Security.AccessControl.FileSystemRights]'WriteData, AppendData, WriteExtendedAttributes, WriteAttributes, Delete, DeleteSubdirectoriesAndFiles'
# Opt-in (-StallDiagnostics): before a timed-out game process is killed, record bounded local evidence in the unit's
# own save-data folder: CPU progress over 5 s, every thread's state and wait reason, and a small minidump
# (thread and module information, no full memory). Nothing leaves the machine.
function Get-TextureCacheListing($Unit) {
    $cache = Join-Path $Unit.SaveData 'TextureCache'
    if (!(Test-Path -LiteralPath $cache)) { return @('TextureCache: absent') }
    @(Get-ChildItem -LiteralPath $cache -Recurse -File -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | ForEach-Object {
        '{0:HH:mm:ss.fff} {1,10} {2}' -f $_.LastWriteTime, $_.Length, $_.FullName.Substring($cache.Length + 1) })
}
function Save-StallDiagnostics($Unit, $Step) {
    try {
        $process = $Unit.Process
        $base = Join-Path $Unit.SaveData ("stall-" + $Step.Stage)
        $first = Get-Process -Id $process.Id -ErrorAction Stop
        $cpu1 = $first.TotalProcessorTime; $threads1 = @{}
        foreach ($thread in $first.Threads) { try { $threads1[$thread.Id] = $thread.TotalProcessorTime } catch { } }
        Start-Sleep -Seconds 5
        $second = Get-Process -Id $process.Id -ErrorAction Stop
        $lines = [Collections.Generic.List[string]]::new()
        $lines.Add("Stage $($Step.Stage); pid $($second.Id); CPU over 5 s: $([math]::Round(($second.TotalProcessorTime - $cpu1).TotalMilliseconds)) ms; working set $([math]::Round($second.WorkingSet64 / 1MB)) MB; handles $($second.HandleCount); threads $($second.Threads.Count); responding $($second.Responding)")
        $rows = foreach ($thread in $second.Threads) {
            try {
                $delta = if ($threads1.ContainsKey($thread.Id)) { ($thread.TotalProcessorTime - $threads1[$thread.Id]).TotalMilliseconds } else { -1 }
                $wait = if ($thread.ThreadState -eq 'Wait') { $thread.WaitReason } else { '' }
                [pscustomobject]@{ Id = $thread.Id; DeltaMs = [math]::Round($delta); TotalMs = [math]::Round($thread.TotalProcessorTime.TotalMilliseconds); State = $thread.ThreadState; Wait = $wait; Start = $thread.StartTime }
            } catch { }
        }
        foreach ($row in ($rows | Sort-Object DeltaMs, TotalMs -Descending | Select-Object -First 60)) {
            $lines.Add(("thread {0,6}  +{1,6} ms  total {2,8} ms  {3,-12} {4,-18} started {5:HH:mm:ss}" -f $row.Id, $row.DeltaMs, $row.TotalMs, $row.State, $row.Wait, $row.Start))
        }
        $lines.Add('TextureCache at stall:'); foreach ($entry in (Get-TextureCacheListing $Unit)) { $lines.Add('  ' + $entry) }
        [IO.File]::WriteAllLines("$base.txt", $lines)
        if (-not ('ProjectGu.StallDump' -as [type])) {
            Add-Type -Namespace ProjectGu -Name StallDump -MemberDefinition @'
[DllImport("dbghelp.dll", SetLastError = true)]
public static extern bool MiniDumpWriteDump(IntPtr process, uint processId, Microsoft.Win32.SafeHandles.SafeFileHandle file, uint type, IntPtr exception, IntPtr user, IntPtr callback);
'@
        }
        $stream = [IO.File]::Create("$base.dmp")
        try {
            # MiniDumpWithThreadInfo (0x1000) | MiniDumpWithUnloadedModules (0x20); stacks and modules only.
            $ok = [ProjectGu.StallDump]::MiniDumpWriteDump($second.Handle, [uint32]$second.Id, $stream.SafeFileHandle, [uint32]0x1020, [IntPtr]::Zero, [IntPtr]::Zero, [IntPtr]::Zero)
        } finally { $stream.Dispose() }
        Add-Content -LiteralPath "$base.txt" -Value "minidump written: $ok ($([math]::Round((Get-Item "$base.dmp").Length / 1MB, 1)) MB)"
    } catch { try { Add-Content -LiteralPath (Join-Path $Unit.SaveData "stall-$($Step.Stage).txt") -Value "diagnostics failed: $($_.Exception.Message)" } catch { } }
}
function New-ReadOnlyRule {
    # Explicit rights only: icacls 'W' also denies SYNCHRONIZE, which blocks reading and execution.
    [Security.AccessControl.FileSystemAccessRule]::new($userSid, $denyRights, 'ContainerInherit, ObjectInherit', 'None', 'Deny')
}
function Set-GameReadOnly([string]$Path) {
    $dir = [IO.DirectoryInfo]$Path
    $acl = $dir.GetAccessControl('Access')
    $acl.AddAccessRule((New-ReadOnlyRule))
    $dir.SetAccessControl($acl)
}
function Clear-GameReadOnly([string]$Path) {
    $dir = [IO.DirectoryInfo]$Path
    $acl = $dir.GetAccessControl('Access')
    [void]$acl.RemoveAccessRuleAll((New-ReadOnlyRule))
    $dir.SetAccessControl($acl)
}
function Get-ProcessesUnder([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path).TrimEnd('\') + '\'
    @(Get-Process -ErrorAction SilentlyContinue | Where-Object {
        try { $_.Path -and $_.Path.StartsWith($full, [StringComparison]::OrdinalIgnoreCase) } catch { $false } })
}
function Test-GameCopyPath([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path)
    $full.StartsWith($objRoot, [StringComparison]::OrdinalIgnoreCase) -and (Split-Path -Leaf $full) -match '^RimWorld(-\d+)?$' -and
        (Test-Path -LiteralPath (Join-Path $full 'RimWorld.exe'))
}
# Removes a disposable game copy of this run. Saves, logs and results beside it are evidence and are never touched.
function Remove-GameCopy([string]$Path) {
    if (!$Path -or !(Test-Path -LiteralPath $Path) -or !(Test-GameCopyPath $Path)) { return }
    $full = [IO.Path]::GetFullPath($Path)
    if (Get-ProcessesUnder $full) { Write-Warning "Game copy still in use, kept: $full"; return }
    Clear-GameReadOnly $full
    if (!$KeepGameCopy) { Remove-Item -LiteralPath $full -Recurse -Force -ErrorAction SilentlyContinue }
}
# Stale-run recovery. Only removes the game copies of runs whose owner and child processes are both gone.
function Remove-StaleGameCopies([string]$OwnRun) {
    if (!(Test-Path -LiteralPath $objRoot)) { return }
    foreach ($run in Get-ChildItem -LiteralPath $objRoot -Directory) {
        if ($run.FullName -eq $OwnRun) { continue }
        $copies = @(Get-ChildItem -LiteralPath $run.FullName -Directory | Where-Object { Test-GameCopyPath $_.FullName })
        if (!$copies) { continue }
        $lockPath = Join-Path $run.FullName 'run.lock'
        $handle = $null
        if (Test-Path -LiteralPath $lockPath) {
            try { $handle = [IO.File]::Open($lockPath, 'Open', 'ReadWrite', 'None') }
            catch { continue }  # The owner still holds its lock: an active run.
        } else {
            # A run from the runner before run locks. Treat it as active until nothing in its evidence changed for two hours.
            $newest = Get-ChildItem -LiteralPath $run.FullName -Directory | Where-Object { !(Test-GameCopyPath $_.FullName) } |
                ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Recurse -File -ErrorAction SilentlyContinue } |
                Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
            if (!$newest -or $newest.LastWriteTimeUtc -gt [DateTime]::UtcNow.AddHours(-2)) { continue }
        }
        try {
            # Holding the dead owner's lock prevents a second recovering runner from racing this one.
            if (Get-ProcessesUnder $run.FullName) { Write-Warning "Stale run still has game processes, kept: $($run.FullName)"; continue }
            foreach ($copy in $copies) {
                Clear-GameReadOnly $copy.FullName
                Remove-Item -LiteralPath $copy.FullName -Recurse -Force -ErrorAction SilentlyContinue
                Write-Host "Removed stale game copy $($copy.FullName)"
            }
        }
        finally { if ($handle) { $handle.Dispose() } }
    }
}

# Hash manifest of a whole tree: every file's size and SHA-256 plus every directory, so creation, deletion, rename and
# modification are all visible.
function Get-TreeManifest([string]$Path) {
    $base = [IO.Path]::GetFullPath($Path).TrimEnd('\') + '\'
    $manifest = New-Object 'System.Collections.Generic.SortedDictionary[string,string]' ([StringComparer]::OrdinalIgnoreCase)
    $sha = [Security.Cryptography.SHA256Cng]::new()  # SHA256.Create() is the managed implementation here: about 8x slower.
    try {
        foreach ($dir in [IO.Directory]::EnumerateDirectories($base, '*', 'AllDirectories')) { $manifest['dir:' + $dir.Substring($base.Length)] = 'dir' }
        foreach ($file in [IO.Directory]::EnumerateFiles($base, '*', 'AllDirectories')) {
            $stream = [IO.File]::Open($file, 'Open', 'Read', 'ReadWrite')
            try { $manifest['file:' + $file.Substring($base.Length)] = '{0}|{1}' -f $stream.Length, ([BitConverter]::ToString($sha.ComputeHash($stream)) -replace '-', '') }
            finally { $stream.Dispose() }
        }
    } finally { $sha.Dispose() }
    $manifest
}
function Compare-TreeManifest($Before, $After) {
    $changes = New-Object System.Collections.Generic.List[string]
    foreach ($key in $Before.Keys) {
        if (!$After.ContainsKey($key)) { $changes.Add("removed $key") }
        elseif ($After[$key] -ne $Before[$key]) { $changes.Add("changed $key") }
    }
    foreach ($key in $After.Keys) { if (!$Before.ContainsKey($key)) { $changes.Add("added $key") } }
    , $changes
}
function Write-Manifest($Manifest, [string]$Path) {
    [IO.File]::WriteAllLines($Path, [string[]]@($Manifest.GetEnumerator() | ForEach-Object { "$($_.Key)`t$($_.Value)" }))
}

function Copy-CheckedSave([string]$Source, [string]$Destination) {
    $path = (Resolve-Path -LiteralPath $Source).Path
    $entry = $sourceSaves[$path]
    Copy-Item -LiteralPath $path -Destination $Destination
    if ((Get-FileHash -LiteralPath $Destination).Hash -ne $entry.Before) {
        throw "Save copy does not match the locked source: $Destination"
    }
    ([IO.FileInfo]$Destination).IsReadOnly = $false
}

function Write-SourceSaveEvidence {
    $entries = @($sourceSaves.Values | Sort-Object Path | Select-Object Path, Before, After, Expected, Unchanged, Error)
    ConvertTo-Json -InputObject $entries |
        Set-Content -Encoding UTF8 -LiteralPath (Join-Path $testRoot 'source-save-hashes.json')
}

# ---------------------------------------------------------------------------------------------------------------------
$runId = [Guid]::NewGuid().ToString('N')
$testRoot = Join-Path $root ('tests/obj/Priority0-' + $runId)
New-Item -ItemType Directory -Path $testRoot -Force | Out-Null
$runLock = [IO.File]::Open((Join-Path $testRoot 'run.lock'), 'CreateNew', 'ReadWrite', 'None')
$workerSlots = if ($GameCopyMode -eq 'PerWorker') { $Parallel } else { 1 }
$games = @(if ($GameCopyMode -eq 'PerWorker') { 1..$workerSlots | ForEach-Object { Join-Path $testRoot "RimWorld-$_" } } else { Join-Path $testRoot 'RimWorld' })
$phases = [ordered]@{}
$units = New-Object System.Collections.Generic.List[object]
$samples = New-Object System.Collections.Generic.List[object]
$integrity = [ordered]@{ ReadOnlyEnforced = $false; ReadOnlyProbe = @(); GameCopyChanges = @(); IsolationProblems = @(); UserDataFolderChanged = $null; SystemSleep = @(); SystemSleepCheck = 'not checked' }
$campaignFailed = $false
$state = @{ StopScheduling = $false; AnyFailure = $false }
$sourceSaves = @{}
[ordered]@{
    RunId = $runId; ProcessId = $PID; StartedUtc = [DateTime]::UtcNow.ToString('o'); Machine = $env:COMPUTERNAME
    Profiles = $profiles; Parallel = $Parallel; FailFast = $FailFast.IsPresent; GameCopyMode = $GameCopyMode; Expansions = $Expansions
} | ConvertTo-Json | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $testRoot 'run-owner.json')

function Measure-Phase([string]$Name, [scriptblock]$Body) {
    $timer = [Diagnostics.Stopwatch]::StartNew()
    try { & $Body } finally { $phases[$Name] = [math]::Round($timer.Elapsed.TotalMilliseconds) }
}

$userDataFolder = Join-Path $env:USERPROFILE 'AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios'
function Get-NewestWrite([string]$Path) {
    if (!(Test-Path -LiteralPath $Path)) { return $null }
    $newest = Get-ChildItem -LiteralPath $Path -Recurse -File -ErrorAction SilentlyContinue | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    if ($newest) { $newest.LastWriteTimeUtc } else { $null }
}

# System sleep during a run suspends every game while the stage timers keep counting, which turns into false timeouts.
# Hold a "system required" power request for the run. It ends with this process. A forced sleep is detected afterwards.
Add-Type -Namespace ProjectGuRunner -Name Power -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint esFlags);'
[void][ProjectGuRunner.Power]::SetThreadExecutionState([uint32]'0x80000001')  # ES_CONTINUOUS | ES_SYSTEM_REQUIRED
$campaignStartLocal = Get-Date

try {
Measure-Phase 'sourcePreflight' {
    $expected = @{}
    $script:immortalLegacySource = $null
    if ($ImmortalFoundationLegacy) {
        $archive = Join-Path $env:USERPROFILE '.projectgu/fixtures/c6-migration'
        $fixture = 'legacy-665312bd-SpringVisitLegacySave.rws'
        $pattern = '^([A-Fa-f0-9]{64})  ' + [regex]::Escape($fixture) + '  '
        $rows = @(Select-String -LiteralPath (Join-Path $archive 'SHA256-MANIFEST.txt') -Pattern $pattern)
        if ($rows.Count -ne 1) { throw "Expected exactly one SHA-256 manifest row for $fixture." }
        $source = Get-Item -LiteralPath (Join-Path $archive $fixture)
        if (!$source.IsReadOnly) { throw "The archived immortal migration fixture must be read-only: $fixture" }
        $script:immortalLegacySource = $source.FullName
        $expected.Add($immortalLegacySource, $rows[0].Matches[0].Groups[1].Value)
    }
    if ($ImmortalFoundationAscensionSuccess -or $ImmortalFoundationAscensionOutcomes) {
        $script:immortalLegacySource = (Resolve-Path -LiteralPath $AscensionLegacySave).Path
        $expected.Add($immortalLegacySource, $AscensionLegacySha256)
    }
    if ($V1Manifest) {
        $manifestPath = (Resolve-Path -LiteralPath $V1Manifest).Path
        foreach ($line in Get-Content -LiteralPath $manifestPath) {
            if ($line -notmatch '^([A-Fa-f0-9]{64}) \*([^/\\]+\.rws)$') { throw "Invalid V1 manifest line: $line" }
            $hash = $Matches[1]
            $path = (Resolve-Path -LiteralPath (Join-Path (Split-Path $manifestPath) $Matches[2])).Path
            $expected.Add($path, $hash)
        }
        $v1Paths = @($V1Saves | ForEach-Object { (Resolve-Path -LiteralPath $_).Path } | Select-Object -Unique)
        if ($v1Paths.Count -ne $expected.Count -or @($v1Paths | Where-Object { !$expected.ContainsKey($_) }).Count) {
            throw 'The supplied V1 saves must match the manifest inventory.'
        }
    }
    # Alpha 6 Slice 0 loads copies of the archived Alpha 5A save and the owner's Alpha 5B logistics checkpoint when present.
    $script:slice0Legacy = @()
    if ($profiles -contains 'Slice0') {
        foreach ($candidate in @(@{ Label = 'legacy5a'; Path = 'tests/obj/Alpha5ASaves/alpha5a-feeding.rws' },
                @{ Label = 'owner5b'; Path = 'tests/obj/Alpha5BOwnerLogistics/owner-logistics-input.rws' })) {
            $candidatePath = Join-Path $root $candidate.Path
            if (Test-Path -LiteralPath $candidatePath -PathType Leaf) {
                $script:slice0Legacy += [pscustomobject]@{ Label = $candidate.Label; Path = (Resolve-Path -LiteralPath $candidatePath).Path }
            } else { Write-Warning "Slice0: $($candidate.Path) not found; its historical stage is skipped." }
        }
    }
    $sources = @($historical.Values) + @($V1Saves) + @($CultivatorV2Saves.Values) + @($CultivatorVariantsSource, $CompatAbsentSave, $CompatValidSave) + @($CompatCurrentSaves) +
        @($Alpha5BStartSave, $alpha5BStartState, $SpringDiversityLegacySave, $SpringCultivationUpgradeSave, $SpringCultivationExistingSave,
          $SpringVisitLegacySave, $CultivationWorkHistoricalSave, $immortalLegacySource, $AutonomousCultivationVisualSave, $CultivationFeedingSave) +
        @($script:slice0Legacy | ForEach-Object { $_.Path })
    foreach ($sourcePath in $sources | Where-Object { $_ }) {
        $path = (Resolve-Path -LiteralPath $sourcePath).Path
        if ($sourceSaves.ContainsKey($path)) { continue }
        # FileShare.Read permits independent copies and denies writers, rename and deletion until final hashing.
        $handle = [IO.File]::Open($path, 'Open', 'Read', 'Read')
        $entry = [pscustomobject]@{ Path = $path; Handle = $handle; Before = $null; After = $null
            Expected = $expected[$path]; Unchanged = $null; Error = $null }
        $sourceSaves.Add($path, $entry)
        $entry.Before = (Get-FileHash -InputStream $handle).Hash
        if ($entry.Expected -and $entry.Before -ne $entry.Expected) { throw "Source hash does not match the manifest: $path" }
    }
    if ($sourceSaves.Count) { Write-SourceSaveEvidence }
}
Measure-Phase 'staleRecovery' { Remove-StaleGameCopies $testRoot }

# Free-space preflight: every game copy plus saves and a safety margin.
Measure-Phase 'preflight' {
    $modsPrefix = [IO.Path]::GetFullPath((Join-Path $RimWorldPath 'Mods')) + '\'
    $script:gameBytes = 0L
    foreach ($file in ([IO.DirectoryInfo][IO.Path]::GetFullPath($RimWorldPath)).EnumerateFiles('*', 'AllDirectories')) {
        if (!$file.FullName.StartsWith($modsPrefix, [StringComparison]::OrdinalIgnoreCase)) { $script:gameBytes += $file.Length }
    }
    $drive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($objRoot))
    $requiredBytes = [long]($script:gameBytes * 1.2 * $workerSlots) + 2GB
    if ($drive.AvailableFreeSpace -lt $requiredBytes) {
        throw ("Not enough free space for {2} disposable game cop(ies): {0:N1} GB free, {1:N1} GB required." -f ($drive.AvailableFreeSpace / 1GB), ($requiredBytes / 1GB), $workerSlots)
    }
}
$userDataBefore = Get-NewestWrite $userDataFolder

$master = $games[0]
Measure-Phase 'gameCopy' {
    New-Item -ItemType Directory -Path $master -Force | Out-Null
    $excluded = @(Join-Path $RimWorldPath 'Mods')
    if ($profiles -contains 'Fr01bCore') {
        $excluded += @('Royalty', 'Ideology', 'Biotech', 'Anomaly', 'Odyssey') | ForEach-Object { Join-Path $RimWorldPath "Data/$_" }
    }
    robocopy $RimWorldPath $master /E /XD @excluded /R:1 /W:1 /NFL /NDL /NJH /NC /NS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Isolated game copy failed with code $LASTEXITCODE." }
}

# The verification assembly builds into one folder shared by every run. A machine-wide mutex keeps a concurrent run from
# rebuilding it while this run builds or stages it.
$source = Join-Path $root 'tests/ProjectGu.LiveVerification'
$buildMutex = [Threading.Mutex]::new($false, 'Local\ProjectGu.LiveVerification.Build')
try {
    try { [void]$buildMutex.WaitOne() } catch [Threading.AbandonedMutexException] { }
    Measure-Phase 'build' {
        $buildProperties = @("-p:RimWorldPath=$RimWorldPath", "-p:HarmonyPath=$HarmonyPath")
        if ($SkipProjectGuBuild) { $buildProperties += '-p:BuildProjectReferences=false' }
        & dotnet build (Join-Path $source 'ProjectGu.LiveVerification.csproj') -c Release @buildProperties --nologo |
            Out-File -Encoding utf8 (Join-Path $testRoot 'build.log')
        if ($LASTEXITCODE -ne 0) { Get-Content (Join-Path $testRoot 'build.log') -Tail 30; throw 'Live verification build failed.' }
    }
    Measure-Phase 'modStaging' {
        $mods = Join-Path $master 'Mods'
        $project = Join-Path $mods 'ProjectGu'
        $test = Join-Path $mods 'ProjectGuPriority0Test'
        $harmony = Join-Path $mods 'Harmony'
        New-Item -ItemType Directory -Path $project,$harmony,(Join-Path $test 'About'),(Join-Path $test 'Assemblies') -Force | Out-Null
        if ($InstalledProjectGuPath) {
            Get-ChildItem -LiteralPath $InstalledProjectGuPath -Force | ForEach-Object {
                Copy-Item -LiteralPath $_.FullName -Destination $project -Recurse -Force
            }
        } else {
            foreach ($entry in @('About','Defs','Languages','Patches','Textures','1.7')) { Copy-Item -LiteralPath (Join-Path $root $entry) -Destination $project -Recurse }
        }
        foreach ($entry in @('About','1.7','LoadFolders.xml')) { Copy-Item -LiteralPath (Join-Path $harmonyMod $entry) -Destination $harmony -Recurse }
        if ($SpringCultivationSocietyCore -or $SocietyCore) {
            $society = Join-Path $RimWorldPath 'Mods/SocietyCore'
            $societyAbout = [xml](Get-Content -LiteralPath (Join-Path $society 'About/About.xml') -Raw)
            if ($societyAbout.ModMetaData.packageId -ne 'Society.Core') { throw 'Expected the Society Core mod.' }
            Copy-Item -LiteralPath $society -Destination $mods -Recurse
        }
        Copy-Item -LiteralPath (Join-Path $source 'About.xml') -Destination (Join-Path $test 'About')
        $testDefs = Join-Path $test 'Defs'
        New-Item -ItemType Directory -Path $testDefs -Force | Out-Null
        Get-ChildItem -LiteralPath (Join-Path $source 'Defs') | Where-Object {
            $_.Name -ne 'Fr01bProbe.xml' -or $profiles -contains 'Fr01b' -or $profiles -contains 'Fr01bCore'
        } | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $testDefs -Recurse }
        Copy-Item -LiteralPath (Join-Path $source 'bin/Release/net10.0/ProjectGu.Verification.dll') -Destination (Join-Path $test 'Assemblies')
    }
}
finally { $buildMutex.ReleaseMutex(); $buildMutex.Dispose() }

if ($GameCopyMode -eq 'PerWorker' -and $games.Count -gt 1) {
    Measure-Phase 'workerCopies' {
        foreach ($copy in $games[1..($games.Count - 1)]) {
            robocopy $master $copy /E /R:1 /W:1 /NFL /NDL /NJH /NC /NS /NP | Out-Null
            if ($LASTEXITCODE -ge 8) { throw "Worker game copy failed with code $LASTEXITCODE." }
        }
    }
}

# ---------------------------------------------------------------------------------------------------------------------
# Units are independent: each has its own save data folder (config, saves, caches, logs, results and timing) and a
# sequence of dependent steps. A failed step skips only the rest of its own unit.
$runnerBaselinePrefs = '<PrefsData><devMode>true</devMode><runInBackground>true</runInBackground></PrefsData>'
function New-ProfileConfig([string]$SaveData, [string]$Name) {
    $societyMod = if ($SpringCultivationSocietyCore -or $SocietyCore) { '<li>society.core</li>' } else { '' }
    $config = Join-Path $SaveData 'Config'
    New-Item -ItemType Directory -Path $config -Force | Out-Null
    $dlc = ''
    if ($Name -in @('IdeologyOdyssey', 'IdeologyReset')) { $dlc = '<li>ludeon.rimworld.ideology</li>' }
    if ($Name -eq 'IdeologyOdyssey') { $dlc += '<li>ludeon.rimworld.odyssey</li>' }
    if ($Name -ne 'Fr01bCore') { foreach ($expansion in $Expansions) { if ($dlc -notlike "*ludeon.rimworld.$expansion*") { $dlc += "<li>ludeon.rimworld.$expansion</li>" } } }
    @"
<ModsConfigData>
  <version>1.7.5014 rev1195</version>
  <activeMods><li>brrainz.harmony</li><li>ludeon.rimworld</li>$dlc<li>projectgu.livingcultivation</li>$societyMod<li>projectgu.priority0test</li></activeMods>
  <knownExpansions><li>ludeon.rimworld.royalty</li><li>ludeon.rimworld.ideology</li><li>ludeon.rimworld.biotech</li><li>ludeon.rimworld.anomaly</li><li>ludeon.rimworld.odyssey</li></knownExpansions>
</ModsConfigData>
"@ | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $config 'ModsConfig.xml')
    $runnerBaselinePrefs | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $config 'Prefs.xml')
}
function New-Unit([string]$Name, [string]$SaveData, [string]$PassMessage) {
    $unit = [pscustomobject]@{
        Name = $Name; SaveData = $SaveData; PassMessage = $PassMessage; Steps = (New-Object System.Collections.Generic.List[object])
        Index = 0; Status = 'QUEUED'; Slot = -1; Process = $null; Timer = $null; Failure = ''; StartedUtc = $null; FinishedUtc = $null
    }
    $units.Add($unit)
    $unit
}
function Add-Launch($Unit, [string]$Stage, [bool]$Fresh, [bool]$UseRenderer, [string]$Extra = '', [bool]$Timing = $true) {
    $Unit.Steps.Add([pscustomobject]@{ Kind = 'Launch'; Stage = $Stage; Fresh = $Fresh; Renderer = $UseRenderer; Extra = $Extra; Timing = $Timing
        Status = 'PENDING'; Detail = ''; LaunchUtc = $null; ProcessStartUtc = $null; ExitUtc = $null; WallMs = $null; ExitCode = $null
        ProcessId = $null; Slot = $null; PeakWorkingSet = 0L; PeakPrivate = 0L; Game = $null })
}
function Add-Action($Unit, [string]$Kind, [hashtable]$Data) {
    $step = [pscustomobject]@{ Kind = $Kind; Stage = $Kind; Status = 'PENDING'; Detail = '' }
    foreach ($key in $Data.Keys) { $step | Add-Member -NotePropertyName $key -NotePropertyValue $Data[$key] }
    $Unit.Steps.Add($step)
}

function Add-CultivatorMigrationUnit([string]$Label, [string]$Path, [string]$Case, [string]$Extra = '') {
    if ($Label -notmatch '^[a-zA-Z0-9_-]+$') { throw "Invalid migration fixture label: $Label" }
    $name = "C3-$Label"
    $data = Join-Path $testRoot $name
    New-ProfileConfig $data $name
    New-Item -ItemType Directory -Path (Join-Path $data 'Saves') | Out-Null
    $working = Join-Path $data 'Saves/autostart.rws'
    Copy-CheckedSave $Path $working
    if ($Case -ne 'archive') {
        & (Join-Path $PSScriptRoot 'prepare-cultivator-migration-fixture.ps1') -Path $working -Case $Case
    }
    $inputCopy = Join-Path $data 'c3-input.rws'
    Copy-Item -LiteralPath $working -Destination $inputCopy
    $inputHash = (Get-FileHash -LiteralPath $inputCopy).Hash
    if ((Get-FileHash -LiteralPath $working).Hash -ne $inputHash) { throw "C3 working copy differs from its input: $name" }
    ([IO.FileInfo]$inputCopy).IsReadOnly = $true
    if ($Extra -like '*-guv1migration*') {
        Copy-CheckedSave $Path (Join-Path $data 'v1-source.rws')
        $v1name = [IO.Path]::GetFileNameWithoutExtension($Path)
        Copy-Item -LiteralPath (Join-Path $V1Phase2Evidence "V1Migration-$v1name/gu-migration-fixture.json") -Destination (Join-Path $data 'c3-phase2-baseline.json')
    }
    $sourcePath = (Resolve-Path -LiteralPath $Path).Path
    [ordered]@{ Case = $Case; Source = $sourcePath; SourceSHA256 = $sourceSaves[$sourcePath].Before; InputSHA256 = $inputHash } |
        ConvertTo-Json | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $data 'c3-fixture-provenance.json')
    $unit = New-Unit $name $data "PASS $name migration and two independent reloads. Evidence in $data"
    $probe = "-guc3=$Case $Extra"
    if ($Case -in @('partial-failure', 'failed-rollback')) {
        Add-Launch $unit 'blocked' $false $false "$probe -guc3stage=blocked"
        Add-Action $unit 'RestoreC3Input' @{ From = $inputCopy; To = $working; Hash = $inputHash }
    }
    foreach ($stage in @('migrate', 'reload1', 'reload2')) {
        Add-Launch $unit $stage $false $false "$probe -guc3stage=$stage"
    }
}

function Add-CompatUnit([string]$Case, [string]$Path) {
    $name = "C3-$Case"
    $data = Join-Path $testRoot $name
    New-ProfileConfig $data $name
    New-Item -ItemType Directory -Path (Join-Path $data 'Saves') | Out-Null
    $working = Join-Path $data 'Saves/autostart.rws'
    Copy-CheckedSave $Path $working
    if ($Case -eq 'compat-invalid') {
        # Disposable copy only: drop the committed-migration marker so the cultivator envelope is invalid.
        $marker = '<guCultivatorMigrationComplete>True</guCultivatorMigrationComplete>'
        $text = [IO.File]::ReadAllText($working)
        if (([regex]::Matches($text, [regex]::Escape($marker))).Count -ne 1) { throw "compat-invalid needs exactly one migration marker in $Path" }
        [IO.File]::WriteAllText($working, $text.Replace($marker, ''), (New-Object Text.UTF8Encoding($false)))
    }
    $inputCopy = Join-Path $data 'c3-input.rws'
    Copy-Item -LiteralPath $working -Destination $inputCopy
    ([IO.FileInfo]$inputCopy).IsReadOnly = $true
    $sourcePath = (Resolve-Path -LiteralPath $Path).Path
    [ordered]@{ Case = $Case; Source = $sourcePath; SourceSHA256 = $sourceSaves[$sourcePath].Before; InputSHA256 = (Get-FileHash -LiteralPath $inputCopy).Hash } |
        ConvertTo-Json | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $data 'c3-fixture-provenance.json')
    $unit = New-Unit $name $data "PASS $name load, save and fresh-process reloads. Evidence in $data"
    $stages = if ($Case -eq 'compat-invalid') { @('guarded') } else { @('migrate', 'reload1', 'reload2') }
    foreach ($stage in $stages) { Add-Launch $unit $stage $false $false "-guc3=$Case -guc3stage=$stage" }
}

Measure-Phase 'planning' {
    foreach ($name in $profiles) {
        if ($name -eq 'CultivationFoundation') {
            & (Join-Path $PSScriptRoot 'prepare-cultivation-foundation-fixtures.ps1') -RunFolder $testRoot -ProfileName $name -WithSocietyCore:$SocietyCore
            continue
        }
        if ($name -eq 'AutonomousCultivation') {
            $data = Join-Path $testRoot $name
            New-ProfileConfig $data $name
            if ($AutonomousCultivationVisualSave) {
                $unit = New-Unit $name $data "PASS $name screenshot replay. Evidence in $data"
                New-Item -ItemType Directory -Path (Join-Path $data 'Saves') | Out-Null
                Copy-CheckedSave $AutonomousCultivationVisualSave (Join-Path $data 'Saves/autostart.rws')
                Add-Launch $unit 'visual' $false $true '-guclanstart -guc6autonomy=visual'
                continue
            }
            $unit = New-Unit $name $data "PASS $name jobs, policy, fresh-process reload and screenshots in $data"
            Add-Launch $unit 'bootstrap' $true $false '-guclanstart -gupriority0bootstrap'
            Add-Launch $unit 'exercise' $false $false '-guclanstart -guc6autonomy=exercise'
            Add-Launch $unit 'reload' $false $false '-guclanstart -guc6autonomy=reload'
            Add-Launch $unit 'visual' $false $true '-guclanstart -guc6autonomy=visual'
            & (Join-Path $PSScriptRoot 'prepare-cultivation-foundation-fixtures.ps1') -RunFolder $testRoot -ProfileName $name -WithSocietyCore:$SocietyCore -WithAutonomousChecks
            continue
        }
        if ($name -eq 'CultivationTab') {
            # CM-1 S2: small clan colony, then a 30-cultivator colony, rendered; then a fresh-process reload. No Society Core needed.
            $data = Join-Path $testRoot $name
            New-ProfileConfig $data $name
            $unit = New-Unit $name $data "PASS $name small and large colony tab, bulk management, reload and screenshots in $data"
            Add-Launch $unit 'bootstrap' $true $false '-guclanstart -gupriority0bootstrap'
            Add-Launch $unit 'small' $false $true '-guclanstart -gucm1tab=small'
            Add-Launch $unit 'large' $false $true '-guclanstart -gucm1tab=large'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gucm1tab=reload'
            Add-Launch $unit 'grouping' $false $true '-guclanstart -gucm1tab=grouping'
            continue
        }
        if ($name -eq 'CultivationAlerts') {
            # CM-1 S3: the S2 small and large colonies (rendered), then the alert scenario on the 30-cultivator colony (rendered),
            # then a fresh-process reload. No Society Core needed.
            $data = Join-Path $testRoot $name
            New-ProfileConfig $data $name
            $unit = New-Unit $name $data "PASS $name feeding, breakthrough and idle alerts, consolidated warnings, reload and screenshots in $data"
            Add-Launch $unit 'bootstrap' $true $false '-guclanstart -gupriority0bootstrap'
            Add-Launch $unit 'small' $false $true '-guclanstart -gucm1tab=small'
            Add-Launch $unit 'large' $false $true '-guclanstart -gucm1tab=large'
            Add-Launch $unit 'alerts' $false $true '-guclanstart -gucm1alerts=alerts'
            Add-Launch $unit 'alertsreload' $false $false '-guclanstart -gucm1alerts=alertsreload'
            Add-Launch $unit 'alertsowner' $false $false '-guclanstart -gucm1alerts=alertsowner'
            continue
        }
        if ($name -eq 'CultivationFeeding') {
            # CM-1 S4: policy-level automatic feeding on a copy of a Slice 3 save (rendered), reload with a feeding in progress, the
            # stripped owner save, and, in its own unit, the individual feeding choice through ascension.
            if (!$CultivationFeedingSave) { throw 'CultivationFeeding requires -CultivationFeedingSave (a Slice 3 save).' }
            $data = Join-Path $testRoot $name
            New-ProfileConfig $data $name
            New-Item -ItemType Directory -Path (Join-Path $data 'Saves') | Out-Null
            Copy-CheckedSave $CultivationFeedingSave (Join-Path $data 'Saves/autostart.rws')
            $unit = New-Unit $name $data "PASS $name migration, inheritance, overrides, conservation, interruption, reload and screenshots in $data"
            Add-Launch $unit 'feeding' $false $true '-guclanstart -gucm1feeding=feeding'
            Add-Launch $unit 'feedingreload' $false $false '-guclanstart -gucm1feeding=feedingreload'
            Add-Launch $unit 'feedingowner' $false $false '-guclanstart -gucm1feeding=feedingowner'
            $ascendData = Join-Path $testRoot 'CultivationFeedingAscension'
            New-ProfileConfig $ascendData $name
            $ascend = New-Unit 'CultivationFeedingAscension' $ascendData "PASS feeding choice through ascension and reload in $ascendData"
            Add-Launch $ascend 'ascension-feeding' $true $false '-guclanstart -guimmortalfoundation=ascension-feeding'
            Add-Launch $ascend 'ascension-feeding-reload' $false $false '-guclanstart -guimmortalfoundation=ascension-feeding-reload'
            Add-Launch $ascend 'ascension-feeding-legacy' $false $false '-guclanstart -guimmortalfoundation=ascension-feeding-legacy'
            continue
        }
        if ($name -eq 'SpringOrders') {
            # CM1-10 follow-up: native right-click prioritized orders for valid spirit spring bills, in the clan's spring cavern.
            $data = Join-Path $testRoot $name
            New-ProfileConfig $data $name
            $unit = New-Unit $name $data "PASS $name spirit spring right-click orders in $data"
            Add-Launch $unit 'bootstrap' $true $false '-guclanstart -gupriority0bootstrap'
            Add-Launch $unit 'order' $false $true '-guclanstart -gucm1spring=order'
            continue
        }
        if ($name -eq 'MortalBreakthrough') {
            $data = Join-Path $testRoot $name
            New-ProfileConfig $data $name
            $unit = New-Unit $name $data "PASS $name assault, fresh-process reload, needs, outcome and visual evidence in $data"
            if ($MortalBreakthroughReplayData) {
                New-Item -ItemType Directory -Path (Join-Path $data 'Saves') | Out-Null
                foreach ($relative in @('Saves/autostart.rws', 'breakthrough.json')) {
                    $source = Join-Path $MortalBreakthroughReplayData $relative
                    $copy = Join-Path $data $relative
                    $hash = (Get-FileHash -LiteralPath $source).Hash
                    Copy-Item -LiteralPath $source -Destination $copy -ErrorAction Stop
                    if ((Get-FileHash -LiteralPath $copy).Hash -ne $hash) { throw "Breakthrough replay copy mismatch: $relative" }
                    Write-Output "Verified breakthrough replay file $relative ($hash)"
                }
            } else {
                Add-Launch $unit 'bootstrap' $true $false '-guclanstart -gupriority0bootstrap'
                Add-Launch $unit 'exercise' $false $false '-guclanstart -guc6breakthrough=exercise'
            }
            Add-Launch $unit 'reload' $false $false '-guclanstart -guc6breakthrough=reload'
            Add-Launch $unit 'visual' $false $true '-guclanstart -guc6breakthrough=visual'
            Add-Launch $unit 'consequences' $false $false '-guclanstart -guc6breakthrough=consequences'
            if (!$MortalBreakthroughReplayData) {
                & (Join-Path $PSScriptRoot 'prepare-cultivation-foundation-fixtures.ps1') -RunFolder $testRoot -ProfileName $name -WithSocietyCore:$SocietyCore -WithBreakthroughChecks
            }
            continue
        }
        if ($name -eq 'CultivatorMigration') {
            if ($CompatAbsentSave -or $CompatValidSave -or $CompatCurrentSaves) {
                $number = 0
                foreach ($path in $CompatCurrentSaves) { $number++; Add-CompatUnit "compat-current$number" $path }
                if ($CompatAbsentSave) { Add-CompatUnit 'compat-absent' $CompatAbsentSave }
                if ($CompatValidSave) { Add-CompatUnit 'compat-valid' $CompatValidSave; Add-CompatUnit 'compat-invalid' $CompatValidSave }
                continue
            }
            if (!$CultivatorFixtures -or $CultivatorFixtures -contains 'aperture-conflicts') {
                Add-CultivatorMigrationUnit 'aperture-conflicts' $CultivatorV2Saves['Phase2Lifecycle'] 'aperture-conflicts'
            }
            if (!$CultivatorFixtures) { foreach ($path in $V1Saves) {
                $label = [IO.Path]::GetFileNameWithoutExtension($path)
                Add-CultivatorMigrationUnit "V1-$label" $path 'archive' "-guv1migration -guv1source=$label"
            }
            foreach ($label in $CultivatorV2Saves.Keys | Sort-Object) {
                Add-CultivatorMigrationUnit "V2-$label" $CultivatorV2Saves[$label] 'archive'
            }
            Add-CultivatorMigrationUnit 'legacy-evidence' $CultivatorVariantsSource 'legacy-evidence'
            foreach ($case in @('aperture-conflicts', 'duplicate-identities', 'valid-committed', 'valid-empty', 'partial-failure', 'failed-rollback')) {
                if ($case -eq 'aperture-conflicts') { continue }
                if ($CultivatorFixtures -and $CultivatorFixtures -notcontains $case) { continue }
                Add-CultivatorMigrationUnit $case $CultivatorV2Saves['Phase2Lifecycle'] $case
            }
            }
            continue
        }
        $probe = switch ($name) {
            'Fr01b' { '-gufr01b' }
            'Fr01bCore' { '-gufr01bcore' }
            'Core' { '-guenginepatchaudit' }
            'IdeologyOdyssey' { '-guenginepatchaudit' }
            'SpringDiversity' { '-guspringdiversity' }
            'IdeologyReset' { '-guemptycavernreset' }
            'Awakening' { '-guawakeningsafety' }
            'Botanical' { '-gubotanical' }
            'CargoPrototype' { '-gucargoprototype' }
            'AutomaticHauling' { '-guautomatichauling' }
            'Slice3A' { '-guslice3a' }
            'Slice3B1' { '-guslice3b1' }
            'Slice3B2' { '-guslice3b2' }
            'Slice3B3A' { '-guslice3b3a' }
            'Slice3B3B' { '-guslice3b3b' }
            'Slice3B3C' { '-guslice3b3c' }
            'Slice3B4' { '-guslice3b4' }
            'Slice3B5A' { '-guslice3b5a' }
            'Slice3B5B' { '-guslice3b5b' }
            'Slice3B5BPerf' { '-guslice3b5bperf' }
            'VanillaGuInventory' { '-guvanillainventory' }
            'V2EngineProbe' { '-guv2engine' }
            'Phase2Lifecycle' { '-guphase2lifecycle' }
            'CultivatorLifecycle' { '-gucultivatorlifecycle' }
            'DormantHauling' { '-gudormanthauling' }
            'ManifestationProbe' { '-gumanifestprobe' }
            'Legacy31' { '-gulegacy31' }
            'Legacy39' { '-gulegacy39' }
            default { '' }
        }
        $saveData = Join-Path $testRoot $name
        if ($historical[$name]) {
            if ($profiles -contains 'CultivatorMigration') {
                $size = $name.Substring(6)
                Add-CultivatorMigrationUnit "$name-derivative" $historical[$name] "historical-$size"
                continue
            }
            New-ProfileConfig $saveData $name
            $original = (Resolve-Path -LiteralPath $historical[$name]).Path
            $saves = Join-Path $saveData 'Saves'
            New-Item -ItemType Directory -Path $saves | Out-Null
            $copy = Join-Path $saves 'autostart.rws'
            Copy-CheckedSave $original $copy
            if ($name -eq 'Legacy31') {
                # The historical generator left an empty test-only component in this fixture.
                $xml = [IO.File]::ReadAllText($copy)
                [IO.File]::WriteAllText($copy, $xml.Replace('<li Class="Legacy31" />', ''))
            }
            $unit = New-Unit $name $saveData "PASS $name historical copy loaded. Evidence in $saveData"
            Add-Launch $unit 'reload' $false $Rendered.IsPresent $probe
            continue
        }
        if ($name -eq 'V1Migration') {
            foreach ($sourceSave in $V1Saves) {
                $original = (Resolve-Path -LiteralPath $sourceSave).Path
                $sourceName = [IO.Path]::GetFileNameWithoutExtension($original)
                $migrationData = Join-Path $testRoot "V1Migration-$sourceName"
                New-ProfileConfig $migrationData $name
                New-Item -ItemType Directory -Path (Join-Path $migrationData 'Saves') -Force | Out-Null
                Copy-CheckedSave $original (Join-Path $migrationData 'Saves/autostart.rws')
                Copy-CheckedSave $original (Join-Path $migrationData 'v1-source.rws')
                $unit = New-Unit "V1Migration-$sourceName" $migrationData "PASS V1Migration $sourceName. Evidence in $migrationData"
                Add-Launch $unit 'reload' $false $false "-guv1migration -guv1source=$sourceName"
                Add-Launch $unit 'resave' $false $false "-guv1migration -guv1resave -guv1source=$sourceName"
            }
            continue
        }
        New-ProfileConfig $saveData $name
        if ($name -eq 'SpringCultivationUpgrade') {
            New-Item -ItemType Directory -Path (Join-Path $saveData 'Saves') -Force | Out-Null
            $unit = New-Unit $name $saveData "PASS $name historical spring migration. Evidence in $saveData"
            Add-Action $unit 'Copy' @{ From = $SpringCultivationUpgradeSave; To = (Join-Path $saveData 'Saves/autostart.rws') }
            Add-Launch $unit 'upgrade' $false $false '-guspringcultivationupgrade'
            continue
        }
        if ($name -eq 'FeedingArt') {
            $unit = New-Unit $name $saveData "PASS $name furniture rendering, selection and fresh-process persistence. Evidence in $saveData"
            Add-Launch $unit 'bootstrap' $true $false '-gupriority0bootstrap'
            Add-Launch $unit 'visual' $false $true '-gufeedingartvisual'
            Add-Launch $unit 'reload' $false $true '-gufeedingartreload'
            continue
        }
        if ($name -eq 'ManagedProduction') {
            $unit = New-Unit $name $saveData "PASS $name knowledge-to-storage integration and fresh-process persistence. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -guspringcultivation -gumanagedproduction'
            Add-Launch $unit 'reload' $false $false '-guspringcultivation -gumanagedproduction'
            if ($SpringCultivationVisual) {
                Add-Launch $unit 'visual' $false $true '-gumanagedproductionvisual'
            }
            if ($SpringVisitLegacySave) {
                $legacyData = Join-Path $testRoot 'SpringVisitLegacySave'
                New-ProfileConfig $legacyData $name
                New-Item -ItemType Directory -Path (Join-Path $legacyData 'Saves') -Force | Out-Null
                Copy-CheckedSave $SpringVisitLegacySave (Join-Path $legacyData 'Saves/autostart.rws')
                $legacyUnit = New-Unit 'SpringVisitLegacySave' $legacyData "PASS existing cavern occupants kept their stays on upgrade. Evidence in $legacyData"
                Add-Launch $legacyUnit 'reload' $false $false '-guspringvisitlegacy'
            }
            continue
        }
        if ($name -eq 'SpringCultivation') {
            $unit = New-Unit $name $saveData "PASS $name clan scenario, research, spring bills and fresh-process reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -guspringcultivation'
            Add-Launch $unit 'reload' $false $false '-guclanstart -guspringcultivation'
            if ($SpringCultivationVisual) {
                Add-Launch $unit 'visual' $false $true '-guclanstart -guspringcultivationvisual'
            }
            if ($SpringCultivationExistingSave) {
                $legacyData = Join-Path $testRoot 'SpringCultivationExistingSave'
                New-ProfileConfig $legacyData $name
                New-Item -ItemType Directory -Path (Join-Path $legacyData 'Saves') -Force | Out-Null
                Copy-CheckedSave $SpringCultivationExistingSave (Join-Path $legacyData 'Saves/autostart.rws')
                $legacyUnit = New-Unit 'SpringCultivationExistingSave' $legacyData "PASS completed research survived the 5B tree change. Evidence in $legacyData"
                Add-Launch $legacyUnit 'reload' $false $false '-guspringresearchexistingsave'
            }
            continue
        }
        if ($name -eq 'CultivationWorkMigration') {
            $unit = New-Unit $name $saveData "PASS $name fresh defaults, legacy assignment and manual priorities across two fresh-process reloads. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gucultivationwork'
            Add-Launch $unit 'upgrade' $false $false '-guclanstart -gucultivationworkupgrade'
            Add-Launch $unit 'persist' $false $false '-guclanstart -gucultivationworkpersist'
            if ($CultivationWorkHistoricalSave) {
                $historicalData = Join-Path $testRoot 'CultivationWorkHistorical'
                New-ProfileConfig $historicalData $name
                New-Item -ItemType Directory -Path (Join-Path $historicalData 'Saves') -Force | Out-Null
                Copy-CheckedSave $CultivationWorkHistoricalSave (Join-Path $historicalData 'Saves/autostart.rws')
                $historicalUnit = New-Unit 'CultivationWorkHistorical' $historicalData "PASS CultivationWorkHistorical. Evidence in $historicalData"
                Add-Launch $historicalUnit 'historical' $false $false '-gucultivationworkhistorical'
            }
            continue
        }
        if ($name -eq 'StoneAbsorption') {
            if (!$SocietyCore) { throw 'StoneAbsorption requires -SocietyCore for its historical save.' }
            $unit = New-Unit $name $saveData "PASS $name manual and autonomous absorption, conservation, restart and presentation. Evidence in $saveData"
            Add-Launch $unit 'bootstrap' $true $false '-guclanstart -gupriority0bootstrap'
            Add-Launch $unit 'exercise' $false $false '-guclanstart -guc6stones=exercise'
            Add-Launch $unit 'reload' $false $false '-guclanstart -guc6stones=reload'
            Add-Launch $unit 'visual' $false $true '-guclanstart -guc6stones=visual'

            $archive = Join-Path $env:USERPROFILE '.projectgu/fixtures/c6-migration'
            $fixture = 'baseline-GU-A6-S2-20261128.rws'
            $entry = @(Get-Content -LiteralPath (Join-Path $archive 'SHA256-MANIFEST.txt') |
                Where-Object { $_ -match "^[A-Fa-f0-9]{64}  $([regex]::Escape($fixture))  " })
            if ($entry.Count -ne 1) { throw "Missing or ambiguous SHA-256 manifest entry for $fixture." }
            $expected = $entry[0].Substring(0, 64)
            $source = Join-Path $archive $fixture
            if ((Get-FileHash -LiteralPath $source).Hash -ne $expected) { throw "SHA-256 mismatch for $fixture." }
            $historical = Join-Path $testRoot 'StoneAbsorptionHistorical'
            New-ProfileConfig $historical $name
            New-Item -ItemType Directory -Path (Join-Path $historical 'Saves') | Out-Null
            foreach ($relative in @('stone-absorption-input.rws', 'Saves/autostart.rws')) {
                $copy = Join-Path $historical $relative
                Copy-Item -LiteralPath $source -Destination $copy
                if ((Get-FileHash -LiteralPath $copy).Hash -ne $expected) { throw "SHA-256 mismatch for $copy." }
                ([IO.FileInfo]$copy).IsReadOnly = $relative -eq 'stone-absorption-input.rws'
            }
            Write-Output "Verified $fixture and both disposable copies ($expected)"
            $legacy = New-Unit 'StoneAbsorptionHistorical' $historical "PASS $name historical migration and fresh-process reload. Evidence in $historical"
            Add-Launch $legacy 'migration' $false $false '-guc6stones=migration'
            Add-Launch $legacy 'migration-reload' $false $false '-guc6stones=migration-reload'
            continue
        }
        if ($name -eq 'RankOne') {
            $unit = New-Unit $name $saveData "PASS $name fresh clan, active cultivation reload and Peak reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $Rendered.IsPresent '-guclanstart -gurankone'
            Add-Launch $unit 'reload' $false $Rendered.IsPresent '-guclanstart -gurankone'
            Add-Launch $unit 'peak' $false $Rendered.IsPresent '-guclanstart -gurankone -gurankonepeak'
            continue
        }
        if ($name -eq 'Alpha1') {
            $unit = New-Unit $name $saveData "PASS $name fresh clan loop, interrupted reload and stored reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $Rendered.IsPresent '-guclanstart -gualpha1'
            Add-Launch $unit 'reload' $false $Rendered.IsPresent '-guclanstart -gualpha1'
            Add-Launch $unit 'stored' $false $Rendered.IsPresent '-guclanstart -gualpha1 -gualpha1stored'
            continue
        }
        if ($name -eq 'Alpha2') {
            # Alpha 2: Moonlight Gu acquisition, refinement and combat; save with a moonblade in flight; withdrawal reload.
            $unit = New-Unit $name $saveData "PASS $name Moonlight Gu combat, in-flight reload and withdrawal reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $Rendered.IsPresent '-guclanstart -gualpha2'
            Add-Launch $unit 'reload' $false $Rendered.IsPresent '-guclanstart -gualpha2'
            Add-Launch $unit 'final' $false $Rendered.IsPresent '-guclanstart -gualpha2 -gualpha2final'
            continue
        }
        if ($name -eq 'Alpha2Visual') {
            # Alpha 2 rendered inspection: the headless Alpha 2 stages, then one windowed stage that writes screenshots.
            # Opens a game window; run with -Parallel 1 and no other RimWorld instance.
            $unit = New-Unit $name $saveData "PASS $name rendered Moonblade inspection. Screenshots in $saveData\alpha2-screenshots"
            Add-Launch $unit 'new' $true $false '-guclanstart -gualpha2'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gualpha2'
            Add-Launch $unit 'final' $false $false '-guclanstart -gualpha2 -gualpha2final'
            Add-Launch $unit 'visual' $false $true '-guclanstart -gualpha2 -gualpha2visual'
            continue
        }
        if ($name -eq 'Alpha3' -or $name -eq 'Alpha3Visual') {
            # Alpha 3: Liquor Worm lure, refinement, shared aperture and essence-refinement channel; save while channeling.
            $unit = New-Unit $name $saveData "PASS $name Liquor Worm acquisition, channel reload and final reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gualpha3'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gualpha3'
            Add-Launch $unit 'final' $false $false '-guclanstart -gualpha3 -gualpha3final'
            # Rendered inspection opens a game window; run with -Parallel 1 and no other RimWorld instance.
            if ($name -eq 'Alpha3Visual') { Add-Launch $unit 'visual' $false $true '-guclanstart -gualpha3 -gualpha3visual' }
            continue
        }
        if ($name -eq 'HuntingZones') {
            $unit = New-Unit $name $saveData "PASS $name deployment policy, native jobs, persistence and multi-zone stress. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guhuntingzones'
            Add-Launch $unit 'reload' $false $false '-guhuntingzones'
            if ($Rendered) {
                Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/hunting-zones-review.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Launch $unit 'visual' $false $true '-guhuntingzones -guhuntingzonesvisual'
            }
            continue
        }
        if ($name -eq 'Hunters') {
            $unit = New-Unit $name $saveData "PASS $name scouting, capture, workload and native custody. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gubodilyforest -guhunters'
            Add-Launch $unit 'scout' $false $false '-guhunters'
            Add-Launch $unit 'pursuit' $false $false '-guhunters -guhunterspursuit'
            Add-Launch $unit 'finish' $false $false '-guhunters -guhuntersfinish'
            if ($Rendered) {
                Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/hunters-review.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Launch $unit 'visual' $false $true '-guhunters -guhuntersvisual'
            }
            continue
        }
        if ($name -eq 'Hunting') {
            $unit = New-Unit $name $saveData "PASS $name physical deployment, attraction and fresh-process persistence. Evidence in $saveData"
            $review = if ($Rendered) { '-guhuntingreview' } else { '' }
            Add-Launch $unit 'new' $true $false "-guhunting $review"
            Add-Launch $unit 'resolution' $false $false '-guhunting'
            Add-Launch $unit 'finish' $false $false '-guhunting -guhuntingfinish'
            Add-Launch $unit 'legacy' $false $false '-guhunting -guhuntinglegacy'
            if ($Rendered) {
                Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/hunting-before.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Launch $unit 'visual' $false $true '-guhunting -guhuntingvisual'
            }
            continue
        }
        if ($name -eq 'SurfaceManifestation') {
            $unit = New-Unit $name $saveData "PASS $name expanded caps, fog-safe habitat and fresh-process persistence. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gubodilyforest -gusurfacemanifestation'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gubodilyforest -gusurfacemanifestation'
            continue
        }
        if ($name -eq 'SiteContinuity') {
            $unit = New-Unit $name $saveData "PASS $name native map removal, retained custody and exact-locality recovery. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gubodilyforest -gusitecontinuity'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gubodilyforest -gusitecontinuity'
            continue
        }
        if ($name -eq 'EncounterReturn') {
            $unit = New-Unit $name $saveData "PASS $name return, fresh-process persistence and compacted replay. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gubodilyforest -guencounterreturn'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gubodilyforest -guencounterreturn'
            Add-Launch $unit 'compacted' $false $false '-guclanstart -gubodilyforest -guencounterreturn -gureturncompacted'
            continue
        }
        if ($name -eq 'RegionalEcology') {
            $unit = New-Unit $name $saveData "PASS $name unloaded recovery, regional migration and fresh-process persistence. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gubodilyforest -guregionalecology'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gubodilyforest -guregionalecology'
            continue
        }
        if ($name -eq 'StoneSkin') {
            $unit = New-Unit $name $saveData "PASS $name ambient ecology, sustained protection and fresh-process upkeep. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gualpha3 -gubodilyforest'
            Add-Launch $unit 'stone' $false $false '-guclanstart -gualpha3 -gustoneskin'
            Add-Launch $unit 'stone-reload' $false $false '-guclanstart -gualpha3 -gustoneskinreload'
            Add-Launch $unit 'stone-death' $false $false '-guclanstart -gualpha3 -gustoneskindeath'
            continue
        }
        if ($name -in 'Bodily', 'WhiteBoar') {
            # Real surface Black Boar lifecycle on the Alpha 3 save, followed by two fresh-process reloads.
            $unit = New-Unit $name $saveData "PASS $name bodily cultivation, mid-pulse reload, full development and final reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gualpha3 -gubodilyforest'
            Add-Launch $unit 'bodily' $false $false '-guclanstart -gualpha3 -gubodily'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gualpha3 -gubodily -gubodilyreload'
            Add-Launch $unit 'final' $false $false '-guclanstart -gualpha3 -gubodily -gubodilyfinal'
            if ($name -eq 'WhiteBoar') {
                Add-Launch $unit 'white' $false $false '-guclanstart -gualpha3 -guwhiteboar'
                Add-Launch $unit 'white-reload' $false $false '-guclanstart -gualpha3 -guwhiteboarreload'
            }
            continue
        }
        if ($name -eq 'Alpha4A' -or $name -eq 'Alpha4AVisual') {
            # Alpha 4A: the Aperture tab's actions on the Alpha 3 save, will-enforcement saved mid-process, fresh-process reload.
            $unit = New-Unit $name $saveData "PASS $name Aperture interface actions and will-enforcement reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gualpha3'
            Add-Launch $unit 'aperture' $false $false '-guclanstart -gualpha3 -gualpha4a'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gualpha3 -gualpha4a -gualpha4areload'
            if ($name -eq 'Alpha4AVisual') {
                # Rendered inspection of the real tab opens a game window; run with -Parallel 1 and no other RimWorld instance.
                Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/alpha4a-refining.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Launch $unit 'visual' $false $true '-guclanstart -gualpha3 -gualpha4a -gualpha4avisual'
            }
            continue
        }
        if ($name -eq 'Alpha4APerf') {
            # Rendered performance profile of the Aperture tab orb; opens a game window. Run with -Parallel 1 and nothing else running.
            $unit = New-Unit $name $saveData "PASS $name Aperture orb performance profile. Results in $saveData\alpha4a-perf.txt"
            Add-Launch $unit 'new' $true $false '-guclanstart -gualpha3'
            Add-Launch $unit 'aperture' $false $false '-guclanstart -gualpha3 -gualpha4a'
            Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/alpha4a-refining.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
            Add-Launch $unit 'visual' $false $true '-guclanstart -gualpha3 -gualpha4a -gualpha4aperf'
            continue
        }
        if ($name -eq 'Alpha5A' -or $name -eq 'Alpha5AVisual') {
            # Alpha 5A: Gu feeding on the Alpha 3 save; reload with a feeding job in progress and starvation deaths; a final
            # fresh-process check; then the same save with every Alpha 5A element removed, loaded as an older save.
            $unit = New-Unit $name $saveData "PASS $name Gu feeding, reload, starvation and older-save activation. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gualpha3'
            Add-Launch $unit 'feeding' $false $false '-guclanstart -gualpha3 -gualpha5a'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gualpha3 -gualpha5a -gualpha5areload'
            Add-Launch $unit 'final' $false $false '-guclanstart -gualpha3 -gualpha5a -gualpha5afinal'
            Add-Action $unit 'LegacyFeedingFixture' @{ From = (Join-Path $saveData 'Saves/alpha5a-legacy-source.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
            Add-Launch $unit 'legacy' $false $false '-guclanstart -gualpha3 -gualpha5a -gualpha5alegacy'
            if ($name -eq 'Alpha5AVisual') {
                # Rendered inspection of feeding opens a game window; run with -Parallel 1 and no other RimWorld instance.
                Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/alpha5a-feeding.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Launch $unit 'visual' $false $true '-guclanstart -gualpha3 -gualpha5a -gualpha5avisual'
            }
            continue
        }
        if ($name -eq 'Alpha5BLogistics') {
            $unit = New-Unit $name $saveData "PASS Alpha 5B native logistics. Evidence in $saveData"
            if ($Alpha5BLogisticsSave) {
                New-Item -ItemType Directory -Path (Join-Path $saveData 'Saves') -Force | Out-Null
                Add-Action $unit 'Copy' @{ From = $Alpha5BLogisticsSave; To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Launch $unit 'logistics' $false $false '-guclanstart -gualpha5bownersave'
            } else {
                Add-Launch $unit 'new' $true $false '-guclanstart -gualpha3'
                Add-Launch $unit 'logistics' $false $false '-guclanstart -gualpha5blogistics'
                Add-Launch $unit 'reload' $false $false '-guclanstart -gualpha5blogisticsreload'
            }
            continue
        }
        if ($name -eq 'Alpha5B' -or $name -eq 'Alpha5BVisual') {
            # Alpha 5B: plant interactions, seed-gated sowing, petal hauling, background provisioning, Hope Gu ambience, capture and the
            # developer spawn on the Alpha 3 save; a fresh-process reload mid-sowing and mid-haul; then a real save written by the Alpha 5A
            # build (d82c723), preserved locally in tests/obj/Alpha5ASaves with its SHA-256.
            $unit = New-Unit $name $saveData "PASS $name gameplay integration, reload and Alpha 5A save compatibility. Evidence in $saveData"
            if ($Alpha5BStartSave) {
                New-Item -ItemType Directory -Path (Join-Path $saveData 'Saves') -Force | Out-Null
                Add-Action $unit 'Copy' @{ From = $Alpha5BStartSave; To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Action $unit 'Copy' @{ From = $alpha5BStartState; To = (Join-Path $saveData 'alpha3-state.json') }
            } else {
                Add-Launch $unit 'new' $true $false '-guclanstart -gualpha3'
            }
            Add-Launch $unit 'integration' $false $false '-guclanstart -gualpha3 -gualpha5b'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gualpha3 -gualpha5b -gualpha5breload'
            $legacySaves = Join-Path $root 'tests/obj/Alpha5ASaves'
            if (Test-Path -LiteralPath (Join-Path $legacySaves 'alpha5a-feeding.rws')) {
                Add-Action $unit 'Copy' @{ From = (Join-Path $legacySaves 'alpha5a-feeding.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Action $unit 'Copy' @{ From = (Join-Path $legacySaves 'alpha5a-ids.json'); To = (Join-Path $saveData 'alpha5a-ids.json') }
                Add-Launch $unit 'legacy5a' $false $false '-guclanstart -gualpha3 -gualpha5b -gualpha5blegacy'
            } else { Write-Warning "Alpha 5A save not found in $legacySaves; the legacy5a stage is skipped." }
            if ($name -eq 'Alpha5BVisual') {
                # Rendered inspection opens a game window; run with -Parallel 1 and no other RimWorld instance.
                Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/alpha5b-midway.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Launch $unit 'visual' $false $true '-guclanstart -gualpha3 -gualpha5b -gualpha5bvisual'
            }
            continue
        }
        if ($name -eq 'Slice0') {
            # Alpha 6 Slice 0: the shared source transaction on a fresh clan start. Spring search and lure receipts, a test-only
            # source, a fault matrix with conservation after every step, then two fresh-process reloads.
            $unit = New-Unit $name $saveData "PASS $name source transaction, fault recovery and two fresh-process reloads. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -guslice0'
            Add-Launch $unit 'reload' $false $false '-guclanstart -guslice0'
            Add-Launch $unit 'final' $false $false '-guclanstart -guslice0 -guslice0final'
            # Historical saves: hash-locked copies, each in its own unit, loaded, resaved and reloaded in fresh processes.
            foreach ($legacy in $script:slice0Legacy) {
                $legacyData = Join-Path $testRoot "Slice0-$($legacy.Label)"
                New-ProfileConfig $legacyData $name
                New-Item -ItemType Directory -Path (Join-Path $legacyData 'Saves') -Force | Out-Null
                Copy-CheckedSave $legacy.Path (Join-Path $legacyData 'Saves/autostart.rws')
                $legacyUnit = New-Unit "Slice0-$($legacy.Label)" $legacyData "PASS Slice0 $($legacy.Label) historical save under the shared transaction. Evidence in $legacyData"
                Add-Launch $legacyUnit 'legacy' $false $false "-guclanstart -guslice0 -guslice0legacy -guslice0source=$($legacy.Label)"
                Add-Launch $legacyUnit 'legacyreload' $false $false "-guclanstart -guslice0 -guslice0legacyreload -guslice0source=$($legacy.Label)"
            }
            continue
        }
        if ($name -eq 'Slice1A') {
            $unit = New-Unit $name $saveData "PASS $name Black Boar Gu surface ecology, capture, feeding and reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -guslice1a'
            Add-Launch $unit 'reload' $false $false '-guclanstart -guslice1a'
            continue
        }
        if ($name -eq 'Slice0Wildlife') {
            # Alpha 6 owner requirement: manifested Gu never enter native wildlife accounting. Matched controls with and without
            # Gu, positive controls with ordinary animals, a matched-seed spawner tick, then a fresh-process reload with Gu present.
            $unit = New-Unit $name $saveData "PASS $name native wildlife independence and fresh-process reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -guslice0wildlife'
            Add-Launch $unit 'reload' $false $false '-guclanstart -guslice0wildlife'
            continue
        }
        if ($name -eq 'GuGeneration') {
            $unit = New-Unit $name $saveData "PASS $name native animal pools, direct factory refusal and fresh-process reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart -gugeneration'
            Add-Launch $unit 'reload' $false $false '-guclanstart -gugeneration'
            continue
        }
        if ($name -eq 'ClanStart') {
            # M1: generated clan start, fresh-process reload, then a reload of the save written before the first tick.
            $unit = New-Unit $name $saveData "PASS $name clan start, reload and pre-founding reload. Evidence in $saveData"
            Add-Launch $unit 'new' $true $false '-guclanstart'
            Add-Launch $unit 'reload' $false $false '-guclanstart'
            Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/clan-prefounding.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
            Add-Launch $unit 'prefounding' $false $false '-guclanstart -guclanprefounding'
            continue
        }
        if ($name -eq 'ClanSession') {
            # M1: two Southern Border games in one process; the second uses a mountainous tile.
            $unit = New-Unit $name $saveData "PASS $name two clan games in one session. Evidence in $saveData"
            Add-Launch $unit 'session' $true $false '-guclanstart -guclansession'
            continue
        }
        New-ProfileConfig $saveData $name
        if ($name -eq 'ImmortalFoundation') {
            if ($ImmortalFoundationLegacy) {
                $saveFolder = Join-Path $saveData 'Saves'
                New-Item -ItemType Directory -Path $saveFolder | Out-Null
                $inputCopy = Join-Path $saveData 'immortal-legacy-input.rws'
                Copy-CheckedSave $immortalLegacySource $inputCopy
                ([IO.FileInfo]$inputCopy).IsReadOnly = $true
                Copy-CheckedSave $immortalLegacySource (Join-Path $saveFolder 'autostart.rws')
                $unit = New-Unit $name $saveData "PASS $name archived legacy load. Evidence in $saveData"
                Add-Launch $unit 'foundation-legacy' $false $false '-guimmortalfoundation=legacy'
                $economyLegacy = Join-Path $testRoot 'ImmortalFoundationEconomyLegacy'
                New-ProfileConfig $economyLegacy $name
                $migration = New-Unit 'ImmortalFoundationEconomyLegacy' $economyLegacy "PASS B1-shaped blessed lands start essence at the load tick. Evidence in $economyLegacy"
                Add-Launch $migration 'economy-legacy-prepare' $true $false '-guclanstart -guimmortalfoundation=economy-legacy-prepare'
                Add-Launch $migration 'economy-legacy-reload' $false $false '-guclanstart -guimmortalfoundation=economy-legacy-reload'
            } elseif ($ImmortalFoundationAscensionFailureVisual) {
                $unit = New-Unit 'ImmortalAscension-visual' $saveData "PASS rendered failure evidence. Evidence in $saveData"
                Add-Launch $unit 'ascension-failure-visual' $true $true '-guclanstart -guimmortalfoundation=ascension-failure-visual'
            } elseif ($ImmortalFoundationAscensionSuccess -or $ImmortalFoundationAscensionOutcomes) {
                foreach ($grade in 'low', 'medium', 'high') {
                    $gradeData = Join-Path $testRoot "ImmortalAscension-$grade"
                    New-ProfileConfig $gradeData $name
                    $gradeUnit = New-Unit "ImmortalAscension-$grade" $gradeData "PASS $grade ascension and fresh-process reload. Evidence in $gradeData"
                    $renderGrade = $ImmortalFoundationAscensionSuccess -and $grade -eq 'medium'
                    $stage = if ($grade -eq 'medium' -and !$renderGrade) { 'ascension-success-medium-headless' } else { "ascension-success-$grade" }
                    Add-Launch $gradeUnit $stage $true $renderGrade "-guclanstart -guimmortalfoundation=$stage"
                    if ($grade -eq 'low') {
                        Add-Launch $gradeUnit 'ascension-success-resume' $false $false '-guclanstart -guimmortalfoundation=ascension-success-resume'
                    }
                    Add-Launch $gradeUnit 'ascension-success-reload' $false $false '-guclanstart -guimmortalfoundation=ascension-success-reload'
                }
                $saveFolder = Join-Path $saveData 'Saves'
                New-Item -ItemType Directory -Path $saveFolder | Out-Null
                Copy-CheckedSave $immortalLegacySource (Join-Path $saveFolder 'autostart.rws')
                $legacy = New-Unit 'ImmortalAscension-Legacy' $saveData "PASS pre-I-1b land reload. Evidence in $saveData"
                Add-Launch $legacy 'ascension-land-legacy' $false $false '-guimmortalfoundation=ascension-land-legacy'
                if ($ImmortalFoundationAscensionOutcomes) {
                    foreach ($case in 'moderate', 'catastrophe', 'death', 'damage', 'mental') {
                        $caseData = Join-Path $testRoot "ImmortalAscension-failure-$case"
                        New-ProfileConfig $caseData $name
                        $failureUnit = New-Unit "ImmortalAscension-failure-$case" $caseData "PASS $case failure and fresh-process reload. Evidence in $caseData"
                        Add-Launch $failureUnit "ascension-failure-$case" $true $false "-guclanstart -guimmortalfoundation=ascension-failure-$case"
                        Add-Launch $failureUnit 'ascension-failure-reload' $false $false '-guclanstart -guimmortalfoundation=ascension-failure-reload'
                    }
                    $regressions = [ordered]@{
                        Lifecycle = @('ascension-prepare-headless', 'ascension-shattering-reload', 'ascension-balancing-reload', 'ascension-pending-reload')
                        Foundation = @('prepare', 'reload')
                        Economy = @('economy', 'economy-reload')
                        EconomyMigration = @('economy-legacy-prepare', 'economy-legacy-reload')
                        Death = @('death', 'death-reload')
                        Daylight = @('daylight', 'daylight-reload')
                        Environment = @('environment', 'environment-reload')
                    }
                    foreach ($regression in $regressions.Keys) {
                        $regressionData = Join-Path $testRoot "ImmortalAscension-$regression"
                        New-ProfileConfig $regressionData $name
                        $regressionUnit = New-Unit "ImmortalAscension-$regression" $regressionData "PASS $regression regression. Evidence in $regressionData"
                        $fresh = $true
                        foreach ($probe in $regressions[$regression]) {
                            $stage = switch ($probe) { 'prepare' { 'foundation' } 'reload' { 'foundation-reload' } default { $probe } }
                            Add-Launch $regressionUnit $stage $fresh $false "-guclanstart -guimmortalfoundation=$probe"
                            $fresh = $false
                        }
                        if ($regression -eq 'Environment') {
                            Add-Action $regressionUnit 'Copy' @{ From = (Join-Path $regressionData 'Saves/immortal-retracted.rws'); To = (Join-Path $regressionData 'Saves/autostart.rws') }
                            Add-Launch $regressionUnit 'environment-retracted' $false $false '-guclanstart -guimmortalfoundation=environment-retracted'
                        }
                    }
                }
            } elseif ($ImmortalFoundationAscension) {
                $unit = New-Unit $name $saveData "PASS $name ascension lifecycle and fresh-process reloads. Evidence in $saveData"
                Add-Launch $unit 'ascension-prepare' $true $true '-guclanstart -guimmortalfoundation=ascension-prepare'
                Add-Launch $unit 'ascension-shattering-reload' $false $false '-guclanstart -guimmortalfoundation=ascension-shattering-reload'
                Add-Launch $unit 'ascension-balancing-reload' $false $false '-guclanstart -guimmortalfoundation=ascension-balancing-reload'
                Add-Launch $unit 'ascension-pending-reload' $false $false '-guclanstart -guimmortalfoundation=ascension-pending-reload'
                $economyData = Join-Path $testRoot 'ImmortalFoundationAscensionEconomy'
                New-ProfileConfig $economyData $name
                $economy = New-Unit 'ImmortalFoundationAscensionEconomy' $economyData "PASS $name ascension economy regression. Evidence in $economyData"
                Add-Launch $economy 'economy' $true $false '-guclanstart -guimmortalfoundation=economy'
                Add-Launch $economy 'economy-reload' $false $false '-guclanstart -guimmortalfoundation=economy-reload'
                $deathData = Join-Path $testRoot 'ImmortalFoundationAscensionDeath'
                New-ProfileConfig $deathData $name
                $death = New-Unit 'ImmortalFoundationAscensionDeath' $deathData "PASS $name ascension death regression. Evidence in $deathData"
                Add-Launch $death 'death' $true $false '-guclanstart -guimmortalfoundation=death'
                Add-Launch $death 'death-reload' $false $false '-guclanstart -guimmortalfoundation=death-reload'
            } elseif ($ImmortalFoundationReadiness) {
                $unit = New-Unit $name $saveData "PASS $name ascension readiness. Evidence in $saveData"
                Add-Launch $unit 'readiness-visual' $true $true '-guclanstart -guimmortalfoundation=readiness-visual'
            } elseif ($ImmortalFoundationDeath) {
                $unit = New-Unit $name $saveData "PASS $name death continuity and fresh-process reload. Evidence in $saveData"
                Add-Launch $unit 'death' $true $false '-guclanstart -guimmortalfoundation=death'
                Add-Launch $unit 'death-reload' $false $false '-guclanstart -guimmortalfoundation=death-reload'
                if ($Rendered) { Add-Launch $unit 'death-visual' $false $true '-guclanstart -guimmortalfoundation=death-visual' }
            } elseif ($ImmortalFoundationDaylight) {
                $unit = New-Unit $name $saveData "PASS $name daylight and fresh-process reload. Evidence in $saveData"
                Add-Launch $unit 'daylight' $true $false '-guclanstart -guimmortalfoundation=daylight'
                Add-Launch $unit 'daylight-reload' $false $false '-guclanstart -guimmortalfoundation=daylight-reload'
                if ($Rendered) { Add-Launch $unit 'daylight-visual' $false $true '-guclanstart -guimmortalfoundation=daylight-visual' }
            } elseif ($ImmortalFoundationEconomy) {
                $unit = New-Unit $name $saveData "PASS $name internal economy and fresh-process reload. Evidence in $saveData"
                Add-Launch $unit 'economy' $true $false '-guclanstart -guimmortalfoundation=economy'
                Add-Launch $unit 'economy-reload' $false $false '-guclanstart -guimmortalfoundation=economy-reload'
                if ($Rendered) { Add-Launch $unit 'economy-visual' $false $true '-guclanstart -guimmortalfoundation=economy-visual' }
            } elseif ($OwnerTestSave) {
                $unit = New-Unit 'OwnerTestSave' $saveData "PASS accelerated owner save built, stripped of test content and reloaded. Evidence in $saveData"
                Add-Launch $unit 'owner-test-save' $true $false '-guclanstart -guimmortalfoundation=owner-test-save'
                Add-Launch $unit 'owner-test-reload' $false $false '-guclanstart -guimmortalfoundation=owner-test-reload'
            } elseif ($AbcEcology) {
                $unit = New-Unit 'AbcEcology' $saveData "PASS abc F3 spring ecology (ABC-2/ABC-3): no daily materialization, deliberate catches, last Hope Gu kept, finite Moonlight pair, fresh-process reload. Evidence in $saveData"
                Add-Launch $unit 'abc-ecology' $true $true '-guclanstart -guimmortalfoundation=abc-ecology'
                Add-Launch $unit 'abc-ecology-reload' $false $false '-guclanstart -guimmortalfoundation=abc-ecology-reload'
            } elseif ($AbcTechprint) {
                $unit = New-Unit 'AbcTechprint' $saveData "PASS abc F1 ancestral manual techprint (ABC-1/ABC-8): scenario item, research tree, legacy book and studied-save migration, fresh-process reloads. Evidence in $saveData"
                Add-Launch $unit 'abc-techprint' $true $true '-guclanstart -guimmortalfoundation=abc-techprint'
                Add-Launch $unit 'abc-techprint-book' $false $false '-guclanstart -guimmortalfoundation=abc-techprint-book'
                Add-Launch $unit 'abc-techprint-studied' $false $false '-guclanstart -guimmortalfoundation=abc-techprint-studied'
            } elseif ($Abc14Abilities) {
                $unit = New-Unit 'Abc14Abilities' $saveData "PASS ABC-14 Gu abilities across ascension: Moonlight, Black Boar, White Boar, Stone Skin, Liquor Worm; bead expenditure, cooldowns, custody, rendered, with fresh-process reload. Evidence in $saveData"
                Add-Launch $unit 'abc14-abilities' $true $true '-guclanstart -guimmortalfoundation=abc14-abilities'
                Add-Launch $unit 'abc14-abilities-reload' $false $true '-guclanstart -guimmortalfoundation=abc14-abilities-reload'
            } elseif ($AbcCorrections) {
                $unit = New-Unit 'AbcCorrections' $saveData "PASS abc corrections F4 Moonblade, F7 destinations, F5 immortal interface, F6 carried daylight, rendered, with fresh-process reload. Evidence in $saveData"
                Add-Launch $unit 'abc-corrections' $true $true '-guclanstart -guimmortalfoundation=abc-corrections'
                Add-Launch $unit 'abc-corrections-reload' $false $true '-guclanstart -guimmortalfoundation=abc-corrections-reload'
            } elseif ($IntegrationAbc) {
                $unit = New-Unit 'IntegrationAbc' $saveData "PASS I1B-14 A+B+C ascension custody, essence, land commands, reload and owner death. Evidence in $saveData"
                Add-Launch $unit 'integration-abc' $true $false '-guclanstart -guimmortalfoundation=integration-abc'
                Add-Launch $unit 'integration-abc-reload' $false $false '-guclanstart -guimmortalfoundation=integration-abc-reload'
            } elseif ($ImmortalFoundationUsabilityVisual) {
                $unit = New-Unit $name $saveData "PASS $name rendered entrance, location displays and targeting refusal. Evidence in $saveData"
                Add-Launch $unit 'usability-visual' $true $true '-guclanstart -guimmortalfoundation=usability-visual'
            } elseif ($ImmortalFoundationUsability) {
                $unit = New-Unit $name $saveData "PASS $name blessed land usability and fresh-process reload. Evidence in $saveData"
                Add-Launch $unit 'usability' $true $true '-guclanstart -guimmortalfoundation=usability'
                Add-Launch $unit 'usability-reload' $false $true '-guclanstart -guimmortalfoundation=usability-reload'
            } elseif ($ImmortalFoundationEnvironment) {
                $unit = New-Unit $name $saveData "PASS $name entrances, transfers, placement and retraction. Evidence in $saveData"
                Add-Launch $unit 'environment' $true $false '-guclanstart -guimmortalfoundation=environment'
                Add-Launch $unit 'environment-reload' $false $false '-guclanstart -guimmortalfoundation=environment-reload'
                if ($Rendered) { Add-Launch $unit 'environment-visual' $false $true '-guclanstart -guimmortalfoundation=environment-visual' }
                Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/immortal-retracted.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Launch $unit 'environment-retracted' $false $false '-guclanstart -guimmortalfoundation=environment-retracted'
            } else {
                $unit = New-Unit $name $saveData "PASS $name generation and fresh-process reload. Evidence in $saveData"
                Add-Launch $unit 'foundation' $true $Rendered.IsPresent '-guclanstart -guimmortalfoundation=prepare'
                Add-Launch $unit 'foundation-reload' $false $Rendered.IsPresent '-guclanstart -guimmortalfoundation=reload'
            }
            continue
        }
        # Immortal feasibility uses one serialized, disposable campaign.
        if ($name -in @('ImmortalGate', 'ImmortalGatePerf')) {
            if ($Parallel -ne 1 -or $profiles.Count -ne 1) { throw "$name must run alone with -Parallel 1." }
            New-ProfileConfig $saveData $name
            $unit = New-Unit $name $saveData "PASS $name. Evidence in $saveData"
            if ($name -eq 'ImmortalGate') {
                $immortalStages = @('associate', 'travel', 'preserve', 'preserve-reload', 'travel-reload', 'inside-reload',
                    'death-inside', 'dropped-reload', 'final-reload', 'death-outside', 'outside-reload',
                    'unload', 'unloaded-reload', 'lift', 'lifted-reload', 'restored-reload', 'held-gu', 'held-gu-reload')
                # Resume from an earlier run's saved checkpoint. The first native process rechecks its census.
                if ($env:PROJECTGU_IMMORTAL_RESUME) {
                    $checkpoint = (Resolve-Path -LiteralPath $env:PROJECTGU_IMMORTAL_RESUME).Path
                    $after = $env:PROJECTGU_IMMORTAL_RESUME_AFTER
                    $index = [array]::IndexOf($immortalStages, $after)
                    if ($index -lt 0 -or $index -ge $immortalStages.Count - 1 -or
                        !(Test-Path -LiteralPath (Join-Path $checkpoint "immortal-$after.json") -PathType Leaf)) {
                        throw 'ImmortalGate resume requires the previous census and its matching autostart save.'
                    }
                    New-Item -ItemType Directory -Path (Join-Path $saveData 'Saves') -Force | Out-Null
                    foreach ($file in @(Get-ChildItem -LiteralPath $checkpoint -Filter 'immortal-*.json' -File)) {
                        Add-Action $unit 'Copy' @{ From = $file.FullName; To = (Join-Path $saveData $file.Name) }
                    }
                    foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $checkpoint 'Saves') -Filter '*.rws' -File)) {
                        Add-Action $unit 'Copy' @{ From = $file.FullName; To = (Join-Path $saveData "Saves/$($file.Name)") }
                    }
                    $stageSave = Join-Path $checkpoint "Saves/immortal-$after.rws"
                    if (Test-Path -LiteralPath $stageSave -PathType Leaf) {
                        Add-Action $unit 'Copy' @{ From = $stageSave; To = (Join-Path $saveData 'Saves/autostart.rws') }
                    }
                    $immortalStages = $immortalStages[($index + 1)..($immortalStages.Count - 1)]
                }
                foreach ($stage in $immortalStages) {
                    if ($stage -in @('death-inside', 'death-outside', 'unload')) {
                        if ($stage -eq 'death-inside') {
                            Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/autostart.rws'); To = (Join-Path $saveData 'Saves/immortal-before-death.rws') }
                        } else {
                            Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/immortal-before-death.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                        }
                    }
                    Add-Launch $unit $stage ($stage -eq 'associate') $false "-guclanstart -guimmortal=$stage"
                }
            } else {
                $cells = @('bare-0', 'furnished-8', 'bare-1', 'furnished-4', 'bare-4',
                    'furnished-1', 'bare-8', 'furnished-0', 'ledger-8')
                $repeats = 1..3
                if ($env:PROJECTGU_IMMORTAL_RESUME) {
                    $checkpoint = (Resolve-Path -LiteralPath $env:PROJECTGU_IMMORTAL_RESUME).Path
                    if ($env:PROJECTGU_IMMORTAL_RESUME_AFTER -ne 'perf-repeat-1') {
                        throw 'ImmortalGatePerf resume requires the first complete bare, furnished and ledger repeat.'
                    }
                    New-Item -ItemType Directory -Path (Join-Path $saveData 'Saves') -Force | Out-Null
                    foreach ($cell in $cells) {
                        $sample = Join-Path $checkpoint "immortal-perf-$cell-1.json"
                        $prepared = "Saves/gu-immortal-$cell.rws"
                        if (!(Test-Path -LiteralPath $sample -PathType Leaf) -or
                            !(Test-Path -LiteralPath (Join-Path $checkpoint $prepared) -PathType Leaf)) {
                            throw "Missing first-repeat sample or matched save for $cell."
                        }
                        Add-Action $unit 'Copy' @{ From = (Join-Path $checkpoint $prepared); To = (Join-Path $saveData $prepared) }
                    }
                    $repeats = 2..3
                } else {
                    foreach ($tier in @('bare', 'furnished')) {
                        Add-Launch $unit "perf-prepare-$tier" ($tier -eq 'bare') $false "-guclanstart -guimmortal=perf-prepare-$tier"
                    }
                }
                foreach ($repeat in $repeats) {
                    $matrix = @($cells.Clone())
                    if ($repeat -eq 2) { [array]::Reverse($matrix) }
                    foreach ($cell in $matrix) {
                        $stage = "perf-$cell-$repeat"
                        Add-Action $unit 'Copy' @{ From = (Join-Path $saveData "Saves/gu-immortal-$cell.rws"); To = (Join-Path $saveData 'Saves/autostart.rws') }
                        Add-Launch $unit $stage $false $false "-guimmortal=$stage"
                    }
                }
                # Optional stress reproduction. Native plants in a mapless holder currently raise tick errors.
                if ($env:PROJECTGU_IMMORTAL_PERF_LIFT -eq '1') {
                    Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/gu-immortal-furnished-8.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                    Add-Launch $unit 'perf-prepare-lifted' $false $false '-guimmortal=perf-prepare-lifted'
                    Add-Action $unit 'Copy' @{ From = (Join-Path $saveData 'Saves/gu-immortal-lifted-8.rws'); To = (Join-Path $saveData 'Saves/autostart.rws') }
                    Add-Launch $unit 'perf-lifted-8-1' $false $false '-guimmortal=perf-lifted-8-1'
                }
            }
            continue
        }

        if ($name -eq 'Slice3B5BPerf') {
            # No game-side timing patches here: the benchmark's measured saves and loads must stay unpatched.
            $unit = New-Unit $name $saveData "PASS $name matched native benchmark. Raw JSON samples in $saveData"
            Add-Launch $unit 'new' $true $false $probe $false
            $sample = 0
            foreach ($variant in @('empty', 'contained', 'contained', 'empty', 'empty', 'contained')) {
                $sample += 1
                $stage = "perf-$variant-$sample"
                Add-Action $unit 'Copy' @{ From = (Join-Path $saveData "Saves/gu-perf-$variant.rws"); To = (Join-Path $saveData 'Saves/autostart.rws') }
                Add-Launch $unit $stage $false $false "$probe -guperf-stage=$stage" $false
            }
            continue
        }
        $unit = New-Unit $name $saveData "PASS $name disposable generation and fresh-process reload. Evidence in $saveData"
        if ($Rendered) {
            # Stock graphical quick-start can stall in the entry scene. Load a seeded disposable colony.
            Add-Launch $unit 'bootstrap' $true $false '-gupriority0bootstrap'
            Add-Launch $unit 'new' $false $true "-gupriority0fixture $probe"
        } else {
            Add-Launch $unit 'new' $true $false $probe
        }
        Add-Launch $unit 'reload' $false $Rendered.IsPresent $probe
        if ($name -eq 'SpringDiversity' -and $SpringDiversityLegacySave) {
            Add-Action $unit 'Copy' @{ From = $SpringDiversityLegacySave; To = (Join-Path $saveData 'Saves/autostart.rws') }
            Add-Launch $unit 'legacy5b' $false $false '-guspringdiversitylegacy'
        }
        if ($name -eq 'CultivatorLifecycle') {
            Add-Launch $unit 'reload2' $false $Rendered.IsPresent "$probe -gucultivatorreload2"
            Add-Action $unit 'CultivatorInvalidFixture' @{}
            Add-Launch $unit 'invalid' $false $Rendered.IsPresent "$probe -gucultivatorinvalid"
        }
        if ($name -eq 'Slice3B4') { Add-Launch $unit 'released' $false $Rendered.IsPresent "$probe -guslice3b4released" }
        if ($name -eq 'Slice3B5B') {
            Add-Launch $unit 'aperture' $false $Rendered.IsPresent "$probe -guslice3b5baperture"
            Add-Launch $unit 'released' $false $Rendered.IsPresent "$probe -guslice3b5breleased"
        }
    }
}

# ---------------------------------------------------------------------------------------------------------------------
# Shared game content is hashed, then locked read-only, and the lock is proven by attempted mutations before any game runs.
Measure-Phase 'hashBefore' {
    $script:manifests = @{}
    for ($i = 0; $i -lt $games.Count; $i++) {
        $script:manifests[$i] = Get-TreeManifest $games[$i]
        Write-Manifest $script:manifests[$i] (Join-Path $testRoot "game-manifest-$i.txt")
    }
}
if ($GameCopyMode -eq 'Shared') {
    Measure-Phase 'readOnly' {
        Set-GameReadOnly $master
        $probeFile = Join-Path $master 'Mods/ProjectGu/About/About.xml'
        $attempts = [ordered]@{
            'create file in game root' = { [IO.File]::WriteAllText((Join-Path $master 'gu-write-probe.tmp'), 'x') }
            'create file in a mod folder' = { [IO.File]::WriteAllText((Join-Path $master 'Mods/ProjectGu/gu-write-probe.tmp'), 'x') }
            'create directory' = { [void][IO.Directory]::CreateDirectory((Join-Path $master 'gu-write-probe-dir')); if (!(Test-Path -LiteralPath (Join-Path $master 'gu-write-probe-dir'))) { throw 'denied' } }
            'open existing file for writing' = { $s = [IO.File]::Open($probeFile, 'Open', 'ReadWrite'); $s.Dispose() }
            'rename file' = { [IO.File]::Move($probeFile, "$probeFile.renamed") }
            'delete file' = { [IO.File]::Delete($probeFile); if (!(Test-Path -LiteralPath $probeFile)) { throw 'deleted' } }
            'rename directory' = { [IO.Directory]::Move((Join-Path $master 'Mods/ProjectGu'), (Join-Path $master 'Mods/ProjectGu-renamed')) }
            'change attributes' = { [IO.File]::SetAttributes($probeFile, 'Hidden') }
            'read file' = { [void][IO.File]::ReadAllBytes($probeFile) }
        }
        $results = foreach ($entry in $attempts.GetEnumerator()) {
            $outcome = try { & $entry.Value; 'allowed' } catch { if ($_.Exception.Message -eq 'deleted') { 'allowed' } else { 'denied' } }
            [pscustomobject]@{ Operation = $entry.Key; Outcome = $outcome }
        }
        $integrity.ReadOnlyProbe = @($results)
        $results | Format-Table -AutoSize | Out-String | Set-Content -Encoding UTF8 (Join-Path $testRoot 'game-readonly-check.txt')
        $breaches = @($results | Where-Object { $_.Operation -ne 'read file' -and $_.Outcome -ne 'denied' })
        if ($breaches -or ($results | Where-Object { $_.Operation -eq 'read file' }).Outcome -ne 'allowed') {
            throw "Read-only enforcement of the shared game copy failed: $(($results | ForEach-Object { "$($_.Operation)=$($_.Outcome)" }) -join ', ')"
        }
        $integrity.ReadOnlyEnforced = $true
    }
}

# ---------------------------------------------------------------------------------------------------------------------
# Scheduler. One process drives every worker, so ownership, timing, resource sampling and fail-fast live in one place.
$slotsFree = New-Object System.Collections.Generic.Queue[int]
for ($i = 0; $i -lt $Parallel; $i++) { $slotsFree.Enqueue($i) }
$active = New-Object System.Collections.Generic.List[object]

# Each stage starts from the runner's baseline prefs. A rendered stage persists full prefs (devMode False, fullscreen
# resolution) into the shared Config; every observed headless stage after such a save (F6D4 replay consequences,
# B1 environment-retracted; 4 of 4) discarded the atlas page cache and spun its main thread in static atlas baking
# past the stage timeout, while no folder without a saved-prefs predecessor stalled (2026-12-15 diagnosis).
function Reset-StagePrefs($Unit) {
    $prefsPath = Join-Path $Unit.SaveData 'Config/Prefs.xml'
    if (Test-Path -LiteralPath (Split-Path -Parent $prefsPath)) { $runnerBaselinePrefs | Set-Content -Encoding UTF8 -LiteralPath $prefsPath }
}
function Start-Launch($Unit, $Step) {
    Reset-StagePrefs $Unit
    if ($StallDiagnostics) { [IO.File]::WriteAllLines((Join-Path $Unit.SaveData "cache-at-launch-$($Step.Stage).txt"), [string[]](Get-TextureCacheListing $Unit)) }
    $game = $games[[math]::Min($Unit.Slot, $games.Count - 1)]
    if ($Step.Stage -eq 'visual' -and $Unit.Name -in @('SpringCultivation', 'ManagedProduction')) {
        # Waylith defaults to fullscreen even when Start-Process uses a normal window style.
        $prefsPath = Join-Path $Unit.SaveData 'Config/Prefs.xml'
        $prefs = [xml](Get-Content -LiteralPath $prefsPath -Raw)
        $fullscreen = $prefs.PrefsData.SelectSingleNode('fullscreen')
        if (!$fullscreen) { $fullscreen = $prefs.PrefsData.AppendChild($prefs.CreateElement('fullscreen')) }
        $fullscreen.InnerText = 'False'
        $prefs.Save($prefsPath)
    }
    $arguments = '-gupriority0test -savedatafolder="' + $Unit.SaveData + '"'
    # The benchmark (the only untimed step) always runs alone and keeps its historical environment, file log included.
    if (!$CaptureFileLog -and $Step.Timing) { $arguments = "-NoFileLog $arguments" }
    if ($Step.Timing) { $arguments = "-gutimingstage=$($Step.Stage) $arguments" }
    if (!$Step.Renderer) { $arguments = '-headless -NoCrashDialog ' + $arguments }
    if ($Step.Fresh) { $arguments = '-quicktest ' + $arguments }
    if ($Step.Extra) { $arguments = "$($Step.Extra) $arguments" }
    $launch = @{
        FilePath = Join-Path $game 'RimWorld.exe'
        WorkingDirectory = $game
        WindowStyle = if ($Step.Renderer) { 'Normal' } else { 'Hidden' }
        PassThru = $true
        ArgumentList = $arguments
        RedirectStandardOutput = Join-Path $Unit.SaveData "$($Step.Stage).stdout.txt"
        RedirectStandardError = Join-Path $Unit.SaveData "$($Step.Stage).stderr.txt"
    }
    if ($SocietyCore) {
        $deadline = (Get-Date).AddMinutes(45)
        while (Get-Process RimWorld,RimWorldWin64 -ErrorAction SilentlyContinue) {
            if ((Get-Date) -ge $deadline) { throw 'An external RimWorld process blocked the next guarded launch for 45 minutes.' }
            Start-Sleep -Seconds 60
        }
    }
    $Step.LaunchUtc = [DateTime]::UtcNow
    # Waylith initializes diagnostics before applying -savedatafolder. Give this child its own crash directory.
    $previousDumpPath = $env:DOTNET_DbgMiniDumpName
    try {
        $env:DOTNET_DbgMiniDumpName = Join-Path $Unit.SaveData 'Crashes/.pending/%p/crash.dmp'
        $process = Start-Process @launch
    }
    finally {
        $env:DOTNET_DbgMiniDumpName = $previousDumpPath
    }
    $null = $process.Handle  # Keeps the handle so the exit code and times stay readable after exit.
    $Step.ProcessId = $process.Id
    $Step.Slot = $Unit.Slot
    try { $Step.ProcessStartUtc = $process.StartTime.ToUniversalTime() } catch { }
    $Step.Status = 'RUNNING'
    $Unit.Process = $process
    $Unit.Timer = [Diagnostics.Stopwatch]::StartNew()
}

function Complete-Launch($Unit, $Step, [string]$Problem) {
    $process = $Unit.Process
    $Unit.Process = $null
    # Runner-observed exit, within one scheduler poll (100 ms). Process.ExitTime reads as 1601-01-01 for these processes.
    $Step.ExitUtc = [DateTime]::UtcNow
    $Step.ExitCode = try { $process.ExitCode } catch { $null }
    if ($CaptureFileLog) {
        $engineLog = Join-Path $userDataFolder 'Logs\Player.log'
        if (Test-Path -LiteralPath $engineLog) { Copy-Item -LiteralPath $engineLog -Destination (Join-Path $Unit.SaveData "$($Step.Stage).player.log") }
    }
    $Step.WallMs = [math]::Round(($Step.ExitUtc - $Step.LaunchUtc).TotalMilliseconds)
    $timingFile = Join-Path $Unit.SaveData "timing-$($Step.Stage).json"
    if (Test-Path -LiteralPath $timingFile) { $Step.Game = Get-Content -Raw -LiteralPath $timingFile | ConvertFrom-Json }
    $result = Join-Path $Unit.SaveData 'priority0-result.txt'
    if (!$Problem -and !((Test-Path -LiteralPath $result) -and (Select-String -LiteralPath $result -SimpleMatch "PASS $($Step.Stage)" -Quiet))) {
        $Problem = "Live stage $($Step.Stage) failed. See $($Unit.SaveData)"
    }
    if (!$Problem -and $Step.Stage -eq 'visual' -and ($SpringCultivationVisual -or $Unit.Name -eq 'FeedingArt')) {
        $screenshots = switch ($Unit.Name) {
            'SpringCultivation' {
                '5b-globe-surface', '5b-globe-spring', '5b-jump-menu-surface', '5b-jump-menu-spring',
                '5b-research-manual', '5b-awakening-walk', 'spring-cultivation-visual',
                'manual-art-closed-and-shelves', 'manual-art-reading'
            }
            'ManagedProduction' { 'spring-view-command', 'managed-production', '5b-founder-walk' }
            'FeedingArt' {
                foreach ($ground in 'soil', 'slate') {
                    foreach ($light in 'day', 'lamplight') {
                        foreach ($zoom in 'ordinary', 'close') { "5b-art-$ground-$light-$zoom" }
                    }
                }
                '5b-art-bowl-small-empty-and-occupied', '5b-art-bowl-light-1-and-4', '5b-art-bowl-10', '5b-art-bowl-40',
                '5b-art-bowl-mixed', '5b-art-bowl-row-ordinary', '5b-art-altar-empty', '5b-art-altar-partial',
                '5b-art-altar-heavy', '5b-art-altar-unloaded'
            }
        }
        foreach ($name in $screenshots) {
            $image = Get-Item -LiteralPath (Join-Path $Unit.SaveData "$name.png") -ErrorAction SilentlyContinue
            if (!$image -or $image.Length -eq 0) {
                $Problem = "Rendered evidence missing: $name.png. See $($Unit.SaveData)"
                break
            }
        }
    }
    if (!$Problem -and $Step.Stage -in @('readiness-visual', 'ascension-prepare', 'ascension-success-medium', 'ascension-failure-visual')) {
        $ascensionScreens = if ($Step.Stage -eq 'readiness-visual') {
            'ascension-ready', 'ascension-lacking', 'ascension-fatal-warning', 'ascension-contributors'
        } elseif ($Step.Stage -eq 'ascension-success-medium') {
            'ascension-shattering', 'ascension-balancing', 'ascension-success-letter', 'ascension-success-land'
        } elseif ($Step.Stage -eq 'ascension-failure-visual') {
            'ascension-contributors', 'ascension-shattering', 'ascension-point-of-no-return', 'ascension-balancing',
            'ascension-failure-letter', 'ascension-released-gu'
        } else {
            'ascension-contributors', 'ascension-shattering', 'ascension-balancing'
        }
        foreach ($name in $ascensionScreens) {
            $image = Get-Item -LiteralPath (Join-Path $Unit.SaveData "$name.png") -ErrorAction SilentlyContinue
            if (!$image -or $image.Length -eq 0) {
                $Problem = "Rendered evidence missing: $name.png. See $($Unit.SaveData)"
                break
            }
        }
        if (!$Problem -and $Step.Stage -ne 'readiness-visual') {
            $evidence = Join-Path $Unit.SaveData 'ascension-evidence'
            New-Item -ItemType Directory -Path $evidence | Out-Null
            foreach ($name in $ascensionScreens) {
                Copy-Item -LiteralPath (Join-Path $Unit.SaveData "$name.png") -Destination $evidence
            }
            foreach ($name in 'stdout.txt', 'stderr.txt', 'player.log') {
                $log = Join-Path $Unit.SaveData "$($Step.Stage).$name"
                if (Test-Path -LiteralPath $log) { Copy-Item -LiteralPath $log -Destination $evidence }
            }
        }
    }
    if ($Problem) { Set-UnitFailed $Unit $Step $Problem; return }
    $Step.Status = 'PASS'
    $Unit.Index += 1
    Step-Unit $Unit
}

function Set-UnitFailed($Unit, $Step, [string]$Problem) {
    $Step.Status = 'FAIL'
    $Step.Detail = $Problem
    $Unit.Status = 'FAIL'
    $Unit.Failure = "$($Step.Stage): $Problem"
    $Unit.FinishedUtc = [DateTime]::UtcNow
    for ($i = $Unit.Index + 1; $i -lt $Unit.Steps.Count; $i++) { $Unit.Steps[$i].Status = 'SKIPPED'; $Unit.Steps[$i].Detail = 'depends on a failed stage' }
    $state.AnyFailure = $true
    if ($FailFast) { $state.StopScheduling = $true }
    Write-Host "FAIL $($Unit.Name) at $($Step.Stage): $Problem" -ForegroundColor Red
    $result = Join-Path $Unit.SaveData 'priority0-result.txt'
    if (Test-Path -LiteralPath $result) { Get-Content -LiteralPath $result | Select-Object -Last 5 }
}

function Step-Unit($Unit) {
    while ($Unit.Index -lt $Unit.Steps.Count) {
        $step = $Unit.Steps[$Unit.Index]
        if ($state.StopScheduling) {
            for ($i = $Unit.Index; $i -lt $Unit.Steps.Count; $i++) { $Unit.Steps[$i].Status = 'SKIPPED'; $Unit.Steps[$i].Detail = 'fail-fast' }
            $Unit.Status = 'SKIPPED'
            $Unit.Failure = 'fail-fast stopped this unit before it finished'
            $Unit.FinishedUtc = [DateTime]::UtcNow
            return
        }
        switch ($step.Kind) {
            'Launch' { Start-Launch $Unit $step; return }
            'Copy' { Copy-Item -LiteralPath $step.From -Destination $step.To -Force }
            'RestoreC3Input' {
                if ((Get-FileHash -LiteralPath $step.From).Hash -ne $step.Hash -or
                    (Get-FileHash -LiteralPath $step.To).Hash -ne $step.Hash) {
                    Set-UnitFailed $Unit $step 'The failed load changed a fixture input.'
                    return
                }
                Copy-Item -LiteralPath $step.From -Destination $step.To -Force
                ([IO.FileInfo]$step.To).IsReadOnly = $false
            }
            'LegacyFeedingFixture' {
                # An older save, as a build before Alpha 5A writes it: the same game without the feeding component,
                # nourishment states or feeding intents. Nothing else in the save changes.
                $doc = New-Object Xml.XmlDocument
                $doc.PreserveWhitespace = $true
                $doc.Load($step.From)
                $removed = 0
                foreach ($xpath in @("//li[@Class='ProjectGu.Sustenance.GuSustenanceComponent']", "//li[@Class='ProjectGu.Domain.GuNourishment']", '//guFeedIntent')) {
                    foreach ($node in @($doc.SelectNodes($xpath))) { [void]$node.ParentNode.RemoveChild($node); $removed += 1 }
                }
                $doc.Save($step.To)
                $text = [IO.File]::ReadAllText($step.To)
                if ($removed -lt 2 -or $text.Contains('GuSustenanceComponent') -or $text.Contains('GuNourishment') -or $text.Contains('GU_FeedGu')) {
                    Set-UnitFailed $Unit $step "The legacy feeding fixture is incomplete ($removed elements removed)."
                    return
                }
                $step.Detail = "Removed $removed Alpha 5A elements"
            }
            'CultivatorInvalidFixture' {
                $workingSave = Join-Path $Unit.SaveData 'Saves/autostart.rws'
                $verifiedCopy = Join-Path $Unit.SaveData 'cultivator-after-reload2.backup.rws'
                $sourceHash = (Get-FileHash -LiteralPath $workingSave).Hash
                Copy-Item -LiteralPath $workingSave -Destination $verifiedCopy
                if ((Get-FileHash -LiteralPath $verifiedCopy).Hash -ne $sourceHash) {
                    Set-UnitFailed $Unit $step 'Cultivator checkpoint backup differs from its source.'
                    return
                }
                $doc = New-Object Xml.XmlDocument
                $doc.PreserveWhitespace = $true
                $doc.Load($verifiedCopy)
                $marker = $doc.SelectSingleNode('//guCultivatorMigrationComplete')
                if ($null -eq $marker) { Set-UnitFailed $Unit $step 'Cultivator commit marker missing from checkpoint.'; return }
                $marker.InnerText = 'False'
                $doc.Save($workingSave)
                if ((Get-FileHash -LiteralPath $verifiedCopy).Hash -ne $sourceHash) {
                    Set-UnitFailed $Unit $step 'The immutable cultivator checkpoint changed.'
                    return
                }
                $step.Detail = "Invalid fixture created from unchanged backup SHA-256 $sourceHash"
            }
        }
        $step.Status = 'PASS'
        $Unit.Index += 1
    }
    $Unit.Status = 'PASS'
    $Unit.FinishedUtc = [DateTime]::UtcNow
    Write-Host $Unit.PassMessage -ForegroundColor Green
    Get-Content -LiteralPath (Join-Path $Unit.SaveData 'priority0-result.txt')
}

# Resource sampling. Memory and CPU of this run's game processes, system CPU and memory, and free disk.
$logicalCpus = [Environment]::ProcessorCount
Add-Type -AssemblyName Microsoft.VisualBasic
$computerInfo = New-Object Microsoft.VisualBasic.Devices.ComputerInfo
$systemCpu = try { $c = New-Object Diagnostics.PerformanceCounter('Processor', '% Processor Time', '_Total'); [void]$c.NextValue(); $c } catch { $null }
$drive = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($objRoot))
$cpuSeen = @{}
$lastSample = [Diagnostics.Stopwatch]::StartNew()
function Add-ResourceSample {
    $elapsedMs = $lastSample.Elapsed.TotalMilliseconds
    $lastSample.Restart()
    $workingSet = 0L; $private = 0L; $cpuDeltaMs = 0.0; $count = 0
    foreach ($unit in $active) {
        $process = $unit.Process
        if (!$process) { continue }
        try {
            $process.Refresh()
            if ($process.HasExited) { continue }
            $count += 1
            $ws = $process.WorkingSet64; $pm = $process.PrivateMemorySize64
            $workingSet += $ws; $private += $pm
            $cpu = $process.TotalProcessorTime.TotalMilliseconds
            $previous = if ($cpuSeen.ContainsKey($process.Id)) { $cpuSeen[$process.Id] } else { 0.0 }
            $cpuDeltaMs += [math]::Max(0, $cpu - $previous)
            $cpuSeen[$process.Id] = $cpu
            $step = $unit.Steps[$unit.Index]
            if ($ws -gt $step.PeakWorkingSet) { $step.PeakWorkingSet = $ws }
            if ($pm -gt $step.PeakPrivate) { $step.PeakPrivate = $pm }
        } catch { }
    }
    $samples.Add([pscustomobject]@{
        Utc = [DateTime]::UtcNow.ToString('o'); GameProcesses = $count
        GameWorkingSetMB = [math]::Round($workingSet / 1MB); GamePrivateMB = [math]::Round($private / 1MB)
        GameCpuPercentOfMachine = if ($elapsedMs -gt 0) { [math]::Round(100 * $cpuDeltaMs / ($elapsedMs * $logicalCpus), 1) } else { 0 }
        SystemCpuPercent = if ($systemCpu) { [math]::Round($systemCpu.NextValue(), 1) } else { $null }
        AvailableMemoryMB = [math]::Round($computerInfo.AvailablePhysicalMemory / 1MB)
        DiskFreeGB = [math]::Round($drive.AvailableFreeSpace / 1GB, 2)
    })
}

$originalLayerSetting = $env:VK_LOADER_LAYERS_DISABLE
if ($AscensionUnits) {
    $selected = @($AscensionUnits -split ',')
    foreach ($unitName in $selected) {
        if ($unitName -notin $units.Name) { throw "Unknown ascension retry unit: $unitName" }
    }
    $units.RemoveAll([Predicate[object]]{ param($unit) $unit.Name -notin $selected }) | Out-Null
}
$queue = New-Object System.Collections.Generic.Queue[object]
foreach ($unit in $units) { $queue.Enqueue($unit) }
try {
    $env:VK_LOADER_LAYERS_DISABLE = '~implicit~'
    Measure-Phase 'scheduler' {
        Add-ResourceSample
        while ($queue.Count -gt 0 -or $active.Count -gt 0) {
            while (!$state.StopScheduling -and $queue.Count -gt 0 -and $slotsFree.Count -gt 0) {
                $unit = $queue.Dequeue()
                $unit.Slot = $slotsFree.Dequeue()
                $unit.Status = 'RUNNING'
                $unit.StartedUtc = [DateTime]::UtcNow
                $active.Add($unit)
                Step-Unit $unit
            }
            if ($state.StopScheduling) {
                while ($queue.Count -gt 0) {
                    $unit = $queue.Dequeue()
                    $unit.Status = 'SKIPPED'; $unit.Failure = 'fail-fast: not started'
                    foreach ($step in $unit.Steps) { $step.Status = 'SKIPPED'; $step.Detail = 'fail-fast' }
                }
            }
            foreach ($unit in $active.ToArray()) {
                if ($unit.Process) {
                    $step = $unit.Steps[$unit.Index]
                    if ($unit.Process.HasExited) { Complete-Launch $unit $step '' }
                    elseif ($unit.Timer.Elapsed.TotalSeconds -gt $StageTimeoutSeconds) {
                        if ($StallDiagnostics) { Save-StallDiagnostics $unit $step }
                        try { $unit.Process.Kill(); [void]$unit.Process.WaitForExit(15000) } catch { }
                        Complete-Launch $unit $step "RimWorld timed out after $StageTimeoutSeconds s in stage $($step.Stage). See $($unit.SaveData)"
                    }
                }
                if ($unit.Status -ne 'RUNNING') { [void]$active.Remove($unit); $slotsFree.Enqueue($unit.Slot) }
            }
            if ($lastSample.Elapsed.TotalMilliseconds -ge $SampleIntervalMs) { Add-ResourceSample }
            Start-Sleep -Milliseconds 100
        }
    }
}
finally {
    $env:VK_LOADER_LAYERS_DISABLE = $originalLayerSetting
}

# ---------------------------------------------------------------------------------------------------------------------
# Post-run integrity: the game copies are unchanged and every process wrote only into its own unit's folder.
Measure-Phase 'hashAfter' {
    for ($i = 0; $i -lt $games.Count; $i++) {
        $changes = Compare-TreeManifest $script:manifests[$i] (Get-TreeManifest $games[$i])
        foreach ($change in $changes) { $integrity.GameCopyChanges += "copy ${i}: $change" }
    }
}
foreach ($unit in $units) {
    foreach ($step in $unit.Steps | Where-Object { $_.Kind -eq 'Launch' -and $_.LaunchUtc }) {
        $log = Join-Path $unit.SaveData "$($step.Stage).stdout.txt"
        $head = if (Test-Path -LiteralPath $log) { (Get-Content -LiteralPath $log -TotalCount 200) -join "`n" } else { '' }
        if ($head -notlike "*-savedatafolder=$($unit.SaveData)*" -or $head -notlike "*Save data folder overridden to $($unit.SaveData)*") {
            $integrity.IsolationProblems += "$($unit.Name)/$($step.Stage): log does not show its own save data folder"
        }
        if ($step.Timing -and $step.Game -and ($step.Game.Stage -ne $step.Stage -or $step.Game.ProcessId -ne $step.ProcessId)) {
            $integrity.IsolationProblems += "$($unit.Name)/$($step.Stage): timing file belongs to stage $($step.Game.Stage), process $($step.Game.ProcessId)"
        }
    }
}
$userDataAfter = Get-NewestWrite $userDataFolder
$integrity.UserDataFolderChanged = ($userDataAfter -ne $userDataBefore)
if ($integrity.GameCopyChanges -and $GameCopyMode -eq 'Shared') { $campaignFailed = $true }
if ($integrity.IsolationProblems) { $campaignFailed = $true }
}
finally {
    # Runs after success, failure and Ctrl+C. Only this run's own child processes and game copies are touched.
    foreach ($unit in $units) {
        try {
            if ($unit.Process -and !$unit.Process.HasExited) {
                $unit.Status = 'ABORTED'
                $state.AnyFailure = $true
                $unit.Process.Kill()
                [void]$unit.Process.WaitForExit(15000)
            }
        }
        catch { Write-Warning "Could not stop the game for $($unit.Name): $($_.Exception.Message)" }
    }
    try {
        foreach ($entry in $sourceSaves.Values) {
            try {
                $entry.Handle.Position = 0
                $entry.After = (Get-FileHash -InputStream $entry.Handle).Hash
                $entry.Unchanged = $entry.Before -eq $entry.After
            }
            catch { $entry.Error = $_.Exception.Message }
            finally { $entry.Handle.Dispose() }
            if (!$entry.Unchanged) {
                $campaignFailed = $true
                Write-Warning "Source save could not be verified after campaign: $($entry.Path) $($entry.Error)"
            }
        }
        if ($sourceSaves.Count) { Write-SourceSaveEvidence }
    }
    finally {
        try {
            $cleanupTimer = [Diagnostics.Stopwatch]::StartNew()
            foreach ($game in $games) { Remove-GameCopy $game }
            $phases['cleanup'] = [math]::Round($cleanupTimer.Elapsed.TotalMilliseconds)
        }
        finally {
            [void][ProjectGuRunner.Power]::SetThreadExecutionState([uint32]'0x80000000')
            $runLock.Dispose()
        }
    }
}

# A resume from sleep or hibernation during the run invalidates its timings and any timeout it produced.
try {
    $integrity.SystemSleep = @(Get-WinEvent -FilterHashtable @{ LogName = 'System'; ProviderName = 'Microsoft-Windows-Kernel-Power'; Id = 42, 107; StartTime = $campaignStartLocal } -ErrorAction Stop |
        ForEach-Object { '{0:o} {1}' -f $_.TimeCreated, $(if ($_.Id -eq 42) { 'entering sleep' } else { 'resumed' }) })
    $integrity.SystemSleepCheck = 'complete'
}
catch {
    $integrity.SystemSleep = @()
    $integrity.SystemSleepCheck = "unavailable: $($_.Exception.Message)"
    Write-Warning "System sleep events could not be inspected; campaign timing validity is unverified: $($_.Exception.Message)"
}
if ($integrity.SystemSleep) { $campaignFailed = $true; Write-Warning "The system slept during this run. Its timings and timeouts are not valid: $($integrity.SystemSleep -join '; ')" }

# ---------------------------------------------------------------------------------------------------------------------
# Reports: timing.csv (one row per process), resources.csv (samples), campaign.json and campaign-summary.txt.
function Get-Mark($Marks, [string]$Name) {
    $mark = @($Marks | Where-Object { $_.Name -eq $Name }) | Select-Object -First 1
    if ($mark) { [double]$mark.SinceProcessStartMs } else { $null }
}
function Get-Span($Marks, [string]$From, [string]$To) {
    $a = Get-Mark $Marks $From; $b = Get-Mark $Marks $To
    if ($null -ne $a -and $null -ne $b) { [math]::Round($b - $a) } else { $null }
}
$rows = foreach ($unit in $units) {
    foreach ($step in $unit.Steps | Where-Object { $_.Kind -eq 'Launch' }) {
        $marks = if ($step.Game) { @($step.Game.Marks) } else { @() }
        $saveMs = 0.0; $saveCount = 0; $open = $null
        foreach ($mark in $marks) {
            if ($mark.Name -eq 'save.start') { $open = [double]$mark.SinceProcessStartMs }
            elseif ($mark.Name -eq 'save.end' -and $null -ne $open) { $saveMs += [double]$mark.SinceProcessStartMs - $open; $saveCount += 1; $open = $null }
        }
        $testMs = Get-Span $marks 'test.start' 'test.end'
        $exitRequested = Get-Mark $marks 'exitRequested'
        [pscustomobject]@{
            Unit = $unit.Name; Stage = $step.Stage; Slot = $step.Slot; Result = $step.Status; ProcessId = $step.ProcessId
            RunnerLaunchUtc = if ($step.LaunchUtc) { $step.LaunchUtc.ToString('o') } else { '' }
            RunnerWallMs = $step.WallMs
            LaunchToProcessStartMs = if ($step.ProcessStartUtc) { [math]::Round(($step.ProcessStartUtc - $step.LaunchUtc).TotalMilliseconds) } else { $null }
            GameStartToModInitMs = if ($null -ne (Get-Mark $marks 'modInit')) { [math]::Round((Get-Mark $marks 'modInit')) } else { $null }
            ModInitToStartupCompleteMs = Get-Span $marks 'modInit' 'startupComplete'
            GameStartToStartupCompleteMs = if ($null -ne (Get-Mark $marks 'startupComplete')) { [math]::Round((Get-Mark $marks 'startupComplete')) } else { $null }
            WorldGenMs = Get-Span $marks 'worldGen.start' 'worldGen.end'
            NewGameMapGenMs = Get-Span $marks 'newGame.start' 'newGame.end'
            LoadMs = Get-Span $marks 'load.start' 'load.end'
            ReadyToTestMs = Get-Span $marks 'playing' 'test.start'
            TestMs = $testMs
            TestSaves = $saveCount
            TestSaveMs = [math]::Round($saveMs)
            TestExcludingSavesMs = if ($null -ne $testMs) { [math]::Round($testMs - $saveMs) } else { $null }
            ExitRequestedToProcessExitMs = if ($null -ne $exitRequested -and $step.ProcessStartUtc -and $step.ExitUtc) {
                [math]::Round(($step.ExitUtc - $step.ProcessStartUtc).TotalMilliseconds - $exitRequested) } else { $null }
            PeakWorkingSetMB = [math]::Round($step.PeakWorkingSet / 1MB)
            PeakPrivateMB = [math]::Round($step.PeakPrivate / 1MB)
            Detail = $step.Detail
        }
    }
}
$rows | Export-Csv -NoTypeInformation -Encoding UTF8 (Join-Path $testRoot 'timing.csv')
$samples | Export-Csv -NoTypeInformation -Encoding UTF8 (Join-Path $testRoot 'resources.csv')

$launched = @($rows | Where-Object { $_.RunnerWallMs })
$peak = [ordered]@{
    GameProcesses = ($samples | Measure-Object GameProcesses -Maximum).Maximum
    GameWorkingSetMB = ($samples | Measure-Object GameWorkingSetMB -Maximum).Maximum
    GamePrivateMB = ($samples | Measure-Object GamePrivateMB -Maximum).Maximum
    GameCpuPercentOfMachine = ($samples | Measure-Object GameCpuPercentOfMachine -Maximum).Maximum
    SystemCpuPercent = ($samples | Where-Object { $null -ne $_.SystemCpuPercent } | Measure-Object SystemCpuPercent -Maximum).Maximum
    MinAvailableMemoryMB = ($samples | Measure-Object AvailableMemoryMB -Minimum).Minimum
    MinDiskFreeGB = ($samples | Measure-Object DiskFreeGB -Minimum).Minimum
}
$evidenceBytes = (Get-ChildItem -LiteralPath $testRoot -Recurse -File -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum
$counts = [ordered]@{}
foreach ($status in 'PASS', 'FAIL', 'SKIPPED', 'ABORTED') { $counts[$status] = @($units | Where-Object { $_.Status -eq $status }).Count }
if ($counts.FAIL -or $counts.SKIPPED -or $counts.ABORTED -or ($units | Where-Object { $_.Status -notin 'PASS', 'FAIL', 'SKIPPED', 'ABORTED' })) { $campaignFailed = $true }
$campaign = [ordered]@{
    RunId = $runId; Profiles = $profiles; Parallel = $Parallel; FailFast = $FailFast.IsPresent; GameCopyMode = $GameCopyMode
    Expansions = $Expansions; LogicalProcessors = $logicalCpus
    TotalPhysicalMemoryMB = [math]::Round($computerInfo.TotalPhysicalMemory / 1MB)
    CampaignWallMs = [math]::Round($campaignTimer.Elapsed.TotalMilliseconds)
    PhasesMs = $phases; Units = $counts
    Processes = $launched.Count
    SumProcessWallMs = ($launched | Measure-Object RunnerWallMs -Sum).Sum
    GameCopyBytes = $gameBytes; EvidenceBytes = $evidenceBytes
    Peak = $peak; Integrity = $integrity
    UnitResults = @($units | ForEach-Object { [ordered]@{ Name = $_.Name; Status = $_.Status; Failure = $_.Failure; SaveData = $_.SaveData } })
}
$campaign | ConvertTo-Json -Depth 6 | Set-Content -Encoding UTF8 (Join-Path $testRoot 'campaign.json')

$summary = New-Object System.Collections.Generic.List[string]
$summary.Add("Campaign $runId  parallel=$Parallel  mode=$GameCopyMode  failFast=$($FailFast.IsPresent)")
$summary.Add(('Wall {0:N1} s; scheduler {1:N1} s; {2} processes, summed process wall {3:N1} s' -f ($campaign.CampaignWallMs / 1000), ($phases['scheduler'] / 1000), $campaign.Processes, ($campaign.SumProcessWallMs / 1000)))
$summary.Add('Phases (ms): ' + (($phases.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ', '))
$summary.Add(('Peak: {0} game processes, {1} MB working set, {2} MB private, game CPU {3}% of machine, system CPU {4}%, min available memory {5} MB, min disk free {6} GB' -f
    $peak.GameProcesses, $peak.GameWorkingSetMB, $peak.GamePrivateMB, $peak.GameCpuPercentOfMachine, $peak.SystemCpuPercent, $peak.MinAvailableMemoryMB, $peak.MinDiskFreeGB))
$summary.Add(('Read-only enforced: {0}; game copy changes: {1}; isolation problems: {2}; user data folder changed: {3}' -f
    $integrity.ReadOnlyEnforced, @($integrity.GameCopyChanges).Count, @($integrity.IsolationProblems).Count, $integrity.UserDataFolderChanged))
foreach ($change in @($integrity.GameCopyChanges) + @($integrity.IsolationProblems)) { $summary.Add("  $change") }
if ($integrity.SystemSleep) { $summary.Add("INVALID RUN: the system slept: $($integrity.SystemSleep -join '; ')") }
$summary.Add('')
foreach ($unit in $units) { $summary.Add(('{0,-8} {1,-28} {2}' -f $unit.Status, $unit.Name, $unit.Failure)) }
$summary.Add(('Units: {0}' -f (($counts.GetEnumerator() | ForEach-Object { "$($_.Key) $($_.Value)" }) -join ', ')))
$summary.Add("Evidence in $testRoot")
$summary | Set-Content -Encoding UTF8 (Join-Path $testRoot 'campaign-summary.txt')
Write-Host ''
$summary | ForEach-Object { Write-Host $_ }
if ($campaignFailed) { exit 1 }
