# 15. Chunk 6 content catalog

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED for owner and ChatGPT review. Planning only; nothing here authorizes implementation.**

Scope comes from the owner's Chunk 6 ratification ([MC1–MC8](../../DECISIONS.md#mortal-cultivation-chunk-6-ratification), 2026-12-14) and the final implementation decisions ([C6-D1–C6-D8, C6-H1](../../DECISIONS.md#mortal-cultivation-chunk-6-implementation-decisions), 2026-12-14). The items earlier marked "evaluate" are now decided. This catalog fulfils Gate C in the [sequence](04-CHUNKS-AND-CHUNK-6.md#42-proposed-sequence) for Chunk 6. Refinement workshop I (Chunk 8) still needs its own catalog.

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
| **Liquor Worm** (`GU_LiquorWorm`, exists, Rank 1) | In scope (**C6-D1**) | **Systemic essence-quality conversion.** A data-driven converter turns essence of one stage into the next at **4:1 volume**: "20 % of initial stage" yields "5 % of middle stage" [C·V 29]. Refined essence is "at least twice" as efficient [C·V 34]. The two qualities sit in the sea as layers that do not mix [C·V 43]. **Rank 1 only:** "useless to a Rank two or Rank three Gu Master" [C·V 44]; no Peak output. **Why cultivators value it (S27):** <br>• Faster Rank 1 nourishment when stones supply the extra volume: the shipped throughput of 10 per seated hour binds, and the model gives 1.33× to Rank 2 for a stone-supplied 44 % C-grade ([22](22-C6-BALANCE-RESULTS.md)). <br>• Stronger, cheaper Gu activation with refined essence (MC8; Moonlight Gu "far stronger" [C·V 34]). <br>• "An extremely precious Gu worm" for Rank 1 [C·V 44]. <br>**Sacrifices:** four times the essence (stones) and its wine. No flat breakthrough bonus. The shipped 1:1 conversion becomes 4:1 for future conversion only. | Wild at spirit springs; alcohol lures (Alpha 3); managed spring production (`GU_SpringProfiles`) | Converter contract (I16); stock and quality ladder | None |
| **Alcohol for Liquor Worm** | In scope (**C6-D2**) | **Green bamboo wine** is the Liquor Worm's proper food and strongest lure: 2 stones a jar, and 20 jars "support the Liquor worm for a long time" [C·V 29]. Native beer and other compatible alcohol are lesser sources. The worm drains "a cup of monkey wine" within a few breaths [C·V 44]; monkey wine is a later candidate. Feeding (`daysPerMeal`) and lure strength are set per alcohol. | Native brewing infrastructure: a recipe that **mortal colonists** can make, from an existing native crop where practical [A]; traders. Vanilla Brewing Expanded (Workshop 2186560858) is an optional compatibility and design reference, never required. | Native brewing; `GuFeeding`; `GuLureProperties` | One item sprite; a plant only if no native crop fits |
| **Relic Gu family** | In scope (**C6-D7**, all five) | Single-use. Raises the cultivator **one minor stage** within the **corresponding rank**, and is **consumed only on successful use**. A use is refused, and nothing is consumed, at the wrong rank or at Peak. Five species on one template: Green Copper (Rank 1), Red Steel (2), White Silver (3), Yellow Gold (4), Purple Crystal (5) [C? names, CR3]. The effect is not weakened; balance comes from scarcity and value. | Rare: trader stock at a high price, opportunity events, starting scenario reward. Not wild-breeding. Refinement recipes come with Chunk 8. | Custody (consumable individual Gu); rare-aid permission (MC6); stage ladder | One dormant Gu sprite tinted per rank, or five sprites if the owner prefers |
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
| **Persistent breakthrough session** (C6-D5) | In scope | The assault pauses for food, sleep and interruptions; cracks repair while it waits; the pawn resumes when able. 8–20 game hours is a balancing reference, not a limit. | Durable session (I4) | None |
| **Cultivation dangers** (C6-D8) | In scope | **Ordinary failure:** wasted essence, stones and time; nourishment kept. **Damaging failure:** from circumstances (forcing an assault while injured, under attack or after a mental break). Aperture integrity drops, and essence leaks while it is reduced; rest restores it. **Catastrophic failure:** only through specialized dangerous methods (hooks in Chunk 6). Native mental breaks and injuries interrupt. | Integrity state; hooks for methods and treatments | Crack and integrity overlays (15.3) |
| **Brewing green bamboo wine** (C6-D2) | In scope | A mortal colonist brews the wine on native brewing infrastructure; it is stored and hauled like native drink | Native brewing | None beyond the item |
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

## 15.5 Large-scale Gu husbandry (C6-H1): compatibility only

Blessed lands must eventually hold enormous collections and populations. Owner-cited canon:
- about a million low-rank Gu in Hu Immortal blessed land (Chapter 409);
- Gu population towers (548);
- blessed land ownership largely resolving mortal Gu feeding (652);
- thousands of personally held Gu, hibernation environments and Food Path (671);
- Immortal Gu feeding tied to paths and land industries (709).

Chunk 6 builds none of this. It keeps three categories distinct so the later work can be added without migration:
- **refined collections**: individual Gu with identity, allegiance and custody;
- **captured commercial inventories**: individual stored Gu held as goods, without allegiance;
- **ecological populations**: aggregate counts in the existing population records (`GuPopulationRecord`, `GuPopulationLedger`).

Feeding stays scheduled by events, never scanned per tick. Research items R8–R10 in the [immortal slice plan](18-IMMORTAL-SLICE-PLAN.md#187-bounded-research-assignments) cover batch feeding, compact storage, population accounting and representative presentation. Hibernation, preservation environments and Food Path are future content.

## 15.6 Out of Chunk 6

- New Rank 2+ Gu species, except Relic Gu.
- Recipe refinement and the Chunk 8 content catalog.
- NPC cultivators with Gu (Chunk 10).
- Ascension (I-1).
- Bone Flesh Unity, Man-Beast and aptitude-raising Gu as items (hooks only).
- Soul, Wisdom Path and mental interference systems (hooks only).
