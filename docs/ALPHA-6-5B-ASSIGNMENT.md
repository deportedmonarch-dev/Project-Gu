# Project GU — Alpha 6: 5B Owner Design and Implementation Authorization

(Owner assignment, received 2026-12-12. Verbatim. Ratified owner decisions; they take precedence over earlier proposals.)

## 1. Assignment

The owner design deliberation for 5B is complete.

Implement the approved artificial Gu production and cultivation infrastructure as two coordinated gameplay chunks.

This assignment establishes the first functioning cultivation resource industry, connecting knowledge, cultivator labor, spiritual vegetation, managed Gu propagation, harvesting, storage and feeding.

Read `docs/DECISIONS.md`, `AGENTS.md`, the FR-01b implementation records and relevant Alpha 6 documentation before implementation.

Record the following newly ratified owner decisions. Where they modify earlier proposals, these decisions take precedence.

Do not reopen settled gameplay decisions or commission another general architecture review.

## 2. Chunk I — Spirit spring cultivation

### Knowledge and specialized research

Specialized cultivation methods require foundational research, access to an appropriate reusable physical knowledge manual and completion of specialized research.

Use mechanitor research as a native interaction and progression reference.

The intended gameplay combines personal study of the manual with colony research.

Manuals are not consumed upon learning.

Once research is completed, losing the original manual does not remove learned knowledge or suspend production.

Generic cultivation methods need not require specialized manuals.

Investigate the demonstrated native book outcome and Biotech's requiredAnalyzed mechanism. Prefer the simplest native-compatible implementation that satisfies the approved gameplay.

All five DLCs remain the canonical development baseline. Do not silently introduce a new mandatory DLC dependency.

The Gu Yue scenario should possess the ancestral Moonlight Gu knowledge manual and appropriate starting biological resources.

Future manual trading, theft, inheritance, independent discovery through attainment and social ownership are not implementation requirements for this assignment.

### Basic spirit spring nourishment

Cultivators spend primeval essence through autonomous work to nourish spirit springs.

Basic nourishment:

- Replenishes spirit grass.
- Accelerates and maintains suitable existing spiritual vegetation.
- Supports the spring's productive habitat.
- Contributes to a persistent nourishment reserve.

The nourishment reserve is gradually depleted through productive activity and natural dissipation.

Essence expenditure should constitute a moderate competing use of a cultivator's personal resources.

Ordinary nourishment must not restore finite primeval stone reserves, permanently upgrade springs or silently overturn existing exhaustion rules.

### Specialized nourishment

Specialized cultivation knowledge unlocks additional nourishment bills.

These bills direct cultivation investment toward specific managed ecological industries.

The distinction between basic and specialized nourishment is primarily knowledge and purpose, not simply nourishment strength.

For 5B, implement the Gu Yue cultivation method as the first specialized example.

New biological resources must be explicitly introduced through seeds, existing vegetation or another appropriate biological source.

Do not spontaneously generate unrelated plant or Gu species solely because essence was invested.

Once introduced, spiritual vegetation may expand naturally across suitable enriched terrain.

Manual planting remains available.

Respect terrain suitability, occupied cells and existing habitat boundaries.

Moon Orchids and spirit grass are immune to ordinary vanilla blight. Specialized spiritual diseases remain a future possibility.

### Spring operations and UI

Prefer native bill-based interactions, including repeatable operations and automatic maintenance conditions.

Cultivators should perform eligible nourishment jobs autonomously.

Use existing primeval essence mechanics and native pawn work functionality.

Investigate the practical native bill implementation before substituting custom interfaces or toggles.

The owner prefers native RimWorld interaction conventions.

## 3. Chunk II — Managed Gu production

### Managed ecological capacity

A spirit spring initially supports up to three distinct managed Gu propagation species.

Make this capacity configurable through the appropriate definition or habitat data rather than scattering a hardcoded constant throughout the implementation.

Naturally occurring Gu populations do not consume managed capacity.

In particular, Hope Gu must not count toward the three-species limit.

Managed species require explicit supported cultivation methods and appropriate ecological conditions.

Not every Gu is eligible for artificial propagation.

Implement Moonlight Gu as the first production method. Do not invent additional Gu species merely to demonstrate extensibility.

Blood pools, milk springs, creature-associated production and other habitats remain future content.

Avoid making spirit springs the universal Gu production mechanism.

### Founding populations

Preserve all approved FR-01b custody and population rules.

Two eligible existing Moonlight Gu are required to establish the managed population.

Founders retain their individual canonical identities and are transferred rather than consumed.

Founders may be withdrawn without artificial cooldowns.

Any two eligible mature members can sustain propagation. Production is not permanently dependent on the original founders.

Below two eligible mature members, new reproduction cannot begin.

Zero population represents local extinction.

Preserve the approved first-establishment interval of 1–2 in-game days and ordinary replacement interval of 3–9 days.

Re-establishment must not repeat the initial establishment bonus.

Preserve threshold-based recovery and population conservation.

Anonymous offspring, retained Gu and materialized physical Gu must never be double-counted.

### Visible maturation and harvesting

Developing Moonlight Gu should appear visibly associated with Moon Orchids.

Reuse existing Gu artwork and employ restrained growth-stage presentation.

Do not create independently ticking creature pawns for each developing Gu.

Mature offspring are collected reliably through autonomous harvesting work.

Provide configurable breeding-stock reserves so automatic harvesting does not unintentionally eliminate the productive population.

