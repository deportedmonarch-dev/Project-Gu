# Project GU — Questionnaire Amendment 1

_Master Cultivation Design Specification · Amendment 1 · 2026-12-14 · for owner and ChatGPT review_

An editable Word version is [OWNER-QUESTIONNAIRE-AMENDMENT-1.docx](OWNER-QUESTIONNAIRE-AMENDMENT-1.docx). Both are generated from `tools/questions-amendment-1.js` by `tools/build-amendment-1.js`. Write answers in the Word file; regenerating it would overwrite them.

This amendment follows the independent review of the master specification. It does not replace the original questionnaire (OWNER-QUESTIONNAIRE.docx and 08-OWNER-QUESTIONNAIRE.md), which is preserved unchanged together with any answers you have written in it.

A question marked “revises” is a revised version of the original question with the same number. Your original answer still stands unless you mark it superseded here. A question marked “new” exists only in this amendment.

Priority 0 count: the original questionnaire has 16 Priority 0 questions (Q1–Q8 and Q10–Q17); an earlier summary said 17 in error. This amendment revises 7 of them and intentionally adds 2 new Priority 0 questions (Q36 and Q37), so the Priority 0 set is now 18. Original P0 questions not revised here (Q1, Q5, Q6, Q7, Q11, Q12, Q13, Q14, Q17) are unchanged.

Each question states its canon basis. [C] is confident canon. [C·R n] is canon cited by the review to Chapter n, accepted as the working basis but not checked against the text by Claude. [C?] is unverified, and its research item is named. [I] is interpretation. [A] is gameplay adaptation.

References point to files in docs/design/master-cultivation/ (for example, 09 §9.4 is 09-BALANCE-MODEL.md, section 9.4). No answer is a decision until you confirm it.

## Summary

