# Alpha 6 Gu Hunting and Acquisition

## Slice 5A-1 equipment scope

Basic Gu Hunting research gates the alcohol-soaked lure recipe at a primitive Gu Hunting Workbench. Use native crafting bills and ordinary item storage, stacking, hauling and trading. The recipe takes 5 cloth and 1 beer. A data-backed lure definition should let future species and equipment tiers use the same framework. Both mortals and Gu Masters can use the basic lure. Preserve silver alongside primeval stones.

| Provisional basic lure parameter | Value |
| --- | --- |
| Scent radius | 10 cells |
| Active duration | 60,000 ticks |
| Attraction probability | 50% once per deployment cycle |
| Successful Gu lingering duration | 60,000 ticks |
| Consumption | Entire lure |

Slice 5A-1 delivered the research, workbench, physical lure, recipe and deployment data. Slice 5A-2 applies the values above to each deployed lure.

The equipment verification covers research and recipe gating, exact consumption and output through a native bill, ordinary storage, stacking and hauling, and persistence after a fresh-process reload. It also covers existing Gu acquisition, awakening and spring behavior.

### Owner acceptance of Slice 5A-1

The owner confirmed all six gameplay checks passed and accepted Slice 5A-1 at baseline `faf5a40455f0e3e3773a8be096604f1e761f9913` in the Slice 5A-2 handoff on 2026-12-10. The automated equipment verification is recorded separately below.

## Slice 5A-2 physical deployment and attraction

After Basic Gu Hunting, use **Architect → Orders → Deploy Gu lure** to mark one cell. A colonist assigned to Hauling reserves the cell and one reachable, unforbidden alcohol-soaked lure. The pawn carries it in the native carry tracker and sets it out at the marked cell. The active lure retains the exact single item. Completing the job removes the designation. Native Cancel withdraws a pending order. Both mortals and Gu Masters can do the work.

The active lure has one attraction opportunity at 30,000 ticks. Its saved identity and deployment tick determine the roll. A spent lure stays in place until its 60,000-tick expiration. Selection shows the active radius, and inspection shows whether an opportunity remains and when the lure expires. A successful draw consumes the whole lure and leaves an independently saved lingering target at the deployment cell for 60,000 ticks.

Compatible species are declared on the lure Def. A reachable compatible wild Gu within the radius has priority and keeps its identity. Hidden attraction uses the registry's source transaction, with a receipt linking the exact lure, source and cohort debit. A spring needs its anchor within range, a reachable open manifestation cell within both the lure radius and six cells of the spring, and an eligible mature adult. An already manifested Gu of the same species from that spring limits additional emergence. Surface attraction uses established local cohorts and suitable ground within range. Exhausted springs can still supply eligible adults. Attraction issues at most one claim per deployment, and a Gu under a valid lingering claim is unavailable to another lure.

Lingering Gu use native movement when they stray from the site. They can move, flee and be captured. Lingering suspends ordinary surface return through the saved deadline. Pending legacy spring-luring jobs retain their original driver, bait and receipt semantics across load. The spring inspector directs new acquisition to the physical lure order.

Each map maintains a transient due queue rebuilt from its deployed objects. Each active position adds one queued event at a time and each map services up to eight due events per tick. Attraction checks nearby cells and eligible sources only when that opportunity is due. Scent is a small native fleck on the visible map.

### Slice 5A-2 automated verification

The managed suite and game-linked build passed. The native Hunting profile on RimWorld 1.7.5028 rev893 exercised the research gate, native recipe, exact stack split, forbidden and blocked placement, competing orders, cancellation, mortal and Gu Master deployment, and production lure parameters. Fresh processes loaded the saves immediately before and after attraction. The fixture verified one settled hidden draw from overlapping lures, existing Gu attraction under the original identity, a failed roll followed by expiration, an empty source, capture during lingering, ordinary surface return after lingering, and a pending legacy order that spent one beer and debited one adult after reload. A deliberately interrupted surface materialization preserved the stock, the lure and the registry.

An additional run on the same package roofed every eligible surface cell within range. Even with a guaranteed successful roll and a compatible cohort, unsuitable habitat left the population and lure intact. Rendered native inspection checks covered the active radius, spent status and the lingering Gu's countdown.

Awakening, Spring Diversity, Botanical, Encounter Return and Slice 0 passed on a separate native campaign using the same gameplay implementation before the final inspection and selection refinements. Slice 0's historical Alpha 5A and owner-logistics inputs were unavailable in this checkout. The Hunting fixture saved and reloaded the legacy job with its shipped driver and save shape.

