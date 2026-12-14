---
name: vanilla-art
description: Produce or review RimWorld-adjacent Project GU sprites and assets without overwriting owner artwork.
---
# Vanilla Art V2

Establish visual style from **actual local RimWorld sprites and Defs**, never from generic AI descriptions or literal copies of third-party art. Fidelity to RimWorld is the goal; any drawing method that achieves it is permitted.

## Workflow

1. **Inspect Defs & references first.** Read the target `ThingDef` (`size`, `drawSize`, `graphicClass`, `rotatable`, `shaderType`, `stuffCategories`, `color`, `costList`) before drawing. Extract and open local RimWorld sprites via [Extract-NativeSprites.ps1](tools/Extract-NativeSprites.ps1); supplement low-res Wiki thumbnails with full-res local textures. Check [OWNER-GU-ARTWORK.md](../../../docs/OWNER-GU-ARTWORK.md) so protected owner art is never overwritten.
2. **Determine projection & material path.** Match the most comparable native asset category using [furniture-and-fixtures.md](guides/furniture-and-fixtures.md), [environmental-openings.md](guides/environmental-openings.md), [books-and-items.md](guides/books-and-items.md), and [materials.md](guides/materials.md). Decide upfront whether the Def uses stuff-tinted neutral grayscale or a baked palette (fixed `costList` with no `stuffCategories`).
3. **Prepare reference sheets (Stage 1).** Pair one primary native form reference with secondary material/outline references, plus a separate owner-concept sheet separating adapted form from excluded rendering traits. Keep proprietary RimWorld and third-party images **out of Git** (store locally under `%USERPROFILE%\.projectgu\art-library\`).
4. **Author & export cleanly (Stage 2).** Choose the best-fit method ([raster-painter.md](methods/raster-painter.md) for organic/carved furniture and stone; [svg-and-other.md](methods/svg-and-other.md) for sharp fractures, UI icons, or optional harness-permitted drafts). Keep editable sources separate from exports and validate every PNG with [Test-ExportPng.ps1](tools/Test-ExportPng.ps1).
5. **Run the pre-delivery Quality Gate (Stage 3).** Build equal-canvas and `28 px/cell` light/dark terrain sheets via [New-ComparisonSheet.ps1](tools/New-ComparisonSheet.ps1) (plus multi-tile context when applicable). Open and inspect every export and sheet visually against [QUALITY-GATE.md](QUALITY-GATE.md) before owner review.
6. **Preserve & integrate (Stages 4–5).** Stop for owner review with clear paths and recommendations. Only after acceptance, integrate exact SHA-256-verified bytes and run native verification (ordinary + close zoom, lighting, stored-item overlays) through the established game-run lock.

## Skill index

- Assignment prompt: [ASSIGNMENT-TEMPLATE.md](ASSIGNMENT-TEMPLATE.md)
- Pre-delivery check: [QUALITY-GATE.md](QUALITY-GATE.md)
- Guides: [furniture-and-fixtures.md](guides/furniture-and-fixtures.md) · [environmental-openings.md](guides/environmental-openings.md) · [books-and-items.md](guides/books-and-items.md) · [materials.md](guides/materials.md)
- Methods: [raster-painter.md](methods/raster-painter.md) · [svg-and-other.md](methods/svg-and-other.md)
- Visual examples (Project GU-only): [examples/README.md](examples/README.md)
- Case study: [structural shape recognition versus numerical similarity](examples/case-study-open-east-structural-shape.md). Read it before matching any native silhouette.
- Tools: [RimWorldRaster.psm1](tools/RimWorldRaster.psm1) · [Extract-NativeSprites.ps1](tools/Extract-NativeSprites.ps1) · [Test-ExportPng.ps1](tools/Test-ExportPng.ps1) · [New-ComparisonSheet.ps1](tools/New-ComparisonSheet.ps1)
