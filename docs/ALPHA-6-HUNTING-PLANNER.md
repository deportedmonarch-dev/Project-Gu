# Hunting planner

The map planner manages policy for native hunting zones and opted-in individual positions. The existing `GU_DeployLure` designation, marker and hauling job carry each authorized order. A marker stores its lure Def and the key of its issuing policy. The map reconstructs its due queue, coverage index and counts from saved policies, markers and physical lures. Existing manually designated cells and saved jobs still work. The deployed building and its existing attraction and custody code continue to own bait, due dates and population transactions.

`GuHuntingPlanner.TryConfigure` and `TryWithdraw` are map-local policy entry points. They check the live zone, research, map access, lure Def and range of the supplied parameters. They reconcile owned orders against the revised policy. Native cancellation and zone removal withdraw through the existing designation cleanup. This boundary provides the validation that a future request adapter needs. Institutional membership, permissions and budgets are outside the planner.

The shared reserve uses the maximum configured floor per lure Def. Planning subtracts outstanding managed orders and stock committed to other work from the reachable supply it samples. At reservation, physical pickup and placement the job checks stock again from the assigned pawn's location and allowed area. Stock already carried, forbidden stock, packed lures and inaccessible or committed units cannot back the reserve. A rotating sample of up to 24 spawned stacks gives a conservative count, so heavily fragmented supplies can delay issuance. Native work reservations and current availability determine the final pickup.

Each map allows 24 pending managed orders and processes up to two due policies per tick. A policy samples up to 16 zone cells per visit. Pending and physical lure positions use spatial buckets for coverage comparisons. Spawn, despawn, cancellation, zone edit and supply events wake affected policies, with a bounded supply wake pass and a 600-tick retry for blocked or unfilled requests. Reachability uses the native engine. The hauling scanner sees the existing deployment designation queue. Each policy stores one due queue entry at most. The planner keeps cancellation suppression only until explicit renewal, with at most 32 suppressed automatic slots per zone.

The native `HuntingZones` profile exercises zone policy, physical hauling, fresh-process loading, a multi-zone workload and optional rendered inspection. The separate `Hunting` profile covers accepted physical bait, attraction and recovery behavior. Fixture performance figures describe the harness scenario only.

### Native workload on RimWorld 1.7.5028 rev893

The fixture uses three colonists, two eligible for Hauling, and 18 workload zones. Forbidden objects block six of those zones. The map also retains the paused zone from the save/load scenario. The fixture runs a paused comparison window on the same map, enables the zones against limited stock, then adds stock to exercise replacement. It shortens lure lifetime to 350 ticks and sets attraction chance to zero for these windows.

| Window | Ticks | Pending at end / peak so far | Reconciliations | Candidate cells | Reach checks | Orders | Job offers | Placements | Native path requests |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Paused | 1,700 | 0 / 2 | 19 | 0 | 0 | 0 | 0 | 0 | 0 |
| Limited stock | 1,700 | 14 / 19 | 84 | 252 | 983 | 19 | 19 | 5 | 13 |
| Replacement after resupply | 3,500 | 24 / 24 | 164 | 306 | 853 | 22 | 57 | 12 | 24 |

In this run the active windows issued 41 orders against 36 initial slots on the unblocked zones. The due queue ended with 18 entries across 19 zones. Reach checks count planner queries. Native path requests count deployment drivers' requests, and job offers count jobs returned by the work giver. The paused and active windows share a fixture and run sequentially, so these counts characterize the workload without establishing a timing ratio or colony-scale limit.

### Verification and owner review

The package and its SHA-256 installation manifest are under `local-references/alpha6-5a3/ProjectGU-LivingCultivation/`. Verification matched all 151 files to the copy loaded by RimWorld. The `zones-complete/` creation stage and `zones-repeat/` fresh-process reload passed, along with all four `hunting-complete/` regression stages. The `zones-render/` captures show the rendered zone inspector, count slider and physical lure. The zone UI uses the native zone controls, command gizmos, float menus and sliders. Slice 5A-3 owner acceptance remains pending.

The original package manifest omitted the installer’s required `version` field. The corrected manifest adds `version: 1`, retains all 151 file hashes, and has SHA-256 `41FE337CD86E50A476FB8C6058C2DEB299CFBFDA9A43BC6FAE27CA8E1FDC7700`. A disposable installation verified the full file list and hashes against the prepared payload and the original native staging copy. For future prepared payloads, run the following check with RimWorld closed before reporting the package ready to install. It verifies the existing files through the installer without building the project.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-install.ps1 `
    -PreparedPayload local-references/alpha6-5a3/ProjectGU-LivingCultivation `
    -NativeStagingPath local-references/alpha6-5a3/engine/Mods/ProjectGU-LivingCultivation
```

The managed verification executable passed the quota and reserve checks with `--hunting`. The broader focused run compiled the game-linked assembly and reached a failing timing comparison in the existing Aperture compositor fixture. The raw focused and hunting-specific results are retained with the local evidence.
