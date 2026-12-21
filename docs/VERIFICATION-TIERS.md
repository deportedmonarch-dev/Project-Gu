# Risk-tiered verification

Owner-approved policy ([S7](DECISIONS.md#strategy-and-process)), effective 2026-12-12. Match verification to the risk of the change. AGENTS.md rules still apply: say what actually ran, never invent results, use disposable copies, keep logs outside Git.

**Choosing a tier.** Classify by the highest-risk file touched. Changing a Scribe key, custody transition, registry transaction, lifecycle patch or migration is always T3 or higher. When unsure, pick the higher tier and say why.

| Tier | Typical change | Required verification |
|---|---|---|
| **T1, presentation** | Artwork, text, translations, Def labels and descriptions, UI layout with no gameplay effect | `scripts/verify.ps1` structural checks and build. One rendered native screenshot or visual check of the affected asset or screen. No campaign. |
| **T2, ordinary gameplay** | New content on existing frameworks (Gu, plants, recipes, research, buildings, jobs), balance, WorkGivers | T1, plus the managed suite and **one focused native profile** covering the new behaviour, including one save/reload of that profile. Run regression profiles only for the systems actually touched. |
| **T3, custody, persistence, architecture** | Registry and custody transactions, Scribe shape, migration, lifecycle and Harmony patches, ecology accounting, underground or site ownership | T2, plus regression profiles for every affected system, **fresh-process reload**, and historical or upgrade saves when the save shape changes. Use an independent review for high-risk designs. |
| **T4, systemic simulation and scale** | Multi-day ecology, sustenance timing, production cycles, off-map settlement, performance budgets, many maps or environments | T3 where applicable, plus targeted long-running native tests and measured tick and allocation budgets. Run them only when the question needs them. |

## Payload integrity (unchanged)

The `scripts/verify-install.ps1 -PreparedPayload … -NativeStagingPath …` receipt, SHA-256 manifest and "ship the DLL that passed native verification" rule apply to **owner-acceptance candidates and releases**. They are not required for every development iteration.

## Bundling

- **Content chunks:** verify the bundle once at the tier of its riskiest item, not once per item.
- **Patches:** usually T1 or T2.
- **Owner acceptance:** may cover a whole chunk.

## Reusable fixtures

- Prefer a seeded, regenerable **mid-game fixture save** (clan, spring level, a few refined and dormant Gu, a hunting zone) over replaying setup in every profile. Regenerate it whenever the save shape changes, and keep it outside Git with its SHA-256 recorded.
- Short bounded fixtures with time advancement cover most behaviour. Reserve long native runs for T4.
- **Deterministic cultivation eligibility (CM1-7).** A native check that measures what an eligible cultivator does must first make the pawn eligible. It does not rely on the generated pawn's random health. Call `EnsureCultivationEligible(pawn, aperture, context)` (`tests/ProjectGu.LiveVerification/LiveCultivationEligibility.cs`) after setting the schedule and before the measurement.
  - It clears only what the engine's medical-rest test counts: tendable conditions, tended injuries that are healing, illnesses the pawn isn't yet immune to, and scheduled surgery. It also undrafts the pawn and fills food and rest.
  - It records any condition it found in `priority0-result.txt`, then asserts that the pawn has no interruption and can cultivate.
  - The gameplay interruption rules, the assertions and the tick budgets stay unchanged.
  - Checks that test the interruptions themselves create the condition explicitly instead.
- The TPS measurement harness on `feature/m0-tps-harness` (not merged) is the candidate tool for T4 tick budgets. See the [consolidation audit](agent/CONSOLIDATION-AND-TRACKS.md).

## Work type changes and existing saves

RimWorld stores each pawn's work priorities by position in `WorkTypeDef` index order. Loading only pads or trims the end of that list. Adding, removing or reordering a `WorkTypeDef` therefore shifts the saved priorities of every later work type, including those from mods loaded after Project GU. The 5B `GU_Cultivation` upgrade found this: Cultivate inherited Underground Hauling's old value.

Treat any such change as T3. Verify existing-save priority preservation with:

- a generated upgrade fixture that gives later work types distinctive priorities, including a later-mod stand-in such as the test mod's `GU_FixtureLaterModWork`;
- a genuine save written by the previous build under the canonical mod list;
- a fresh-process reload of the migrated save to show nothing shifts twice.

Correct a known insertion inside the one-time migration only. Do not attempt a general priority serialization layer. The single exception is the owner-approved one-shot layout repair of [PA-4](DECISIONS.md#pawn-activity-architecture): a game-level layout record and a name-keyed restoration on a detected layout change, under its own bounded T3 assignment and cases V1–V14. It does not authorize replacing RimWorld work-priority serialization. Until it is implemented, the rules below apply. Simultaneous mod-list changes in the same upgrade, such as enabling or removing DLCs or other work-type mods, cannot be distinguished from the insertion and are unsupported.
