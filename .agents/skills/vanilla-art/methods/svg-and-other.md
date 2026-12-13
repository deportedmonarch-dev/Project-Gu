# SVG, Image Generation, and Alternative Methods

Any drawing method that achieves native RimWorld visual fidelity is acceptable; the skill does not mandate raster painting for every asset.

## Editable SVG + WPF (`RenderTargetBitmap`)
- **Best suited for**: Sharp layered UI icons, designations, crisp geometric props, or layered environmental fracture openings (such as `Collapsed Earth A` and `Slate Fissure B` in `spirit-spring-remediation`).
- **Caution for furniture**: Pure SVG rectangles, nested strokes, and linear/radial gradients easily produce an artificial vector-diagram or "electronic terminal" look on stone/wood furniture unless strokes are omitted internally and organic shape variation is introduced.
- **Reference exporter**: See `art-source/5b-furniture/pass1/export-5b.ps1` for PowerShell 5.1 WPF `DrawingVisual` + `RenderTargetBitmap` + `PngBitmapEncoder` rasterization.

## AI Image Generation
- **Harness availability**: Dedicated image-generation tools (such as Nano Banana) may be used **only** when the active agent harness permits them directly. Under Orchestrator worker rules that disallow built-in subagent delegation, standalone image generation is unavailable; **no image generation was used** in the accepted 5B furniture campaign.
- **Usage rule**: When image generation *is* available and used, record exact prompts in provenance, treat output strictly as a draft concept, and redraw or clean outlines, palette, projection, and alpha edges to RimWorld native standards before review.
