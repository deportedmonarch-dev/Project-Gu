# 21. "Prove the Floor": performance engineering protocol

Part of the [Master Cultivation Design Specification](README.md). **Status: standing methodology, recorded by the owner on 2026-12-14 ([S26](../../DECISIONS.md#strategy-and-process)) as a future engineering capability.** No optimization campaign or implementation is authorized by this page; each use needs its own assignment. The protocol below is the owner's text, arranged for reference.

## When it applies

**Apply it selectively,** to substantial engineering and scalability hurdles:
- immortal aperture persistence: loading, unloading and restoring environments (L2; research R2, R3, R6);
- internal time simulation and background settlement (IM4, R5);
- off-map immortals and abstract environments at scale (IM3, R4);
- Society Core population scaling;
- complex autonomous systems at colony scale, such as autonomous cultivation and autonomous industries.

**It is not** a mandatory optimization campaign for every ordinary development chunk. Ordinary chunks keep the normal [risk tiers](../../VERIFICATION-TIERS.md), including T4 measurement where a scaling risk is relevant.

## Objective

Achieve a substantial, measurable performance improvement in the designated system while preserving all approved functionality, correctness, persistence and gameplay semantics.

**The desired optimization target is 100×** unless the assignment sets another target. This is an ambitious engineering objective, not permission to manufacture favourable benchmark results.

## Ground rules

- Establish and record a reproducible baseline before modifying production code.
- Profile the actual system and identify its dominant costs.
- Freeze the existing acceptance tests, reference outputs and benchmark workloads.
- Do not modify, weaken, bypass or remove existing acceptance criteria.
- Additional tests and benchmarks may be introduced without replacing the frozen baseline.
- Preserve approved gameplay behaviour, identity, custody, persistence and compatibility.
- Do not silently substitute approximate simulation for exact simulation.
- Do not hide costs by moving work outside the measured interval.
- Measure memory consumption, allocations and garbage collection alongside execution time.
- Use representative small, medium, large and extreme workloads.
- Report unsuccessful experiments as well as successful ones.

## Optimization process

Investigate algorithmic improvements before relying on micro-optimizations. Consider:
- event-driven execution;
- indexing and incremental updates;
- lazy evaluation and batching;
- cache invalidation;
- allocation avoidance and data layout;
- eliminating unnecessary work.

Investigate more substantial architectural alternatives where evidence justifies them.

For each candidate:
1. Record the proposed improvement and its rationale.
2. Implement it in an isolated experimental branch.
3. Run the unchanged correctness tests.
4. Run the unchanged benchmark.
5. Record timing distributions, memory behaviour and correctness results.
6. Keep the candidate only if the evidence supports it.

## Prove the floor

If the target cannot be reached, do not merely declare it impossible. Demonstrate:
- the best verified performance achieved;
- the remaining dominant costs;
- the unavoidable work under the approved simulation semantics;
- the relevant algorithmic complexity and measured scaling behaviour;
- native engine or hardware constraints;
- the alternatives investigated and why they failed;
- whether larger gains require an architectural or gameplay change;
- which limitations are demonstrated and which remain uncertain.

Distinguish a **theoretical lower bound** from an **experimentally observed practical floor**.

Stop when the authorized investigation budget is exhausted or further work needs owner approval. A budget-limited investigation never establishes impossibility.

## Verification

Return:
- reproducible evidence and the benchmark scripts;
- exact source commits;
- raw timing results;
- workload descriptions;
- unchanged acceptance-test results.

Substantial optimization changes need independent review before integration. Do not install, push, merge or modify protected branches without authorization.

## Project conventions for a Prove the Floor assignment

These follow existing project practice (`AGENTS.md`, S7, S14).

**The brief states up front:**
- the designated system;
- the target (100× unless set otherwise);
- the frozen acceptance tests and benchmark workloads;
- the workload sizes (small, medium, large, extreme);
- the time box;
- the protected branches.

**The benchmark method** extends the S14 gate:
- prepared saves with SHA-256 and fixed seeds;
- a fresh process for each sample;
- warm-up, then timed windows;
- repeats in alternating order;
- all five DLCs canonical;
- hardware and build recorded.

**Results** separate:
- native execution, static analysis and stub tests;
- the theoretical bound and the observed floor.

Raw outputs stay local, outside Git, and their paths are reported.
