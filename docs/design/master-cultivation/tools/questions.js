// Single source for the owner questionnaire (Markdown and Word are both generated from this).
module.exports = [
  // ---------------- P0: Chunk 6 ----------------
  {
    id: "Q1", p: "P0", area: "Chunk 6", title: "Scope of Chunk 6",
    q: "Which playable chunk should Chunk 6 be?",
    ctx: "Ranks 2–5 are the only missing mortal dependency of Rank 6 ascension (S3 objective 2). Recipe refinement (R1–R3) is the other strong candidate.",
    opts: [
      ["A. The cultivation ladder: Ranks 1–5, breakthroughs, stone absorption, essence display (B31), Cultivate schedule (PA-7)", "On the December critical path; activates two ratified items; low engineering risk. Ranks 2–5 get new Gu species only in Chunk 8."],
      ["B. Refinement workshop I first", "Realizes R1–R3 immediately with the most variety. Delays the December path by about a week; Rank 2 recipes would have no Rank 2 users yet."],
      ["C. Compressed ladder (advancement and breakthrough only)", "Fastest (2–3 days) but thin; drops stones and the schedule. This is a scope reduction."],
      ["D. Combat cultivators first", "Closes the largest conflict gap but is off the critical path and needs ranks anyway."],
    ],
    rec: "A.", ref: "04 §4.3",
  },
  {
    id: "Q2", p: "P0", area: "Schedule", title: "Path to December 31",
    q: "How should Track A refinement and the Track B immortal slice be sequenced?",
    ctx: "With one implementation worker, Chunk 6 then I-1 fill the time to December 31, and Refinement workshop I starts in January. A second worker could run it in parallel from about December 20 (S4 two tracks). This assignment may not mobilize agents.",
    opts: [
      ["A. Chunk 6, then I-1 and Refinement I in parallel with a second worker", "Keeps both tracks moving; needs your approval for a second worker and more integration review."],
      ["B. Serial: Chunk 6, I-1, then Refinement I in January", "One worker; December target kept; refinement starts about January 2. A sequencing delay, not a scope cut."],
      ["C. Serial: Chunk 6, Refinement I, then I-1", "Refinement sooner; the immortal slice slips to roughly mid-January."],
    ],
    rec: "A if you are willing to approve a second worker; otherwise B.", ref: "05 §5.2",
  },
  {
    id: "Q3", p: "P0", area: "Chunk 6", title: "Major breakthrough risk",
    q: "What can go wrong when a cultivator attempts a major breakthrough (Peak to the next rank)?",
    ctx: "Canon treats breakthroughs as hard and risky (to verify, CR1). Observable risk makes preparation meaningful.",
    opts: [
      ["A. No risk: a full Peak wall guarantees success", "Simple; preparation has no meaning."],
      ["B. Risk of a setback only (lost wall progress, temporary aperture strain), reduced by preparation", "Meaningful preparation without permanent loss."],
      ["C. As B, plus a small chance of lasting injury when badly prepared", "More tension; risk of frustration."],
      ["D. As C, with death possible at high ranks", "Most canon-like intensity; harsh in a colony game."],
    ],
    rec: "B, with C available as a difficulty setting. Also decide whether to include Relic Gu (breakthrough aids) in Chunk 6: recommended yes, as rare optional content.",
    ref: "01 I.4; 04 item 6.2, 6.10",
  },
  {
    id: "Q4", p: "P0", area: "Chunk 6", title: "Lower-rank essence after a breakthrough",
    q: "What happens to essence left in the sea when a cultivator enters a new rank?",
    ctx: "Canon detail unverified (CR2). Today all four Rank 1 qualities share one capacity.",
    opts: [
      ["A. The breakthrough consumes the sea; the new rank starts empty or partly filled", "Simple and dramatic; makes stones valuable right after a breakthrough."],
      ["B. Old essence stays, spendable at lower potency", "No loss; more bookkeeping and UI."],
      ["C. Old essence converts at a fixed ratio", "Middle ground; a ratio to balance."],
    ],
    rec: "A, pending canon research.", ref: "01 I.1",
  },
  {
    id: "Q5", p: "P0", area: "Chunk 6", title: "Primeval stone absorption",
    q: "How should cultivators absorb primeval stones?",
    ctx: "Stones are canon cultivation fuel and currency. Springs already produce them.",
    opts: [
      ["A. Fast: one stone gives a large share of the sea in minutes", "Stones dominate; wealth outweighs aptitude."],
      ["B. Moderate: absorption roughly doubles a resourced cultivator's pace", "Balances aptitude and wealth (aptitude spec)."],
      ["C. Slow: a minor supplement only", "Aptitude dominates; stones mostly currency."],
    ],
    rec: "B. Also: may pawns absorb clan stones autonomously during Cultivate time? Recommended yes by default, with a per-pawn toggle; Society Core may restrict later (C2).",
    ref: "04 item 6.4",
  },
  {
    id: "Q6", p: "P0", area: "Chunk 6", title: "Mortal aperture Gu capacity",
    q: "How many Gu can a mortal aperture hold?",
    ctx: "Today the limit is two. Canon Gu Masters hold many Gu, limited mainly by feeding and essence (RFC-0005 Q4).",
    opts: [
      ["A. Hard slot count rising with rank", "Clear; arbitrary."],
      ["B. No slot count; upkeep (feeding, essence) constrains it, with a large technical safety cap", "Most canon-like; records are cheap."],
      ["C. Soft capacity: beyond a threshold, penalties to recovery or control", "Middle ground; more balance work."],
    ],
    rec: "B.", ref: "04 item 6.7",
  },
  {
    id: "Q7", p: "P0", area: "Chunk 6", title: "Cultivate schedule and autonomy",
    q: "How autonomous should cultivation be in Chunk 6?",
    ctx: "PA-7 approves a Cultivate schedule assignment, introduced with meaningful cultivation gameplay. The owner direction wants pawns to pursue cultivation themselves.",
    opts: [
      ["A. Schedule only: pawns cultivate during Cultivate hours; breakthroughs need a player command", "Predictable; little emergent ambition."],
      ["B. As A, plus a per-pawn permission for autonomous breakthrough attempts", "Some autonomy with control."],
      ["C. Ambition-driven: pawns also choose their own schedule time", "Closest to the vision; needs the ambition model, which is not designed yet."],
    ],
    rec: "B now; C in a later chunk.", ref: "04 item 6.6",
  },
  {
    id: "Q8", p: "P0", area: "Chunk 6", title: "Pace to Rank 5",
    q: "How long should a dedicated, resourced B-grade cultivator take from awakening to Rank 5 Peak?",
    ctx: "With a per-rank multiplier k on raw requirements: k=3 is about 1.7 RimWorld years of continuous recovery alone, k=4 about 4.7, k=5 about 10.8. Stones shorten it. The owner direction mentions a twenty-year campaign.",
    opts: [
      ["A. About 2–3 years (k=3)", "Rank 5 common in long games."],
      ["B. About 4–6 years, halved by heavy stone use (k=4)", "Rank 5 rare but reachable within a campaign."],
      ["C. About 10 years or more (k=5)", "Rank 5 exceptional; ascension rare."],
    ],
    rec: "B. Development tools allow testing without the wait.", ref: "04 §4.3 balance sketch",
  },
  {
    id: "Q10", p: "P0", area: "Chunk 6", title: "Gu above or below one's rank",
    q: "Can a cultivator use or refine a Gu above their own rank, and does higher-rank essence power lower-rank Gu more cheaply?",
    ctx: "Canon detail unverified (CR4). Refinement resistance already grows with Gu rank.",
    opts: [
      ["A. No use above one's rank; lower-rank Gu cost less with higher-quality essence", "Clear progression reward."],
      ["B. Use above one's rank at a steep surcharge; same discount below", "Flexible; risk of early power spikes."],
      ["C. Rank-neutral costs", "Simplest; ranks matter less."],
    ],
    rec: "A, pending canon research.", ref: "04 item 6.3",
  },
  // ---------------- P0: immortal slice ----------------
  {
    id: "Q11", p: "P0", area: "I-1", title: "Ascension preconditions and qi",
    q: "What must a Rank 5 cultivator have to ascend, and what determines the land they get?",
    ctx: "Canon: heaven and earth qi gathered at ascension, with human qi involved (to verify, CR23–24).",
    opts: [
      ["A. Rank 5 Peak and a full sea; site qi (biome, terrain, spring) and the cultivator's history set the land grade", "Rewards choosing a good site and a rich life; no new resource."],
      ["B. As A, plus consumable preparation items (rare materials or Gu)", "More preparation gameplay; needs new content."],
      ["C. Fixed outcome: every ascension gives the same starter land", "Fastest; no meaningful choice."],
    ],
    rec: "A for I-1; B when Refinement I provides the items.", ref: "05 §5.3",
  },
  {
    id: "Q12", p: "P0", area: "I-1", title: "Ascension failure",
    q: "What happens when ascension fails?",
    ctx: "Canon ascension can fail. A failed attempt should matter without ending a long campaign arbitrarily.",
    opts: [
      ["A. Cannot fail when the preview shows ready", "Safe; less tension."],
      ["B. Failure injures and sets back the cultivator; they may retry later", "Tension without permanent loss."],
      ["C. Failure can kill, with a risk previewed in advance", "Canon intensity; the player chooses the risk knowingly."],
    ],
    rec: "B for I-1; C as a difficulty setting later.", ref: "05 §5.3",
  },
  {
    id: "Q13", p: "P0", area: "I-1", title: "Cap on loaded blessed lands",
    q: "How many blessed lands may exist at once while they stay always loaded (S11 experimental)?",
    ctx: "S14 found no defensible ceiling; eight bare maps cost about 105 MiB heap. Furnished, populated lands cost more.",
    opts: [
      ["A. One per colony", "Safest; limits multi-immortal clans."],
      ["B. Two, revisited after the I-1 T4 measurement", "Room for a second immortal; measured before raising."],
      ["C. Four", "More freedom; unmeasured cost."],
    ],
    rec: "B.", ref: "05 §5.3; 06 P1",
  },
  {
    id: "Q14", p: "P0", area: "I-1", title: "Time flow in the first slice",
    q: "Should the first blessed land run faster than the outside world?",
    ctx: "Owner direction: native rate while visited, acceleration applied while outside (RFC-0006 option 2).",
    opts: [
      ["A. No acceleration in I-1; catch-up arrives in I-2", "Keeps I-1 small and safe."],
      ["B. Simple catch-up on exit for the one production resource only", "A taste of time flow; small extra risk."],
    ],
    rec: "A.", ref: "05 §5.4",
  },
  {
    id: "Q15", p: "P0", area: "I-1", title: "Immortal essence sources and the first production",
    q: "Where does immortal essence come from, and what does the first land produce?",
    ctx: "Canon suggests immortals do not regenerate immortal essence naturally and rely on land output and immortal essence stones (to verify, CR25).",
    opts: [
      ["A. Initial amount from the ascension grade; the land slowly produces it", "Self-contained; less economic pressure."],
      ["B. Initial amount only; the land produces a resource (for example primeval stones or spirit plants) to trade later for immortal essence stones", "Canon-like scarcity; trade arrives in I-4."],
      ["C. Natural regeneration like mortal essence", "Simplest; least canon-like."],
    ],
    rec: "B, with one land operation (nourish growth) as the first immortal essence consumer.", ref: "05 §5.3",
  },
  {
    id: "Q16", p: "P0", area: "I-1", title: "Immortal death in the first slice",
    q: "Should I-1 include dropped-land handling when the immortal dies?",
    ctx: "The probe proved it (L3). Without it, death would have to refuse or erase the land, and erasure contradicts the vision.",
    opts: [
      ["A. Include a minimal dropped land: a sealed fixed site with everything retained", "Consistent with the vision; adds 1–2 days."],
      ["B. Defer to the first January patch; until then the land stays loaded as an ownerless site", "Protects the date; temporary limitation."],
    ],
    rec: "A if the schedule allows on December 26; otherwise B.", ref: "05 §5.3 fallback",
  },
  {
    id: "Q17", p: "P0", area: "I-1", title: "Mortal Gu after ascension",
    q: "What happens to the Gu in the cultivator's mortal aperture when they ascend?",
    ctx: "Canon detail to verify (CR27). The vision allows refined and unrefined Gu to live in blessed lands.",
    opts: [
      ["A. They stay contained in the immortal aperture, usable as before", "Smallest change; no loss."],
      ["B. They move into the land as manifested residents and can be retrieved", "Visible; more custody work."],
      ["C. Player chooses per Gu", "Flexible; more UI."],
    ],
    rec: "A in I-1; C later.", ref: "05 §5.3",
  },
  // ---------------- P1 ----------------
  {
    id: "Q9", p: "P1", area: "Chunk 8", title: "Vital Gu",
    q: "When should vital Gu arrive, and what should losing one do?",
    ctx: "Canon details to verify (CR8).",
    opts: [
      ["A. Chunk 8, with a backlash hediff on loss", "Ties into refinement."],
      ["B. Later, with vital-Gu growth", "Richer; later."],
      ["C. Not at all", "Simplest."],
    ],
    rec: "A.", ref: "01 I.6",
  },
  {
    id: "Q18", p: "P1", area: "I-1/I-2", title: "Land spirit",
    q: "Should the first land have a visible land spirit?",
    ctx: "Land spirits are canon. A presence with status reports adds observability (B32).",
    opts: [
      ["A. Presence only in I-1 (a non-combat figure with status and warnings)", "Visible life in the land; small cost."],
      ["B. I-2 with full functions", "Keeps I-1 smaller."],
    ],
    rec: "B, unless time allows a presence-only version.", ref: "05 §5.4",
  },
  {
    id: "Q19", p: "P1", area: "Chunk 8", title: "How recipe knowledge is acquired",
    q: "Which sources of recipe knowledge should Chunk 8 include?",
    ctx: "R3 approves personal knowledge and physical carriers. B21 already uses personal manual study.",
    opts: [
      ["A. Manuals only", "Smallest."],
      ["B. Manuals and teaching", "Introduces mentors."],
      ["C. Manuals, teaching and experimentation", "Richest; more balance."],
    ],
    rec: "A in Chunk 8, teaching in Chunk 11, experimentation in Refinement II.", ref: "01 II.1",
  },
  {
    id: "Q20", p: "P1", area: "Chunk 8", title: "Refinement failure severity",
    q: "What can a failed refinement cost?",
    ctx: "Outcome rolled once at commitment (never per tick). Canon details to verify (CR16).",
    opts: [
      ["A. Materials only", "Forgiving."],
      ["B. Materials and sometimes an ingredient Gu, plus a mild backlash", "Meaningful risk."],
      ["C. As B, with rare mutated or degraded products", "Most interesting; more content."],
    ],
    rec: "B, with C for selected recipes.", ref: "01 IV.5",
  },
  {
    id: "Q21", p: "P1", area: "Chunk 8", title: "Practical proficiency",
    q: "How should proficiency be grouped and advance?",
    ctx: "R3 leaves advancement mechanics open. PA-3: training sets how well; it is not attainment.",
    opts: [
      ["A. Per recipe", "Precise; many counters."],
      ["B. Per method family or path (for example, Moon-path refinement)", "Readable; transfers sensibly."],
      ["C. One refinement proficiency", "Simple; too coarse."],
    ],
    rec: "B, rising on completion, with slow or no decay.", ref: "01 II.3",
  },
  {
    id: "Q22", p: "P1", area: "Chunk 8", title: "Path attainment",
    q: "How should path attainment advance?",
    ctx: "PA-3: not a generic experience bar. P2: only with a consumer.",
    opts: [
      ["A. Insight events (notable successes, deduction, special sites, inheritances)", "Rare and memorable; observable."],
      ["B. Thresholds of proficiency", "Predictable; blurs with proficiency."],
      ["C. Defer attainment beyond Chunk 8", "Smaller Chunk 8."],
    ],
    rec: "A, introduced only where a recipe needs it.", ref: "01 II.4",
  },
  {
    id: "Q23", p: "P1", area: "Chunk 8", title: "Facility advantages",
    q: "What should refinement stations provide over personal refinement?",
    ctx: "R1: facilities give method-dependent advantages; personal refinement stays possible.",
    opts: [
      ["A. Success bonus only", "Simple."],
      ["B. Success, cost and access to specialized methods", "Matches R1 fully."],
    ],
    rec: "B.", ref: "01 IV.8",
  },
  {
    id: "Q24", p: "P1", area: "Chunk 8", title: "Work type for refinement",
    q: "Where should bill-based refinement sit in the Work tab?",
    ctx: "PA-1: new work types need demonstrated need, approval and migration verification; PA-4 restoration is not built yet.",
    opts: [
      ["A. Native Crafting with qualification gates", "No save churn."],
      ["B. A new Gu Refinement work type (after PA-4)", "Clearer control; needs PA-4 first."],
    ],
    rec: "A in Chunk 8; revisit B once PA-4 exists.", ref: "06 A7",
  },
  {
    id: "Q25", p: "P1", area: "Chunk 8", title: "Industrial labour",
    q: "What role do mortals play in industrial refinement?",
    ctx: "Owner direction: mortals serve and farm. R1 requires industrial scale.",
    opts: [
      ["A. Mortals make intermediates and haul; only cultivators refine Gu", "Canon-plausible; mortals matter economically."],
      ["B. Mortals may also perform simple refinements", "Larger workforce; less canon."],
    ],
    rec: "A.", ref: "01 VI.4",
  },
  {
    id: "Q26", p: "P1", area: "Chunk 8", title: "Transcription and secrecy",
    q: "Can any knowledgeable pawn copy a manual, and who controls copies?",
    ctx: "C1: Society Core owns permission. R3 approves transcription.",
    opts: [
      ["A. Anyone with the knowledge can copy; Society Core may restrict later", "Simple; default-allow."],
      ["B. Copying requires institutional permission from the start", "Needs Society Core work first."],
    ],
    rec: "A.", ref: "01 II.6",
  },
  {
    id: "Q27", p: "P1", area: "Chunk 11", title: "Education mod timing",
    q: "When should optional Progression: Education integration be explored?",
    ctx: "D4: optional only. The mod has no licence, so integration must be through our seam only.",
    opts: [
      ["A. With the clan academy (Chunk 11)", "Natural fit."],
      ["B. Not planned", "Less compatibility work."],
    ],
    rec: "A.", ref: "01 II.8",
  },
  // ---------------- P2 ----------------
  {
    id: "Q28", p: "P2", area: "Chunk 10", title: "NPC cultivators",
    q: "How common and how strong should hostile and visiting cultivators be?",
    ctx: "The largest conflict gap. Each NPC Gu is a record, not a pawn.",
    opts: [
      ["A. Rare, mostly Rank 1–2, scaled by colony strength", "Gentle start."],
      ["B. Regular, ranks by region and faction", "Living world; harder balance."],
    ],
    rec: "A first, then B with regional factions.", ref: "01 X.1",
  },
  {
    id: "Q29", p: "P2", area: "Later", title: "Righteous and demonic alignment",
    q: "Should alignment exist as a reputation system?",
    ctx: "A major canon social axis missing from the register.",
    opts: [
      ["A. Yes, owned by Society Core with Project GU events", "Rich social consequences."],
      ["B. Via Ideology precepts when present", "Native; optional DLC."],
      ["C. Not yet", "—"],
    ],
    rec: "A, with B as optional flavour.", ref: "01 VIII",
  },
  {
    id: "Q30", p: "P2", area: "Later", title: "Lifespan",
    q: "Should cultivators have a lifespan budget that Longevity Gu extend?",
    ctx: "Canon scarcity of Longevity Gu drives conflict. RimWorld has no natural maximum age.",
    opts: [
      ["A. A lifespan budget separate from biological age", "Canon pressure; new system."],
      ["B. Native age and age-related death only", "No new system; weak canon fit."],
      ["C. None", "—"],
    ],
    rec: "A, after the immortal slice.", ref: "01 III.6",
  },
  {
    id: "Q31", p: "P2", area: "Chunk 14", title: "Variant humans and Biotech",
    q: "Should variant humans use Biotech xenotypes, making Biotech required for that content?",
    ctx: "D2: mandatory DLCs only with a requirement. Biotech is the strongest candidate.",
    opts: [
      ["A. Biotech xenotypes when present; a simpler fallback otherwise", "Compatible; two paths."],
      ["B. Make Biotech required", "One path; excludes some players."],
    ],
    rec: "A.", ref: "01 IX",
  },
  {
    id: "Q32", p: "P2", area: "Chunk 13", title: "Formations",
    q: "Should formations install real Gu (in custody) or use only materials?",
    ctx: "Canon formations use Gu. Installing Gu needs a new custody container (T3).",
    opts: [
      ["A. Real installed Gu", "Canon; theft and capture become possible."],
      ["B. Materials only", "Simpler; less canon."],
    ],
    rec: "A.", ref: "01 V.3",
  },
  {
    id: "Q33", p: "P2", area: "Later", title: "Luck visibility",
    q: "Should luck be visible?",
    ctx: "A hidden modifier on a few named rolls; observable only through luck-viewing Gu.",
    opts: [
      ["A. Hidden unless observed with a Gu", "Makes Luck Path Gu valuable."],
      ["B. Always visible", "Transparent; less mystery."],
    ],
    rec: "A.", ref: "01 III.4",
  },
  {
    id: "Q34", p: "P2", area: "Later", title: "Heaven's Will",
    q: "Should Heaven's Will be a custom storyteller, or incidents within the native storytellers?",
    ctx: "Owner direction wants Heaven's Will to affect the experience, possibly as a storyteller.",
    opts: [
      ["A. Custom storyteller", "Strong identity; replaces player choice of storyteller."],
      ["B. Incidents and conditions within any storyteller", "Compatible; subtler."],
    ],
    rec: "B first; A as an option later.", ref: "01 X.11",
  },
  {
    id: "Q35", p: "P2", area: "Reserved", title: "Spoiler-controlled topics",
    q: "When, and with what spoiler consent, should dream realms and Fate be deliberated?",
    ctx: "Reserved by the assignment. This specification describes neither.",
    opts: [
      ["A. After you pass a chapter you name", "Spoiler-safe."],
      ["B. Now, with explicit spoiler consent", "Earlier planning."],
    ],
    rec: "A.", ref: "01 III.5",
  },
];