The exact tested installable package, SHA-256 manifest, native logs and rendered inspection images are retained locally under `local-references/gu-hunting-slice-5a2/`. The package requires the normal Project GU RimWorld 1.7 and Harmony setup.

### Owner acceptance corrections at baseline 8c9b5e8

On 2026-12-10 the owner confirmed the implemented hunting mechanics worked as intended and accepted Slice 5A-2 subject to deployment cancellation, lure recovery and relocation, and the workbench wood color correction.

Pending deployment markers are selectable. Use the marker's **Cancel** command or **Architect → Orders → Cancel**. Withdrawing the designation removes the marker and uses native job cleanup to release queued or active reservations and return carried stock to the map. Existing saves with pending cell orders get a selection marker on load. Society Core can later withdraw the same designation without owning the pawn job or the lure.

**Uninstall** assigns native Construction work to pack a deployed lure. Pawns can haul the package to a stockpile and use **Install** to set it out again. **Reinstall at…** combines packing, carrying and placement into a native relocation job. Packing preserves the same lure, bait and attraction outcome. The package emits no scent and stores the remaining active lifetime. The original attraction deadline continues to run while packed. If that deadline passes in storage or in transit, the lure resumes as spent and can still use its remaining active lifetime. A resolved opportunity stays resolved. Consumed or expired lures cannot be recovered. The single-lure package keeps its saved state through storage and cannot merge with fresh lure stock.

The workbench uses a baked wood palette sampled against the native wooden hand tailoring bench and 2 × 2 wooden table in the same Waylith map. This keeps fixed 40-wood construction and supports existing benches with no saved stuff material. Both variants retain their tabletop props, directional geometry and alpha. The two lure PNGs are unchanged.

The corrections were exercised on RimWorld 1.7.5028 rev893. The native fixture covers selection and cancellation before pickup, queued and active job cleanup, exact stock conservation, direct relocation before the original attraction deadline, stockpile hauling, packed state across fresh-process reload, and installation of spent and overdue lures. It verifies one debit at the original opportunity and no debit or recovery at expiration. Focused structural, managed and game-linked checks also passed.

Under `local-references/alpha6-5a2-acceptance/`, `ProjectGU-LivingCultivation/` contains the exact staged payload and its 151-file SHA-256 install manifest. The `acceptance/`, `acceptance-legacy/` and `review-acceptance/` folders retain logs and rendered screenshots. The day and torchlight comparison columns show the native tailoring bench, native wooden table, corrected variant A and corrected variant B. The render log retains a stale Epic Vulkan overlay diagnostic that the fixture excludes from its game error assertion.

### Final owner acceptance of Slice 5A-2

On 2026-12-10, in the Slice 5A-3 handoff, the owner accepted all Slice 5A-2 corrections at `e0d4e83856ecc82482bcbb4e3e077c939439a0dc`. This closes owner review of the deployment cancellation, physical lure recovery and relocation, and wood palette changes. The automated evidence remains in the preceding sections.

## Slice 5A-3 hunting zones and tending

After Basic Gu Hunting, use **Architect → Zone → Hunting zone**. Draw or expand the selected zone with the native designation. Use the standard zone name, shrink and delete controls. The zone inspector shows its lure type, its deployed and ordered count, its target and reserve, and the current deployment mode.

- **Lure target** counts physical and pending lures at cells inside the zone, including manual orders and relocated lures. The zone authorizes at most 32 positions. Existing lures continue their normal lifecycle after quota reductions, boundary changes and zone deletion. **Lure** selects the bait used in new orders.
- **Lure reserve** is the number of accessible, unforbidden units of that lure type protected from automated jobs. The highest reserve configured on the map for a type applies to all zones and individually tended positions using that type. An explicitly paused zone still contributes its configured reserve. Manual orders retain their own stock and reservation behavior.
- **Automatic replacement** fills empty slots as lures are consumed, expire or leave the zone. **One-time deployment** authorizes a finite batch when selected. Each issued order spends one authorization. **Renew deployment** starts a new batch based on current vacancies. **Pause deployment** suspends issuance while outstanding hauling orders can finish.
- Native **Cancel** withdraws the order, interrupts its hauling job and leaves its automatic quota slot dormant. **Renew deployment** clears that suppression. Quota reductions, lure-type changes and zone edits withdraw excess or invalid zone-managed orders. Use **Replace lure** on an individual pending or deployed manual lure to tend that spot. Cancel a pending replacement or use **Architect → Orders → Stop tending lure** to remove the policy. Packing a lure ends the policy for its original individual spot.

