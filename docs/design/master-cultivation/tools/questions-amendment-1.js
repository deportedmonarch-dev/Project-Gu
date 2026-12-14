// Source for Questionnaire Amendment 1 (Markdown and Word are generated from this).
// The original questionnaire (questions.js, 08-OWNER-QUESTIONNAIRE.md, OWNER-QUESTIONNAIRE.docx)
// is preserved unchanged. `kind` is "revises" (a revised version of an original question)
// or "new". `canon` separates confirmed canon, unverified claims and adaptations.
module.exports = [
  // ---------------- P0 revised ----------------
  {
    id: "Q2", kind: "revises", p: "P0", area: "Schedule", title: "Parallel refinement and immortal development",
    q: "Should Refinement workshop I (Chunk 8) run alongside the immortal slice (I-1), and on what conditions?",
    canon: "Not a canon question.",
    ctx: "The review names parallel development as the preferred provisional direction, pending resource allocation and integration planning. It needs a second implementation worker, which no assignment has authorized yet. I-1 has grown by about two days (Q36, Q37, minimum dropped land), so a serial plan would push Chunk 8 well into January.",
    opts: [
      ["A. Parallel from about December 20, with a second worker, on three conditions: Chunk 6's rank and essence interfaces frozen first; one integration owner; the content catalog (Gate C, Q40) approved before Chunk 8 starts", "Both tracks move; more review load over the holidays; you approve the worker separately."],
      ["B. Serial: Chunk 6, I-1, then Chunk 8 in January", "One worker; Chunk 8 starts around the second week of January. A delay, not a scope cut."],
    ],
    rec: "A, as the review prefers, once you approve a second worker. This questionnaire does not approve one.",
    ref: "05 §5.2; 04 §4.2 Gate C",
  },
  {
    id: "Q3", kind: "revises", p: "P0", area: "Chunk 6", title: "Breakthrough risk and Relic Gu strength",
    q: "What can go wrong in a major breakthrough, and how strong should Relic Gu be?",
    canon: "Breakthroughs are hard and can fail [C]. How often failure injures or kills is unverified (CR1). Relic Gu advancing a minor stage is unverified (CR3). Setback lengths are adaptations [A].",
    ctx: "The balance model shows setback length barely affects pace (3 to 10 days: 14.7 to 14.8 years for a wealthy B-grade), so risk mostly adds tension and a reason to prepare. It also shows that one Relic Gu per rank, each skipping a minor stage, nearly halves the time to Rank 5 Peak (27.3 to 14.7 years).",
    opts: [
      ["A. Risk: setback only (as before, option B); Relic Gu: a full minor-stage advance if canon confirms, kept rare and costly", "Canon-faithful effect; rarity is the balance lever."],
      ["B. Risk: setback, plus lasting injury when badly prepared; Relic Gu as in A", "More tension at little cost in pace."],
      ["C. Risk as A; Relic Gu weakened to a partial wall grant", "Easier balance; less canon-like if CR3 confirms a full advance."],
    ],
    rec: "B. The model shows harsher risk costs players little time. Keep Relic Gu at full strength and control them through rarity and price. Original Q3 recommendation (B, with C as a difficulty setting) remains compatible.",
    ref: "09 §9.4 findings 7 and 10; 01 I.4",
  },
  {
    id: "Q4", kind: "revises", p: "P0", area: "Chunk 6", title: "Mixed-rank essence after a breakthrough",
    q: "How should essence left over from the previous rank behave after a breakthrough?",
    canon: "[C·R 92] Lower-rank essence can remain and mix with newly generated higher-rank essence (cited by the review; I could not check the chapter text). Its value for nourishing new walls is unverified (CR2) [I].",
    ctx: "The original recommendation (the breakthrough consumes the sea) contradicts Chapter 92 and is withdrawn. The save migration keeps every existing Rank 1 balance at its Rank 1 quality, with no conversion or purge. The balance model finds no measurable pace effect.",
    opts: [
      ["A. It remains, shares capacity, is spendable on abilities and refinement, and nourishes walls at its own lower quality weight", "Canon-faithful; consistent with the existing quality weights; the Aperture tab shows the mixture."],
      ["B. It remains and is spendable, but cannot nourish the new rank's walls", "Simpler wall rules; a little harsher."],
      ["C. It remains with full value", "Simplest; ignores quality."],
    ],
    rec: "A.",
    ref: "01 I.1, I.3; 09 finding 9",
  },
  {
    id: "Q8", kind: "revises", p: "P0", area: "Chunk 6", title: "Cultivation pace and calibration",
    q: "Which pace should the ladder be calibrated to, and may the provisional Rank 1 numbers be re-based to get there?",
    canon: "Early Gu Yue clan expectations (Chapter 4) are the intended benchmark, but I could not check the text (CR5, CR48). The general shape (most clan members at low ranks; Rank 5 exceptional) is [C?]. All numbers are adaptations [A].",
    ctx: "The per-rank multiplier is not ratified. The balance model finds three things. Today's Rank 1 reaches Rank 2 in a few game days. At today's nourishment rate, hours rather than essence decide pace, so stones are never spent on walls. Calibrating to two anchors (ordinary C-grade reaches Rank 2 in about 1 year; wealthy B-grade reaches Rank 5 Peak in about 15) needs Rank 1 walls about 37 times larger, nourishment of 40 per hour and k about 2.6. Medians to Rank 5 Peak then come out at 7.5 years (exceptional A), 14.7 (wealthy B) and over 50 (ordinary C, poor D).",
    opts: [
      ["A. Keep today's Rank 1 numbers; choose k for the later ranks only", "No change to accepted fixtures; early ranks fly by; stones and aptitude barely matter unless nourishment also rises."],
      ["B. Re-base to the calibrated scheme S3 (two anchors above), then tune after the Chapter 4 check", "Canon-shaped pace; stones, aptitude and aids all matter. Rank 1 walls grow; saves keep their progress, but in-progress walls take longer; RankOne fixtures change."],
      ["C. Re-base with faster anchors (for example, Rank 2 in half a year, Rank 5 Peak in 10 years for wealthy B)", "Same mechanics as B, quicker campaign; rerun the script with your anchors."],
    ],
    rec: "B, with pace also exposed as a mod setting. Decide the Rank 1 pace before k. Also say whether the wealth-to-talent balance is right: about 4× for wealth and 2× for talent in the model.",
    ref: "09 §9.4, §9.5; 10 results",
  },
  {
    id: "Q10", kind: "revises", p: "P0", area: "Chunk 6", title: "Gu above or below one's rank",
    q: "How should using and refining Gu of a different rank be governed?",
    canon: "Immortal Gu need immortal essence [C]. Whether and how mortals use or refine higher-rank mortal Gu, and at what cost, is unverified (CR4, CR47). Default surcharges are adaptations [A].",
    ctx: "The review asks for no universal hard-coded prohibition, with requirements specific to methods and species instead. The original recommendation (no use above one's rank) is withdrawn.",
    opts: [
      ["A. No universal ban. Each species and method declares requirements (minimum essence quality, rank-gap cost, will or control check, attainment, immortal essence). Default when nothing is declared: a steep surcharge and higher failure per rank of gap; lower-rank Gu cost less with higher-quality essence", "Canon-flexible; data-driven; needs per-species review in the content catalog."],
      ["B. As A, but a gap of more than two ranks needs an explicit species opt-in", "A guard against early power spikes."],
      ["C. Rank-neutral costs", "Simplest; ranks matter less."],
    ],
    rec: "A; revisit B if playtests show spikes.",
    ref: "01 V.1; 04 item 6.3",
  },
  {
    id: "Q15", kind: "revises", p: "P0", area: "I-1", title: "Immortal essence: renewable generation and physical production",
    q: "Where does immortal essence come from in the first slice?",
    canon: "[C·R 609] Initial immortal essence is generated during ascension. [C·R 750] Healthy immortal apertures periodically generate immortal essence. Both are cited by the review and unchecked by me. Amounts and intervals are unverified (CR42). Immortal essence stones exist [C].",
    ctx: "The original context (no natural regeneration) is withdrawn.",
    opts: [
      ["A. Initial grant at ascension; periodic generation by a healthy land, with the rate set by grade and health; one physical resource produced as well; immortal essence stones through trade in I-4", "Canon-faithful; land health gains a consumer; calamities (I-2) can threaten income."],
      ["B. As A, but periodic generation waits for I-2", "Saves perhaps half a day; I-1 is less faithful."],
      ["C. Natural regeneration like mortal essence", "Simplest; not canon."],
    ],
    rec: "A.",
    ref: "05 §5.3 item 7; 01 VII",
  },
  {
    id: "Q16", kind: "revises", p: "P0", area: "I-1", title: "Minimum dropped-land continuity",
    q: "Confirm the minimum dropped-land behaviour required in I-1.",
    canon: "A dead immortal's aperture falls into the world and can be found and claimed [C]. Details are unverified (CR32).",
    ctx: "The review requires minimum dropped-land continuity in immortal development: death must not erase the land or arbitrarily prevent the owner's death. Original option B and the fallback that refused death are withdrawn. The probe proved the path (L3).",
    opts: [
      ["A. On the owner's death, the land becomes a fixed, sealed world site with everything inside retained under existing custody rules. No production or claiming until I-3. Works whether the owner dies inside or outside the land", "Meets the review; about 1–2 days."],
      ["B. As A, plus a visible marker and a rumour letter so the player learns where it fell", "More observable (B32); about half a day more."],
    ],
    rec: "B if it fits; A is the floor.",
    ref: "05 §5.3 death row and fallback",
  },
  // ---------------- P0 new ----------------
  {
    id: "Q36", kind: "new", p: "P0", area: "I-1", title: "Ascension calamity and tribulation",
    q: "What should the ascension calamity and tribulation look like in I-1?",
    canon: "Ascension brings its own calamity and tribulation, distinct from the recurring ones that follow (review item 3). Its form, order and length are unverified (CR40). The wave design is an adaptation [A].",
    ctx: "The review requires a meaningful initial ascension calamity and tribulation inside I-1, not removed or deferred. Recurring calamities stay in I-2.",
    opts: [
      ["A. Announced waves of native threats at the site during the channel (for example lightning, beasts drawn by the qi, backlash on the ascender), two or three wave types, defended by allies; intensity grows with the qi drawn; the outcome shapes land grade and health", "Meaningful and observable; about 1.5–2 days; saved mid-wave."],
      ["B. One climactic wave", "Smaller; still meaningful; less variety."],
      ["C. A visual event with an abstract roll", "Not recommended: the review asks for a meaningful calamity."],
    ],
    rec: "A. If the date is at risk, fall back to B. Never drop it.",
    ref: "05 §5.3 item 3; 01 VII",
  },
  {
    id: "Q37", kind: "new", p: "P0", area: "I-1", title: "Immortal aperture placement, ownership, entry and retraction",
    q: "How should a living immortal's aperture be placed, owned, entered and used to retract people and things?",
    canon: "The aperture belongs to the immortal's body; the immortal can enter it and take people and things in or out [C?, CR41]. The probe's behaviour (a separate always-loaded map, entered by a channel from anywhere) is technical evidence, not a canon ruling.",
    ctx: "The review asks for deliberate design here, separate from the probe. Proposed: no world-map site while the owner lives, and the gate opens where the immortal stands. The immortal enters physically and leaves the outer map, returning to the entry point or the nearest safe cell. Others enter only when admitted. Inside, the immortal has owner authority over land operations and guests. Retraction draws nearby items and consenting or captured pawns in and releases them at the immortal's position.",
    opts: [
      ["A. All of the proposal in I-1, including retraction", "Most canon-like; about one extra day."],
      ["B. Placement, ownership and physical entry in I-1; retraction in I-2", "Protects the date; retraction follows soon."],
      ["C. The probe's model as is (channel entry from anywhere, no admission rules)", "Fastest; treats a technical proof as gameplay."],
    ],
    rec: "B, or A if the schedule allows. Also decide whether retraction may take unwilling pawns (recommended: only downed or captured ones).",
    ref: "05 §5.3 item 5, §5.6; 01 VII",
  },
  // ---------------- P1 revised ----------------
  {
    id: "Q9", kind: "revises", p: "P1", area: "Chunk 8", title: "Vital Gu and refinement-failure protection",
    q: "When should vital Gu arrive, and what should protect them?",
    canon: "[C·R 106, 494] Vital Gu receive special protection when a refinement involving them fails (cited by the review; unchecked by me). What makes a Gu vital, and what its loss does, is unverified (CR8).",
    ctx: "Chunk 8 introduces refinement failure (Q20). Without the protection, a failed refinement could destroy a vital Gu, contrary to canon.",
    opts: [
      ["A. Chunk 8: designation, refinement-failure protection (the vital Gu is never destroyed or consumed by a failed refinement; each method declares its effect on it), and a backlash if it dies by other causes", "Canon-faithful with refinement; small extra work."],
      ["B. Chunk 8: designation and protection only; loss effects later", "Smaller; protection still arrives with failure."],
      ["C. Later", "Not recommended: Chunk 8 failure would then contradict canon."],
    ],
    rec: "A.",
    ref: "01 I.6",
  },
  {
    id: "Q18", kind: "revises", p: "P1", area: "I-3", title: "Land spirit",
    q: "Where should land spirits appear?",
    canon: "Land spirits exist [C]. How they form, and whether an ordinary living immortal's aperture has one, is unverified (CR30). The review asks for verification before one is proposed for a living immortal.",
    ctx: "The original options (a presence in I-1, or full functions in I-2) are withdrawn until CR30 is answered.",
    opts: [
      ["A. None in a living immortal's land. Working assumption: land spirits come with dropped and inherited lands (I-3), pending CR30. A living immortal sees status and warnings through an aperture-sense panel", "Safe under either canon answer."],
      ["B. Make no assumption; decide after CR30", "Defers I-3 design."],
      ["C. A living-immortal land spirit as an explicit adaptation [A]", "Visible life; may contradict canon."],
    ],
    rec: "A.",
    ref: "01 VII land spirits",
  },
  // ---------------- P1 new ----------------
  {
    id: "Q38", kind: "new", p: "P1", area: "Chunk 8, 10", title: "Attainment: paths and disciplines",
    q: "Should the attainment model cover recognized disciplines such as flying, alongside cultivation paths?",
    canon: "[C·R 810] Flying attainment exists (cited by the review; unchecked by me). Its effects without a flight Gu, and other disciplines before Chapter 838, are unverified (CR11). Effects are [I].",
    ctx: "The review asks for both cultivation paths and recognized attainment disciplines. P2 still applies: each domain needs a consumer.",
    opts: [
      ["A. One attainment model with path and discipline domains; Refinement Path first (Chunk 8); flying attainment with flight Gu in Chunk 10", "Matches canon; no extra framework."],
      ["B. Paths now; disciplines as a separate system later", "Risks two systems for one concept."],
    ],
    rec: "A.",
    ref: "01 II.4, II.5",
  },
  {
    id: "Q39", kind: "new", p: "P1", area: "I-2 design", title: "Where Dao marks are stored",
    q: "Should the Dao-mark store sit on the cultivator record at every rank?",
    canon: "The review removes the claim that mortals cannot have Dao marks. How mortals bear them is unverified (CR44).",
    ctx: "Detailed mortal Dao marks can stay deferred. Where the store sits decides whether adding them later needs a migration.",
    opts: [
      ["A. Cultivator record at any rank, plus the environment record; built with the first consumer (I-2); mortal mechanics deferred", "No later migration; no speculative build now."],
      ["B. Immortal tier only for now", "Simpler today; a migration later."],
    ],
    rec: "A.",
    ref: "01 V.7",
  },
  {
    id: "Q40", kind: "new", p: "P1", area: "Gate C", title: "Scope of the Gu and resource content catalog",
    q: "What should the content catalog cover before Refinement workshop I?",
    canon: "Each entry will be labelled [C] with a chapter reference, [C?] or [A] (CR43).",
    ctx: "The review requires a concrete Gu and resource catalog before Chunk 8. It is a planning document, not code.",
    opts: [
      ["A. Everything Chunk 8 ships in full detail (species, ranks, paths, recipes and methods, ingredients and sources, feeding, abilities, art needs), plus a named long list for Ranks 2–5 and the resource industries", "Enough to build Chunk 8 and to see what comes next; 1–2 days."],
      ["B. A full Rank 1–5 catalog for all paths first", "Complete but slow; delays Chunk 8."],
    ],
    rec: "A.",
    ref: "11 §7",
  },
  // ---------------- P2 revised ----------------
  {
    id: "Q30", kind: "revises", p: "P2", area: "Later", title: "Lifespan",
    q: "Should cultivators have a lifespan budget that Longevity Gu extend, and should rank change it?",
    canon: "Lifespan is finite and Longevity Gu extend it [C]. Whether rank or ascension changes lifespan, and how, is unverified (CR34).",
    ctx: "The review asks for verification before rank raises lifespan automatically. The original design's line \"rank raises the base\" is withdrawn.",
    opts: [
      ["A. A lifespan budget separate from biological age; Longevity Gu and specific methods extend it; no automatic rank increase unless CR34 supports one", "Canon pressure; faithful until verified."],
      ["B. Native age and age-related death only", "No new system; weak canon fit."],
    ],
    rec: "A, after the immortal slice.",
    ref: "01 III.6",
  },
];
