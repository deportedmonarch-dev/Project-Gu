# Supersampled Raster Painting Method

Use [RimWorldRaster.psm1](../tools/RimWorldRaster.psm1) when authoring **furniture, carved stone, wooden vessels, or organic silhouettes** where SVG gradients and sharp strokes look too mechanical or vector-like.

## Why it works for RimWorld sprites
- **2× supersampling + box downsampling**: Shapes evaluate at `256×256` (for `128×128`) or `512×512` (for `256×256`) and downsample cleanly via `LockBits` without jagged stairsteps or halo fringes.
- **Asymmetric organic SDFs**: `RimWorldRaster.Sdf.AsymChamferBox` + low-frequency `MathUtil.Fbm` edge drift break robotic CAD symmetry while staying crisp and architectural.
- **Zero internal wireframe strokes**: Internal regions blend directly in floating-point RGBA with directional plane shading (`Palette.Stone`, `Palette.Wood`, `Palette.Jade`, `Palette.NeutralGray`).
- **Morphological outer silhouette**: `Add-RimOutline` computes a 2-pass Chamfer distance field around the combined shape alpha and composites a uniform dark charcoal contour behind the interior—eliminating uneven corner blobs or outline ears.

## Minimal recipe
```powershell
Import-Module "$PSScriptRoot\..\tools\RimWorldRaster.psm1" -Force
$c = New-RimRasterCanvas -Width 128 -Height 128 -Supersample 2
# Evaluate SDFs and blend into $c.BlendPixel(x, y, r, g, b, a)
Add-RimOutline -Canvas $c -ThicknessPx 6.5 -R 18 -G 16 -B 15
Save-RimRasterPng -Canvas $c -Path "$outDir\MyAsset.png"
```
See `art-source/5b-furniture/pass3/paint-5b-pass3.ps1` for the complete accepted furniture implementation.
