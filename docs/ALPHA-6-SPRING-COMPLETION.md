# Alpha 6 spring completion

The starting point is accepted 5B at `31f1006`, with Waylith `1.7.5028 rev893`.

## Findings and changes

1. **View spirit spring.** The surface pit offered pawn travel but had no command for viewing the destination by itself. `Building_GuPocketProbeEndpoint.GetGizmos` now offers **View spirit spring** once the linked cavern exists. The action revalidates the passage and uses `CameraJumper` on its underground endpoint. Players can inspect the cavern or issue local orders while it is empty. B30's discovery letter belongs to scenario presentation.
2. **Autonomous return.** Waylith's `MainColonistBehaviorCore` chooses food, rest, recreation and work on the pawn's current map. Project GU provided a passage job for ordered travel and a return leg for underground haulers. A successfully dispatched autonomous spring worker now records the surface entrance on the cavern's map component under `guSpringVisitOrigins`. The native think tree can send that visitor back to that entrance after local work, for an available surface meal, at rest time without an available local bed, or during scheduled recreation without local options. Native food and rest nodes keep their classes. The inserted food fallback runs after native food selection. The rest fallback checks for a native bed before it can preempt ground sleep. The visit ends on departure, an accepted local pawn order, or assignment to a bed on the cavern map. Ordered arrivals and pawns already present in older saves begin without a visit. Drafted pawns and pawns under a lord or duty keep their native orders. Each passage leg revalidates its route and permissions at crossing. A repeat nourishment bill can dispatch an eligible cultivator under Cultivate priority when the spring reserve falls.
3. **Autonomous managed harvest.** `GU_HarvestManagedGu` already ran as local Plant Cut work at priority 95. Native work scanning only enumerated springs on the worker's own map. The adjacent-priority passage work giver dispatches a surface worker only for an eligible, reachable spring with mature harvestable stock. Native local Plant Cut work takes over after arrival. The collector still uses the same stock reserve, access check and transaction. Autonomous trips preserve the current camera view.
4. **Moonlight before founding.** `GU_SpringProfiles.xml` seeds Gu Yue with two mature wild Moonlight Gu. `CompGuSpiritSpring.TickManifestations` can draw one from that natural cohort through the registry's `SpringAmbient` transaction. Planting or growing Moon Orchids changes botanical state. A managed cohort row is created by `NotifyManagedDeposit` after a valid founder transfer. `TickManagedBrood` returns if the row is absent, and requires two eligible mature members, nourishment and a suitable orchid to start reproduction. The first establishment takes 1–2 days and subsequent production takes 3–9 days. The habitat's natural cohort is assigned separately by its spring profile.
5. **Reported placeholder — unresolved.** `DrawManagedBrood` draws a small mesh on the host orchid, with no Thing or independent identity. `GuSpringAmbience` uses a cosmetic profile for Hope Gu. In the controlled native reproduction, two natural adults became one unmanifested adult and one authorized wild pawn with one receipt debit and one new record. The dormant projection count and the managed habitat were unchanged. An immediate second manifestation was refused. The reported visual instance has not been identified.

## Final verification

The final T3 campaign started from commit `3a0cfbad442de11f98ffc921ce5766f9e6990a30`. It used RimWorld Waylith `1.7.5028 rev893` with all five DLCs and Society Core, under the shared native launch lock. `scripts/verify.ps1` exited 0. Its managed test DLL, the prepared DLL, and the DLL staged in the disposable game copy share SHA-256 `3CE9B6B506E830534C83663DED1EED15AAFAA0B2DB4CCEFD2143ABB0162E88B1`. The native campaign used the prepared DLL without rebuilding it.

| Profile | Passed stages |
| --- | --- |
| `SpringCultivation` | New game, fresh-process gameplay reload, and rendered load with seven PNG captures |
| `ManagedProduction` | New game, fresh-process gameplay reload, and rendered load with three PNG captures |
| `SpringDiversity` | Bootstrap, new game, and rendered fresh-process reload |
| `SpringVisitLegacySave` | Fresh-process reload of a save from before the visit key |

The final campaign exited 0. The historical save retained its source hash. The runner could not inspect system sleep events, so the whole-campaign wall time is unverified. The benchmark below uses in-process timings around the individual scans.

- Prepared payload `C:\Users\monve\.projectgu\runs\spring-final-3a0cfba-20261213-190457\ProjectGu`
- Native run root `tests/obj/Priority0-02d053b04a82420bb35f75bcf47f7d48` in the session worktree. The staged payload is `RimWorld/Mods/ProjectGu` under that root.
- Results in each of `SpringCultivation`, `ManagedProduction`, `SpringDiversity` and `SpringVisitLegacySave` under the native run root, in `priority0-result.txt`. Rendered PNGs are in the profile folders.
- Logs in `C:\Users\monve\.projectgu\logs`, with `spring-final-3a0cfba-managed.log`, `spring-final-3a0cfba-native.log`, `spring-final-3a0cfba-native-build.log` and `spring-final-3a0cfba-<profile>-<stage>.stdout.txt`/`.stderr.txt`.

