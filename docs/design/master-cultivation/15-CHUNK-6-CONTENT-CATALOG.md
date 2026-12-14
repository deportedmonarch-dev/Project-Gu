# 15. Chunk 6 content catalog

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED for owner and ChatGPT review. Planning only; nothing here authorizes implementation.**

Scope comes from the owner's Chunk 6 ratification ([MC1–MC8](../../DECISIONS.md#mortal-cultivation-chunk-6-ratification), 2026-12-14). This catalog fulfils Gate C in the [sequence](04-CHUNKS-AND-CHUNK-6.md#42-proposed-sequence) for Chunk 6. Refinement workshop I (Chunk 8) still needs its own catalog.

**Labels:**
- [C] canon; [C·V n] checked against a translation of Chapter *n* ([09 §9.8](09-BALANCE-MODEL.md#98-q3-circumstance-driven-breakthroughs)); [C?] unverified; [I] interpretation; [A] gameplay adaptation.
- **In scope:** ratified in MC1.
- **Evaluate:** MC1 asks for evaluation; owner decides.
- **Later:** a hook only in Chunk 6; the content comes in a later chunk.

## 15.1 Cultivation aids

Each aid keeps its own effect (MC2). None becomes a generic experience bonus.

| Aid | Status | Effect | Acquisition | Dependencies | Artwork |
|---|---|---|---|---|---|
| **Primeval stone** (`GU_PrimevalStone`, exists) | In scope | Absorbed physically, which takes time and consumes the stone: ordinary recovery, assisted wall nourishment, and, with enough proficiency, sustained supply during a breakthrough (MC4). Yield and absorption rate scale with aptitude [A]. | Spirit springs (exist); trade; opportunities | Absorption job; permissions, budgets, treasury reserve; essence stock | None new. An absorption effect can reuse a native fleck tinted to the essence colour. |
| **Liquor Worm** (`GU_LiquorWorm`, exists, Rank 1) | In scope (generalization); breakthrough effect **evaluate** | Today it refines current-stage essence into the next quality, **Rank 1 only** (`TryUpgradeEssence`). Chunk 6 must generalize it to every rank and stage, or it stops working at Rank 2; this is compatibility, not a scope increase. Canon says a Liquor Worm–type Gu "helps to break the barrier" [C·V 91], but the mechanism is unknown (CR50). Today it cannot refine Peak essence. | Wild at spirit springs; beer lure (Alpha 3); managed spring production (`GU_SpringProfiles`) | Generalized stock and quality ladder | None for the generalization |
| **Alcohol for Liquor Worm** | **Evaluate** | Liquor Worm drinks wine; beer is today's poor substitute (Alpha 5A feeding data). A **green bamboo wine** item would be its proper food and a better lure [C? lore note in the species Def]. | Native brewing chain: a recipe at the fermenting barrel or a brewing bench, from a crop or a bamboo-like plant [A] | Native brewing; feeding data (`daysPerMeal`) | One item sprite; a plant only if a new crop is added (prefer an existing native crop) |
| **Relic Gu family** | In scope (initial family) | A single-use Gu that raises the cultivator one minor stage within its own rank, in place of the Upper→Peak or another stage's wall [C?, CR3]. Proposed: Green Copper (Rank 1), Red Steel (2), White Silver (3), Yellow Gold (4) and Purple Crystal (5) Relic Gu as five species sharing one template. The effect is final only after CR3. | Rare: trader stock, opportunity events, starting scenario reward. Not wild-breeding. Refinement recipes come with Chunk 8. | Custody (consumable individual Gu); rare-aid permission (MC6); stage ladder | One dormant Gu sprite, tinted per rank from `GuApertureRankDef` colours, or five sprites if the owner prefers distinct art |
| **Bone Flesh Unity Gu** | Later (hook only) | A partner's essence is converted into the cultivator's during a breakthrough [C·V 273]. Model: +30 burst, +3 per hour. | Unique paired Gu; refinement needs a special pair [C? per wiki; not used] | Hook: an **assistance source** in the breakthrough planner | None in Chunk 6 |
| **Man-Beast Life Burial Gu** | Later (hook only) | Specialized for Rank 2→3; impure black-red essence; permanent aptitude loss and wall pollution [C·V 148, 152]. | Grim recipe involving a human victim and an enslaved beast [C·V 148]. Needs an owner content policy before it is designed. | Hooks: **specialized method** and **aptitude modification** | None in Chunk 6 |
| **Aptitude-raising Gu** | Later (hook only) | Raises the aptitude percentage [C·V 91, 273] | Rare | Hook: **aptitude modification** API | None in Chunk 6 |
| **Four Flavors Liquor Worm** | Later | Advanced Liquor Worm [C?]; candidate answer to CR50 | Refinement (Chunk 8): a fusion with four wines [C?] | Recipe refinement | Later |

## 15.2 Cultivation activities and places

| Item | Status | Description | Dependencies | Artwork |
|---|---|---|---|---|
| **Wall nourishment** (exists, `GU_NourishAperture`) | In scope (generalized) | Seated work spending essence on the walls, now for every rank and stage | Ladder | None |
| **Stone absorption** | In scope | A short job at a seat or spot, consuming stones from a stack the pawn may use | Stones, permissions | Reuses native effects |
| **Major breakthrough** | In scope | A visible, interruptible assault session: the pawn sits, essence visibly drains, and cracks spread across the wall in the aperture view. It ends in success (new wall, rank colour change, letter) or failure (message, exhaustion). | Ladder, stones, integrity | See 15.3 |
| **Breakthrough preparation** | In scope | Preparation comes from existing native things, not new buildings: an enclosed room (sealed chamber), provisions (food carried or needs met first), protectors (colonists nearby, no hostiles), stones in the stack, and permitted aids. These set the session length and the concentration-lapse chance [A]. | Native rooms and needs | None |
| **Cultivation mat** | Optional; propose only if playtests need a place marker | A simple furniture spot that marks where a pawn cultivates and breaks through | None | One furniture sprite |

## 15.3 Presentation (observable gameplay)

| Item | Status | Description | Artwork |
|---|---|---|---|
| **Aperture tab, Ranks 2–5** | In scope | `GuApertureRankDef` already names the Rank 2–5 essence colours; only Rank 1 has art. | **16 textures**: base, sea mask, wall mask and highlights for each of Ranks 2–5, matched to the accepted Rank 1 set |
| **Wall cracks and integrity** | In scope | Temporary breakthrough damage shown as cracks on the wall layer; lasting integrity damage shown differently (scars or dimming) [A] | 2–3 overlay masks shared by all ranks |
| **Essence selection gizmo** (B31) | In scope | A native psyfocus-style bar with quality segments and a choice of which quality to spend or preserve (MC3) | None; swatches come from the Def colours |
| **Breakthrough effects in the world** | In scope | A rank-coloured aura or glow while assaulting; a burst on success | Prefer native flecks tinted by code; one custom fleck at most |
| **Cultivate time assignment** | In scope | A schedule colour in the native timetable (PA-7) | None |
| **Health and inspection** | In scope | Aperture integrity as a hediff stage with a clear explanation | None |

Art production would use the accepted vanilla-art skill V2 pipeline. That needs a separately authorized worker; no worker is mobilized by this plan.

## 15.4 Rules data (no new content, but new fields)

| Data | Status | Purpose |
|---|---|---|
| Wall requirements per rank and stage | In scope | Replace the Rank 1 constants with data: Rank 1 walls ×4 and *k* = 3.5 under the accelerated preset ([14](14-Q3-BREAKTHROUGH-RESULTS.md)) |
| Breakthrough values per rank | In scope | Wall integrity, crack recovery, potency thresholds ([09 §9.8](09-BALANCE-MODEL.md#98-q3-circumstance-driven-breakthroughs)) |
| Pacing presets | In scope | Accelerated (default), canon-inspired and custom multipliers on minor-stage walls |
| Gu activation requirements | In scope | Per species and per ability: minimum essence quality, quantity, will resistance and proficiency, with quality-based cost efficiency (MC8). Fill in for the existing species: Hope, Moonlight, Liquor Worm, Black and White Boar, Stone Skin. |
| Gu control or pressure | Data field only | Per-species requirement; empty by default. No universal pressure penalty (MC2, MC5, CR51). |

## 15.5 Out of Chunk 6

- New Rank 2+ Gu species, except Relic Gu.
- Recipe refinement and the Chunk 8 content catalog.
- NPC cultivators with Gu (Chunk 10).
- Ascension (I-1).
- Bone Flesh Unity, Man-Beast and aptitude-raising Gu as items (hooks only).
- Soul, Wisdom Path and mental interference systems (hooks only).
