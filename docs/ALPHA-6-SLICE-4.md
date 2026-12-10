# Alpha 6 Slice 4 spring diversity

The owner accepted Slice 4 at `4faad1f` on `feature/alpha6-spring-diversity`. The target is RimWorld `1.7.5028 rev893`, Windows Steam build `27117547`. [Engine compatibility evidence](COMPATIBILITY-1.7.md#public-17-checkpoint-for-alpha-6-slice-4)

## Final owner acceptance

On December 10, 2026, the owner reported observing natural Hope Gu and Moonlight Gu manifestation after one in-game day, confirmed that Liquor Worm luring was available, and gave general final acceptance of `4faad1f`. These are the individual observations reported by the owner.

## Deferred follow-ups

- Replace the temporary spring Liquor Worm lure gizmo with physical hunting equipment.
- Replace the wild Hope Gu placeholder artwork.
- Move technical Gu identity and custody information into developer diagnostics.
- Revisit the rule reserving the last mature Hope Gu for awakening during hunting design.

## Mechanical closeout

The December 10, 2026 owner decisions apply from baseline `781cb0f`.

- Spring reserves are finite. The last reserve unit can produce a dry-shore stone. At zero reserve, stone output and Hope Gu births stop. Existing juveniles can mature under the usual capacity rules. Exhaustion imposes no extra mortality or forced migration. Awakening still consumes an available mature Hope Gu.
- Nondestructive harvesting preserves support because living patches count independently of growth or flowering. Unsuitable ground and direct habitat obstruction can reduce support. Ordinary collection and construction outside habitat impose no penalty. Qi-rich soil retains 140% agricultural fertility. Natural primeval essence recovery uses aptitude.
- Accessible springs attempt natural encounters on their saved daily schedule when a colonist is present. An opportunity can manifest one mature adult per eligible species, with at most one active wild projection of that species from the spring on its map. The last mature Hope Gu is kept for awakening. Each successful appearance debits the cohort through the existing transaction and publishes one registered wild Gu for the ordinary capture job. The existing Liquor Worm beer lure and Development Mode materialization are available. Surface Gu continue to appear through existing surface ecology.
- Instant spring searches and new ground-click search orders are removed. Historical issuance receipts keep their original trigger. The old surface job definition remains readable for active and queued jobs in existing saves.
- [Owner direction](agent/OWNER-DIRECTION.md#gu-hunting-and-spring-exhaustion) records future hunting and spring decline. This slice leaves the approved optics and artwork intact.

The closeout payload and its `.projectgu-install.json` are preserved under `tests/obj/Slice4Mechanical/Package/Mods/ProjectGU-LivingCultivation`. The package contains 134 files. All 132 assets and definitions outside the assembly directory match the prior approved package, including all 71 textures. The manifest SHA-256 is `0E630B56317D3DC0D9E25756A2389C5B5C50F0E420DA244C03D98EE232E6C551`.

### Automated verification

The full `scripts/verify.ps1` suite passed. On RimWorld `1.7.5028 rev893`, campaign `e0919c98925e4d20aada2bf08e6ddf48` passed Botanical, SpringDiversity, Awakening, SurfaceManifestation, StoneSkin, Slice3B5A, Slice0 and historical Alpha 5A checks. Botanical exercised the final stone debit, habitat recount, exhausted-spring acquisition and awakening, and fresh-process restoration of the manifestation deadline, individual IDs and cohort receipts. SpringDiversity loaded the hash-matched pre-Slice 4 Alpha 5B fixture and preserved its original reserve, clock, flora, ownership and route.

The Alpha1 rerun `c4f51b60df024d639430aa3ee64b29f0` passed acquisition, interrupted refinement and stored reload after scoping the custody assertions to the tested Gu. The Core rerun `c9678e6aded340ee930e578ca1cbb0cb` passed after the patch audit included the existing spring selection hook. Alpha5B campaign `35fea839774e4e3ca5fae4d7a528ee76` recounted support after native petal and seed harvests. Both plants survived and habitat support stayed level. The campaign also passed fresh-process reload and the historical Alpha 5A fixture. All 134 package entries matched the native test copy. The campaigns reported zero game-copy changes and zero isolation problems. The optional Slice0 owner-logistics input was unavailable, and system sleep telemetry was unavailable for timing validation.

## Foundation and profile rules

- The Southern Border clan scenario explicitly requests the authored Moon Orchid cavern. Its Hope Gu, Moonlight Gu, Liquor Worm, plant targets and prototype reserve use the established Alpha 5B values. Development Mode has separate ordinary and authored entrance tools.
- Ordinary generation samples water within 12 cells of the original entrance and uses the source tile's native biome, temperature, hilliness and rock. An ordinary wet cavern has shallow basins and patches of qi-rich soil. A dry cavern keeps its walkable rock plan. Profile eligibility uses those physical facts before deterministic weighted selection.
- The **spirit grass seep** requires surface water in the entrance's 25×25 sampling square, a mean of the tile's native minimum and maximum temperatures of at least −8 °C, and at least 12 shallow-water, 16 qi-soil and 12 roofed cells near the underground core. It targets 36 Spirit Grass patches and starts with two adult Hope Gu.
- The **rock seep** requires Small Hills or higher and at least 12 roofed cells near the core. It establishes a reserve without seeding plants or Gu. Water and qi-rich soil depend on the entrance environment, so dry hills produce a stone-floor cavern. Wet hills can qualify for both profiles, with weights of 3 for grass and 1 for rock. A site with no eligible profile records an empty claim with zero reserve. Both eligible ordinary profiles start with 100,000 reserve and 75% purity. Natural seeding includes neither Moon Orchids nor rare Liquor Worms.
- The cultivated prototype is a Development Mode authoring operation on an independently owned spring level. It requires a usable surface route, an unclaimed flowering, deliberately sown Moon Orchid on roofed qi-rich soil, and a reachable vacant 2×2 dry footprint within five cells of the plant. Its first claim grants no reserve or Gu. The orchid continues to exist as physical support.
- A level saves each new resource claim under a separate ID. Existing cohorts, receipts, reserve and production clocks follow that claim through detachment. Replacing an anchor at its recorded cell reuses its balances. An authorized level regeneration uses the saved layout seed, reattaches existing claims and skips founding flora and cohorts. A rebuilt surface entrance reuses its existing site, level and endpoint at the recorded geography and cell. Overlapping compatible plants go to the nearest spring by squared horizontal distance with a stable spring-ID tie for new springs. Two legacy anchors retain the native Thing ID tie.
- Established springs continue to save their anchor-owned cohorts and existing Scribe keys. The new rows apply to newly established claims and do not retrofit Alpha 5B spring profiles.

Profile and flora Defs support additional eligibility and stock rules. Automatic world discovery, ordinary construction, Gu introduction and breeding, specialized Earth and Water Path stock, and spring relocation remain extension points.

## Owner acceptance corrections

The owner accepted the functionality of commit `49620ed`. The grass and soil visuals have a separate rendered acceptance gate.

- Ambient Hope Gu use cached, spaced cells across the spring habitat, with suitable water and nearby banks first. Each available mature Hope Gu occupies one presentation slot up to the 14-spirit limit. The renderer checks each slot for fog and obstructions before drawing. Juvenile growth and awakening affect the count through the existing spring ledger and ecology clock.
- The authored Gu Yue profile supplies wild Moon Orchids and its starting Moonlight Gu. Legacy spring defaults no longer start those cohorts or refill orchid vacancies. Existing plants and saved Gu remain in place. A grower can sow Moon Orchids with seeds on qi-rich soil, and the existing harvest jobs still collect seeds and petals. Planting and cultivated spring founding do not add Moonlight Gu.

The correction passed `scripts/verify.ps1` and the headless `Awakening`, `Botanical`, `Core`, and `Alpha5B` profiles in campaign `ef758c69823d4db7bedb2476331246be`. The original diversity fixture assumed a temperate quicktest tile. Campaign `4638dfd55c7b4a33860d871bc21cd8fe` passed `SpringDiversity` new generation, fresh-process reload and the archived Alpha 5B save with the fixture's wet source conditions controlled. Both campaigns used identical 131-file Project GU payloads and recorded zero game-copy changes and zero isolation problems. The original archived save hash matched before and after the final run.

The exact payload is preserved locally under `tests/obj/Slice4-Acceptance-Payload/ProjectGU-LivingCultivation`. Its `ProjectGu.dll` SHA-256 is `2F7F05B0E08C5DB61651AED8C8AD49E022CE59C02C1CD6647C15849103E85839`. Native checks covered the slot count, habitat selection, and fog rejection. Rendered visual acceptance remains with the owner.

## Spirit Grass and qi-rich soil visual correction

- Spirit Grass uses original green tufts with staggered blades and cyan tips. Following owner feedback, three blade tips per tuft have stronger cool highlights for dim cavern lighting. The legacy patch Def uses the same treatment across its four existing variants.
- Qi-rich soil uses an original seamless brown earth texture with sparse muted flecks. Local vanilla Grass, Anima Grass and Soil served as visual references for the independently drawn assets.
- The authored and wet cavern layouts already use `GU_PrimevalQiRichSoil` for their soil cells. Dry caverns use stone. Water, exposed stone and natural rock keep their existing placement. Additional qi-rich cells could expand flora and sowing eligibility or satisfy a spring profile's minimum qi-soil count, so the correction uses the existing terrain footprint. Save data and fertility, density and population rules are identical to the accepted baseline.

The exact 131-file visual payload is preserved locally at `tests/obj/Slice4Visual/OwnerReview/ProjectGU-LivingCultivation`. Its `.projectgu-install.json` SHA-256 is `DC2FF0AD0721AC3F150E9B6CF64FA5EB1DD74C2F2263A958CAFDA04EDA3CC8EA`. It reuses the production assembly from the accepted baseline.

On RimWorld `1.7.5028 rev893`, `scripts/verify.ps1 -Focused` passed structural checks, game-linked compilation and managed verification. All 131 payload entries matched both the disposable installation and native campaign `973d9378f8c84ff2827b29327259a4fb`. The campaign passed SpringDiversity generation, fresh-process reload and the copied Alpha 5B save. The new and reload stages checked the soil Def across the generated habitats. All 20 owner artwork hashes matched.

The final campaign also passed rendered inspection using a known-good copied Alpha 5B save. The wider visual run on the previous palette stopped before the screenshot stage because its randomized grower had 98% harvest yield and the fixture expected full yield. The final gameplay-zoom capture shows green tufts with visible cyan tips in the dim authored cavern. The captures and logs are under `tests/obj/Slice4Visual/OwnerReview` for rendered owner acceptance.

### Spring pool and stone production

The authored spring's visible highlight follows the center of the connected main basin. The saved building, bank footprint, and awakening and lure targets stay in place. The visible water also selects the same building. The neutral-cool native light has an 11-cell radius. Its new position and falloff can change native light readings around the pool and the bank. No terrain, fertility or habitat rules change in this pass.

New stones from water-bearing caverns go to reachable dry shore cells. Rocky seeps retain dry output beside the footprint. Saved stone stacks stay in their original cells. Haulers collect new stone from the shore, and fully blocked production leaves reserve and lifetime output unchanged. The interval, batch size and native stack limit still use the existing settings.

On RimWorld 1.7.5028 rev893, `scripts/verify.ps1 -Focused` passed. Native campaign `74f2d5c643b54d34a6c10adca50431e9` passed Botanical generation and fresh-process reload, SpringDiversity generation, reload and pre-Slice 4 save, and the authored cavern render from a copied Alpha 5B save. Botanical checked the normal selector at the illuminated water, reachable dry output, stacking to 200, and zero debit with all dry outputs blocked. The first run caught an unregistered selection patch. The final run exercised the installed hook through the native selector.

The gameplay-zoom capture and exact installable payload are at `tests/obj/Slice4Pool/Review`. All 131 packaged files match the native test copy and a disposable installation. The package's `.projectgu-install.json` SHA-256 is `D59CECE4560FA52A784B904BF2ABFB5932CF9CA4FC9F3F1B0217B3BF14008AE0`. Rendered acceptance remains with the owner.

### Initial pool and tuft refinements

The pool highlight uses an original radial texture with a smooth falloff and clear water underneath. RimWorld 1.7.5028 Grass and Anima Grass both use nine mesh copies per plant, with size ranges of `0.4~0.6` and `0.3~0.45`. Spirit Grass now draws one mesh at `0.52~0.90`. Native section rendering chooses among four original 128-pixel sprites by cell. The tufts vary in blade count, height, width, lean, and cyan intensity, with staggered bases and narrower tufts that expose more soil. This uses the existing clustered grass population and incurs no per-tick rendering work. The four existing fixed shore lights and faint garden light are slightly brighter and more neutral. Their radii, the pool light, and orchid accents stay at their existing settings.

Focused structural, game-linked and managed checks passed. The first managed run tripped a timing assertion in the Aperture interface benchmark and passed on retry. Native campaign `e8f96845a3de4263aed6d23e1350eb62` passed Alpha5BVisual, Botanical, and SpringDiversity, including fresh-process reloads and a pre-Slice 4 save. The botanical test checked the original 110 plants and seven support, all four tuft variants, dry outputs and reserve conservation. The runner could not inspect system sleep events, so campaign timings are unverified.

The owner review captures and exact installable payload are under `tests/obj/Slice4Final/VariedReview`. All 134 files matched the disposable native copy and installation. The prepared manifest SHA-256 is `8237EB4DD3F3A7B6BEB10CBFB327995D76B794CF20317602ACDA05FC66DA98BC`.

### Owner-approved Spirit Grass artwork

The owner approved the four original 64-pixel Spirit Grass sprites and draw settings from `tests/obj/SpiritGrassReview/Preview-Thicker`. The approved tufts use narrow, slightly curved blades with staggered roots, uneven heights and subtle cyan tips. Native section rendering scales the tufts by growth over `0.35~0.47` and draws up to nine meshes per plant. The review folder retains the local side-by-side with native grass and the approved gameplay captures.

`scripts/verify.ps1 -Focused` passed structural checks, game-linked compilation, and managed checks. Native campaign `7d8a378129684be6bd9b05f152535967` passed Botanical and SpringDiversity, including fresh-process reloads and a pre-Slice 4 save. Botanical verified all four variants, the approved draw settings, 110 plants, seven habitat support, regrowth, dry-shore production, and blocked-output reserve conservation. The runner could not inspect system sleep events, so campaign timings are unverified.

The installable payload is preserved at `tests/obj/SpiritGrassApproved/ProjectGU-LivingCultivation`. All 134 packaged files matched the approved preview, the native test copy, and a disposable installation. The prepared `.projectgu-install.json` SHA-256 is `AFC4834EF12D92F4C8799EA927DEB716136393FA3955348904D95A1A222D2A99`.

## Owner gameplay check

Use a disposable save with Core, Harmony and Project GU. Enable Development Mode in Options and use the **Project GU** category of the debug actions menu.

1. Start **Southern Border Clan**, or use **Place authored moon orchid cavern entrance** on a clear surface home map. Select a colonist, right-click the entrance and choose **Enter underground level**. Select the spring. Expect **moon orchid cavern**, budding or mature Spirit Grass and Moon Orchids, and starting adults of three Hope Gu, two Moonlight Gu and two Liquor Worms. Check the return passage with **Use underground passage**.
2. Use **Place spirit spring cavern entrance** on a warm, flat surface settlement within 12 cells of visible water. Enter and check for the grass seep, shallow water, qi-rich soil, Spirit Grass and two adult Hope Gu before drawing stock. A separate Small Hills or higher settlement with no water within that square gives the dry rock seep, with walkable stone, a reserve, and no seeded plants or Gu. Dry flat ground provides a quick empty-profile control.
3. In the authored cavern, right-click a flowering orchid and choose **Gather moon orchid seeds**. Carry the seeds into the ordinary grass cavern. Sow a Moon Orchid in a growing zone on qi-rich soil and let it flower. Use **Establish cultivated spring** within five cells on a clear, dry, roofed 2×2 footprint. Inspect the new cultivated spring and the original grass seep. Expect separate balances, a living orchid and zero initial Gu and reserve at the cultivated spring.
4. Optional stock check in the disposable save. Select each spring and use **GU: seed secondary test cohort**. With one spring selected, use **Materialize adult Gu from selected spring** on an open nearby cell. Expect that spring's test adults to fall from two to one, with two still at the other spring. Save under a new name, quit to desktop, restart, and verify both balances, the visible flora and the return route. Use a copy if checking a pre-Slice 4 colony.

## Verification

`scripts/verify.ps1` passed structural validation, public Waylith-linked compilation and the full managed suite, including the profile-selection control and both sets of 5,760 cavern and botanical cases. The production and native verification assemblies built with zero warnings and errors. The initial authored `Alpha5B` and logistics runs stopped because the lure menu still consulted the legacy cohort field. The fix routes its menu and bait lookup through the active cohorts.

`Core`, `Alpha5B` and `Alpha5BLogistics` passed on the profile and ownership candidate in `ea94f5ce5431414e878d5908a8a743a2`. Core passed again on the production payload with level regeneration in `fb6671f411f24743b9400253c50eeb9a`. The diversity fixture's initial surface-route control tried to destroy a native indestructible passage. The corrected control despawns it in the disposable map to exercise route reconstruction.

The final `SpringDiversity` campaign `7d05b1b4207d4524a5bab2487a494ebb` passed new, fresh-process reload and the archived Alpha 5B save. It verified the authored, wet, rocky, empty and cultivated cases, separate receipts, duplicate-claim refusal, both anchor rebuilds and level regeneration using the saved reserve and clock. The legacy load matched the original site route, plant counts, cohort revisions and receipts, and reserve and production history. All three stages used a read-only game copy. The runner recorded zero game-copy changes, zero isolation problems and no normal user-data timestamp change.

## Closeout payload

The review of `008cacd` added a live-route check for cultivated founding. The native fixture checks refusal when only the saved landing cell remains, and checks exclusive allocation when both spring profiles accept the same live plant. The full managed suite passed on rerun after a timing-sensitive aperture assertion. Installer checks passed clean deployment, Alpha 5A upgrade, manifest-aware retirement and exact installation from a prepared payload.

Closeout campaign `5506bf7b2030437994bac4496b2cd4f4` passed 20 stages across `SpringDiversity`, `Core`, `IdeologyOdyssey`, `Alpha5B`, `Alpha5BLogistics`, `Botanical`, `Awakening`, and `Slice3B5A`. It preserved the original archived Alpha 5B save hash and recorded zero game-copy changes, zero isolation problems, and no normal user-data timestamp change.

The campaign used the 131-file package at `tests/obj/Install-4ef56b9183e64c10a42e72283598a653/Clean/Mods/ProjectGU-LivingCultivation`. Every prepared file matched the native copy's SHA-256. The production `ProjectGu.dll` SHA-256 is `1AD3FED14DED9C491E46F588E6CB10EB053B27985C8A8D6A6D401C24CB41DFCF` and its portable PDB SHA-256 is `D57FE1A65114DD18EF791233B3CA32E74A5730073AC952690C3C90A590ABEDA6`.

All 20 artwork provenance hashes matched. The production package contains the 12 integrated directional sprites. The eight Bronze Skin and Iron Skin archive sprites remain in `ArtInbox`.

## Continuation

Run the same profiles when changing spring selection, founding, route authorization or resource persistence. The historical stage reads a copied rev1365 Alpha 5B midpoint fixture under the runner's source hash lock. Raw saves and test output remain local.

```powershell
& scripts/verify.ps1
& scripts/verify-priority0-live.ps1 -Profile SpringDiversity,Core,Alpha5B,Alpha5BLogistics -SpringDiversityLegacySave $legacy5B -Parallel 2 -StageTimeoutSeconds 900
```

`$legacy5B` is the original `Alpha5B/Saves/alpha5b-midway.rws` from the Slice 3C campaign `089a2faf356c4a119fa41cd9c631ce37`. Its expected SHA-256 is `39388D9E4DFD01C41968F3CCCA103108137D4A09586DBB9B27524F00B372A953`. The evidence above is automated and headless.

For an exact deployment, reuse the verified prepared mod directory with `scripts/install.ps1 -PreparedPayload $prepared`. This path checks the package manifest and requires RimWorld to be closed. It deploys the saved bytes directly. The local `tests/obj/slice4-install-receipt.json` records the verified installed hashes and the backup location after deployment.
