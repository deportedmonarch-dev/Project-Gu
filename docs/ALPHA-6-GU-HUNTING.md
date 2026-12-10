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

These values describe the later deployment behavior. The equipment slice is limited to research, the workbench, the physical lure, the recipe and the data definition. Keep the temporary Liquor Worm spring lure until its physical replacement is operational in Slice 5A-2. Preserve the current species roster and accepted spirit spring behavior.

Before equipment acceptance, check research availability and recipe gating, exact ingredient consumption and output through a native bill, ordinary storage, stacking and hauling, and persistence after a fresh-process reload. Regress existing Gu acquisition, awakening and spring behavior. Equipment data needs no periodic scanning. Preserve the verified installable payload and manifest.

## Approved direction for later slices

- Basic lures are low-tech and fully consumable. Higher-tier lures are reusable. Some species may require more advanced acquisition technology. Ordinary lures attract compatible Gu and encourage them to linger. Specialized traps physically restrain Gu.
- Local attraction draws from existing eligible populations and creates no additional individuals. A future advanced or border-compatible lure may probabilistically introduce at most one external Gu into the local hidden population without generating neighboring maps or simulating their populations. External attraction may fail or bring an alternative arrival such as an ordinary bear, a wild man or one vagrant mortal. Reuse native wildlife and quest behavior where practical.
- Individually designated lure positions and hunting zones use shared deployment mechanics. Zones support active lure quotas, a minimum undeployed reserve, automatic replacement, one-time deployment and pausing. Assigned hunters autonomously capture suitable Gu within their capabilities. Generic scouting should resemble native wandering or exploration.
- Project GU owns the hunting mechanics. Society Core governs institutional assignments, budgets, permissions and autonomous priorities. Preserve ecological conservation, individual identity and settled attraction outcomes across save/load. Persist the outcome of the deployment-cycle roll so repeated checks and reloads cannot reroll it.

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
