# Furniture and Fixtures Guide

Grounded in RimWorld Core/Ideology/Royalty furniture (`PlantPot`, `Column`, `Urn`, `Altar1x1_south`, `IncenseShrine`, `Brazier`, `ShelfSmall_south`, `RusticTable2x2_north`) and the Alpha 6 5B storage/feeding campaign.

## 1. Perspective & surface proportions
- **Measure your primary native reference** rather than assuming one universal angle or ratio: extract the primary reference PNG (`Extract-NativeSprites.ps1`) and measure its actual vertical top-surface vs. front-face row split before blocking out silhouettes.
- Measured examples from named RimWorld categories (for reference only, not universal rules):
  - **Low container & altar fixtures** (`Altar1x1_south`, `PlantPot`, `Brazier`, `IncenseShrine`, `RusticTable2x2`): in `Altar1x1_south` (`128×128`), the flat top runs `y=4..100` out of `4..123` (`~80%`) with an `~15%` front step (`y=108..120`); in the accepted 5B bowls/altar, the top surface measured `~68–80%` and the front plinth `~18–30%`.
  - **Long workbenches** (`TableTailorHand`, `GuHuntingWorkbench`): broad overhead tabletop (~70% in those measured benches) with a clean front apron and four short stubby legs (`3.5 × 1.5` drawSize on `224 × 96` px north/south).
  - **Architectural columns** (`Column`, `64 × 128`, `drawSize=(0.5, 1.25)`): tall narrow vertical shafts for structural columns—do not reuse column proportions for offering altars or pedestals.

## 2. Outline hierarchy
- **Outer silhouette**: Measure the outer black/charcoal contour width on your primary native reference at its native canvas size, then match that visual weight at `28 px/cell` gameplay zoom (measured examples: `~3.2–3.5 px` at `128×128` and `~6–6.5 px` at `256×256` on the 5B family, scaling to `~1 px` at `28 px/cell`, matching `Altar1x1_south` and `IncenseShrine`).
- **Internal boundaries**: **No thick dark wireframe strokes** inside the silhouette. Separate top decks, plinth steps, and bowl interiors with soft tonal steps, gentle edge shadow (`1–2 px`), and subtle lip highlights.

## 3. Shape language & dynamic contents
- Favor simple, sturdy block/vessel massing. Avoid adding rectangular cabinet recesses, drawer-like panels, or ornate corner hardware just to add detail.
- For containers and altars that hold real RimWorld items (`Building_Storage` / `ITab_Storage`), leave a broad, unobstructed, slightly lighter interior floor and **never** bake permanent Gu, food, or props into the base sprite.

## 4. Draw size, padding & adjacent placement
- Confirm `size`, `drawSize`, `rotatable`, and `graphicClass` in the Def XML before sizing the silhouette inside the canvas.
- Leave ~10–15% clean margin around `1×1` storage fixtures if they will be placed directly beside identical fixtures (e.g., `~0.18`-cell breathing gap at `drawSize=(1.0, 1.0)`), so adjacent rows read as distinct tiled units without overlapping.
- Use square `drawSize` proportions for square `1:1` canvases (`(1.05, 1.1)` rather than `Column`'s `1:2` `(1.1, 1.5)`).