| ID | Kind | Priority | Area | Question |
|---|---|---|---|---|
| [Q2](#q2-revised--parallel-refinement-and-immortal-development) | revises Q2 | P0 | Schedule | Parallel refinement and immortal development |
| [Q3](#q3-revised--breakthrough-risk-and-relic-gu-strength) | revises Q3 | P0 | Chunk 6 | Breakthrough risk and Relic Gu strength |
| [Q4](#q4-revised--mixed-rank-essence-after-a-breakthrough) | revises Q4 | P0 | Chunk 6 | Mixed-rank essence after a breakthrough |
| [Q8](#q8-revised--cultivation-pace-and-calibration) | revises Q8 | P0 | Chunk 6 | Cultivation pace and calibration |
| [Q10](#q10-revised--gu-above-or-below-ones-rank) | revises Q10 | P0 | Chunk 6 | Gu above or below one's rank |
| [Q15](#q15-revised--immortal-essence-renewable-generation-and-physical-production) | revises Q15 | P0 | I-1 | Immortal essence: renewable generation and physical production |
| [Q16](#q16-revised--minimum-dropped-land-continuity) | revises Q16 | P0 | I-1 | Minimum dropped-land continuity |
| [Q36](#q36-new--ascension-calamity-and-tribulation) | new | P0 | I-1 | Ascension calamity and tribulation |
| [Q37](#q37-new--immortal-aperture-placement-ownership-entry-and-retraction) | new | P0 | I-1 | Immortal aperture placement, ownership, entry and retraction |
| [Q9](#q9-revised--vital-gu-and-refinement-failure-protection) | revises Q9 | P1 | Chunk 8 | Vital Gu and refinement-failure protection |
| [Q18](#q18-revised--land-spirit) | revises Q18 | P1 | I-3 | Land spirit |
| [Q38](#q38-new--attainment-paths-and-disciplines) | new | P1 | Chunk 8, 10 | Attainment: paths and disciplines |
| [Q39](#q39-new--where-dao-marks-are-stored) | new | P1 | I-2 design | Where Dao marks are stored |
| [Q40](#q40-new--scope-of-the-gu-and-resource-content-catalog) | new | P1 | Gate C | Scope of the Gu and resource content catalog |
| [Q30](#q30-revised--lifespan) | revises Q30 | P2 | Later | Lifespan |

## Priority 0 — needed before Chunk 6 and the December slice

### Q2 (revised) — Parallel refinement and immortal development

**Should Refinement workshop I (Chunk 8) run alongside the immortal slice (I-1), and on what conditions?**

*Canon basis:* Not a canon question.

The review names parallel development as the preferred provisional direction, pending resource allocation and integration planning. It needs a second implementation worker, which no assignment has authorized yet. I-1 has grown by about two days (Q36, Q37, minimum dropped land), so a serial plan would push Chunk 8 well into January.

| Option | Consequence |
|---|---|
| A. Parallel from about December 20, with a second worker, on three conditions: Chunk 6's rank and essence interfaces frozen first; one integration owner; the content catalog (Gate C, Q40) approved before Chunk 8 starts | Both tracks move; more review load over the holidays; you approve the worker separately. |
| B. Serial: Chunk 6, I-1, then Chunk 8 in January | One worker; Chunk 8 starts around the second week of January. A delay, not a scope cut. |

**Recommendation:** A, as the review prefers, once you approve a second worker. This questionnaire does not approve one.

Reference: 05 §5.2; 04 §4.2 Gate C

**Your answer:**

**Supersedes your original answer?**

**Notes:**

### Q3 (revised) — Breakthrough risk and Relic Gu strength

**What can go wrong in a major breakthrough, and how strong should Relic Gu be?**

*Canon basis:* Breakthroughs are hard and can fail [C]. How often failure injures or kills is unverified (CR1). Relic Gu advancing a minor stage is unverified (CR3). Setback lengths are adaptations [A].

The balance model shows setback length barely affects pace (3 to 10 days: 14.7 to 14.8 years for a wealthy B-grade), so risk mostly adds tension and a reason to prepare. It also shows that one Relic Gu per rank, each skipping a minor stage, nearly halves the time to Rank 5 Peak (27.3 to 14.7 years).

| Option | Consequence |
|---|---|
| A. Risk: setback only (as before, option B); Relic Gu: a full minor-stage advance if canon confirms, kept rare and costly | Canon-faithful effect; rarity is the balance lever. |
| B. Risk: setback, plus lasting injury when badly prepared; Relic Gu as in A | More tension at little cost in pace. |
| C. Risk as A; Relic Gu weakened to a partial wall grant | Easier balance; less canon-like if CR3 confirms a full advance. |

**Recommendation:** B. The model shows harsher risk costs players little time. Keep Relic Gu at full strength and control them through rarity and price. Original Q3 recommendation (B, with C as a difficulty setting) remains compatible.

Reference: 09 §9.4 findings 7 and 10; 01 I.4

**Your answer:**

**Supersedes your original answer?**

**Notes:**

### Q4 (revised) — Mixed-rank essence after a breakthrough

**How should essence left over from the previous rank behave after a breakthrough?**

*Canon basis:* [C·R 92] Lower-rank essence can remain and mix with newly generated higher-rank essence (cited by the review; I could not check the chapter text). Its value for nourishing new walls is unverified (CR2) [I].

The original recommendation (the breakthrough consumes the sea) contradicts Chapter 92 and is withdrawn. The save migration keeps every existing Rank 1 balance at its Rank 1 quality, with no conversion or purge. The balance model finds no measurable pace effect.

| Option | Consequence |
|---|---|
| A. It remains, shares capacity, is spendable on abilities and refinement, and nourishes walls at its own lower quality weight | Canon-faithful; consistent with the existing quality weights; the Aperture tab shows the mixture. |
| B. It remains and is spendable, but cannot nourish the new rank's walls | Simpler wall rules; a little harsher. |
| C. It remains with full value | Simplest; ignores quality. |

**Recommendation:** A.

Reference: 01 I.1, I.3; 09 finding 9

**Your answer:**

**Supersedes your original answer?**

**Notes:**

### Q8 (revised) — Cultivation pace and calibration

**Which pace should the ladder be calibrated to, and may the provisional Rank 1 numbers be re-based to get there?**

*Canon basis:* Early Gu Yue clan expectations (Chapter 4) are the intended benchmark, but I could not check the text (CR5, CR48). The general shape (most clan members at low ranks; Rank 5 exceptional) is [C?]. All numbers are adaptations [A].

The per-rank multiplier is not ratified. The balance model finds three things. Today's Rank 1 reaches Rank 2 in a few game days. At today's nourishment rate, hours rather than essence decide pace, so stones are never spent on walls. Calibrating to two anchors (ordinary C-grade reaches Rank 2 in about 1 year; wealthy B-grade reaches Rank 5 Peak in about 15) needs Rank 1 walls about 37 times larger, nourishment of 40 per hour and k about 2.6. Medians to Rank 5 Peak then come out at 7.5 years (exceptional A), 14.7 (wealthy B) and over 50 (ordinary C, poor D).

| Option | Consequence |
|---|---|
| A. Keep today's Rank 1 numbers; choose k for the later ranks only | No change to accepted fixtures; early ranks fly by; stones and aptitude barely matter unless nourishment also rises. |
| B. Re-base to the calibrated scheme S3 (two anchors above), then tune after the Chapter 4 check | Canon-shaped pace; stones, aptitude and aids all matter. Rank 1 walls grow; saves keep their progress, but in-progress walls take longer; RankOne fixtures change. |
| C. Re-base with faster anchors (for example, Rank 2 in half a year, Rank 5 Peak in 10 years for wealthy B) | Same mechanics as B, quicker campaign; rerun the script with your anchors. |

**Recommendation:** B, with pace also exposed as a mod setting. Decide the Rank 1 pace before k. Also say whether the wealth-to-talent balance is right: about 4× for wealth and 2× for talent in the model.

Reference: 09 §9.4, §9.5; 10 results

**Your answer:**

**Supersedes your original answer?**

**Notes:**

### Q10 (revised) — Gu above or below one's rank

**How should using and refining Gu of a different rank be governed?**

*Canon basis:* Immortal Gu need immortal essence [C]. Whether and how mortals use or refine higher-rank mortal Gu, and at what cost, is unverified (CR4, CR47). Default surcharges are adaptations [A].

The review asks for no universal hard-coded prohibition, with requirements specific to methods and species instead. The original recommendation (no use above one's rank) is withdrawn.

| Option | Consequence |
|---|---|
| A. No universal ban. Each species and method declares requirements (minimum essence quality, rank-gap cost, will or control check, attainment, immortal essence). Default when nothing is declared: a steep surcharge and higher failure per rank of gap; lower-rank Gu cost less with higher-quality essence | Canon-flexible; data-driven; needs per-species review in the content catalog. |
| B. As A, but a gap of more than two ranks needs an explicit species opt-in | A guard against early power spikes. |
| C. Rank-neutral costs | Simplest; ranks matter less. |

**Recommendation:** A; revisit B if playtests show spikes.

Reference: 01 V.1; 04 item 6.3

**Your answer:**

**Supersedes your original answer?**

**Notes:**

### Q15 (revised) — Immortal essence: renewable generation and physical production

**Where does immortal essence come from in the first slice?**

*Canon basis:* [C·R 609] Initial immortal essence is generated during ascension. [C·R 750] Healthy immortal apertures periodically generate immortal essence. Both are cited by the review and unchecked by me. Amounts and intervals are unverified (CR42). Immortal essence stones exist [C].

The original context (no natural regeneration) is withdrawn.

| Option | Consequence |
|---|---|
| A. Initial grant at ascension; periodic generation by a healthy land, with the rate set by grade and health; one physical resource produced as well; immortal essence stones through trade in I-4 | Canon-faithful; land health gains a consumer; calamities (I-2) can threaten income. |
| B. As A, but periodic generation waits for I-2 | Saves perhaps half a day; I-1 is less faithful. |
| C. Natural regeneration like mortal essence | Simplest; not canon. |

**Recommendation:** A.

Reference: 05 §5.3 item 7; 01 VII

**Your answer:**

**Supersedes your original answer?**

**Notes:**

### Q16 (revised) — Minimum dropped-land continuity

**Confirm the minimum dropped-land behaviour required in I-1.**

*Canon basis:* A dead immortal's aperture falls into the world and can be found and claimed [C]. Details are unverified (CR32).

The review requires minimum dropped-land continuity in immortal development: death must not erase the land or arbitrarily prevent the owner's death. Original option B and the fallback that refused death are withdrawn. The probe proved the path (L3).

| Option | Consequence |
|---|---|
| A. On the owner's death, the land becomes a fixed, sealed world site with everything inside retained under existing custody rules. No production or claiming until I-3. Works whether the owner dies inside or outside the land | Meets the review; about 1–2 days. |
| B. As A, plus a visible marker and a rumour letter so the player learns where it fell | More observable (B32); about half a day more. |

**Recommendation:** B if it fits; A is the floor.

Reference: 05 §5.3 death row and fallback

**Your answer:**

**Supersedes your original answer?**

**Notes:**

### Q36 (new) — Ascension calamity and tribulation

**What should the ascension calamity and tribulation look like in I-1?**

*Canon basis:* Ascension brings its own calamity and tribulation, distinct from the recurring ones that follow (review item 3). Its form, order and length are unverified (CR40). The wave design is an adaptation [A].

The review requires a meaningful initial ascension calamity and tribulation inside I-1, not removed or deferred. Recurring calamities stay in I-2.

| Option | Consequence |
|---|---|
| A. Announced waves of native threats at the site during the channel (for example lightning, beasts drawn by the qi, backlash on the ascender), two or three wave types, defended by allies; intensity grows with the qi drawn; the outcome shapes land grade and health | Meaningful and observable; about 1.5–2 days; saved mid-wave. |
| B. One climactic wave | Smaller; still meaningful; less variety. |
| C. A visual event with an abstract roll | Not recommended: the review asks for a meaningful calamity. |

**Recommendation:** A. If the date is at risk, fall back to B. Never drop it.

Reference: 05 §5.3 item 3; 01 VII

**Your answer:**

**Notes:**

### Q37 (new) — Immortal aperture placement, ownership, entry and retraction

**How should a living immortal's aperture be placed, owned, entered and used to retract people and things?**

*Canon basis:* The aperture belongs to the immortal's body; the immortal can enter it and take people and things in or out [C?, CR41]. The probe's behaviour (a separate always-loaded map, entered by a channel from anywhere) is technical evidence, not a canon ruling.

The review asks for deliberate design here, separate from the probe. Proposed: no world-map site while the owner lives, and the gate opens where the immortal stands. The immortal enters physically and leaves the outer map, returning to the entry point or the nearest safe cell. Others enter only when admitted. Inside, the immortal has owner authority over land operations and guests. Retraction draws nearby items and consenting or captured pawns in and releases them at the immortal's position.

| Option | Consequence |
|---|---|
| A. All of the proposal in I-1, including retraction | Most canon-like; about one extra day. |
| B. Placement, ownership and physical entry in I-1; retraction in I-2 | Protects the date; retraction follows soon. |
| C. The probe's model as is (channel entry from anywhere, no admission rules) | Fastest; treats a technical proof as gameplay. |

**Recommendation:** B, or A if the schedule allows. Also decide whether retraction may take unwilling pawns (recommended: only downed or captured ones).

Reference: 05 §5.3 item 5, §5.6; 01 VII

**Your answer:**

**Notes:**

## Priority 1 — needed before Chunk 8, I-2 and I-3

### Q9 (revised) — Vital Gu and refinement-failure protection

**When should vital Gu arrive, and what should protect them?**

*Canon basis:* [C·R 106, 494] Vital Gu receive special protection when a refinement involving them fails (cited by the review; unchecked by me). What makes a Gu vital, and what its loss does, is unverified (CR8).

Chunk 8 introduces refinement failure (Q20). Without the protection, a failed refinement could destroy a vital Gu, contrary to canon.

| Option | Consequence |
|---|---|
| A. Chunk 8: designation, refinement-failure protection (the vital Gu is never destroyed or consumed by a failed refinement; each method declares its effect on it), and a backlash if it dies by other causes | Canon-faithful with refinement; small extra work. |
| B. Chunk 8: designation and protection only; loss effects later | Smaller; protection still arrives with failure. |
| C. Later | Not recommended: Chunk 8 failure would then contradict canon. |

**Recommendation:** A.

Reference: 01 I.6

**Your answer:**

**Supersedes your original answer?**

**Notes:**

### Q18 (revised) — Land spirit

**Where should land spirits appear?**

*Canon basis:* Land spirits exist [C]. How they form, and whether an ordinary living immortal's aperture has one, is unverified (CR30). The review asks for verification before one is proposed for a living immortal.

The original options (a presence in I-1, or full functions in I-2) are withdrawn until CR30 is answered.

| Option | Consequence |
|---|---|
| A. None in a living immortal's land. Working assumption: land spirits come with dropped and inherited lands (I-3), pending CR30. A living immortal sees status and warnings through an aperture-sense panel | Safe under either canon answer. |
| B. Make no assumption; decide after CR30 | Defers I-3 design. |
| C. A living-immortal land spirit as an explicit adaptation [A] | Visible life; may contradict canon. |

**Recommendation:** A.

Reference: 01 VII land spirits

**Your answer:**

**Supersedes your original answer?**

**Notes:**

### Q38 (new) — Attainment: paths and disciplines

**Should the attainment model cover recognized disciplines such as flying, alongside cultivation paths?**

*Canon basis:* [C·R 810] Flying attainment exists (cited by the review; unchecked by me). Its effects without a flight Gu, and other disciplines before Chapter 838, are unverified (CR11). Effects are [I].

The review asks for both cultivation paths and recognized attainment disciplines. P2 still applies: each domain needs a consumer.

| Option | Consequence |
|---|---|
| A. One attainment model with path and discipline domains; Refinement Path first (Chunk 8); flying attainment with flight Gu in Chunk 10 | Matches canon; no extra framework. |
| B. Paths now; disciplines as a separate system later | Risks two systems for one concept. |

**Recommendation:** A.

Reference: 01 II.4, II.5

**Your answer:**

**Notes:**

### Q39 (new) — Where Dao marks are stored

**Should the Dao-mark store sit on the cultivator record at every rank?**

*Canon basis:* The review removes the claim that mortals cannot have Dao marks. How mortals bear them is unverified (CR44).

Detailed mortal Dao marks can stay deferred. Where the store sits decides whether adding them later needs a migration.

| Option | Consequence |
|---|---|
| A. Cultivator record at any rank, plus the environment record; built with the first consumer (I-2); mortal mechanics deferred | No later migration; no speculative build now. |
| B. Immortal tier only for now | Simpler today; a migration later. |

**Recommendation:** A.

Reference: 01 V.7

**Your answer:**

**Notes:**

### Q40 (new) — Scope of the Gu and resource content catalog

**What should the content catalog cover before Refinement workshop I?**

*Canon basis:* Each entry will be labelled [C] with a chapter reference, [C?] or [A] (CR43).

The review requires a concrete Gu and resource catalog before Chunk 8. It is a planning document, not code.

| Option | Consequence |
|---|---|
| A. Everything Chunk 8 ships in full detail (species, ranks, paths, recipes and methods, ingredients and sources, feeding, abilities, art needs), plus a named long list for Ranks 2–5 and the resource industries | Enough to build Chunk 8 and to see what comes next; 1–2 days. |
| B. A full Rank 1–5 catalog for all paths first | Complete but slow; delays Chunk 8. |

**Recommendation:** A.

Reference: 11 §7

**Your answer:**

**Notes:**

## Priority 2 — later chunks

### Q30 (revised) — Lifespan

**Should cultivators have a lifespan budget that Longevity Gu extend, and should rank change it?**

*Canon basis:* Lifespan is finite and Longevity Gu extend it [C]. Whether rank or ascension changes lifespan, and how, is unverified (CR34).

The review asks for verification before rank raises lifespan automatically. The original design's line "rank raises the base" is withdrawn.

| Option | Consequence |
|---|---|
| A. A lifespan budget separate from biological age; Longevity Gu and specific methods extend it; no automatic rank increase unless CR34 supports one | Canon pressure; faithful until verified. |
| B. Native age and age-related death only | No new system; weak canon fit. |

**Recommendation:** A, after the immortal slice.

Reference: 01 III.6

**Your answer:**

**Supersedes your original answer?**

**Notes:**
