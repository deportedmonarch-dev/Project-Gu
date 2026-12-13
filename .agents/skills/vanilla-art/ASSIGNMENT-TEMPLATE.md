# Artwork Assignment Template

Copy and fill in this prompt when assigning new Project GU sprites to Codex, Claude, or Antigravity.

```markdown
## Asset Scope
- **Asset(s) & Def(s)**: <ThingDef / ItemDef names and XML file paths>
- **Gameplay role**: <What it does in colony play; whether runtime items/overlays draw on top of it>
- **Canvas, facings & drawSize**: <e.g., 128x128 Graphic_Single rotatable=false, proposed drawSize=(1.0,1.0); or 4-facing Graphic_Multi>
- **Material & shader path**: <Stuff-tinted grayscale OR baked non-stuffed palette matching costList (e.g., Granite + Wood + muted Jade); shaderType if any>

## References (Inspect PNGs Directly)
- **Primary native form reference**: <e.g., Ideology SmallAltar (128x128) — match its ~80% top surface / ~18% front step projection>
- **Secondary native material/scale references**: <e.g., PlantPot, Urn, RusticTable2x2, IncenseShrine, Brazier>
- **Owner conceptual references (local only, never commit)**: <path to manhua/sketch/photo; note what to adapt vs. exclude>
- **Existing Project GU context**: <accepted sprites that must share family/palette consistency>

## Methodology & Guardrails
- Read `.agents/skills/vanilla-art/SKILL.md`, relevant `guides/`, and `examples/README.md` first.
- Preferred method: <supersampled raster (`tools/RimWorldRaster.psm1`) for furniture/carved stone/organic vessels; editable SVG+WPF for crisp fractures/UI; or state flexibility>.
- **Avoid known pitfalls upfront**:
  - Do NOT exaggerate vertical front faces into cabinets, counters, or kiosks when native equivalents emphasize upper surfaces.
  - Do NOT draw hard dark wireframe outlines inside the sprite or repeat nested bevels/rectangular inset panels.
  - Do NOT use pillowy radial dome gradients on flat stone, machined concentric rings on wood, or bright neon green on jade.
  - Do NOT bake permanent stored Gu, food, or dynamic contents into empty container/altar base sprites.
  - Keep proprietary RimWorld extractions, third-party references, and comparison sheets containing them **out of Git** (`%USERPROFILE%\.projectgu\art-library\`).

## Required Deliverables & Acceptance Gate
1. Editable/reproducible source scripts or masters + validated PNG exports (`tools/Test-ExportPng.ps1` + SHA-256 manifest).
2. Comparison sheet (`tools/New-ComparisonSheet.ps1`) showing candidates side-by-side with native references at equal canvas and `28 px/cell` on light soil and dark stone.
3. Contextual sheet(s) at `28 px/cell` and close-up (`72 px/cell`) covering adjacent placement, neighboring native furniture, and intended room arrangement (specify simulated preview vs. native render).
4. Complete the bounded `.agents/skills/vanilla-art/QUALITY-GATE.md` check (at most 1 internal correction pass) before stopping for owner review.
5. **Boundaries**: Do not modify `Textures/`, `Defs/`, `Source/`, or `docs/OWNER-GU-ARTWORK.md` owner assets; do not install, push, or merge until authorized.
```
