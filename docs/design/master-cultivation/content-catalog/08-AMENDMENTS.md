# 08. Owner amendments to the content catalog

Owner acceptance of 2026-12-14 ([S33](../../../DECISIONS.md#strategy-and-process)). The catalog is accepted **as a research foundation, with these amendments**. Corrections C1–C8 have been **applied as targeted edits** across files `00`–`07` (see `Applied` ledger below). Where this file and the catalog disagree, this file wins.

## Owner decisions

| ID | Decision |
|---|---|
| O1 | Retain all 15 initial Gu targets, organized into the coherent deliveries below. |
| O2 | Invented (`[A]`) recipes are accepted conditionally, after an economic and dependency review of each. |
| O3 | Relic Gu are initially non-craftable. |
| O4 | Man-Beast Life Burial and Blood Skull are deferred until their supporting systems are ready. |
| O5 | Reuse artwork intelligently; each species stays recognizable and passes visual acceptance ([S32](../../../DECISIONS.md#strategy-and-process)). |
| O6 | Feeding filters are derived from species definitions and cached appropriately (replaces the hardcoded `GU_FeedingPillar` list). |

## Corrections applied (C1–C8)

| ID | Correction | Target Files | Applied (Files & Sections) |
|---|---|---|---|
| C1 | Reconcile Moon Gu feeding quantities, intervals and economic trade-offs so they agree across files. | 01, 03, 05 | **Applied:** `01 §3.1, §4.2, §4.3`; `03 §1.1`; `05 §1.1, §1.3` — identical 5-row Moon Gu schedule (`4` → `5` [`Moonscar`] / `6` [`Moonglow`] → `9` petals/d, `Blood Moon` `0` petals; 5 claims updated). |
| C2 | White Jade consumes four times Jade Skin's jade **per meal**, but only twice its **daily** amount under the cited intervals. State both. | 01, 05 | **Applied:** `01 §4.6` (Diet & S27 Costs); `05 §1.1` — states `4× per meal` (`8 vs 2 liang`) and `2× per day` (`8/20d = 0.4/d vs 2/10d = 0.2/d`; 3 claims updated). |
| C3 | Nine Leaf Vitality Grass is acquired initially from scarce, justified sources. Defer unsupported self-replicating recipes and generic Vitality Leaf crafting. | 01, 03, 07 | **Applied:** `01 §3, §4.8, §4.9`; `03 §3` (#19); `07 §3` (`W2-2`); `00 §3` — restricted initial `Nine Leaf` to vaults/trade/inheritance and marked self-replication & `Healroot → Vitality Leaf` fallback `[A-deferred]`/`[R]` (6 claims updated). |
| C4 | Replace universal refinement-failure assumptions with method-dependent resource and Gu outcomes (Q20). | 01, 04 | **Applied:** `01 §2.2, §4.1–§4.2, §4.4–§4.5, §4.7–§4.15`; `04 §3`; `00 §3` — per-method failure table (Personal, Immersion, Station/Batch, Environmental/Sacrificial, Will, Reverse) + `Q9` applicable-refinement Vital Gu boundary (14 claims updated). |
| C5 | Liquor Worm modifies essence **quality**; the consumer determines potency. Higher-rank conversion coefficients are provisional. | 01, 02, 05 | **Applied:** `01 §4.7`; `02 §1–§2, §4`; `04 §1.2`; `05 §1.1–§1.2, §2.2` — states quality-only conversion, consumer-determined potency, and marks R2–R4 conversion ratios & R2+ potency multipliers `[A-provisional]`/`[R]` (11 claims updated). |
| C6 | Audit proposed ingredients; avoid unnecessary resource frameworks. | 01, 03 | **Applied:** `01 §4.1, §4.8, §4.10–§4.15`; `02 §6`; `03 §2, §4–§5`; `05 §1.1, §2.1`; `07 §1` (`W0-1`) — removed/replaced non-Core & ungrounded ingredients (`Glowstone`, `Glowpod/RawFungus`, `Clean Water`, `Fish`, `Ink/Paper`, `Bronze/Iron Ore`, `Primeval Stone Dust`, `Earth Treasury Flower`) and justified kept new resources (19 claims updated; see removal list below). |
| C7 | Preserve identity and custody through Revert, Tusita Flower and Digital Shade mechanics. | 01, 04 | **Applied:** `01 §4.11, §4.14, §4.15, §5`; `04 §2` (#2, #8); `05 §1.1` — defined `Revert` 1→2 `GuRecord` retirement/minting & operator custody, `Tusita Flower` isolated `ThingOwner` (`IM7` no allegiance transfer), and `Digital Shade` `IGuAccessPolicy` read-only borrowing (8 claims updated). |
| C8 | Reconcile every `[impl]` label against the actual production source. | all | **Applied:** `02 §4` (5 Relic Gu `C6-D7` planned); `03 §2` (#9 `GU_GuSpecies.xml` comment note), `03 §3–§4, §6` (`vanilla RimWorld` for `Healroot`, `Cloth`, `Jade`, `Steel`, `Brewery`); `05 §1.1` (`Liquor Worm` wine comment note) (12 claims updated). |

### C6 Removals and Replacements Ledger

- **Removed / replaced in `01` & `03` (replaced with existing RimWorld Core or Project GU items):**
  - `Glowstone` (`01 §4.1`) → `Steel` + `Jade` (`[A]`).
  - `Glowpod / RawFungus / 0.1 primeval stone dust` (`01 §4.1`, `05 §1.1`) → `GU_MoonOrchidPetals` / `Jade` (`[A]`).
  - `Clean Water` (`01 §4.8, §4.12, §4.13`, `05 §1.1`, `07 §1`) → unroofed daylight/rain or river/`GU_SpiritSpring` proximity + `Beer` / `RawRice` / `GU_SpiritGrass` / `RawBerries` / `MedicineHerbal` (`Healroot`).
  - `Odyssey Fish` from Core Chunk 8 `Water Shield` / `Sky Canopy` (`01 §4.12, §4.13`, `03 §5 #40`, `05 §1.1`) → spring/river proximity + `Beer` / `RawRice` / `GU_SpiritGrass` (preserving `D1` Core-only smoke test; #40 kept strictly for future `Stealth Scales` / `Odyssey` blessed lands).
  - `Ink / Paper` & `Glowpod / Insect` (`01 §4.14`, `05 §1.1`) → `Cloth` / `WoodLog` / `GU_MoonOrchidPetals` + `Jade` (`[A]`).
  - `Earth Treasury / Earth Treasury Flower` in Chunk 8 recipes (`01 §4.10, §4.11`) → `GU_SpiritGrass` (`[impl]`).
  - `Primeval Stone Dust` (`01 §4.15`, `05 §1.1`) → `GU_PrimevalStone` / `Natural Stone Chunks` (`[impl]`).
  - `Bronze Ore` & `Iron Ore` (`02 §6 #58–#59`, `03 §4 #28`) → `Steel` + `Gold` (`vanilla RimWorld`).
  - `Rootless Water` (`03 §4 #29`) & `Odyssey Fish` (`03 §5 #40`) → detached from Chunk 8 `Water Shield Gu`; retained solely for future regional/blessed-land tiers (`[C·V 127, 490, 829]`).
- **Retained new Chunk 8 resources (each backed by a verified consumer):**
  - `Green Bamboo Wine` (`GU_LiquorWorm` `[impl]` / `[C·V 29]`; `Spear Bamboo` justified as its brewing crop `[A]`, deferrable to `Brewery + RawRice/WoodLog`), `4 Wines` (`Redberry`, `Golden Honey`, `Bitter Shell`, `White Grains` — all required by `Four Flavors Liquor Worm` `[C·V 121]`), `Dried Ginseng` (`Earth Communication Ear Grass` `[C·V 128]`), `Wild Boar King Tusk` (`White Jade Gu` `+20%` `[C·V 99]`), `Eyeball Jade` (`Jade Skin` / `White Jade` cave drop `[C·V 100]`), plus future Chunk 10+ `Seven Spices` (`Seven Fragrances Liquor Worm` `[C·V 326]`).

Already corrected on acceptance: the Chapter 4 benchmark summary, the chapter-source bookkeeping (157, 405) and the `GU_CaptureWildGu` Def name (see [SOURCES](SOURCES.md#review-corrections-claude-2026-12-14)).

## Chunk 8 delivery direction

Coherent implementation groups, **not** mandatory sequential gates. Gate C implementation authorization remains separate.

| Group | Content |
|---|---|
| Foundation | Recipe knowledge, refinement sessions, Vital Gu protection (Q9), feeding infrastructure (O6) |
| Delivery I: refinement and advancement | Little Light, Moonglow, Scar Rock, Moonscar, Jade Skin, White Jade |
| Delivery II: cultivation economy | Four Flavors Liquor Worm, Nine Leaf Vitality Grass, Vitality Leaf (C3 applies) |
| Delivery III: extended capabilities | Water Shield, Sky Canopy, Digital Shade, Revert, Tusita Flower, Earth Communication Ear Grass |

High-value follow-up candidates: Wine Sack Flower, Rice Pouch Grass, Heavenly Essence Treasure Lotus, Primeval Elder, Yellow Camel Longhorn Beetle, Blood Moon, Earth Treasury Flower, Moon Raiment.
