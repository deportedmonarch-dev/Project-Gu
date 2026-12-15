# 08. Owner amendments to the content catalog

Owner acceptance of 2026-12-14 ([S33](../../../DECISIONS.md#strategy-and-process)). The catalog is accepted **as a research foundation, with these amendments**. Corrections C1–C8 are **not yet applied** to files 01–07; a targeted amendment (not a rewrite) applies them. Where this file and the catalog disagree, this file wins.

## Owner decisions

| ID | Decision |
|---|---|
| O1 | Retain all 15 initial Gu targets, organized into the coherent deliveries below. |
| O2 | Invented (`[A]`) recipes are accepted conditionally, after an economic and dependency review of each. |
| O3 | Relic Gu are initially non-craftable. |
| O4 | Man-Beast Life Burial and Blood Skull are deferred until their supporting systems are ready. |
| O5 | Reuse artwork intelligently; each species stays recognizable and passes visual acceptance ([S32](../../../DECISIONS.md#strategy-and-process)). |
| O6 | Feeding filters are derived from species definitions and cached appropriately (replaces the hardcoded `GU_FeedingPillar` list). |

## Corrections to apply

| ID | Correction | Files |
|---|---|---|
| C1 | Reconcile Moon Gu feeding quantities, intervals and economic trade-offs so they agree across files. | 01, 03, 05 |
| C2 | White Jade consumes four times Jade Skin's jade **per meal**, but only twice its **daily** amount under the cited intervals. State both. | 01, 05 |
| C3 | Nine Leaf Vitality Grass is acquired initially from scarce, justified sources. Defer unsupported self-replicating recipes and generic Vitality Leaf crafting. | 01, 03, 07 |
| C4 | Replace universal refinement-failure assumptions with method-dependent resource and Gu outcomes (Q20). | 01, 04 |
| C5 | Liquor Worm modifies essence **quality**; the consumer determines potency. Higher-rank conversion coefficients are provisional. | 01, 02, 05 |
| C6 | Audit proposed ingredients; avoid unnecessary resource frameworks. | 01, 03 |
| C7 | Preserve identity and custody through Revert, Tusita Flower and Digital Shade mechanics. | 01, 04 |
| C8 | Reconcile every `[impl]` label against the actual production source. | all |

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