Mortals may collect, haul, feed and physically store eligible dormant Gu.

Mortals cannot use an aperture, and mortal cultivator apertures are not generic dormant-Gu storage containers.

Physical capability remains distinct from future Society Core authorization.

## 4. Gu storage and feeding infrastructure

### Ordinary storage

Ordinary dormant Gu remain valid physical items subject to canonical sustenance requirements.

Specialized storage infrastructure is beneficial, not mandatory.

### Storage bowls

Implement two sizes:

- Small storage bowl: one Gu.
- Large storage bowl: eight stacks of Gu.

The initial standard stack size is five Gu, giving the large bowl a nominal capacity of forty ordinary Gu.

Species-specific stack limits may differ.

Both bowl types should support appropriate storage filters and feeding-pillar linkage.

A proposed initial footprint is 1×1 for small bowls and 2×2 for large bowls. Final dimensions should follow usability and approved artwork.

### Identity-safe stacking

Before implementing stacking, inspect the existing dormant-Gu representation and native stack behavior.

Stacking must never merge, overwrite or discard individual canonical Gu identities.

Preserve per-Gu refinement, nourishment, lifecycle state and custody.

Test splitting, combining, hauling, withdrawal, feeding and save/load.

If ordinary native stacking cannot safely preserve those properties, investigate a storage-slot representation providing equivalent capacity and convenient handling.

Do not introduce an unnecessarily broad inventory rewrite.

Do not silently sacrifice individual Gu identity for storage convenience.

Report any genuine blocker requiring an owner decision.

### Feeding pillar

The feeding pillar links to specialized storage bowls using native-style facility relationships wherever appropriate.

Approved initial balance:

- 50% of normal feeding-material consumption.
- Feeding-material shelf life doubled.
- Normal Gu hunger progression.
- Automatic feeding when sufficient appropriate materials are present.
- Autonomous hauling using storage filters.
- No electricity requirement.
- No recurring primeval essence requirement initially.
- No stacking of overlapping pillar benefits.

Use real physical feeding materials. Prefer native item containment rather than an abstract resource buffer.

Conserve feeding resources exactly, including fractional efficiency accounting where necessary.

Use FR-01b's canonical sustenance mechanisms.

Construction requires research, stone blocks, primeval stones and a small amount of jade.

Exact construction quantities, linkage range and service capacity remain initial balancing decisions. Choose reasonable provisional values and document them.

Do not make ordinary dormant Gu indefinitely self-sustaining.

## 5. Visual and presentation directive

The owner approves the following visual direction:

- Vanilla-adjacent sprites, proportions, silhouettes and shading.
- Restrained spiritual effects.
- Subtle ambient spring illumination.
- Visible effects while cultivators actively nourish springs.
- Developing Gu visibly associated with host vegetation.
- Ancient stone and jade cultivation furniture with simple, functional silhouettes.
- Native RimWorld interface conventions.

Avoid excessively ornate fantasy props, futuristic machinery and generic AI-designed dashboard interfaces.

Prefer native bills, storage filters, linked facilities, inspection panes and appropriate tabs.

### Asset responsibilities

Owner-controlled artwork:

- Moon Orchid redesign.
- Gu sprite redesigns.

AI-assisted artwork:

- Knowledge manuals.
- Seeds and appropriate crafting ingredients.
- Small storage bowl.
- Large storage bowl.
- Feeding pillar.
- Research icons.

Implementation agent:

- Native visual effects.
- Developing Gu presentation.
- Interface implementation.
- Integration of approved assets.

AI-assisted assets require owner approval before final integration.

Temporary assets may be used during development and clearly identified as such. Do not overwrite owner artwork without approval.

Prepare an asset manifest specifying required textures, dimensions, rotation requirements and intended use.

## 6. Engineering and verification

Use the consolidated main containing the accepted FR-01b work.

Exploit verified infrastructure before extending it.

Use two coordinated implementation checkpoints, not numerous isolated development campaigns.

Apply risk-tiered verification:

- T1 for artwork and presentation.
- T2 for ordinary gameplay behavior.
- T3 for canonical identity, custody, population conservation, stacking and persistence.

Include focused native gameplay and fresh-process save/load tests at consequential transitions.

Demonstrate an interconnected production loop rather than only isolated component tests.

Specifically verify:

- Manual acquisition, study and research.
- Continued production after manual removal.
- Essence expenditure and nourishment reserve persistence.
- Suitable vegetation growth and introduction.
- Managed population establishment and recovery.
- Founder withdrawal and extinction.
- Natural Hope Gu exclusion from managed capacity.
- Breeding-stock protection.
- Autonomous harvesting and physical Gu materialization.
- Identity-safe storage.
- Feeding efficiency and actual resource conservation.

Prepare the final native-tested payload for bundled owner acceptance.

Retain the required installation verification and SHA-256 evidence for that acceptance candidate.

## 7. Coordination

Use one Track A Codex worker at medium effort initially.

Track B's immortal feasibility investigation remains independent and should not be interrupted by ordinary 5B development.

Maintain the native execution lock, orphan-process safeguards and worktree isolation.

Do not introduce a separate continuous supervisory agent.

Escalate consequential design ambiguities or demonstrated technical blockers, not ordinary implementation decisions.

Do not prematurely defer approved functionality based on speculative calendar estimates.

The owner expects the existing foundation to enable efficient implementation of complete, interconnected gameplay chunks.
