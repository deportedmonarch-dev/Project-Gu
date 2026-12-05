# Alpha 6 Slice 4 spring diversity

Development continues on `feature/alpha6-spring-diversity` from the published public-engine checkpoint `9f0fcc9`. The target is RimWorld `1.7.5028 rev893`, Windows Steam build `27117547`. [Engine compatibility evidence](COMPATIBILITY-1.7.md#public-17-checkpoint-for-alpha-6-slice-4)

## Foundation and profile rules

- The Southern Border clan scenario explicitly requests the authored Moon Orchid cavern. Its Hope Gu, Moonlight Gu, Liquor Worm, plant targets, output cells and prototype reserve use the established Alpha 5B values. Development Mode has separate ordinary and authored entrance tools.
- Ordinary generation samples water within 12 cells of the original entrance and uses the source tile's native biome, temperature, hilliness and rock. An ordinary wet cavern has shallow basins and patches of qi-rich soil. A dry cavern keeps its walkable rock plan. Profile eligibility uses those physical facts before deterministic weighted selection.
- The grass seep uses the existing Spirit Grass and Hope Gu. The rocky seep establishes reserve without seeding flora or Gu. A site with no eligible profile records an empty founding claim. Natural seeding includes neither Moon Orchids nor rare Liquor Worms. The first profile thresholds are prototype tuning, with no new species or artwork.
- The cultivated prototype is a Development Mode authoring operation on an independently owned spring level. It requires an unused flowering, deliberately sown Moon Orchid on roofed qi-rich soil and a reachable vacant footprint. Its first claim grants no reserve or Gu. The Orchid continues to exist as physical support. The culture profile defines a habitat, with existing-source introductions and player construction outside this prototype path.
- A level saves each new resource claim under a separate ID. Existing cohorts, receipts, reserve and production clocks follow that claim through detachment. Replacing an anchor at its recorded cell reuses its balances. An authorized level regeneration uses the saved layout seed, reattaches existing claims and skips founding flora and cohorts. A rebuilt surface entrance reuses its existing site, level and endpoint at the recorded geography and cell. Overlapping compatible plants go to the nearest spring by squared horizontal distance with a stable spring-ID tie for new springs. Two legacy anchors retain the native Thing ID tie.
- Established springs continue to save their anchor-owned cohorts and existing Scribe keys. The new rows apply to newly established claims and do not retrofit Alpha 5B spring profiles.

## Verification

`scripts/verify.ps1` passed structural validation, public Waylith-linked compilation and the full managed suite, including the profile-selection control and both sets of 5,760 cavern and botanical cases. The production and native verification assemblies built with zero warnings and errors. The initial authored `Alpha5B` and logistics runs stopped because the lure menu still consulted the legacy cohort field. The fix routes its menu and bait lookup through the active cohorts.

`Core`, `Alpha5B` and `Alpha5BLogistics` passed on the profile and ownership candidate in `ea94f5ce5431414e878d5908a8a743a2`. Core passed again on the production payload with level regeneration in `fb6671f411f24743b9400253c50eeb9a`. The diversity fixture's initial surface-route control tried to destroy a native indestructible passage. The corrected control despawns it in the disposable map to exercise route reconstruction.

The final `SpringDiversity` campaign `7d05b1b4207d4524a5bab2487a494ebb` passed new, fresh-process reload and the archived Alpha 5B save. It verified the authored, wet, rocky, empty and cultivated cases, separate receipts, duplicate-claim refusal, both anchor rebuilds and level regeneration using the saved reserve and clock. The legacy load matched the original site route, plant counts, cohort revisions and receipts, and reserve and production history. All three stages used a read-only game copy. The runner recorded zero game-copy changes, zero isolation problems and no normal user-data timestamp change.

## Continuation

Run the same profiles when changing spring selection, founding, route authorization or resource persistence. The historical stage reads a copied rev1365 Alpha 5B midpoint fixture under the runner's source hash lock. Raw saves and test output remain local.

```powershell
& scripts/verify.ps1
& scripts/verify-priority0-live.ps1 -Profile SpringDiversity,Core,Alpha5B,Alpha5BLogistics -SpringDiversityLegacySave $legacy5B -Parallel 2 -StageTimeoutSeconds 900
```

`$legacy5B` is the original `Alpha5B/Saves/alpha5b-midway.rws` from the Slice 3C campaign `089a2faf356c4a119fa41cd9c631ce37`. Its expected SHA-256 is `39388D9E4DFD01C41968F3CCCA103108137D4A09586DBB9B27524F00B372A953`. The evidence above is automated and headless.
