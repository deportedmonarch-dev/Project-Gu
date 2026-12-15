# 00. Project GU Master Cultivation Content Catalog (Gate C)

**Status: accepted; owner amendments O1–O6 & C1–C8 applied ([08-AMENDMENTS](08-AMENDMENTS.md)).**

Planning document for **Q40 (Expanded A, [S29](../../../DECISIONS.md#strategy-and-process))**: Gate C before Refinement Workshop I (Chunk 8). **Research and documentation only; no code, Defs, textures, or implementation are authorized here.**

---

## 1. Index

| File | Scope |
|---|---|
| [00-README.md](00-README.md) | Index, research method, label key, summary of findings, open questions for the owner |
| [01-CHUNK8-REFINEMENT.md](01-CHUNK8-REFINEMENT.md) | **15 fully specified Chunk 8 Gu** with `11 §7` + `S27` fields, recipes, ingredients, failure rules, and system links |
| [02-GU-CANDIDATES.md](02-GU-CANDIDATES.md) | **102 named Rank 1–5 Gu** (`6` `[impl]` + `15` Chunk 8 + `81` additional candidates) across 16+ paths and roles |
| [03-RESOURCES-PRODUCTION.md](03-RESOURCES-PRODUCTION.md) | **47 resources, plants, beasts, and industrial buildings/processes** bridging Chunk 6/8 to blessed-land economies |
| [04-ADVANCEMENT-AND-METHODS.md](04-ADVANCEMENT-AND-METHODS.md) | **Gu advancement families**, **8 refinement/acquisition methods**, and failure/vital-Gu protection semantics |
| [05-FEEDING-ECONOMY-MATRIX.md](05-FEEDING-ECONOMY-MATRIX.md) | **Feeding supply chains, economic dependencies, chokepoints, and feedback loops** |
| [06-ART-REQUIREMENTS.md](06-ART-REQUIREMENTS.md) | **Artwork audit** against `Textures/ProjectGU/` (reusable assets, code tints, lean Chunk 8 new sprite list) |
| [07-RECOMMENDATIONS.md](07-RECOMMENDATIONS.md) | **Wave 0–3 implementation recommendations** tied to interfaces `I1`–`I18` and existing systems |
| [08-AMENDMENTS.md](08-AMENDMENTS.md) | **Owner amendments (S33): decisions O1–O6, corrections C1–C8 (applied), C6 removal list, Chunk 8 delivery groups. Takes precedence over 01–07.** |
| [SOURCES.md](SOURCES.md) | **54 directly verified chapters (all ≤ 838)** with URLs, secondary discovery sources, and time log |

---

## 2. Method & Label Key

### Verification Method & Spoiler Boundary
1. **Internal baseline first:** Inspected `Defs/`, `Source/ProjectGu/Domain/GuRefinement*.cs`, `Textures/ProjectGU/`, `DECISIONS.md`, and master cultivation docs `04`, `07`, `09`, `11`, `15`, `16`, `19`, and `20`.
2. **Discovery then direct verification:** Web search / wiki summaries were used **only** to locate candidate chapter numbers. Every canon fact marked `[C·V n]` was verified directly by reading the chapter text (Chapters `4`–`838` on `roliascan.com`).
3. **Strict Chapter 838 boundary:** No chapter after `838` was opened or used (including Refinement Path Convention rounds after Ch. 838 and later refinement-style terminology). Dream realms and Fate Gu are omitted.
4. **No invented canon recipes:** A recipe is marked `[C·V n]` only if Chapter *n* states its ingredients. Where canon omits ingredients, proposed Chunk 8 recipes are explicitly tagged `[A]`.

### Labels
- **`[C·V n]`:** Verified directly in *Reverend Insanity* Chapter *n* (`n ≤ 838`).
- **`[C?]`:** Reported in secondary sources or prior docs, not directly chapter-verified.
- **`[I]`:** Reasonable interpretation grounded in verified canon.
- **`[A]`:** Gameplay adaptation for RimWorld 1.7 / Project GU.
- **`[R]`:** Unresolved; further canon research needed.
- **`[impl]`:** Already implemented in Project GU (`Defs/`, `Source/ProjectGu/`, `Textures/ProjectGU/`).

---

## 3. Summary of Findings

1. **Chunk 8 forms a tight 15-Gu economic & tactical expansion (`01`):** Starting directly from the 5 playable `[impl]` Rank 1 Gu (`Moonlight`, `Liquor Worm`, `Stone Skin`, `Black Boar`, `White Boar`), Chunk 8 adds dual-branch Rank 2 Moon specialization (`Moonglow` vs `Moonscar`), Rank 2 essence conversion (`Four Flavors Liquor Worm` via sequential vessel-immersion + 4 wines), Rank 1→2→3 defense (`Jade Skin → White Jade → Sky Canopy`), medical/economic production (`Nine Leaf Vitality Grass → Vitality Leaf`), surgical reconnaissance (`Earth Communication Ear Grass` + non-perishable `Dried Ginseng`), caravan storage (`Tusita Flower`), borrowable recipe archives (`Digital Shade Gu` for `I17`), and reverse refinement (`Revert Gu` for `CR15`).
2. **Every path creates concrete resource tradeoffs (`03`, `05`):**
   - *Moonlight lineage* burns **rapidly spoiling Moon Orchid petals** (`[C·V 156]`), making `GU_FeedingPillar` preservation essential until Rank 3 **Blood Moon Gu** pivots to wild blood (`[C·V 157]`).
   - *White Boar → White Jade* lets a cultivator keep permanent bodily strength while **dropping pork upkeep for 20-day Jade** (`[C·V 100]`), and turns wild boar hunting into a `+20%` fusion tusk catalyst (`[C·V 99]`).
   - *Liquor Worm → Four Flavors* turns native colony brewing (`C6-D2`) and regional scarcity (`Bitter Shell Wine` `[C·V 105, 111]`) into Rank 2 progression speed (`I16`).
   - *Nine Leaf Vitality Grass* enters initially only from scarce sources (clan vaults `[C·V 106]`, rare trade/auctions, inheritance/quests; `self-replication & generic leaf crafting [A-deferred]/[R]`, `C3`), converting ambient sunlight/water + spare Rank 2 essence into `50`-stone healing consumables (`[C·V 106]`).
3. **`GU_FeedingPillar` filter is the main Wave 0 blocker (`S16`):** `Defs/ThingDefs/GU_FeedingFurniture.xml` hardcodes 8 ThingDefs; deriving allowed feeds from `GuSpeciesDef.feeding` unblocks every new Chunk 8 diet cleanly (`07`).
4. **High art reuse keeps Chunk 8 lean (`06`):** Recolouring `StoneSkinGu` (flat oval series `[C·V 62]`), `Moonblade` FX, `LiquorWorm` FX, and `WillEnforcement` FX reduces Chunk 8's required new art to **~14–16 sprites** (or ~18–26 without tint reuse).
5. **Key canon questions resolved (`07-CANON-RESEARCH.md`):**
   - `CR8` (vital Gu protection, `Q9`): during failed **applicable** refinement, a living cultivator's vital Gu **retains persistent `GuRecord` identity** and survives injured (`~3d` recovery `[C·V 106]`) with meaningful backlash, rather than blanket immunity outside refinement (`C4`). Failure penalties for stones/materials/ingredients depend on the refinement method (`Q20`, `04 §3`).
   - `CR12` (recipe transmission): `Digital Shade Gu` (`[C·V 156]`), `East Window Gu` (`[C·V 490]`), jade plates, and manuals/steles (`[C·V 548]`).
   - `CR14–CR16` (fusion, reverse refinement, failures): verified across Ch. `99, 105, 106, 113, 121, 155, 156, 157, 326, 831`.
   - `CR49` (Ch. 19): directly read (`ch19` covers Gu refinement counterattack, vital-Gu definition, and rank-mismatch hazard).
   - `CR50` (Rank 2–4 converters): `Four Flavors (2)`, `Seven Fragrances (3)`, `Nine Eyes (4)` verified (`[C·V 121, 326]`).
   - `CR57` (large-scale husbandry): `ch409, 548, 652, 671, 707, 709` directly verified (hibernation, Gu towers, `490` ecological food chains, Stone Nest pipelines).

---

## 4. Open Questions for the Owner

1. **Chunk 8 Scope Size:** Confirm shipping all **15 Gu** in Chunk 8 (`01`), or splitting into Wave 1 (`6` Gu: `Little Light`, `Moonglow`, `Scar Rock`, `Moonscar`, `Jade Skin`, `White Jade`) and Wave 2 (`9` Gu: `Four Flavors`, `Nine Leaf Vitality Grass`, `Vitality Leaf`, `Earth Comm. Ear Grass`, `Tusita Flower`, `Water Shield`, `Sky Canopy`, `Digital Shade`, `Revert`) if Chunk 8 runs strictly parallel to I-1.
2. **Approval of `[A]` Recipes (`01`):** Nine Chunk 8 Gu (`Little Light`, `Scar Rock`, `Jade Skin`, `Nine Leaf Vitality Grass`, `Earth Comm. Ear Grass`, `Tusita Flower`, `Water Shield`, `Digital Shade`, `Revert`) lack ingredient lists in Chapters ≤ 838 and use clearly marked `[A]` recipes. Confirm or adjust these ingredients before Def authoring.
3. **Relic Gu Craftability (`C6-D7`):** Confirm keeping all 5 Relic Gu non-craftable in Chunk 8 (trader/event scarcity only) to preserve Chunk 6 balance.
4. **Content Policy Gate (`15 §15.1`):** `Man-Beast Life Burial Gu` (`[C·V 152]`) and `Blood Skull Gu` (`[C·V 197]`) remain excluded from Chunk 8 pending explicit owner policy.
5. **Lean Art Plan (`06`):** Confirm code-tinted reuse (`StoneSkinGu`, `Moonblade`, `LiquorWorm`, `1` tintable wine bottle, `1` tintable `Digital Shade Gu`) to keep Chunk 8 art to ~14–16 sprites.
6. **`S16` Feeding Pillar Follow-Up:** Confirm fixing the hardcoded Feeding Pillar ThingDef filter (`S16` item 1) as Wave 0 (`07`).
