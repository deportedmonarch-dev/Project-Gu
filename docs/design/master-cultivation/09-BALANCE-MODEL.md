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