Planning uses terrain, visible springs and worker access. It samples positions throughout the zone and gives preference to separation from existing and pending lures. It never consults cohort stock, attraction rolls or hidden Gu identities. Haulers use the existing pickup and placement job. Packed lures keep their existing bait, outcome and deadlines. A zone can count a reinstalled lure within its boundary.

See [Hunting planner technical notes](ALPHA-6-HUNTING-PLANNER.md) for request ownership, save behavior and verification.

### Owner acceptance of Slice 5A-3

The owner accepted Slice 5A-3 at baseline `409a218` after directly observing native hunting zone creation, configuration controls and autonomous lure deployment during Society Core testing. The other checks retain their automated evidence. The owner withdrew the reported pickup defect after the pawn successfully picked up the Gu.

## Slice 5A-4 scouting and autonomous capture

After Basic Gu Hunting research, enable **Gu Hunting** for individual colonists in the native **Work** tab. It starts disabled. Hunting runs during **Work** and **Anything** schedule slots and competes through native work priorities and interruption rules. Unchecking the work type withdraws active autonomous work. The job requires Moving and Manipulation and is available to mortals and Gu Masters. Lure deployment remains Hauling work.

An assigned hunter checks the visible area within six cells for eligible targets. If there is no eligible target, the hunter may walk to a reachable, revealed natural cell and spend 300 ticks looking around there. Search destinations come from the local terrain and can be used without a zone or lure. The search reads physical projections and records legitimate nearby observations through the existing ecology discovery mechanism. Ecology and lure attraction retain their existing responsibility for revealing and manifesting Gu.

Rank 1 **White Boar Gu** and **Liquor Worm** are the provisional basic targets. A species must explicitly enable basic capture. A hunter uses the existing physical capture job, native exclusive reservation and revision-checked dormancy transaction. Active pursuit respects forbidden targets and allowed areas. An autonomous pursuit ends within 1,200 ticks. Reserving a target starts a shared 3,600-tick automatic retry interval on that exact wild individual. This interval persists across saves. Player-ordered captures retain their existing eligibility and feedback.

Capture leaves the same unrefined individual in a dormant Thing on valid nearby ground. Native Hauling can move it to accepting storage when available. Personal pickup continues to use the existing inventory custody transaction. `WorkGiver_GuHunter.CanHunt(Pawn)` reports whether a pawn with native assignment currently meets the mechanical requirements. The planner makes physical work offers under the existing Project GU map and custody rules.

The existing map planner tracks whether any wild projections are present through native spawn and despawn events. On a native work probe it examines at most 12 wild candidates within six cells and makes at most three capture reachability requests. It can sample up to 12 scout cells within 24 cells on each axis and make at most three scout reachability requests. Each pawn normally waits 180 ticks between probes and at least 1,200 ticks between scout offers. A successful physical observation can open the next probe early. Native jobs handle their own movement and pursuit paths. Planner counters record offers, attempts, captures, candidate and terrain checks, and the planner's reachability requests.

### Verification and owner review

The native fixture on RimWorld 1.7.5028 rev893 restored the same scout job, pursuit and native recovery haul in three fresh processes. It exercised opt-in and withdrawal, Sleep scheduling, scouting without lures, fog and allowed-area exclusions, competition for a single native reservation, natural capture by a mortal, lure capture by a Gu Master, bounded pursuit, unavailable storage, ordinary hauling and personal pickup by a hauling-disabled pawn. The workload included a naturally manifested White Boar Gu, a Liquor Worm drawn by a physical lure, an unreachable target, an unsupported target and higher-priority hauling. The attraction fixture controls the roll for repeatability. The existing Hunting profile exercises the shipped attraction rules.

Ten native regression profiles passed on the prepared payload. They covered Hunting, HuntingZones, DormantHauling, SurfaceManifestation, EncounterReturn, RegionalEcology, SpringDiversity, Awakening, Botanical and Slice0.

The passing headless Hunters profile measured three assigned hunters and four fixture targets over 2,400 ticks. It recorded one scout offer, two capture offers, two attempts, two captures, three candidate checks, four planner reachability requests, three native path requests and two scout samples. Whole-engine tick time was 0.742 ms median and 2.318 ms at p95. These measurements describe this fixture. The runner could not verify whether system sleep affected campaign timing.

The focused managed Aperture compositor assertion passed at 0.781 ms incremental versus 1.153 ms full composition at median, with zero incremental allocations over 400 frames. A separate broad managed invocation failed the same timing assertion at 0.786 ms incremental versus 0.530 ms full composition. The compositor received no gameplay or rendering changes in this slice.

