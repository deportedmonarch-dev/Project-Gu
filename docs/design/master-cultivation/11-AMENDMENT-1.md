# 11. Amendment 1: response to the independent review

Part of the [Master Cultivation Design Specification](README.md). **Status: PROPOSED, 2026-12-14, for owner and ChatGPT review. Implementation remains unauthorized.**

The review provisionally accepted the specification as a planning foundation and asked for focused amendments. Everything below was done as planning and documentation only:
- no production code or Defs changed;
- no native runs;
- no additional workers;
- no installation, push or merge.

The existing documents and the proposed sequence are preserved and amended in place. Each change is marked "Amendment 1" in its file. The original questionnaire is untouched; revisions are in a separate, versioned amendment.

**Canon labels.** **[C·R n]** marks canon the review cited to Chapter *n*. I accepted these as the working basis. I tried to read the cited chapters online, but the pages returned no chapter text. So they are confirmed by citation, not by my reading. **[C?]** is unverified, **[I]** is interpretation and **[A]** is gameplay adaptation.

## 1. Canon corrections

| # | Review finding | Basis | What changed | Where |
|---|---|---|---|---|
| 1 | Lower-rank essence remains and mixes after a breakthrough | [C·R 92] | Withdrew "the breakthrough consumes the sea." The migration keeps every Rank 1 balance at its own quality, with no conversion or purge. Leftover essence shares capacity, stays spendable and nourishes at its own lower weight [I]. The model finds no pace effect. | Register I.1, I.3; Chunk 6 item 6.3; Q4 revised; CR2 |
| 2 | Immortal essence: initial grant at ascension, periodic generation by a healthy aperture | [C·R 609], [C·R 750] | Withdrew "not naturally regenerated." I-1 now has the ascension grant, periodic generation scaled by land grade and health, and one physical production. Essence stones arrive through trade in I-4. | Register VII; plan §5.3 item 7; Q15 revised; CR25, CR42 |
| 3 | Ascension calamity and tribulation are distinct from recurring tribulations and belong in I-1 | Review; form [C?] (CR40) | I-1 gains announced, defended waves during the ascension channel (two or three native threat types). The outcome shapes land grade and health. The fallback may simplify them but never remove them. Recurring calamities stay in I-2. | Register VII; plan §5.3 item 3, systems, fallback; Q36 new |
| 4 | Vital Gu are specially protected when refinement fails | [C·R 106, 494]; exact form [C?] (CR8) | A failed refinement never destroys or consumes the vital Gu; each method declares its effect on it. The protection must arrive with Chunk 8, because that chunk introduces refinement failure. | Register I.6; Chunk 8 row; Q9 revised |
| 5 | Flying attainment exists | [C·R 810] | One attainment model with **path** and **discipline** domains. Flight Gu grant movement; flying attainment improves its use [I]. Other disciplines only where canon names them. | Register II.4, II.5; Q38 new; CR11 |
| 6 | No categorical ban on mortal Dao marks | Review; details [C?] (CR44) | Withdrew "mortals carry no Dao marks." The Dao-mark store sits on the cultivator record at any rank, so mortal marks need no later migration. Mortal mechanics stay deferred. | Register V.7; Q39 new |
| 7 | No universal ban on higher-rank Gu activation or refinement | Review; canon limits [C?] (CR4, CR47) | Requirements are declared per species and per method: essence quality, rank-gap cost, will check, attainment, immortal essence. A default surcharge applies when a Def declares nothing. | Register V.1; Chunk 6 item 6.3; Q10 revised |
| 8 | Deliberate immortal aperture placement, ownership, entry and retraction, separately from the probe | Review; canon [C?] (CR41) | A new register row and Q37. While the owner lives, the land has no world site and the gate opens where the immortal stands. Entry is physical; others are admitted; the owner has authority inside. Retraction is in I-1 or I-2. The probe's behaviour is labelled as technical evidence only. | Register VII; plan §5.3 item 5, §5.6; Q37 new |
| 9 | Verify land-spirit formation before proposing one for a living immortal | Review; [C?] (CR30) | Withdrew land spirits from I-1 and I-2 for living immortals. Working assumption: they come with dropped and inherited lands (I-3). A living immortal gets an aperture-sense panel instead. | Register VII; sequence rows 9 and 12; Q18 revised; CR30 |
| 10 | Verify lifespan before automatic rank increases | Review; [C?] (CR34) | Withdrew "rank raises the base." No automatic increase until CR34 is answered. | Register III.6; Q30 revised; CR34 |

