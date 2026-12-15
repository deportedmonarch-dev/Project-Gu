# 9. Cultivation balance model

Part of the [Master Cultivation Design Specification](README.md). Added by [Amendment 1](11-AMENDMENT-1.md). **Status: PROPOSED. No number here is ratified.** The review withdrew the earlier per-rank multiplier sketch and asked for a lightweight mathematical model instead. This is that model. It is a script, not a native game run.

- **Script:** [`tools/balance-model.js`](tools/balance-model.js). Run `node balance-model.js > ../10-BALANCE-MODEL-RESULTS.md` from `tools/`. It takes about two seconds.
- **Results:** [10-BALANCE-MODEL-RESULTS.md](10-BALANCE-MODEL-RESULTS.md), generated. The numbers quoted below come from it.

## 9.1 What it models

It simulates one cultivator day by day, from Rank 1 Initial to Rank 5 Peak. Each scheme and profile gets 400 seeded runs. Breakthrough outcomes are the only random element. All quantities are raw essence units, where 100 is a full sea at 100 % aptitude. That is the convention of the [aptitude spec](../../APTITUDE-SPEC-0.1.1.md) and [Rank 1 foundation](../../RANK-1-CULTIVATION.md).

| Review factor | How the model represents it | Source |
|---|---|---|
| Aptitude | Sea capacity at the grade midpoint (D 30, C 50, B 70, A 90). Recovery per hour of 2 / 4 / 6 / 8. Base breakthrough chance by grade. | Capacity and recovery: implemented [impl]. Breakthrough chance: [A] |
| Essence quality | Rank 1 walls are 24 / 80 / 224 nourishment, which is 24 / 40 / 56 raw at each stage's own quality (weights 1 / 2 / 4). Higher ranks scale the raw requirement by *k* per rank. | [impl], then [A] |
| Actual daily cultivation hours | Hours per day in the Cultivate schedule, by profile (3 / 4 / 6 / 8). | [A] |
| Recovery and storage capacity | Recovery runs all day. While resting, recovery is capped by the sea's capacity, so a small sea wastes recovery overnight. | [impl] rates; [A] day structure |
| Rank-dependent nourishment rates | How many raw units per hour a cultivator can pour into the walls. Flat or rising with rank, depending on the scheme. | [A] |
| Primeval stones | 15 raw units per stone, absorbed during Cultivate hours (at most 2 stones per hour), drawn only when recovery falls short. One spring makes 1 stone a day [impl]. | Stone value [A] (CR46) |
| Breakthroughs and setbacks | At Peak, the cultivator fills the sea and then attempts. Each attempt spends a full sea. Chance = grade base + aid − 5 % per rank above 1. A failure causes 3 days of strain. Essence left after a success stays (Ch. 92 per review) and nourishes at half value. | [A]; mixed essence [C·R 92] |
| Cultivation aids | Liquor Worm upgrades a share of the essence spent, which doubles its nourishment [I]. Relic Gu skip the Upper→Peak wall, one per rank [C?, CR3]. Cultivating at a spring adds 25 % recovery [A]. A breakthrough aid adds to the success chance [A]. | as marked |
| Investment levels | Four profiles plus an aptitude × investment matrix. | [A] |

### Profiles

| Profile | Grade | Cultivate hours | Stones per day (start bank) | Liquor Worm share | Relic Gu per rank | Spring site | Breakthrough aid |
|---|---|---:|---|---:|---:|---|---:|
| Poorly resourced | D | 3 | 0 (0) | 0 | 0 | no | 0 |
| Ordinary | C | 4 | 0.5 (10) | 0 | 0 | no | 0 |
| Wealthy | B | 6 | 3 (60) | 25 % | 1 | yes | +10 % |
| Exceptional | A | 8 | 6 (120) | 50 % | 1 | yes | +15 % |

"Exceptional" means an A-grade talent who also gets lavish clan backing, like a clan's chosen genius. The matrix in the results separates talent from wealth.

## 9.2 Canon context: early Gu Yue clan expectations

The review asks for Chapter 4's clan expectations as contextual benchmarks. I could not retrieve the chapter text (Amendment 1), so the specifics are a **research item (CR5, CR48)**, not stated here as canon. What I am confident of from the early chapters [C?]:
- The clan's newly awakened youths are graded A to D.
- Most clan Gu Masters stay at low ranks.
- Higher ranks mark elders and leaders.
- Rank 5 is exceptional in the region.
- Resources matter as much as talent.

The model turns that shape into two **adjustable anchors** [A], set at the top of the script (`TARGETS`):
1. An ordinary C-grade clan member reaches **Rank 2 in about one RimWorld year** (60 days).
2. A wealthy B-grade reaches **Rank 5 Peak in about 15 RimWorld years**, inside the owner's twenty-year campaign, leaving room for ascension.

When Chapter 4 is checked, change the anchors and rerun the script.

## 9.3 Schemes compared