The local `local-references/alpha6-5a4/ProjectGU-LivingCultivation/` payload contains the tested assembly and `.projectgu-install.json`. The 152-file disposable install matched the native staging files by SHA-256 without building. The receipt is `local-references/alpha6-5a4/disposable-install.log`. The native Work tab and active scouting screenshots are under `local-references/alpha6-5a4/review/`.

With RimWorld closed, install the reviewed payload from the repository root using the prepared-payload mode.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\install.ps1 -PreparedPayload .\local-references\alpha6-5a4\ProjectGU-LivingCultivation
```

## Slice 5A-4a scouting routes

The owner observed that hunters scouted autonomously and could return to other responsibilities. The original job stopped at one observation point. A scout now walks up to four waypoints in one native work assignment, with a short pause at each. The route ends after at most 2,400 ticks, so a long terrain detour may leave later waypoints unreached. Waypoint samples stay within 32 cells on either axis of the start and within 24 cells on either axis of the current position. An unavailable waypoint ends the assignment when the bounded search finds no alternative.

The first and third waypoints prefer nearby deployed lure surroundings or hunting-zone cells. A zone can guide scouts with lure replacement paused. A map-local index updates when zone cells change or lures spawn or despawn. A search samples local index blocks and falls back to revealed natural terrain. The second and fourth waypoints use general wilderness sampling. Each waypoint search tries at most three native reachability queries.

A moving scout examines the visible six-cell radius every 120 ticks and checks again on reaching a waypoint. It uses the same capture eligibility as an idle hunter. Finding an eligible Gu records an ordinary encounter observation and gives the native work evaluator an immediate opportunity to take the existing capture job. Higher-priority work can take precedence. The scout also asks the native evaluator to check for higher-priority jobs every 240 ticks. The route, its current waypoint and the observation schedule survive save/load.

The basic allowlist still contains White Boar Gu and Liquor Worm. Black Boar Gu and Stone Skin Gu were excluded because the initial slice opted in two proven targets. Black Boar Gu uses the same speed, mandibles, and flightless evasion as White Boar Gu. It is the strongest candidate for a later owner-approved expansion. Stone Skin Gu also evades and is slower, with the same base mandible damage. Its rocky habitat and value as a 200-primeval-stone defensive Gu make autonomous harvesting a separate balance decision. Keep it player-directed until an owner review of capture behavior and acquisition rate in rocky terrain. Neither species is excluded on evidence of exceptional combat danger in its present wild form.

On RimWorld 1.7.5028 rev893, the Hunters fixture reached two wilderness waypoints in one assignment over 844 ticks, walking 51.2 cells with two planner reachability requests and two native path requests. A fresh process restored the route. The fixture placed an already manifested White Boar Gu near a reachable, zone-guided waypoint. The scout discovered it at route tick 2,250, with one candidate check, two planner reachability requests and two native path requests during the measured post-load segment. The pursuit held the only claim, survived another fresh load, and the hunter later hauled the same dormant Gu. A separate case verified that higher-priority hauling interrupts an active zone route.

The workload ran for 2,400 ticks across three hunters and four targets, including a lured Liquor Worm and an unreachable target. It recorded two scout offers, two capture attempts, two captures, eight candidate checks, 13 planner reachability requests and seven native path requests. Hunting, HuntingZones, SurfaceManifestation, and the focused managed hunting assertions passed on the same game payload. These measurements describe the fixture.

The prepared Slice 5A-4a payload and its SHA-256 manifest are under `local-references/alpha6-5a4a/ProjectGU-LivingCultivation/`. With RimWorld closed, install this payload from the repository root.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\install.ps1 -PreparedPayload .\local-references\alpha6-5a4a\ProjectGU-LivingCultivation
```

## Approved direction for later slices

- Basic lures are low-tech and fully consumable. Higher-tier lures are reusable. Some species may require more advanced acquisition technology. Ordinary lures attract compatible Gu and encourage them to linger. Specialized traps physically restrain Gu.
- Local attraction draws from existing eligible populations and creates no additional individuals. A future advanced or border-compatible lure may probabilistically introduce at most one external Gu into the local hidden population without generating neighboring maps or simulating their populations. External attraction may fail or bring an alternative arrival such as an ordinary bear, a wild man or one vagrant mortal. Reuse native wildlife and quest behavior where practical.
- Project GU owns the hunting mechanics. Society Core governs institutional assignments, budgets, permissions and autonomous priorities. Preserve ecological conservation, individual identity and settled attraction outcomes across save/load. Persist the outcome of the deployment-cycle roll so repeated checks and reloads cannot reroll it.
- New Gu species and artificial propagation remain deferred.

