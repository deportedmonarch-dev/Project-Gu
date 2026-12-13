# Preserved Owner Corrections (Alpha 6 5B Campaign)

Faithful summary of the owner's Pass 1 → Pass 2 and Pass 2 → Pass 3 directions and the [QUALITY-GATE.md](../QUALITY-GATE.md) defect rows they produced.

## Pass 1 → Pass 2 (Revision II direction)

- **Core diagnosis**: *"The artwork suffers from an excessively geometric, procedural SVG appearance... they look like vector illustrations of furniture rather than native RimWorld sprites."*
- **Perspective & upper surface**: *"places excessive emphasis on vertical front faces... Give greater visual emphasis to the functional upper surfaces where appropriate."* → Mapped to **Front-heavy cabinet / kiosk perspective**.
- **Geometry, contours & panels**: *"Reduce mathematically perfect nested contours. Simplify repeated bevels and inset rectangular panels... Use strong outer silhouettes and more restrained internal outlines. Use broader, simpler value groups."* → Mapped to **Wireframe / vector-diagram look** and **Cabinet panels & nested bevels**.
- **Material truthfulness**: *"Stone should resemble solid carved or assembled stone, not smooth molded concrete, polished metal or plastic. Wooden bowls should resemble simple wooden vessels, not precisely machined concentric rings. Jade should resemble a muted decorative mineral accent, not luminous circuitry or technological equipment."* → Mapped to **Pillowy stone**, **Machined concentric wood rings**, and **Tech / neon jade**.
- **Feeding altar redesign**: *"The current Family A version resembles an electronic terminal, while Family B resembles a birdbath. Study the native Ideology small altar... Create a grounded ancient offering altar with a recognizable food-offering surface. Reduce bright green rectangular borders..."* → Mapped to **Front-heavy perspective**, **Tech / neon jade**, and **Gameplay-scale collapse** (usable offering surface).
- **Methodology**: *"Consider raster-based refinement, manual shape adjustments and selective repainting instead of adding increasingly complicated SVG geometry."* → Produced `tools/RimWorldRaster.psm1` and `methods/raster-painter.md`.

## Pass 2 → Pass 3 (Narrow correction pass)

- **Baseline selection**: Approved Pass 2 overhead raster direction (`SmallStorageBowlA_v2`, `LargeStorageBowlA_v2`, `FeedingAltarA_v2`) as the baseline.
- **Symmetry & stone chunkiness**: *"reduce any remaining 'too perfect' / overly controlled symmetry... slightly firm up stone chunkiness where forms feel too soft or pillowy... do NOT add busy detail or texture noise."* → Mapped to **Robotic CAD symmetry** and **Pillowy stone**.
- **Large Bowl B vessel shape**: *"the bowl cavity/opening shape feels unusual by RimWorld standards. It reads too custom / tub-like / rounded-square. Revise LargeStorageBowlB_v2 so the basin is: shallower, simpler, more conventional, more circular or gently oval..."* → Corrected in `LargeStorageBowlB_v3`, then retired in favor of `LargeStorageBowlA_v3` for family consistency.
- **Feeding Altar RimWorldification**: *"small 'RimWorldification' pass so it reads a little more immediately as a usable feeding / offering structure at gameplay scale."* → Mapped to **Gameplay-scale collapse** (enlarged/flattened stone offering platter inside a thinner jade collar).