## 2. Cultivation balance

The per-rank multiplier is recorded as **not ratified**. The earlier *k* sketch is kept but marked superseded. A script-based model replaces it: [09-BALANCE-MODEL.md](09-BALANCE-MODEL.md), with generated [results](10-BALANCE-MODEL-RESULTS.md).

**What it covers.** Every factor the review listed:
- aptitude;
- essence quality;
- daily hours;
- recovery and storage;
- rank-dependent nourishment;
- stones;
- breakthroughs and setbacks;
- aids;
- four investment levels, plus an aptitude × investment matrix.

**What it finds.**
- **Today's Rank 1 is a prototype pace.** Every profile reaches Rank 2 within a few game days.
- **At today's nourishment rate, hours decide pace.** Stones are never spent on walls. My earlier claim that stones would "roughly double the pace" was wrong.
- **A calibrated scheme fits the canon shape.** Two adjustable anchors set it: an ordinary C-grade reaches Rank 2 in about 1 RimWorld year, and a wealthy B-grade reaches Rank 5 Peak in about 15. That needs Rank 1 walls about 37 times larger, nourishment of 40 per hour and *k* ≈ 2.6. Medians to Rank 5 Peak are 7.5 years (exceptional A) and 14.7 (wealthy B). Ordinary C and poor D do not reach it within 50 years.
- **Choose the Rank 1 pace before *k*.** With a canon-paced Rank 1, *k* = 4 makes Rank 5 unreachable.
- **Wealth outweighs talent, by about 4 to 2.**
- **Relic Gu are the strongest aid.**
- **Mixed-rank essence and setback length barely affect pace.**

The Chapter 4 benchmarks could not be read, so the anchors are adjustable [A] and the check is a research item (CR5, CR48).

## 3. Scope and sequencing

- **Chunk 6** stays the cultivation ladder (Q1 unchanged).
- **Refinement workshop I alongside I-1** is recorded as the preferred provisional direction, under three conditions: Chunk 6's rank and essence interfaces are frozen first, there is one integration owner, and Gate C is approved first. It still needs a second worker, which this amendment does not approve (Q2 revised).
- **Minimum dropped-land continuity** is required in I-1. The fallback that deferred death handling, or refused death, is withdrawn (Q16 revised; risk A12 lowered).
- **I-1 grows by about two days**, to 8–10. December 31 is now at real risk of a two- to four-day slip. The scope does not shrink to protect the date; the fallback trims only inside each item (plan §5.2; risk A13).
- **Land spirits** move from I-2 to I-3, pending CR30.

## 4. Future designs preserved

The register now carries "eventual scope" notes. They state that the first implementations may be bounded, but the long-term design is not a set of numerical modifiers:
- **Luck Path** (III.4): luck that is observed, protected, borrowed, taken and lost, and that shapes opportunities.
- **Wisdom Path** (III.3): Wisdom Gu, deduction, and inference about others.
- **Soul cultivation** (III.1): soul damage, attacks, defences, trials and states of existence.
- **Attainment** (II.4): what a cultivator can understand and create, across paths and disciplines.
- **Education** (II.6): academies, lineages, inheritances, and guarded and stolen knowledge.
- **Resource industries** (VI.8): agriculture, Gu breeding, extraction, husbandry, processing, workshops and trade.

## 5. Questionnaire

[Questionnaire Amendment 1](12-QUESTIONNAIRE-AMENDMENT-1.md), with an editable Word copy, [OWNER-QUESTIONNAIRE-AMENDMENT-1.docx](OWNER-QUESTIONNAIRE-AMENDMENT-1.docx):
- **Revised:** Q2, Q3, Q4, Q8, Q10, Q15, Q16 (P0); Q9, Q18 (P1); Q30 (P2).
- **New:** Q36, Q37 (P0); Q38, Q39, Q40 (P1).
- **Each question** states its canon basis with the labels above.
- **Each revised question** asks whether the new answer supersedes your original one, so earlier answers are never silently replaced.