## Native visual reference study

The reference pass used the installed RimWorld 1.7.5028 rev893 Core, Ideology, Odyssey and Biotech assets and their `GraphicData` definitions. The local sheets, exact archive paths and extracted sprite files are under `local-references/gu-hunting-visual-study/`. The sheets compare native draw sizes at 28 pixels per cell, preserve original texture proportions in the enlarged views, and show the engine's directional fallbacks. The terrain panels approximate gameplay scale using flat backgrounds. Material tint masks, shadows and map lighting affect the final appearance in game.

| Asset | Primary native reference | Secondary references | Suggested production starting point |
| --- | --- | --- | --- |
| Gu Hunting Workbench | Core hand tailoring bench for the long rectangular slab, simple supports and small tool grouping | Core butcher table for a legible hand tool, unstyled 1 × 2 table for construction, stonecutter and sculptor tables for spacing, and the drug lab for alcohol-container shape | Use the hand tailoring bench scale as the comparison target. Its 3 × 1 footprint draws at 3.5 × 1.5 cells. The base textures are 224 × 96 px for north and south, and 96 × 224 px for east. Use a mirrored west view if the props read correctly when flipped. |
| Alcohol-soaked lure | Pemmican for a compact, slightly irregular organic silhouette | Cloth and bedroll for broad fabric folds, plainleather for edge treatment, herbal medicine for reduced-size readability, and beer for the optional tabletop bottle. Project GU's separate primeval stone artwork is a secondary reference for broad color faces. | Start at 64 × 64 px per sprite and a draw size of 0.85 × 0.85 cells. Compare a single and an overlapping stack on light and dark ground. The native pemmican texture uses 64 × 64 px at a 1 × 1 draw size. Herbal and industrial medicine use the same texture dimensions at 0.85 × 0.85. |

Keep the workbench visibly primitive. Group scissors beside the cloth and coarse rope and leave usable tabletop space. Add a single bottle or a few primeval stones only if the group still reads at normal zoom. A flat tabletop color, a darker edge and simple legs are enough to convey wood construction. The clean table sprite has substantial transparent padding, so use its visible tabletop as the reference for form.

For the lure, round the silhouette beyond the flatter pemmican outline. Use a couple of broad fabric shapes and one clearly readable band of rope. Indicate saturation with a restrained cloth value shift if it helps the sprite read. The current `GU_PrimevalStone` Def uses a warm tint on the native silver stack sprites. The separate `Textures/ProjectGU/PrimevalStone.png` serves as a visual reference.

## Approved artwork and equipment implementation

The owner approved workbench A and B and lure A and B as visual variants of their respective objects. Both workbench variants use a small single cloth piece and slightly protruding, squared tabletop supports based on the native hand tailoring bench. The two lure silhouettes carry over from the approved artwork. The workbench retains its 3 × 1 footprint and 3.5 × 1.5-cell draw size. Both lure sprites draw at 0.85 × 0.85 cells. The artwork sources, comparison sheets and map captures are local under `local-references/gu-hunting-candidates/`.

Each object has one gameplay ThingDef. Waylith's native `Graphic_Random` groups workbench sprites by their common filename prefix and resolves each instance's variant from its saved thing ID. Each bench variant supplies all four facings. Lure stacks show the surviving thing's artwork. A split creates a new thing ID and can show the other variant. The production menu and stockpile filter use a representative A icon.

The Cultivation research tab lists Basic Gu Hunting for 200 research points. Finishing it unlocks the 40-wood workbench and its Crafting bill. The bill uses 300 work units to turn five cloth and one beer into one lure. The lure stacks to 75, appears under Manufactured in stockpile filters, and is accepted by native traders that buy special utility items. The data for later deployment lives on the lure ThingDef as a `GuLureProperties` extension.

Native verification on RimWorld 1.7.5028 rev893 covered research and bill gating, exact ingredient consumption, native stockpile delivery, cross-variant stacking, trader eligibility and fresh-process reload of the research, bill, object IDs and all variant textures. The corrected bench artwork was rendered in all four facings beside the native hand tailoring bench in daylight and torchlight. The local payload manifest records the staged Defs, assembly and PNG hashes.

Deferred visual convention for future lure artwork: use light brown damp patches for alcohol, muted green for vegetation-based attractants, and red for wine or blood. Additional lure variants and broader lure family visuals are also deferred.
