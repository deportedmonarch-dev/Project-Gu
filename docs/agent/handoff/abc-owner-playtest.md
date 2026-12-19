# A + B + C owner playtest record

## Baseline

- **Verified technical baseline:** candidate `abc-8cc2da9`.
  - Branch `integration/abc-playable`: gameplay at merge 6a6b9ac, test and docs commits through c1b9ca2.
  - ProjectGu.dll `21578E6D78614ED56DC63072C55A7279F05B5FBDCCAAD24F0724232A2D0B2F24`.
  - Receipts: `~/.projectgu/candidates/abc-8cc2da9/` (RECEIPT.md, INSTALL-RECEIPT.md, OWNER-TEST.md).
- **Installed** in the real Mods folder on 2026-12-19, with owner authorization.
  - Backup of the previous mod and saves: `~/.projectgu/backups/pre-abc-8cc2da9-20261219`.
  - Do not modify, rebuild or replace the installed candidate without owner direction.

## Status (2026-12-19, findings received)

- **Owner gameplay acceptance of abc-8cc2da9: WITHHELD pending corrections.**
- **abc-8cc2da9 remains the verified technical baseline and stays installed.** Do not modify, rebuild or replace it.
- **The owner played the build in-game.**
  - Saves written 03:03–03:33 CT: `Autosave-5`, `Autosave-1` and `Economy test faction.rws`.
  - These are the owner's private saves: never commit them; copy them only to a disposable location.
- **Written findings received 2026-12-19:** the owner's eight-point directive, recorded below.
- **Correction batch AUTHORIZED 2026-12-19 (ABC-10).** Ascension redesign deferred (ABC-9, design file 27); the interim I-1b ascension
  is kept unchanged in this batch.

## Standing conditions on every correction (owner)

- Corrections require player-facing acceptance, not only internal state assertions.
- Preserve existing saves, Gu identities and accepted mechanics.
- Use focused regressions and rendered checks on the affected systems.
- Do not change balance merely to force an expected test outcome.
- No unrelated feature expansion or infrastructure work.

## Findings

| # | Area | Owner finding and required outcome | Status |
|---|---|---|---|
| 1 | Gu Yue cultivation manual | Implement a consumable knowledge unlock using the appropriate native research-unlock mechanism. Successful application permanently satisfies the knowledge prerequisite and consumes the manual. Provide a readable locked-research explanation. | Approved in principle; ABC-1 |
| 2 | Moon Orchid harvesting | Enable automatic harvesting through normal pawn plant work. Preserve physical petal production, underground storage and authorized surface hauling. Avoid mandatory individual plant commands. | Proposed |
| 3 | Gu Yue ecology | Investigate unauthorized Moonlight Gu and physical Hope Gu manifestation after about 24 hours. Remove test-specific or obsolete production behavior from normal gameplay. Managed Moonlight Gu propagation must require Gu Yue knowledge, research and deliberate habitat founding. Represent Hope Gu primarily through population counts and ambient sprites, preserving legitimate awakening, capture and identity conservation. | Proposed; investigation first |
| 4 | Moonblade regression | A drafted pawn with a refined, fed Moonlight Gu shows Moonblade as available in the aperture interface but has no Moonblade combat command. Reproduce and correct in ordinary gameplay. | Proposed; reproduce first |
| 5 | Immortal aperture interface | Preserve aperture inspection and Gu management after successful ascension. Show retained Gu, allegiance, nourishment, compatible techniques, immortal essence and blessed land access. Reuse the existing interface where practical. Do not restore obsolete mortal cultivation mechanics to immortals. | Proposed |
| 6 | Blessed land daylight | Investigate the persistently dark interior reported in owner testing. Verify actual rendered daylight at appropriate internal times, including after save/reload. | Proposed; investigation first |
| 7 | Autonomous cultivation reservations | The owner log has 116 reservation failures for Caio's `GU_NourishAperture` job from `JobGiver_GuCultivate`. Correct destination eligibility and repeated invalid job issuance. Test blocked, occupied and competing cultivation destinations. | Proposed |
| 8 | Investigations | Determine whether mixed Rank 1 and higher-rank essence is expected or a test fixture artifact. Verify breakthrough and ability expenditure eligibility. Determine whether Pitou's extreme-risk success was legitimate under the approved instability model. Do not change balance to force the expected outcome. | Investigation only unless a defect is found |

