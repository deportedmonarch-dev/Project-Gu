# Project GU — owner decision register

This is the maintained index of owner decisions. Add one row per decision and link to the source record. Labels:
- **APPROVED**: owner decision.
- **DEFERRED**: decision postponed to a named point.
- **PROPOSED**: reviewer or agent detail, not an owner decision.
- **OPEN**: balancing or design question still unresolved.
- **SUPERSEDED**: replaced by a later decision.

Older decisions remain in their slice records and [owner direction](agent/OWNER-DIRECTION.md). This register does not restate them all; it records decisions made from FR-01 onward and the key standing policies.

Source for FR-01 rows: [FR-01 review](reviews/FR-01-FOUNDATION-REVIEW.md), ratified by the owner on 2026-12-12 after independent ChatGPT and Gemini examination.

## Strategy and process

| ID | Status | Decision |
|---|---|---|
| S1 | APPROVED 2026-12-12 | Complete FR-01a (documentation and branch audit) and the minimal FR-01b reinforcement before Alpha 6 Slice 5B. |
| S2 | APPROVED 2026-12-12 | Project GU moves from foundation-oriented to gameplay-oriented development:<br>- New infrastructure needs an identifiable gameplay consumer.<br>- Extend verified systems before building frameworks.<br>- Reuse native and DLC functionality.<br>- Bundle related content.<br>- Measure progress by playable capabilities.<br>- Avoid repetitive documentation, verification and research ceremony.<br>Code size is not a reason for indiscriminate deletion or a general rewrite. |
| S3 | APPROVED 2026-12-12 | Target: an initial playable immortal-cultivation vertical slice with persistent blessed lands by **2026-12-31**. This is a target, not permission to weaken identity, custody or persistence guarantees. If it becomes infeasible, name the blocker and propose the smallest meaningful scope reduction. See [roadmap](ROADMAP.md#strategic-direction-december-2026). |
| S4 | APPROVED 2026-12-12 | Two cooperating tracks:<br>- **Track A, foundational gameplay:** FR-01b, artificial Gu production, ecology, refinement, cultivation progression.<br>- **Track B, immortal feasibility:** the feasibility gate, then immortal aperture and dropped-land continuity, then initial immortal gameplay.<br>They converge through shared cultivation, ecology, resource and persistence systems. The December target must not discard or hollow out Track A gameplay. |
| S5 | APPROVED 2026-12-12 | Hunting, lures, autonomous acquisition, research and crafting stations, spring development, artificial propagation and interconnected resource production are foundational gameplay, not stepping stones. Preserve their design depth. |
| S6 | APPROVED 2026-12-12 | Development units:<br>- **Slices:** architecture, persistence, custody and high-risk simulation.<br>- **Content chunks:** batches of related Gu, plants, recipes, equipment, research and structures on existing frameworks.<br>- **Patches:** localized fixes, balance and presentation.<br>Bundle owner acceptance where practical. |
| S7 | APPROVED 2026-12-12 | Adopt [risk-tiered verification](VERIFICATION-TIERS.md) immediately. Release and owner-acceptance payload integrity guarantees remain. |
| S8 | APPROVED 2026-12-12 | Repository consolidation is authorized after a branch audit. Do not delete unique work, force-push or rewrite shared history. Audit and procedure: [consolidation](agent/CONSOLIDATION-AND-TRACKS.md). |
| S9 | APPROVED 2026-12-12 | Bring the immortal environment feasibility gate forward. Do not wait for the mortal era to finish. Scope: [feasibility gate](IMMORTAL-FEASIBILITY-GATE.md). |
| S10 | APPROVED 2026-12-12 | Do not formally defer spring nourishment. Preserve the approved 5B scope until measured development throughput calls for reductions. The later 5B assignment commits feeding pillars to the authorized scope (B27). |
| S11 | APPROVED 2026-12-12 | An always-loaded blessed land is acceptable as an experimental limitation, not as the final scalable architecture. The feasibility gate reports basic functional persistence separately from unloading and restoration, dropped-land continuity and multi-environment scalability. |
| S12 | APPROVED 2026-12-12 | Limited Agent Orchestrator activation is approved in principle. The first two-track assignment (FR-01b with the feasibility gate) is its operational trial. No separate orchestrator engineering campaign. |
| S13 | DONE 2026-12-12 | Consolidation executed. `main` and `feature/alpha6-gu-hunting` were fast-forwarded to `7db1d3a` after `verify.ps1` passed. Archive and acceptance tags were pushed. No branch was deleted and no worktree removed. |
| S14 | ACCEPTED 2026-12-12 | Immortal Environment Feasibility Gate executed (probe `c54ab5f`..`156c16e`, development-only test mod). **L1 functional persistence: pass. L3 dropped-land continuity: pass. L2 unload and restore: partial** (pawn-free ledger restore works; inhabited and exact-identity restoration open; unloaded plant holders fail natively). **L4 scalability: partial** (up to 8 environments measured; no reliable ceiling). The always-loaded path remains an experimental limitation (S11), not the production architecture. No further unloading investigation and no production immortal cultivation until owner gameplay and visual design deliberation. The probe is preserved for reuse and is not merged into `main` without authorization. |
| S15 | APPROVED 2026-12-12 | Google Antigravity is an available development agent alongside Claude Code and Codex (Agent Orchestrator harness `agy`). Use it for independent research, implementation, interface work, experimental prototypes or parallel capacity, assigned by demonstrated capability, available usage and suitability. Same worktree isolation, owner decision, verification and integration rules as other agents. No dedicated adoption or benchmarking campaign. Also recorded: 5B checkpoint 1 provisionally accepted pending bundled 5B acceptance; nourishment balance provisional until gameplay testing; intermittent aperture timing assertion is a known verification concern. |
| S16 | APPROVED 2026-12-12 | 5B storage: the 40-slot identity-safe large bowl (4 cells x 10 singleton slots) is accepted as the intended fallback to native stacking. Follow-ups for broader content expansion, not a reinforcement campaign now: (1) the feeding pillar storage filter hardcodes current species diets instead of deriving them from species feeding Defs; (2) Moonlight managed population capacity (8) is a code constant instead of species/spring data. 5B acceptance payload (production `7276872`, DLL SHA-256 `98B9C3B9…ED26`) installed for owner playtest; push and main merge await explicit owner acceptance. |

## Dependencies and compatibility

| ID | Status | Decision |
|---|---|---|
| D1 | APPROVED 2026-12-12 | All five official DLCs (Royalty, Ideology, Biotech, Anomaly, Odyssey) form the **canonical development and verification environment**. Core-only remains a lightweight smoke test while it is supported. |
| D2 | APPROVED 2026-12-12 | Mandatory DLC dependencies are added only when an actual gameplay or engineering requirement justifies them, not at a fixed milestone. Biotech and Ideology are the strongest candidates. Agents may recommend native DLC functionality instead of recreating it. |
| D3 | APPROVED 2026-12-12 | No runtime dependency changes during FR-01a or FR-01b. |
| D4 | APPROVED 2026-12-12 | Progression: Education and Vanilla Expanded Framework are declined as **foundational** dependencies. Education remains a strong **optional** integration candidate for classroom and teaching mechanics. Neither is rejected as an optional compatibility target. See the [portfolio](agent/MOD-PORTFOLIO.md). |

## Progression

| ID | Status | Decision |
|---|---|---|
| P1 | APPROVED 2026-12-12 | Project GU owns attainment and practical-proficiency data. Rank, aptitude, proficiency, attainment and colony research are separate dimensions. |
| P2 | DEFERRED | Implement attainment only when a concrete gameplay consumer exists. Keep `Contracts/IGuEducationProvider` without expanding it. |

## Society boundary

| ID | Status | Decision |
|---|---|---|
| C1 | APPROVED 2026-12-12 | Society Core owns social ownership and authorization policy. Project GU owns Gu custody. Physical possibility stays distinct from social permission. Unauthorized possession and theft must remain possible future gameplay. |
| C2 | PROPOSED (FR-01b) | Default-allow `IGuAccessPolicy` seam at existing revalidation points (pickup, feed, provision, collect, aperture store, capture). Custody-change events. The ownership ledger is keyed by Gu ID and kept off `GuRecord`. |

## Alpha 6 Slice 5B — artificial production (gameplay implementation belongs to 5B)

| ID | Status | Decision |
|---|---|---|
| B1 | APPROVED | Distinguish regional wild ecology from deliberately managed production. Artificial production depends on environmental conditions, knowledge, investment and establishing a population, not only the tile's regional ecology. |
| B2 | SUPERSEDED by B21 | Specialized methods need:<br>- foundational research;<br>- access to a specific knowledge manual or scroll;<br>- specialized research;<br>- physical conditions.<br>Generic methods need no manual. High Refinement Path attainment may later enable independent discovery. |
| B3 | SUPERSEDED by B21 | Manuals are persistent physical possessions, not consumable techprints. They may later be traded, inherited, protected, stolen, loaned or venerated. The Gu Yue start includes an ancestral Moonlight Gu manual, possibly in a protected chest. Milk spring and Blood Path methods get analogous sources later. No full knowledge economy now. |
| B4 | APPROVED 2026-12-12 | Moonlight founding:<br>- Requires **two eligible existing Moonlight Gu**, refined or otherwise validly acquired. Moon Orchids beside a spring never spawn Gu spontaneously.<br>- Founders keep their canonical identities in the managed habitat. They are never destroyed as bill ingredients.<br>- Founders can be withdrawn, with no artificial cooldown.<br>- Propagation does not depend on the original founders: any two eligible mature members sustain it.<br>- Below two eligible mature members, reproduction cannot start until the requirement is met again.<br>- Zero population is local extinction.<br>- Re-establishment needs eligible founders and does not grant another fast-establishment bonus.<br>- Retained individuals, cohort counts and immature offspring must never double-count. |
| B5 | APPROVED | Timing:<br>- first establishment 1–2 in-game days;<br>- ordinary replacement 3–9 days;<br>- falling below the minimum threshold triggers replenishment until capacity is restored;<br>- no repeatable initial-establishment exploit. |
| B6 | SUPERSEDED by B22 and B23 | Cultivators can spend primeval essence to nourish a spirit spring. Nourishment:<br>- accelerates existing vegetation;<br>- lets new suitable vegetation establish;<br>- supports Gu formation and maturation.<br>Vegetation respects actual terrain suitability: never stone floors, walls or occupied cells. Moon Orchid seeds can be introduced, and manual planting remains possible. Ordinary nourishment is distinct from permanent reinforcement or upgrading. Strengthening, upgrading and destruction are future operations. |
| B7 | SUPERSEDED by B22 | Investigate native **bill-based** spring operations before replacing the owner's preferred interaction with designations or toggles. |
| B8 | APPROVED | Gu Yue spring: a productive underground garden with more suitable ground, spirit grass and Moon Orchids, and less water. Ordinary springs need not share this profile. |
| B9 | APPROVED | Developing Moonlight Gu appear visibly on or with Moon Orchids, with observable growth. Use persistent development records and lightweight visuals, not ticking creature pawns. |
| B10 | SUPERSEDED by B25 | Mature Gu in managed habitats are collected reliably and autonomously, like crop harvesting. Ordinary wild hunting stays less predictable. |
| B11 | APPROVED | Mortals may collect, feed, haul and physically store eligible dormant Gu. Mortals get no aperture storage. An awakened aperture is not a generic dormant-item container. Physical capability stays separate from social permission. |
| B12 | APPROVED | Ordinary dormant Gu remain valid physical storage items with their existing feeding needs. Specialized bowls are optional. |
| B13 | SUPERSEDED by B27 | Feeding pillar:<br>- Links to specialized storage bowls.<br>- Accepts real feeding materials and auto-feeds linked Gu more efficiently than direct feeding.<br>- **Conserves the actual materials and extends their shelf life**, preferring native physical item containment.<br>- No duplicated effect from overlapping pillars.<br>- Requires research; built from primeval stones, stone blocks and a little jade.<br>- Uses the canonical nourishment system, with no continuous proximity searches or duplicate hunger state. |
| B14 | APPROVED | Ordinary dormancy does not imply indefinite survival. Petrification, stasis and exceptional preservation are future specialized-Gu features. |
| B15 | APPROVED | Defer general Gu integrity, physical damage and conditional combat destruction until cultivation and combat development needs them. |
| B16 | APPROVED | Moon Orchid artwork redesign from vanilla botanical references is planned. It is not part of architectural work. Owner artwork changes need owner approval. |
| B17 | SUPERSEDED by B23 | Blight behavior for Moon Orchid and spirit grass (native blight, `neverBlightable`, or cultivation-specific safeguards). |
| B18 | SUPERSEDED by B27 | Pillar efficiency, preservation multipliers and construction quantities. |
| B19 | SUPERSEDED by B21 | Whether a manual must remain possessed for continued production or only for completing research. |
| B20 | SUPERSEDED by FR-01b and B24–B29 | Implementation shape, subject to FR-01b and 5B review:<br>- `GuContainerKind.Habitat` for retained individuals;<br>- a sustenance rate-source hook;<br>- native facility links for pillar and bowls;<br>- a direct cohort-to-dormant-Thing materialization for harvest;<br>- 5B split into four sub-slices.<br>Not owner decisions. |
| B21 | APPROVED 2026-12-12 | Specialized methods combine foundational research, personal study of a reusable physical manual, colony research and appropriate conditions. Completed research remains usable after manual loss. Generic methods need no specialized manual. The Gu Yue scenario starts with the ancestral Moonlight manual and suitable biological resources. No new mandatory DLC dependency is authorized. [Assignment §2](ALPHA-6-5B-ASSIGNMENT.md#2-chunk-i--spirit-spring-cultivation) |
| B22 | APPROVED 2026-12-12 | Cultivators autonomously spend a moderate amount of personal primeval essence through native repeatable spring bills. Basic nourishment replenishes spirit grass and supports existing spiritual vegetation and habitat. Specialized bills direct investment to an ecological industry, starting with Gu Yue. The persistent reserve dissipates and is spent by productive activity. Ordinary nourishment preserves finite stone reserves, spring level and exhaustion rules. [Assignment §2](ALPHA-6-5B-ASSIGNMENT.md#2-chunk-i--spirit-spring-cultivation) |
| B23 | APPROVED 2026-12-12 | Introduce new biological resources explicitly. Once introduced, spiritual vegetation can spread naturally across suitable enriched terrain, respecting occupancy and habitat boundaries. Keep manual planting available. Moon Orchid and spirit grass are immune to ordinary vanilla blight. [Assignment §2](ALPHA-6-5B-ASSIGNMENT.md#2-chunk-i--spirit-spring-cultivation) |
| B24 | APPROVED 2026-12-12 | Configurable initial managed capacity is three distinct species per spring. Natural Hope Gu and other natural populations use no managed slots. Moonlight Gu is the first supported method and preserves the founding and timing rules in B4–B5 through FR-01b habitat custody. [Assignment §3](ALPHA-6-5B-ASSIGNMENT.md#3-chunk-ii--managed-gu-production) |
| B25 | APPROVED 2026-12-12 | Display developing Moonlight Gu on Moon Orchids with lightweight maturation visuals. Autonomous harvest reliably collects mature offspring while protecting configurable breeding stock. Wild hunting stays less predictable. B11 still governs mortal access. [Assignment §3](ALPHA-6-5B-ASSIGNMENT.md#3-chunk-ii--managed-gu-production) |
| B26 | APPROVED 2026-12-12 | Small bowls hold one Gu. Large bowls hold eight stacks, with five as the initial ordinary stack size and species-specific limits permitted. Both support storage filters and pillar linkage. Inspect native stacking first and use equivalent storage slots if needed to preserve identity, refinement, nourishment, lifecycle and custody. [Assignment §4](ALPHA-6-5B-ASSIGNMENT.md#4-gu-storage-and-feeding-infrastructure) |
| B27 | APPROVED 2026-12-12 | Feeding pillars use native-style facility links and real contained feed, consume 50% of normal feed and double its shelf life. Hunger progresses normally. Automatic feeding and filtered hauling require neither electricity nor recurring essence. Overlapping benefits do not stack. Conserve fractional feed exactly through canonical sustenance. Research, stone blocks, primeval stones and jade are required. Quantities, range and service capacity are provisional balancing choices. [Assignment §4](ALPHA-6-5B-ASSIGNMENT.md#4-gu-storage-and-feeding-infrastructure) |
| B28 | APPROVED 2026-12-12 | Use restrained nourishment effects, subtle spring light, vegetation-associated Gu and vanilla-adjacent stone and jade structures. The owner controls Orchid and Gu artwork. AI-assisted textures require approval before final integration. Temporary assets are marked and the implementation records texture dimensions, rotations and uses in an asset manifest. [Assignment §5](ALPHA-6-5B-ASSIGNMENT.md#5-visual-and-presentation-directive) |
| B29 | APPROVED 2026-12-12 | Deliver two coordinated 5B checkpoints, one per gameplay chunk. Verify the interconnected loop and fresh-process persistence at consequential transitions. Preserve the exact verified payload for the disposable acceptance install and retain its SHA-256 manifest and receipt. [Assignment §6](ALPHA-6-5B-ASSIGNMENT.md#6-engineering-and-verification) |

## Superseded

| ID | Status | Decision |
|---|---|---|
| X1 | SUPERSEDED by D1/D2 | The prototype-era policy "avoid Harmony and external dependencies; lightweight Core-only test list" (`COMPATIBILITY-1.7.md` §3, §9). Harmony is a declared dependency and production uses verified native patches. |
| X2 | SUPERSEDED by S3/S9 | The roadmap assumption that immortal environments wait until the mortal era and Society Core integration are complete. |
| X3 | SUPERSEDED by B4 | The FR-01 proposal that re-establishment rules for founders remained open. |
