# Proposed Validation Assignment — Ancestral Moonlight Gu Manual (Skill V2 Test)

Status: **PROPOSED (awaiting owner authorization; do not start without approval)**.

## Purpose

Validate whether [Vanilla Art V2](file:///C:/Users/monve/.ao/data/worktrees/project-gu-agent-foundation/project-gu-agent-foundation-9/.agents/skills/vanilla-art/SKILL.md) materially improves first-pass RimWorld fidelity and transfers across asset categories—specifically from single-facing `Graphic_Single` stone/wood furniture to a multi-state, multi-facing item (`Graphic_Multi` / `Book`-adjacent physical manual).

## Inputs (clean start)

The assigned artwork worker starts **exclusively** from:
1. `.agents/skills/vanilla-art/SKILL.md`, `QUALITY-GATE.md`, `ASSIGNMENT-TEMPLATE.md`, `guides/`, `methods/`, `tools/`, and `examples/`
2. `docs/ALPHA-6-5B-ASSET-MANIFEST.md` (lines 12–16: closed `128 × 128` single sprite; open and upright `128 × 128` south, north, east facings with west mirrored)
3. Relevant Def inspection (Core `Novel` / `TextBook` / `Bookcase` XML & extracted local native PNGs via `Extract-NativeSprites.ps1`)
4. Project GU palette context (`MoonlightGu/Dormant.png`, `MoonOrchid/ColonyA.png`, `WorkbenchA_south.png`)

The worker is **not** fed the 5B furniture correction transcript—only the consolidated Skill V2 toolkit and filled `ASSIGNMENT-TEMPLATE.md`.

## Metrics to record

1. **First-pass stylistic quality**: Owner/supervisor assessment of the initial Stage 4 delivery before any owner corrections (targeting vanilla-adjacent silhouette, outline hierarchy, and readable closed/open/upright book forms).
2. **Owner correction cycles required**: Count of owner-directed revision passes before acceptance (target: `0` major redesigns, `≤ 1` minor polish cycle).
3. **Total production effort**: Passes executed (respecting the max-1 internal `QUALITY-GATE.md` polish cap) and wall-clock/turn count.
4. **Technical correctness**: `Test-ExportPng.ps1` pass across all 7 exports (`128×128`, non-clipped alpha margins, zero cool-fringe bias, SHA-256 manifest) + correct `south/north/east` asymmetry for `west` mirroring.
5. **Cross-category transfer**: Whether `SKILL.md` + `QUALITY-GATE.md` + `materials.md` generalize cleanly to small handheld/tabletop cloth/parchment/lacquer-cover items and multi-facing `Graphic_Multi` props without inventing unshipped speculative rules.

## Stopping rule

- Run at most **one** internal Quality Gate correction cycle before Stage 4 delivery.
- Stop at Stage 4 (comparison sheets at equal canvas + `28 px/cell` light/dark terrain + `Bookcase` / `Novel` native parity) for owner review; do **not** integrate into `Textures/`, modify `Defs/`, or launch RimWorld without subsequent authorization.
