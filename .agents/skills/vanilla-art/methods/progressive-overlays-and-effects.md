# Progressive Overlays and World-Scale Effects

Method notes for authoring multi-stage UI overlays (such as aperture-wall cracks and shatter bursts) and tintable RimWorld world-scale pawn motes/overlays.

## 1. Progressive UI Overlays Registered to Existing Masks
- **Measure the exact mask geometry first.** Before authoring, scan the target base/mask PNGs (e.g., `Rank1_Base.png`, `Rank1_WallMask.png`, `Rank1_SeaMask.png`) for exact center, inner/outer radii, and feature spacing rather than eyeballing. Apply a smooth radial/mask clamp (`Smoothstep`) so fractures never bleed into protected zones like the primeval sea.
- **Build stages from a single seeded network.** Store one deterministic list of fracture trees tagged with `stageMin` (`1..5`) and widen active cracks slightly per stage (`1 + 0.11 * (stage - 1)`). Stage 2 visibly lengthens and branches Stage 1 rather than shuffling cracks randomly each threshold.
- **Use dual-tone neutral mineral cracks for multi-rank readability.** Pure white lines vanish on pale walls (Rank 1 Middle, Rank 3 White Silver), and pure black lines vanish on dark unnourished walls. Paint a dark charcoal fissure trough (`RGB ~17`) paired with an upper-left lit pale mineral bevel (`RGB ~222`) so cracks read clearly over both dark and bright backgrounds while staying rank-agnostic.
- **Avoid raw GDI+ `DrawLine` zigzags.** Tapered polyline distance fields evaluated on a `2×` supersampled float RGBA buffer (`RimWorldRaster.psm1`) with subtle FBM edge wobble look organic and anti-alias cleanly without polygonal elbows.

## 2. Grayscale World-Scale Motes & Overlays (`MoteGlow` + `Transparent` Safe)
- **Use pure neutral grayscale (`R == G == B`) + straight alpha (`A = 0` outside).** Black-background opaque textures (`A = 255, RGB = 0`) break non-additive `Transparent` blending and comparison sheets. Pure neutral white/gray with straight alpha works identically in `ShaderDatabase.MoteGlow`, `Transparent`, and `GUI.DrawTexture`, and passes `Test-ExportPng.ps1 -CheckCoolFringe` with `CoolFringe = 0`.
- **Keep the pawn silhouette clear.** For pawn-centered aura and instability overlays (`128×128`), taper alpha toward zero inside `r < 0.36..0.42` so the pawn's face, hair, and clothing stay legible at `28 px/cell` default zoom.
- **Never index FBM noise by raw polar angle.** Evaluating `Fbm(angle, ...)` creates an ugly radial seam at `0 / 2π` (12 o'clock). Always sample noise in continuous Cartesian `(u, v)` space.
- **Avoid geometric spoked-wheel patterns.** Concentric secondary rings intersecting radial rays look mechanical at `28 px/cell`. Prefer one clean, FBM-modulated shock crest with soft outward bloom and crisp discrete peripheral motes.
- **Ensure `Test-ExportPng.ps1` compatibility on dissipating frames.** `Test-ExportPng.ps1` requires `opaque > 0` (`A == 255`) and `MinMargin >= 1`. Give bright ring spines or the sharpest shard facet centers full `A = 1.0` core pixels while fading outer bloom smoothly to `0` at `r <= 0.96`.