## Owner decisions 2026-12-19

Recorded in the [decision register](../../DECISIONS.md) as ABC-1 to ABC-8 (corrections) and S39/S40 (standing principles).

- **ABC-1 (Q1, amended; binding):** the Gu Yue ancestral manual is an actual native Royalty techprint with ancestral artwork and naming: vanilla application job, consumption, techprint count and research tree presentation; no custom equivalent, tracker or lock interface; supersedes B3/B19/B21 manuals; research still separately required; completed research preserved; report non-Royalty limitations before any fallback.
- **ABC-2 (Q2):** managed habitat founding needs completed Gu Yue research and two existing Moonlight Gu; keep existing individuals and legitimate habitats; no grandfathering of unauthorized production; unmanaged Gu stay capturable and usable for founding.
- **ABC-3 (Q3):** existing physical Hope Gu stay until captured, consumed or naturally removed; no inappropriate automatic manifestation going forward; counts and ambient sprites; no duplicate population credits.
- **ABC-4 (Q4):** immortal aperture is a full management interface (inspection, feeding, lawful custody transfers, techniques, immortal essence, blessed land); ordinary refinement under valid rules; immortal Gu refinement deferred; mortal cultivation and primeval essence controls removed; no invented essence conversion; escalate unresolved expenditure or refinement rules.
- **ABC-5:** Moon Orchid automatic harvesting reuses the native plant framework.
- **ABC-6:** risk-based verification; rendered evidence for player-facing corrections; focused native save/load tests for persistent state.
- **ABC-7:** direct Claude development; plan approved in principle; wait for ascension feedback before implementing.
- **ABC-8:** Royalty stays optional. Without Royalty, Gu Yue research is ordinary research; legacy manuals kept, no config or load errors from missing generated Defs. Techprint distribution uses a Project GU-specific faction category only (no vanilla factions); the scenario supplies the manual; future distribution not implemented now. Verify with and without Royalty.
- **S39 GVS / S40 PMB:** gameplay visibility and player management burden are standing acceptance criteria.

## Owner ascension feedback 2026-12-19

The current ascension is too quick, visually unimpressive, mechanically shallow and insufficiently consequential. The owner requested a proposal (not yet authorized) for an ascension presentation and pacing slice that preserves the verified I-1b persistence architecture, three-Qi model and two-phase state machine, covering:

1. Explicit selection of the ascension location.
2. Meaningful preparation and phase durations.
3. Visually distinct aperture shattering.
4. An unmistakable point-of-no-return event.
5. Visible representation of three-Qi convergence.
6. Readable instability and disruption feedback.
7. Distinct success, failure and catastrophe effects.
8. Validation of outcome probabilities across risk bands.
9. Functional immortal aperture management after success (see ABC-4).

Constraints: reuse native animations, postures, effects, flecks, sounds and interactions where practical; ascension recognizable from the normal colony camera, not only menus or progress bars; no mandatory balancing minigame; no tribulations, Dao marks, environmental Qi depletion or advanced immortal systems in this slice; exact durations, effects and balance changes go to the owner for approval before implementation; S39 (GVS) and S40 (PMB) are binding acceptance criteria.

**Outcome (2026-12-19):** the owner deferred the comprehensive ascension redesign (ABC-9). Long-term requirements: [design file 27](../../design/master-cultivation/27-ASCENSION-LONG-TERM-REQUIREMENTS.md). The correction batch is authorized (ABC-10).
