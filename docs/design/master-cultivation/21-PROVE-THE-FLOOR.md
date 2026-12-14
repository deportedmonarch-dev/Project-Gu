# 21. "Prove the Floor": engineering methodology for hard scalability problems

Part of the [Master Cultivation Design Specification](README.md). **Status: standing methodology, recorded by the owner on 2026-12-14 ([S26](../../DECISIONS.md#strategy-and-process)) as a future engineering capability.** No optimization campaign or implementation is authorized by this page; each use needs its own assignment.

## Purpose

For a few hard engineering problems, "fast enough on the fixture" is not good enough evidence. Prove the Floor asks two questions:
- how close to the practical minimum cost the design can get;
- what that minimum actually is.

It answers both with reproducible measurements, not estimates. It lets the project promise scale, such as many immortals, large populations and long campaigns, on evidence.

## When to apply it

**Apply selectively,** to substantial engineering and scalability hurdles:
- immortal aperture persistence: loading, unloading and restoring environments (L2, research R2, R3, R6);
- internal time simulation and background settlement (IM4, R5);
- off-map immortals and abstract environments at scale (IM3, R4);
- Society Core population scaling;
- complex autonomous systems at colony scale, such as autonomous cultivation and autonomous industries.

**Do not apply it** to ordinary development chunks. They keep the normal [risk tiers](../../VERIFICATION-TIERS.md), including T4 measurement where a scaling risk is relevant. Prove the Floor is never a mandatory optimization campaign.

## The protocol

1. **Fix the functional contract first.**
   - List the approved gameplay behaviour the system must keep, as **immutable acceptance criteria**: correctness, conservation, identity, custody, save-and-load continuity and the observable behaviour the player relies on.
   - These criteria cannot be relaxed during the campaign to improve a number. Changing them needs an owner decision.
   - Approved gameplay functionality is never removed to reach a target.
2. **Set ambitious, measurable targets.** Per unit of scale, for example:
   - tick cost per environment or per pawn;
   - managed memory per record;
   - save bytes per record;
   - load and restore time;
   - settlement cost per simulated day.

   Each target names its fixture and its budget, for example the share of a 60 TPS frame at a stated count.
3. **Build a reproducible benchmark.** Use the S14 method as the baseline:
   - prepared saves with SHA-256;
   - fixed seeds;
   - fresh processes for each sample;
   - warm-up, then timed windows;
   - repeats in alternating order;
   - all five DLCs, with Core-only as a smoke test;
   - the hardware and build recorded.

   Raw outputs are kept locally outside Git, and their paths are reported.
4. **Measure comprehensively:**
   - mean, p50, p95, p99 and maximum tick time, and TPS;
   - managed heap, working set and GC allocations;
   - save size, load time and generation time;
   - per-operation timings, such as unload, restore, settle and materialize;
   - the variation between repeats.
5. **Find the floor, with evidence.**
   - Measure the baseline that cannot be beaten, such as an empty colony, a bare loaded map or a data structure's lower bound.
   - Profile and decompose the cost above that baseline.
   - Change one thing at a time, and run the benchmark again after every change.
6. **Stop on a defined rule.**
   - The result is within the stated distance of the floor;
   - **or** returns have measurably diminished;
   - **or** the floor is shown to be out of reach, with the reason.

   Every campaign has a time box set in its assignment.
7. **Report:**
   - target, achieved and floor, side by side;
   - what was proven and what remains open;
   - which acceptance criteria were checked and how.

   Unmeasured claims are never reported as results. Static analysis, stub tests and native execution stay separate.

## Use in assignments

A research or performance assignment that adopts Prove the Floor states, at the top:
- its acceptance criteria;
- its targets;
- its benchmark fixture;
- its time box;
- its stop rule.

The current candidates are marked in the [immortal research list](18-IMMORTAL-SLICE-PLAN.md#187-bounded-research-assignments). Society Core population scaling is a candidate when that work is assigned.