| Scheme | Rank 1 walls | Per-rank *k* | Nourishment per hour | Purpose |
|---|---|---|---|---|
| S0 | as implemented | 4 | 10, flat (today's rate) | The withdrawn Q8 sketch, extrapolated |
| S1 | as implemented | 4 | 30, flat | Same walls, essence-limited |
| S2 | as implemented | 3 | 10, × 1.5 per rank | The earlier "scale nourishment with rank" idea |
| **S3** | **× 37** | **2.6** | **40, flat** | **Calibrated to the two anchors** |

## 9.4 Findings

1. **Today's Rank 1 is a prototype pace.** Under S0–S2, every profile reaches Rank 2 within about 0.1 RimWorld years (a few days). Canon pacing needs much larger walls. Calibration puts the factor near 37 (S3).
2. **At today's nourishment rate, hours decide everything.** Under S0, essence is never the limit on any day, and **stones are never spent on walls** (0 stones used). Aptitude matters only through breakthrough odds. That contradicts the aptitude spec's constraint that stones should let wealthy, low-aptitude cultivators keep up. It also shows that my earlier claim that stones would "roughly double the pace" was wrong at today's rate.
3. **Fast nourishment makes essence the limit, and then everything the review listed matters.** Under S1 and S3, aptitude (capacity and recovery), stones, the Liquor Worm and Relic Gu all change the pace. **Storage capacity matters**: a small sea fills overnight and wastes the rest of its recovery.
4. **The calibrated scheme (S3)** gives, as medians in RimWorld years:

   | Profile | Rank 2 | Rank 3 | Rank 4 | Rank 5 | Rank 5 Peak |
   |---|---:|---:|---:|---:|---:|
   | Poorly resourced D | 2.1 | 7.6 | 21.6 | >50 | >50 |
   | Ordinary C | 1.0 | 3.7 | 10.6 | 28.4 | >50 |
   | Wealthy B | 0.2 | 0.7 | 2.1 | 5.6 | 14.7 |
   | Exceptional A | 0.1 | 0.4 | 1.0 | 2.9 | 7.5 |

   That fits the canon shape [C?]. Most clan members stay at Ranks 1–3 for a campaign. Backed talents reach Rank 5 and can attempt ascension within twenty years.
5. **The multiplier *k* depends on Rank 1.** With S3's Rank 1, a wealthy B-grade reaches Rank 5 Peak in 8.4 years at *k* = 2.2, 14.7 at 2.6, 24.0 at 3 and more than 50 at 4. Even the exceptional A-grade needs 34.5 years at *k* = 4. So with a canon-paced Rank 1, the plausible band is about 2.2–2.8, and *k* = 4 would put Rank 5 out of reach in any campaign. With today's fast Rank 1, a larger *k* is needed. **Choose the Rank 1 pace first, then *k*.**
6. **Wealth outweighs talent, by about 4 to 2.** At equal investment, A-grade reaches Rank 5 Peak about twice as fast as D-grade (wealthy: 12.0 against 25.9 years). At equal talent, wealthy backing is about four times faster than poverty (A-grade: 12.0 against 48.0). Canon stresses resources heavily, so this may be right. If not, the levers are stone value, stone income and absorption rate.
7. **Relic Gu are the strongest single aid.** Removing them moves a wealthy cultivator from 14.7 to 27.3 years. If canon confirms a full minor-stage advance (CR3), keep the effect and control it with rarity and price.
8. **Stones and the Liquor Worm are meaningful, not dominant.** With no stone income it takes 20.5 years; doubling stone income or stone value gives 11.5. Without the Liquor Worm it takes 18.3.
9. **Mixed-rank essence (Q4) has no measurable effect on pace.** Each attempt spends most of the sea, so little is left over. Q4 is an accounting and presentation decision, not a balance one.
10. **Setback length barely matters at these failure rates.** Raising it from 3 to 10 days changes 14.7 years to 14.8. Breakthrough risk works as drama and as a reason to prepare, not as a brake on pace.
11. **Cultivate hours matter, but they do not dominate.** Wealthy B goes from 16.1 years at 4 hours to 12.4 at 10 hours. The schedule (PA-7) is meaningful without becoming a grind.

## 9.5 Recommendations for deliberation

- **Decide the Rank 1 pace before *k*** (Q8, amended). Recommended: re-base Rank 1 toward the S3 calibration and make nourishment fast enough that essence, not hours, is the usual limit. This changes accepted (provisional) Rank 1 numbers. Saved paid nourishment and stages stay valid, so no data is lost; in-progress cultivators simply face a longer wall. The RankOne test fixtures change, and owner acceptance is needed.
- **Treat S3 as a starting point, not a ratified value.** Check it against Chapter 4 (CR5, CR48) and stone value (CR46), then rerun.
- **Keep breakthrough risk for drama.** Its pace cost is small, so the harsher options in Q3 cost players little time and add tension.
- **Mixed-rank essence** can follow canon (Ch. 92) at no balance cost.
- **Expose pace as a mod setting** (register X.10), so players can compress the campaign without code changes.

## 9.6 Limitations

- It models a single cultivator, not competition for a clan's stones. Stone income per profile stands in for allocation.
- It ignores combat use of essence, Gu feeding costs, injuries, and time lost to other work.
- Breakthrough chances, stone value, absorption rate and aid strengths are placeholders [A].
- Canon benchmarks are unchecked (§9.2).
- It does not model mortal ranks beyond 5 or ascension.
- No native game run was made, as the review instructed.

## 9.7 Q8 recalibration: accelerated default pacing

> **Partly superseded by §9.8 (2026-12-14).** The owner's breakthrough decision (MC2) replaces this section's generic success roll, failure wall cost and per-grade wall multipliers with a circumstance-driven assault and continuous aptitude percentages. The pacing targets, presets and principles here still apply. Q8 mode is kept so its results stay reproducible.

**Decision.** The owner approved Q8 on 2026-12-14 ([P3](../../DECISIONS.md#progression)): an accelerated default preset, custom pacing and an optional slower canon-inspired preset. The 37-fold Rank 1 increase from §9.4 is **not** adopted. The same decision made "respect the player's time" a standing principle ([S25](../../DECISIONS.md#strategy-and-process)).

- **Script:** `node balance-model.js q8 > ../13-Q8-RECALIBRATION-RESULTS.md`, about 5 seconds. The default mode still reproduces the Amendment 1 results exactly; this was checked after every change.
- **Results:** [13-Q8-RECALIBRATION-RESULTS.md](13-Q8-RECALIBRATION-RESULTS.md), generated. The numbers below come from it.

### Targets and how each requirement is tested

| P3 requirement | How the model tests it |
|---|---|
| Exceptional A-grade to Rank 5 Peak in about 1–2 years | Median of the "Exceptional" profile |
| Wealthy B-grade in about 2–4 years | Median of the "Wealthy" profile |
| Aptitude is the primary intrinsic determinant | At equal (wealthy) investment, the D/A time ratio exceeds what wealth alone does to a B-grade (ordinary/wealthy) |
| Wealth is a significant supplementary advantage | Ordinary/wealthy B-grade ratio at least 1.5×, and below the aptitude ratio |
| Cultivation aids, preparation, proficiency and opportunities meaningfully influence advancement | Removing any one slows a wealthy B-grade by at least 10 % |
| Passive replenishment and repetitive cultivation alone are insufficient | The same B-grade, same hours, with no stones, aids, preparation or opportunities, is at least 2× slower |
| C- and D-grade limits grow with rank, with no absolute ceiling | Mean time per rank relative to a B-grade rises from Rank 1→2 to 4→5, at both ordinary and wealthy investment; a lavishly backed D-grade still reaches Rank 5 Peak |
| Respect the player's time | 4 or 10 Cultivate hours a day differ by less than 1.5× |
| Player and NPC cultivators follow consistent rules | By construction: one rule set for every cultivator. This is a design rule, not something the model can test. |

The 10 %, 1.5×, 2× and 20 % thresholds are **my operational stand-ins** for "meaningful", "significant" and "increasing". Change them if they don't match your intent.

### Calibrated values (all [A], under deliberation)

- **Accelerated default:** Rank 1 walls **×7.25** (not ×37), per-rank multiplier ***k* = 2.8**, nourishment 40 per Cultivate hour.
- **Canon-inspired preset:** the same rules with every wall **×17**.
- **Custom pacing:** one multiplier on every wall. The results show ×0.5, ×1, ×2 and the canon preset.

### Mechanics added for Q8

These apply only in Q8 mode, so the Amendment 1 results stay reproducible:
- **Stones scale with aptitude.** Absorption rate is proportional to sea capacity, and yield per stone is D 0.5, C 0.75, B 1.0, A 1.25.
- **Aptitude widens with rank.** Below B-grade, walls grow faster with rank: C ×1.15 and D ×1.25 per rank. There is no ceiling.
- **Breakthroughs need preparation.** Unprepared success is D 45 %, C 55 %, B 65 %, A 75 %, minus 7 % per rank above 1. Preparation (protectors, a formation, aids, timing) adds 5 / 10 / 20 / 25 % by profile. A failure costs the Upper→Peak wall (in effect a fall back to Upper) and 7 days of aperture strain.
- **Cultivation proficiency.** Up to +35 % wall efficiency after two years of practice, counted in days of practice, not hours.
- **Exceptional opportunities.** Finds, special sites and insights arrive 0.5 / 1 / 1.5 / 2 times a year by profile. Each is worth half the rank's standard wall, or +15 % on the next breakthrough at Peak.
- **Spring sites.** Cultivating at a spring gives +25 % wall nourishment. Extra recovery would be wasted, because the sea's size caps it overnight.
- **Relic Gu are rarer.** A wealthy clan gets one every other rank; lavish backing gets one per rank.

### Results (median RimWorld years to Rank 5 Peak)

| Profile | Accelerated default | Canon-inspired preset |
|---|---:|---:|
| Exceptional A (lavish) | **1.2** | 5.8 |
| Wealthy B | **3.3** | 14.5 |
| Ordinary C | 14.7 | >50 |
| Poorly resourced D | 42.2 | >50 |

| Grade \ investment | Poor | Ordinary | Wealthy | Lavish |
|---|---:|---:|---:|---:|
| D | 42.2 | 27.9 | 12.2 | 5.8 |
| C | 21.6 | 14.7 | 6.5 | 3.0 |
| B | 10.4 | 7.5 | 3.3 | 1.6 |
| A | 8.1 | 6.2 | 2.6 | 1.2 |

**All criteria are met:**
- **Aptitude:** D/A is 4.6×, against 2.3× for wealth.
- **Aids, removed one at a time:** stones 1.30×, Liquor Worm 1.16×, Relic Gu 1.13×, spring site 1.16×.
- **Preparation, proficiency and opportunities, removed one at a time:** preparation 1.19×, proficiency 1.13×, opportunities 1.41×.
- **No stones, aids, preparation or opportunities:** 3.7× slower.
- **Hours:** 4 or 10 hours a day give 3.5 or 3.0 years.
- **The C-grade gap rises** from 1.4 to 2.1, and the D-grade gap from 2.6 to 4.6 (wealthy investment).

### Findings and cautions

1. **Rank 1 needs about a sevenfold increase, not 37-fold.** The ordinary C-grade still reaches Rank 2 in about 0.2 years. Saved progress stays valid. The RankOne fixtures and owner acceptance are still needed (risk A14).
2. **Reaching the criteria took iteration, and every adjustment is an [A] assumption,** not canon:
   - The first calibration met the pace targets but let wealth outweigh aptitude (3.6× against 2.8×). One Relic Gu per rank was the main cause.
   - The spring site added only 5 %.
   - Time-based opportunities worth a share of the *current* wall rewarded slow cultivators for waiting, which hid the growing aptitude gap. They are now valued at the rank's standard wall.
   - Preparation mattered only once a failed breakthrough had a real cost.
3. **A defect was found and fixed during this work.** An opportunity could complete Rank 5's last wall and trigger an extra breakthrough on the same day, pushing simulated cultivators to "Rank 6–9". The stop check now runs after opportunities.
4. **Ordinary C-grades reach Rank 5 Peak in about 15 years under the accelerated default.** Because NPCs follow the same rules, the world's rank distribution will depend on how NPC resources, deaths and opportunities are generated. Without that, a long campaign could fill with Rank 5s. The NPC cultivator chunk (Chunk 10) must model this.
5. **Pace multipliers are not linear.** Opportunities arrive per year, not per wall. Under slower presets they are worth relatively more, so the canon preset needs ×17 rather than ×5 to reach about 15 years.
6. **Variance is wider now** (wealthy B: P10–P90 2.5–4.2 years). Breakthrough failures and opportunities make individual careers diverge, which suits a society simulator.
7. **Still provisional:** stone value, breakthrough odds, aid strengths, opportunity rates, proficiency, the grade-by-rank factors and the thresholds. The decision expects modelling and playtesting before final numbers.

## 9.8 Q3: circumstance-driven breakthroughs

**Decisions.** On 2026-12-14 the owner ratified the breakthrough model and the rest of the mortal cultivation questions ([MC1–MC8](../../DECISIONS.md#mortal-cultivation-chunk-6-ratification)), and asked for a recalculation with the ratified mechanics and realistic cultivation schedules ([P3](../../DECISIONS.md#progression)).

- **Script:** `node balance-model.js q3 > ../14-Q3-BREAKTHROUGH-RESULTS.md`, about 6 seconds.
- **Results:** [14-Q3-BREAKTHROUGH-RESULTS.md](14-Q3-BREAKTHROUGH-RESULTS.md), generated. The numbers below come from it.
- **Regression:** the default mode and Q8 mode still reproduce their published results exactly.

### Canon checked for this section

Chapters 91, 92, 148, 152 and 273 were read in an online translation by a fetch agent and paraphrased. I didn't read them myself, and the translation is unofficial; the label is **[C·V n]** ([canon research](07-CANON-RESEARCH.md)). **Chapter 19 could not be reached.**

| Chapter | What it establishes |
|---|---|
| 91 | The breakthrough is an assault: essence attacks the crystal wall and cracks form. The attack must be continuous; after a pause of more than about fifteen minutes the wall fully recovers and the attempt restarts. Essence recovery must stay slightly above crack recovery. Stones are "the driving force". A rank-2 push needs at least 55 % essence, so C-grades at 55–59 % can pass from a full sea. Most C-grades reach Rank 2 and very few reach Rank 3; for B and A grades it is "not difficult". A Liquor Worm–type support Gu can help break the barrier. A talent-raising worm exists. |
| 92 | The Rank 1→2 attempt ran four days and three nights without stopping. Essence fell from about 44 % to 13 %, then the wall broke and was replaced by a new wall. Rank 1 essence stayed mixed with the new Rank 2 essence. Exhaustion followed, and he slept about a day. Absorbing stones while attacking is very draining and needs experience and precise matching. |
| 148 | For a C-grade, Rank 2→3 by the normal route is "almost an impossible barrier"; in his first life he stayed at Rank 2 Peak for over a century. The Man-Beast Life Burial Gu is specialized for Rank 2→3, with a costly, grim recipe. |
| 152 | With the Man-Beast Gu, the wall broke after 38 % of the sea was spent. Its black-red essence cannot power Gu, pollutes the walls and lowers aptitude; repeated expulsion reduced the impurity but did not remove it. |
| 273 | With Bone Flesh Unity Gu, a partner's essence was converted into his own during the Rank 2→3 breakthrough, which took six hours instead of an estimated day or more. More than half of the lower-rank essence remained afterwards. Higher-quality essence is needed to push lower-rank essence up. |

Not found in these chapters: Relic Gu (CR3 stays open), lasting damage from an ordinary failed attempt, essence leakage, and Gu pressure on the aperture.

### Model

All values are [A] unless the source column says otherwise.

| Element | Rule |
|---|---|
| Aptitude | A percentage drawn per cultivator within the grade band (D 20–39 %, C 40–59 %, B 60–79 %, A 80–99 %). Capacity equals the percentage; recovery and stone handling scale with it continuously. There are no per-grade multipliers, so limits must emerge. |
| Minor stages | Accumulated wall nourishment as in Q8; never erased. Calibrated Rank 1 walls ×4 and *k* = 3.5 meet the P3 targets. |
| Major breakthrough | An assault. Wall integrity is 55 at Rank 1 [C·V 91] and grows ×1.4 per rank. Cracks heal at 2 per hour at Rank 1, growing ×1.5 per rank. Damage comes from the sea (burst) plus recovery and stones absorbed during the assault (sustained), weighted by essence potency. The assault must break the wall within one session. |
| Session | A RimWorld pawn must eat and sleep, so one session of 8 (poor), 12 (ordinary), 16 (wealthy) or 20 (lavish) game hours stands in for canon's four days. Preparation (sealed chamber, provisions, protectors) lengthens it and lowers the hourly chance of a concentration lapse (1/40 to 1/400). |
| Failure | A lapse or a premature attempt wastes essence, stones used and time, plus a day of exhaustion [C·V 92]. Walls and nourishment are untouched. |
| Stones during an assault | Up to 3.6 essence per hour at 70 %, scaled by aptitude and by skill from novice (×0.6) to expert (×1.4), because it is draining and needs experience [C·V 92]. Skill comes from days of cultivation practice. |
| Aids | Each keeps its own effect. **Liquor Worm:** nourishment as in Q8, plus +25 % assault potency [C·V 91, mechanism I]. **Relic Gu:** skips the Upper→Peak wall [C?]. **Essence transfer** (Bone Flesh Unity–style): +30 burst and +3 per hour [C·V 273]. **Man-Beast Life Burial Gu:** Rank 2→3 only, +50 burst and −2 aptitude points permanently [C·V 152]. **Aptitude-raising Gu:** +10 points, found 0.01 to 0.05 times a year by means [C·V 91, 273]. |
| Opportunities | 0.5 to 2 a year by means. Each gives half a standard wall, or 20 stones while waiting at Peak. A potency bonus at Peak was tried and rejected: even +5 % erased the C-grade Rank 2→3 barrier. |

### Results

**Natural barriers by aptitude** (analytic, ordinary 12-hour session, ample stones):

| Aptitude | Novice | Expert | + Liquor Worm | + essence transfer |
|---|---:|---:|---:|---:|
| 25 % | 1 | 1 | 2 | 4 |
| 35 % | 1 | 2 | 3 | 4 |
| 44 % | 2 | 3 | 3 | 5 |
| 55 % | 3 | 3 | 4 | 5 |
| 65 % | 3 | 4 | 5 | 5 |
| 80 % | 4 | 5 | 5 | 5 |
| 95 % | 5 | 5 | 5 | 5 |

The 44 % row matches canon: a novice C-grade can reach Rank 2 with stones, and Rank 3 needs experience (ch. 91, 148).

**Within a 20-year campaign at ordinary investment,** the most common highest rank is D 2, C 3, B 4 and A 5, exactly the ratified tendencies. Lavish means lift D to 4 and C and B to 5.

**Time to Rank 5 Peak** (median RimWorld years, accelerated default):

| Grade \ investment | Poor | Ordinary | Wealthy | Lavish |
|---|---:|---:|---:|---:|
| D | >50 | >50 | >50 | 42.1 |
| C | >50 | >50 | 26.2 | 2.7 |
| B | >50 | >50 | **3.1** | 1.6 |
| A | 14.9 | 5.9 | 2.8 | **1.3** |

**All criteria are met:**
- **P3 targets:** exceptional A-grade 1.3 years; wealthy B-grade 3.1 years.
- **Tendencies:** D 2, C 3, B 4, A 5 at ordinary investment, and every A-grade with ordinary means reaches Rank 5 Peak within 20 years.
- **Overcoming limits:** a 40 % C-grade passes Rank 2→3 in 20 % of cases with ordinary means. Each of these alone raises that to 98–100 %: preparation, a Liquor Worm, essence transfer, the Man-Beast Gu, or an early aptitude-raising Gu.
- **Pace influences** (wealthy B-grade, one removed at a time): stones 1.37×, Liquor Worm 1.43×, Relic Gu 1.14×, spring site 1.14×, proficiency 1.53×, opportunities 1.63×.
- **Passive replenishment** with no stones, aids, preparation or opportunities never reaches Rank 5 Peak.
- **Canon-inspired preset** (walls ×25, the end of the search range): wealthy B-grade 10.9 years, exceptional A-grade 5.7.

### Findings and cautions

1. **Rank 1 walls rise about fourfold, not 37-fold** (Q8 mode had ×7.25). The breakthrough barrier now does part of the pacing work that larger walls did before.
2. **Aptitude now dominates outcomes far more than in Q8 mode.** A wealthy C-grade takes 26 years to Rank 5 Peak against 3.1 for a wealthy B-grade, and an ordinary B-grade mostly stops at Rank 4. This is what MC2 asks for, but it is a large gap. The levers that narrow it are the aids, assistance and opportunities listed above.
3. **The barrier is sensitive to anything that boosts assault potency.** That is why a potency opportunity was rejected and why Liquor Worm's assault effect needed an owner decision (now C6-D1; see the [implementation plan](16-CHUNK-6-IMPLEMENTATION-PLAN.md#163-implementation-decisions-resolved) and §9.9). Canon says it "helps"; how it helps at Peak is unknown, and today's Liquor Worm cannot refine Peak essence.
4. **Proficiency in absorbing stones during an assault is now load-bearing:** it is the main way an unaided cultivator moves up one barrier. This is the first concrete consumer of practical proficiency (P1, P2).
5. **The session length decides feasibility.** It stands in for canon's multi-day assaults and is an [A] choice. Changing 12 hours changes the barriers. It also makes preparation (provisions, chamber, protectors) matter.
6. **Poorly resourced cultivators make many premature attempts** (about 49 over 50 years). They cost only essence and time, but the game should explain to the player why an attempt is hopeless (observable gameplay).
7. **Lower-rank essence** after a breakthrough is modelled as 25 % of the sea with no further effect. Its value against higher-rank walls is still unverified (MC3, CR2).
8. **The canon-inspired preset can't reach 15 years for a wealthy B-grade within the ×25 range** (10.9 years), because barriers don't scale with pace. Lengthening the session limit or raising barrier values under that preset would be the lever.
9. **Not modelled:** structural integrity and leakage (beyond Man-Beast's aptitude loss), backlash, regression, death, NPC resource distribution, and the effect of essence-quality selection on abilities. These are design rules in the [register](01-DESIGN-REGISTER.md#i4-breakthroughs-and-cultivation-methods), not calibrated numbers.

## 9.9 Chunk 6 final decisions: the Liquor Worm recalibration

Owner decision C6-D1 (2026-12-14): model the Liquor Worm by genuine essence-quality interactions, with Chapter 29 as the reference, not by an assistance bonus. Run `tools/balance-model.js c6`; results in [22](22-C6-BALANCE-RESULTS.md). q3, q8 and the default mode still reproduce [14](14-Q3-BREAKTHROUGH-RESULTS.md), [13](13-Q8-RECALIBRATION-RESULTS.md) and [10](10-BALANCE-MODEL-RESULTS.md) exactly (checked byte for byte; the working copy of 10 differs only in CRLF line endings).

### Canon checked on 2026-12-14

An online translation of Chapters 29, 34, 43 and 44 was checked (fan translation; wording may differ from the official release):

| Fact | Chapter |
|---|---|
| A tenth of the sea sent through the worm "was left with 5 %"; "to condense out 5 % of middle stage primeval essence I would need to use 20 % of initial stage". The ratio is **4:1 by volume**, about 180 % of essence for a full 44 % sea. | 29 |
| The worm "increase[s] it by a small realm rank": one minor stage of quality | 29 |
| Green bamboo wine: twenty jars for forty stones, enough to "support the Liquor worm for a long time" | 29 |
| Refined essence: "the efficiency is at least twice"; Moonlight Gu activated with it is "far stronger" | 34 |
| The two qualities sit as layers that do not mix; the refined layer grows as the worm keeps working | 43 |
| "Useless to a Rank two or Rank three Gu Master as they are unable to refine their primeval essence any further with it"; "an extremely precious Gu worm" for Rank 1 | 43, 44 |
| No passage uses refined essence for a stage or rank breakthrough | 29, 34, 43, 44 |

### What changed in the c6 mode

1. **Conversion:** 4 units of a stage become 1 unit of the next stage, which nourishes at ×2 [C·V 29, 34]. **Rank 1 only** [C·V 43, 44]. Peak essence has no higher stage, so there is **no major-breakthrough bonus**. q3 gave wealthy and lavish profiles +25 % assault potency and +25–50 % nourishment; both are removed.
2. **Nourishment throughput, grounded in the shipped rule.** q3 let a cultivator pour 40 volume per seated hour [A], a limit that never binds, so supply always decided the pace. Under that rule a 4:1 conversion at ×2 potency always loses essence, so the Liquor Worm could never help, contrary to canon. c6 uses the shipped rule: a nourishment pulse every 250 ticks consumes at most one raw essence, which is 10 per hour [impl: `Hediff_Aperture.Cultivation.cs`, `NourishmentPulseTicks`]. With that limit, refining pays only when stones supply the extra volume: **the worm turns stones and wine into time**, which is the trade Fang Yuan makes.
3. **Wine:** 10 stones a year while at Rank 1 [price C·V 29; rate A].
4. The **session lengths** are relabelled as a balancing reference (C6-D5). The model's arithmetic is unchanged.

Nothing else changed. The adaptation-labelled assault values (σ = 3.6, wall growth ×1.4, repair ×1.5) keep their q3 values.

### Results

| Measure | q3 | c6 |
|---|---|---|
| Liquor Worm, 44 % C-grade, days to Rank 2 (ordinary / wealthy / lavish means) | not modelled separately | 25 vs 29 (1.16×) / 12 vs 16 (**1.33×**) / 7 vs 9 (1.29×) |
| Exceptional A-grade (lavish) to Rank 5 Peak | 1.3 y | 1.5 y |
| **Wealthy B-grade to Rank 5 Peak** | 3.1 y | **6.0 y (target 2–4: not met)** |
| Tendencies at ordinary means (D, C, B, A) | 2, 3, 4, 5 | 2, 3, 4, 5 |
| 40 % C-grade passing Rank 2→3: base and lift per aid | 20 %; +78 to +81 | 21 %; preparation +79, transfer +79, Man-Beast +73, aptitude Gu +79; Liquor Worm +0 (canon) |
| Calibrated walls | ×4, k = 3.5 | ×9.5, k = 1.6 (the search range's lower edge) |
| Canon-inspired preset, wealthy B / exceptional A | 10.9 / 5.7 y | 15.5 / 7.4 y |

**Where the wealthy B-grade stalls:** it reaches Rank 4 in 1.0 year but Rank 5 only at 4.8. In q3 the +25 % assault bonus carried wealthy B-grades over the Rank 4→5 wall. That bonus was a stand-in for "helps break the barrier" [C·V 91]. Canon now shows the Liquor Worm cannot do this above Rank 1, so Chapter 91's remark is better read as referring to a different Gu (CR50).

### Acceptance criteria: what changed and why

Every q3 criterion is kept, with the same thresholds. Two are **scoped for the Liquor Worm only**, and the scoping is written into the criterion text in [22](22-C6-BALANCE-RESULTS.md):
- "Each aid lifts the 40 % C-grade past Rank 2→3 by at least 10 points" no longer requires the Liquor Worm. Canon gives it no use at Rank 2 (C6-D1, [C·V 43, 44]). Its measured lift is still printed (+0).
- "Removing one aid slows a wealthy B-grade by at least 10 %" no longer applies to the Liquor Worm, which cannot affect a campaign beyond Rank 1. Its measured value is still printed.

In their place, one **new criterion, fixed before the run:** a 44 % C-grade with wealthy means reaches Rank 2 at least **1.25× faster** with a Liquor Worm. Result: 1.33×, met. No other threshold was changed or relaxed.

**Criteria not met in c6** (reported, not hidden):
1. **P3 wealthy B-grade 2–4 years: 6.0 years.** A ratified target.
2. **Each other aid slows a wealthy B-grade by at least 10 %:** stones 0.74×, Relic Gu 0.55×, spring site 0.56× (values below 1 mean removing the aid did not slow the median at all). In a regime where the Rank 4→5 wall decides the outcome, minor-stage aids stop mattering and these comparisons mostly measure sampling noise. Proficiency 7.6× and opportunities "never" pass.

### Recalibration attempts (bounded, not adopted)

Two grids were run on scratch copies against the **unchanged** criteria:

| Varied (adaptation values) | Effect |
|---|---|
| Wall growth per rank, 1.25–1.34 (was 1.4) | Wealthy B-grade back to 2.7–2.9 y and the Liquor Worm criterion met. At 1.34, tendencies and lavish lift are met too. But the Rank 2→3 barrier collapses (**100 %** of 40 % C-grades pass with ordinary means), and Relic Gu and site stay at 1.04–1.09×. |
| Stone absorption during an assault, σ 4.2–6.0 (was 3.6) | At 4.2–4.8, P3 targets, tendencies, lavish lift and the Liquor Worm criterion are all met. The Rank 2→3 barrier again collapses to 100 %, and Relic Gu stays at 1.06–1.07×. Above 5.4, tendencies break. |

**Finding:** the Rank 2→3 barrier criterion sits on a cliff. The assault planner is deterministic, so a given aptitude either can or cannot break a wall within a session. Small changes to σ or `w` flip the whole 40 % band at once (21 % → 100 %). With the canon Liquor Worm, the q3 value set cannot meet the B-grade target and the barrier criterion together. No set tried satisfies all criteria. Stopping here follows the bounded-attempts policy; fitting further would risk tuning the model to pass rather than to describe the game.

### Next modelling step (planning-only, needed before deliverable C fixes its values)

**M1, about 1–2 days.** Make breakthrough feasibility continuous instead of a cliff, so that circumstances shift probabilities rather than flip whole bands:
- vary concentration and repair within a session;
- vary the stones available;
- add a persistent session's pause and resume (C6-D5), which also gives the model the multi-day assaults canon describes.

Then refit `w`, σ and the walls against the unchanged criteria. If the B-grade target still cannot be met without collapsing the barrier, the trade-off goes to the owner: the P3 B-grade target or the P4 barrier strength. Neither is relaxed here. Until M1, Chunk 6 deliverables A, P, B, E and the F content can proceed; only C's breakthrough values wait on it.

## 9.10 Model v2: corrections before M1

The ChatGPT review of `e38b956` (R1) asked for a corrected method before any further calibration. `tools/cultivation-model-v2.js` is a versioned successor. `balance-model.js` and reports 10, 13, 14 and 22 are unchanged and still reproduce exactly. Results: [24](24-MODEL-V2-RESULTS.md) (`--refit`). Two further runs are quoted below, each with its command.

### What v2 corrects (review items 1–10)

| # | Correction |
|---|---|
| 1 | **Paired cohorts.** Every scenario of a grade runs the same cultivators, with the same aptitudes and seeds. |
| 2 | **Separate random streams** per cultivator: attributes, opportunities, assistance, interruptions, impatience. Each is drawn on a fixed daily schedule, so an ablation never shifts another stream. |
| 3 | **Proficiency rules are switchable:** per cultivation day (as in q3), per practice hour, fixed expert, none. |
| 4 | **Two stone ablations:** *no purchased stones* (income removed; the starting bank and finds stay) and *no stone use* (none anywhere, including breakthroughs and finds). |
| 5 | **No negative stocks.** Stones come only from the bank. Wine is bought only when affordable, and an unfed Liquor Worm dies after ten days. |
| 6 | **Conservation.** The stone ledger (start + income + finds = nourishment + sea filling + breakthroughs + wine + remaining) and the essence ledger (start + recovery + stones + transfer + Man-Beast = wall + assault + overflow + dissipated + remaining) close on every run. A violation, or any negative stock or flow, stops the program. The first run found an open ledger, a partner's burst counted but never poured, which was fixed. |
| 7 | **Durable sessions (C6-D5)**, simulated hour by hour: needs force a daily pause; lapses force two-hour pauses; cracks repair and the sea recovers while paused. A session is abandoned after a full day with no net progress, or after four days and three nights [C·V 92]. |
| 8 | **Reports:** p10, median and p90 per rank; attainment; days at each barrier; attempts and abandoned sessions; proficiency at the break; expenditure by category. |
| 9 | **Pacing sweep** on the same cohort, under all four proficiency rules. |
| 10 | **Liquor Worm value beyond speed:** activations per full sea with plain and refined essence. |

### Findings

1. **The c6 pacing non-monotonicity was an artefact.** With paired cohorts and separate streams, every pacing sweep is monotonic under all four proficiency rules: slower pacing is always slower. Proficiency matters at the high barriers (the Rank 4→5 break happens at proficiency 0.45–0.73 for wealthy B-grades), but it does not reverse pacing. The c6 table should not be read as a real pacing effect.
2. **Persistent sessions change where barriers sit.** Pausing lets the sea recover while cracks repair. With the q3 repair rate (H1 = 2.0), the Rank 2→3 barrier stops binding at all (base 100 %), and only resource-poor cultivators meet a real barrier (D-grade: about 20 attempts over 63 days at Rank 1→2). Repair, not wall integrity, becomes the lever that keeps barriers meaningful.
3. **The B-grade target and meaningful barriers are not shown to be incompatible.** In the bounded refit (W1 = 55 and σ = 3.6 unchanged; walls recalibrated at each point):
   - At **w 1.3, H1 2.6–2.7**, 7 of 9 criteria pass, including:
     - A-grade lavish 1.4 years and wealthy B-grade 2.8–3.1 years;
     - tendencies D 2, C 3, B 4, A 5 with lavish lifts;
     - the Liquor Worm at 1.33×.

     At this point the aptitude barrier sits at Rank 3→4 for C-grades and Rank 4→5 for B-grades, not at Rank 2→3.
   - At **w 1.3, H1 2.8**, the Rank 2→3 barrier becomes meaningful: base 18 %, every circumstance lifts +78 to +82 points. The wealthy B-grade takes 4.5 years, just outside the 1.8–4.4 tolerance of the 2–4-year target.

   The transition between H1 2.7 and 2.8 is still a cliff: v2's feasibility remains nearly deterministic in aptitude. The next step (M1, continued) is a finer H1 search between 2.7 and 2.8, together with continuous feasibility: variable repair and concentration within a session. **Neither owner target is relaxed.**
4. **Two aids stay weak.** At the best point, random opportunities slow the wealthy B-grade by only 1.08× when removed, and aptitude Gu by 1.02×, against the 1.10× criterion. Removing all stone use stops progression entirely. Removing only purchased stones slows it by 1.23×.
5. **Liquor Worm.** At Rank 1, refined essence doubles the activations of a full sea: a 44 % sea gives 22 instead of 11 activations of a 4-unit ability. Filling the sea that way costs 176 raw essence, about 17 stones. This is the species-appropriate advantage that the production activation tests must show (16.5). Its speed effect stays 1.33× at the best point. **No higher-rank bonus is modelled or proposed.**
6. **Expenditure** (file 24, q3 coefficients). Breakthrough absorption is nearly all the stone spend of resource-poor and ordinary cultivators: about 110 stones over 50 years. Wealthy and lavish cultivators spend only about 22 and 15 stones against an income of thousands, so **stone income rarely binds once a cultivator is wealthy.** That is why removing purchased stones barely slows them. A stone economy in which wealth matters needs sinks or limits; this is an M1 question, not a reason to change the targets. Wine costs about 0.3 stones per cultivator, because the worm is useful only at Rank 1.

Reproduce the best point and the transition grid with `node cultivation-model-v2.js --coef w=1.3,H1=2.6 --refit --fine` (about 3 minutes).

### Status for implementation

The values above are **not adopted**. Track A builds the ladder, the store and the sessions with data-driven values (file 16) and does not wait for M1. Final breakthrough tuning waits for the M1 continuation and the owner targets as written.

## 9.11 M1: continuous feasibility (2026-12-14)

`tools/cultivation-model-v2.js` gains opt-in options; with none of them, report [24](24-MODEL-V2-RESULTS.md) reproduces exactly (only the run-time line differs).
- `--form vc,vr,pq`: per attempt, concentration in [1−vc, 1+vc] scales the damage poured; hourly crack repair varies in [1−vr, 1+vr]; a cultivator attempts when the session would succeed at concentration quantile pq (a good day). Draws are keyed by (cultivator, rank, attempt), so paired scenarios keep the same luck per attempt and the ledgers still close. Runs used vc 0.15, vr 0.2, pq 0.75 [A].
- `--yield impl`: the stone yield Track A implemented (0.3 + aptitude/100). It changed no result in these grids.
- `--ws`, `--h1s`: grid overrides.

**Deterministic (w 1.3):** the cliff lies between H1 2.75 and 2.80: the Rank 2→3 pass rate of 40 % C-grades on ordinary means jumps from 100 % to 18 %, and the wealthy B-grade from 3.3 to 4.5 years.

**Continuous:** the barrier now tightens gradually. At w 1.3 the base pass rate is 100 % up to H1 3.0, then 70, 40 and 19 % at 3.1, 3.2 and 3.3, while the wealthy B-grade goes 3.7, 6.1, 12.6, 18.6 years.

| w | H1 | Walls | Criteria | A-lavish (y) | B-wealthy (y) | Rank 2→3 base pass | Lifts (preparation / transfer / Man-Beast / aptitude Gu) |
|---:|---:|---|---:|---:|---:|---:|---|
| 1.2 | 3.05 | ×9, k 1.6 | 7/9 | 1.4 | 3.3 | 84 % | +16 / +16 / −10 / +16 |
| **1.2** | **3.1** | ×8.5, k 1.6 | **7/9** | 1.4 | **3.6** | **77 %** | +24 / +24 / −6 / +24 |
| 1.2 | 3.15 | ×8, k 1.6 | 6/9 | 1.3 | 4.4 (edge) | 67 % | +33 / +33 / −1 / +33 |
| 1.2 | 3.2 | ×8, k 1.6 | 6/9 | 1.3 | 4.5 | 54 % | +47 / +47 / +8 / +47 |
| 1.25 | 3.05 | ×8, k 1.6 | 7/9 | 1.3 | 3.6 | 82 % | +18 / +18 / −16 / +18 |
| 1.15 | 3.1–3.2 | ×8–9.5 | 5/9 | 1.4 | 2.9–3.1 | 61–81 % | tendencies break (B reaches Rank 5) |

**Findings.**
1. Continuous feasibility removes the cliff: circumstances now shift probabilities, as intended.
2. Best provisional point: **w 1.2, H1 3.1, hh 1.5, σ 3.6** (walls ×8.5, k 1.6). It meets the P3 pace targets, tendencies and lavish lifts, with a mild Rank 2→3 barrier (23 % of 40 % C-grades held back on ordinary means; preparation, essence transfer and aptitude Gu each lift +24 points).
3. Two criteria still fail, neither by coefficient: (a) the **Man-Beast** lift is negative because its permanent aptitude loss hurts later attempts; Man-Beast Life Burial is deferred (O4), so this waits for its own design; (b) **opportunities and aptitude Gu** stay below the 1.10× effect criterion: their content is too weak, a content question for later chunks.
4. The barrier-versus-pace trade-off is now continuous, not a cliff: a stronger barrier (54 % pass at H1 3.2) costs the wealthy B-grade about 4.5 years, just outside the 4.4 tolerance. Where to sit on that curve is an owner choice if the default is not acceptable in play. **No target was relaxed and no coefficient forced.**
5. The form parameters are themselves [A]; deliverable C should implement per-attempt concentration and hourly repair variation as Def data so play-testing can tune them.

Reproduce: `node cultivation-model-v2.js --coef w=1.2,H1=3.1 --refit --fine --ws 1.15,1.2,1.25 --h1s 3.05,3.1,3.15,3.2 --form 0.15,0.2,0.75` (about 3 minutes).