**Priority 0 count.** The original has 16 Priority 0 questions; the summary that said 17 was wrong (README corrected). This amendment intentionally adds Q36 and Q37, so the Priority 0 set is now **18**.

## 6. Defects found in the original delivery

1. **The Priority 0 count was 17; the correct count is 16.** Corrected in the README.
2. **The original questionnaire files show "â€”" instead of a dash in the title and 39 headings.** This affects both `08-OWNER-QUESTIONNAIRE.md` and `OWNER-QUESTIONNAIRE.docx`. The cause is that `tools/build.js` was saved double-encoded; my earlier visual check missed it. The broken headings also break the Markdown summary links. **I left both files unchanged because they may hold your answers.** *Follow-up (same day):* the generator's encoding is fixed and it now writes only separately named copies: [08-OWNER-QUESTIONNAIRE-CORRECTED.md](08-OWNER-QUESTIONNAIRE-CORRECTED.md) and [OWNER-QUESTIONNAIRE-CORRECTED.docx](OWNER-QUESTIONNAIRE-CORRECTED.docx). Their text is identical to the originals apart from the repaired punctuation, a one-line note and the Word-file link; their Markdown links resolve. The originals remain unchanged. The amendment files were generated by a new, clean script and checked for the defect.
3. **The earlier balance sketch's claim that stones roughly double the pace was wrong at today's nourishment rate** (section 2).

## 7. Gu and resource content catalog gate

Before Refinement workshop I, a concrete catalog is prepared as a planning document, called **Gate C** in the [sequence](04-CHUNKS-AND-CHUNK-6.md#42-proposed-sequence). It is not prepared in this amendment; its scope is Q40.

- **Recommended scope:**
  - everything Chunk 8 will ship, in full detail;
  - a named long list for Ranks 2–5;
  - the resource industries.
- **Fields per Gu species:** name; rank; path; canon status with chapter, or [C?] or [A]; diet and feeding; abilities and their consumer; refinement recipes and methods (personal, station, environmental), with ingredients and failure outcomes; vital-Gu eligibility; rank-gap requirements (Q10); wild sources and habitat; managed production; trade value; art needs.
- **Fields per resource:** name; canon status; source (plant, mineral, beast, processed); producing industry and building; who produces it (mortal or cultivator); consumers; preservation; rarity and regional distribution.
- **Sources:** the existing species Defs, CR14, CR43 and the owner's reading. Every entry not marked [C] with a chapter stays visibly marked.
- **Timing:** 1–2 days. It can be prepared December 15–20 while Chunk 6 is built, if authorized.

## 8. Revised deliberation recommendations

In order of urgency, for owner and ChatGPT review:

1. **Answer Q8 first.** Decide the Rank 1 pace before *k*. Recommended: re-base toward the calibrated scheme, then tune after the Chapter 4 check.
2. **Answer Q36 and Q37 early.** They size I-1. Recommended: Q36 A (falling back to B, never dropped). Q37 B, or A if time allows.
3. **Confirm Q16** (minimum dropped land; recommended B, with A as the floor) and **Q15** (recommended A: renewable generation in I-1).
4. **Decide Q2 and, separately, whether to approve a second worker.** Recommended: parallel Refinement workshop I under the three conditions in section 3.
5. **Accept the canon-driven revisions** to Q3, Q4 and Q10, and to Q9, Q18 and Q30, unless chapter checks contradict the review's citations.
6. **Authorize Gate C** (the content catalog) as the next planning task, so Chunk 8 is ready to start whenever it is resourced.
7. **Plan the date honestly.** Treat December 31 as at risk by a few days, and prefer moving the date to cutting the ascension tribulation, renewable essence or dropped-land continuity.
8. **Check the [C·R n] chapters against the text** when convenient (92, 106, 494, 609, 750, 810), along with Chapter 4 for the balance anchors.

## 9. Limitations

- **Chapter citations are taken from the review.** I did not read them.
- **The balance model is a single-cultivator abstraction** with placeholder values for stone worth, breakthrough odds and aid strengths ([09 §9.6](09-BALANCE-MODEL.md#96-limitations)).
- **No native runs, by instruction.**
- **Society Core and the probe code were not re-inspected** in this amendment.