`ManagedProduction` saved an active visitor with the `guSpringVisitOrigins` key and found the same entrance after a fresh-process reload. A successful crossing cleared the record. A separate fresh process loaded one existing cavern occupant from a save created before the key existed and left them without an automatic return. The new-game fixture covered local meals and beds, draft, explicit orders and managed breeding. Growing orchids alone did not seed a new cohort. Natural emergence debited one adult from the authored natural cohort and registered one manifest pawn.

Earlier final-correction runs are recorded in `spring-final-e150c64-native.log` and `spring-final-86d0081-native.log`. The first exposed a manual-reading setup failure and a reachability fixture that passed a pawn from the wrong map. The second stopped before launching because the historical save option was missing from the source-hash registry. The final campaign includes the corresponding fixture and runner corrections.

### Native performance sample

`ManagedProduction` measured three warm-up passes and twelve timed passes per case using 10 and 50 Plant Cut workers on a surface map with one linked Gu Yue cavern. Each pass made one call per worker. The sample measures warmed job selection and indexed food search in this fixture.

| Operation | Median ms/pass, 10 workers | Median ms/pass, 50 workers | Max ms/pass, 50 workers |
| --- | ---: | ---: | ---: |
| Surface entrance `CanReserveAndReach` | 0.0054 | 0.0399 | 0.0417 |
| Cavern `CanReach` | 0.0046 | 0.0213 | 0.0227 |
| `PlanWork` with harvestable stock | 0.1181 | 0.6061 | 0.6835 |
| `PlanWork` with reserve-protected stock | 0.0764 | 0.3980 | 0.4349 |
| `HasReachableFood` with accessible food | 0.0292 | 0.1395 | 0.1761 |
| `HasReachableFood` with forbidden stock | 0.0188 | 0.0973 | 0.1131 |

`PlanWork` checks the indexed entrances and actionable stock or nourishment bills before asking either map for reachability. At 50 workers the protected-stock case averaged 0.00796 ms per pawn within the median pass, and the successful food case averaged 0.00279 ms. These measured costs did not warrant delaying retries. This sample covers one warm fixture and does not measure cold reachability or several simultaneous springs.

### Rendered capture

The earlier runner used a normal window launch style with a copied game preference for fullscreen. The original fixture also treated elapsed frames as evidence of capture even though Waylith writes screenshots asynchronously. The corrected runner explicitly sets windowed mode in the disposable preferences. The fixture waits for each PNG to reach disk, renewing pending captures if needed. In the final windowed run, all seven SpringCultivation images were written at 2560 × 1600, including `5b-globe-surface.png`.

## Initial verification

The initial native campaign exercised T3 custody and persistence with fresh-process reloads. It used all five official DLCs and Society Core, with rendered checks for the entrance command and spring.

Project GU DLL SHA-256 by campaign:

- First two native campaigns: `0CF646DF178ABB4DB9811684BC5C1CE03DB403780A0230DBD01E697603F5D95E`.
- Focused cultivation rerun, rebuilt from `779c7b2`: `DD09AFB7F04BF608D2794DE2DF58208732BA32840297EB726C4692BEF0A49240`.

- `scripts/verify.ps1` exited 0. XML and structural checks, engine-linked compilation and isolated managed checks passed. The new eligibility checks use native pawn, map and reservation state and are exercised in the live fixtures.
- `SpringDiversity` passed bootstrap, authored and ordinary variants, the exhausted-cohort rebuild and rendered fresh-process reload. The combined run returned 1 because the first versions of two other fixtures assumed their worker was still underground. Those fixtures now locate the cavern through the registered map or passage.
- `ManagedProduction` passed new game, fresh-process reload and the rendered stage on retry. The check invoked the view command while the cavern had no pawns. A surface worker with Plant Cut enabled crossed, collected once and returned while the spring habitat persisted. Disabled work priority and a forbidden allowed area rejected dispatch. The worker also returned for food and scheduled rest, and stayed underground when drafted. The founding fixture rejected one founder before accepting two, then tested brood maturation, harvest and conservation.
- `SpringCultivation` passed new game and fresh-process reload in both corrected runs. The saved repeat bill dispatched a surface cultivator and restored the Gu Yue reserve without reacquiring the manual. The first visual fixture reported `PASS visual`, but its screenshot files did not reach disk, so the runner returned 1. The focused rerun enabled the fixture's existing screenshot wait and returned 1 after timing out on `5b-globe-surface.png`. The dedicated ManagedProduction entrance screenshot was present.

Full logs are in `C:\Users\monve\.projectgu\logs`. `spring-completion-managed-final.log` contains the managed suite output. The initial wrapper invocation exited before launching the game because it failed to forward PowerShell array arguments. `spring-completion-native.log` records that attempt. `spring-completion-native-retry1.log`, `spring-completion-managed-native-retry2.log` and `spring-completion-cultivation-native-retry3.log` contain the native console output. The corresponding `spring-completion-retry1-*`, `spring-completion-retry2-*` and `spring-completion-retry3-*` files contain build and stage logs.

## Open question

A screenshot and the corresponding save from the reported placeholder incident would let us correlate the visible position with the selected Thing, the cohort and any managed host marker.
