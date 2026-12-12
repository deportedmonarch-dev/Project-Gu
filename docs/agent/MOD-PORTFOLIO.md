# Mod research portfolio

Maintained record of third-party mods considered for Project GU. **Historical grade** is the owner-considered assessment from before FR-01; it is kept for reference, not as a conclusion. **Disposition** is current per the [FR-01 review](../reviews/FR-01-FOUNDATION-REVIEW.md#e-mod-research-portfolio-revised) and the owner decisions [D2 and D4](../DECISIONS.md#dependencies-and-compatibility).

Nothing here is a dependency. The only runtime dependency is Harmony. A candidate is researched only when its trigger arrives.

**Identity:**
- **Verified:** a source URL or Workshop ID was confirmed on 2026-12-11.
- **Unverified:** the identity was not confirmed. Do not guess. Ask the owner for the original link.

## Spatial and world infrastructure

| Mod | Historical grade | Identity | Disposition | Trigger |
|---|---|---|---|---|
| Seamless Pockets | S+ / 98 | **Unverified.** Closest public match is the discontinued "Pocket Dimensions". | **Priority engineering reference for immortal environments.** Investigate its pocket-map persistence, entry/exit and unload/restore lessons in the [feasibility gate](../IMMORTAL-FEASIBILITY-GATE.md). | Feasibility gate (Track B). Owner to supply the link. |
| Custom Base Framework | S / 96 | Workshop 3813689040. 1.6/1.7, needs Harmony, no source link, licence not stated. | Research later: NPC clan and sect base generation. | Regional faction milestone |
| Location Matters | S / 95 | Workshop 3840582600 (Cockylida). 1.7, permissive licence statement, no source link. | Research later: geography-based raids and faction strength match the owner's direction. | Regional diplomacy and warfare design |
| World Map in Motion | A− / 86 | Unverified | Archive | — |
| Endless Horizon | B+ / 80 | Unverified | Archive | — |
| No More Waterwalking | B+ / 77 | Unverified | Archive | — |
| RimWorld: Waves | B / 73 | Unverified | Archive | — |

## Society, economy and autonomy

| Mod | Historical grade | Identity | Disposition | Trigger |
|---|---|---|---|---|
| Society Core | — | Owner's own framework, local (`Society-Core-1.7-stable`). Stage G verified on 1.7.5028; Stage H deferred. | Separate cooperating mod with domain contracts. Society owns ownership and authorization policy; Project GU owns custody ([C1](../DECISIONS.md#society-boundary)). | Society milestone |
| RimMarket | S / 94 | Workshop 3817820660 (BenFD). 1.6/1.7, no source link. | Research later: caravan stalls as a model for auctions. | Economy and auction design |
| Vehicles at Work | A+ / 91 | Unverified | Defer | After identity is confirmed |
| Work for Hire | A+ / 90 | Unverified (possibly confused with "Hire Labor") | Defer | After identity is confirmed |
| Research Commission | A− / 83 | Unverified | Defer | After identity is confirmed |
| Progression: Education | — | [GitHub fernyrepos/Progression-Education](https://github.com/fernyrepos/Progression-Education). **No licence.** Needs Harmony, VEF and Biotech. About.xml lists 1.7 but the only content folder is `1.6/`. | **Declined as a foundational dependency. Strong optional integration candidate** for classrooms and teaching. Project GU owns attainment data. Its model stores each tier as a trait and has no practice-based gain. | Academy milestone, if its classroom UX is wanted |
| RimWar | — | Workshop 2222935097 (Torann). 1.2–1.6, HugsLib; 1.7 unverified. | Reference only, for off-map war lessons | Regional warfare design |
| Rimesis | — | Unverified | Archive | — |
| Progression: Worlds | — | fernyrepos (starting-planet pack) | Archive. Not relevant to world simulation despite the earlier owner note. | — |

## Combat, anatomy and presentation

| Mod | Historical grade | Identity | Disposition | Trigger |
|---|---|---|---|---|
| Combat Motion and Parry | A+ / 93 | Unverified. Similar: Vanilla Melee Modes 3675337268, Parry Galore 3245416354. | Compatibility target, not a dependency | Combat presentation pass |
| More Shader Visuals | A+ / 92 | Workshop 3835938747. 1.7, no source link. | Compatibility target | Presentation pass |
| Ink Combat | A− / 85 | Unverified | Compatibility target | Combat presentation pass |
| Stylish Dialogs | A− / 82 | Unverified | Compatibility target | UI pass |
| Expressive Appendages | B+ / 79 | Unverified | Compatibility target | Variant-human work |
| Kindred: Visceral Anatomy | — | Workshop 3813009890; audited locally (`RimWorld-Mod-Research`) | Parked. Encyclopedia lessons were already absorbed into the ability review. | Owner-authorized only |

## Ecology and miscellaneous

| Mod | Historical grade | Identity | Disposition | Trigger |
|---|---|---|---|---|
| Vanilla Ranching Expanded | S / 95 | [GitHub Vanilla-Expanded/VanillaRanchingExpanded](https://github.com/Vanilla-Expanded/VanillaRanchingExpanded). 1.7, **no licence**, needs VEF. | Architectural reference only. Its trough is a storage building with a refill job and finds its pen by lookup. Project GU should prefer registered native facility links. | Done |
| Vanilla Expanded Framework | — | [GitHub Vanilla-Expanded/VanillaExpandedFramework](https://github.com/Vanilla-Expanded/VanillaExpandedFramework). 1.0–1.7, **CC BY-NC-ND 4.0** (no derivatives), about 1,572 C# files. | **Declined as a foundational dependency.** Acceptable as an optional compatibility target. Revisit only if an adopted mod forces it. | — |
| Weathering | B+ / 78 | Unverified | Archive | — |
| Quiet Wonders | B / 74 | Unverified | Archive | — |
| Pawn Chronicles: Personal Epics | C− / 55 | Unverified | Archive | — |
| Living Society | — | Workshop 3827476997; audited locally (`Living-Society-Research`) | Reference only. Its engineering encyclopedia informs Society Core. | Done |

## Rules

- Before adopting any candidate, verify its licence, 1.7 support, dependency chain and tick and patch footprint against the [performance budgets](../reviews/FR-01-FOUNDATION-REVIEW.md#performance-boundaries-r).
- Never copy code from unlicensed or no-derivatives sources.
- Record new findings here, not in chat.
