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
- **The findings are the proposed correction scope, not authorization to implement.** Implementation waits for owner approval of the
  plan and answers to the open design questions. More ascension design feedback may still arrive and may extend this scope.

## Standing conditions on every correction (owner)

- Corrections require player-facing acceptance, not only internal state assertions.
- Preserve existing saves, Gu identities and accepted mechanics.
- Use focused regressions and rendered checks on the affected systems.
- Do not change balance merely to force an expected test outcome.
- No unrelated feature expansion or infrastructure work.

## Findings

| # | Area | Owner finding and required outcome | Status |
|---|---|---|---|
| 1 | Gu Yue cultivation manual | Implement a consumable knowledge unlock using the appropriate native research-unlock mechanism. Successful application permanently satisfies the knowledge prerequisite and consumes the manual. Provide a readable locked-research explanation. | Proposed; design question open (differs from B3/B21 reusable manuals) |
| 2 | Moon Orchid harvesting | Enable automatic harvesting through normal pawn plant work. Preserve physical petal production, underground storage and authorized surface hauling. Avoid mandatory individual plant commands. | Proposed |
| 3 | Gu Yue ecology | Investigate unauthorized Moonlight Gu and physical Hope Gu manifestation after about 24 hours. Remove test-specific or obsolete production behavior from normal gameplay. Managed Moonlight Gu propagation must require Gu Yue knowledge, research and deliberate habitat founding. Represent Hope Gu primarily through population counts and ambient sprites, preserving legitimate awakening, capture and identity conservation. | Proposed; investigation first |
| 4 | Moonblade regression | A drafted pawn with a refined, fed Moonlight Gu shows Moonblade as available in the aperture interface but has no Moonblade combat command. Reproduce and correct in ordinary gameplay. | Proposed; reproduce first |
| 5 | Immortal aperture interface | Preserve aperture inspection and Gu management after successful ascension. Show retained Gu, allegiance, nourishment, compatible techniques, immortal essence and blessed land access. Reuse the existing interface where practical. Do not restore obsolete mortal cultivation mechanics to immortals. | Proposed |
| 6 | Blessed land daylight | Investigate the persistently dark interior reported in owner testing. Verify actual rendered daylight at appropriate internal times, including after save/reload. | Proposed; investigation first |
| 7 | Autonomous cultivation reservations | The owner log has 116 reservation failures for Caio's `GU_NourishAperture` job from `JobGiver_GuCultivate`. Correct destination eligibility and repeated invalid job issuance. Test blocked, occupied and competing cultivation destinations. | Proposed |
| 8 | Investigations | Determine whether mixed Rank 1 and higher-rank essence is expected or a test fixture artifact. Verify breakthrough and ability expenditure eligibility. Determine whether Pitou's extreme-risk success was legitimate under the approved instability model. Do not change balance to force the expected outcome. | Investigation only unless a defect is found |
