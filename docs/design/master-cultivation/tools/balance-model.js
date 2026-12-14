// Project GU — lightweight cultivation balance model (planning only; not game code).
//
// Run:  node balance-model.js > ../10-BALANCE-MODEL-RESULTS.md
//
// A day-step Monte Carlo of one cultivator from Rank 1 Initial to Rank 5 Peak.
// Units are raw essence units (100 = a full sea at 100% aptitude), the
// convention of APTITUDE-SPEC-0.1.1 and RANK-1-CULTIVATION. Every number below
// is a parameter for deliberation, not a ratified value. Labels:
// [impl] implemented today, [A] gameplay adaptation, [I] interpretation.

"use strict";

// ---------- Fixed inputs taken from the implemented Rank 1 foundation ----------
const GRADES = {           // capacity = midpoint of the grade band [impl ranges]; recovery per hour [impl]
  D: { cap: 30, rec: 2 },
  C: { cap: 50, rec: 4 },
  B: { cap: 70, rec: 6 },
  A: { cap: 90, rec: 8 },
};
// Aptitude-scaled stone use [A], used only by schemes with `aptitude: true` (Q8 accelerated
// calibration). A larger, purer sea absorbs stones faster (absorption ∝ capacity) and draws
// more essence from each stone (yield factor below). Not canon-verified (CR6, CR46).
const APT_STONE_YIELD = { D: 0.6, C: 0.8, B: 1.0, A: 1.2 };
const RANK1_WALL_RAW = [24, 40, 56]; // raw units at the stage's own quality: 24/1, 80/2, 224/4 [impl]
const DAY_HOURS = 24;
const RW_YEAR_DAYS = 60;

// ---------- Cultivator profiles [A] ----------
// hours: daily Cultivate hours actually spent; stonesPerDay: primeval stone income
// (one spring makes 1 stone/day [impl]); bank: stones at the start; liquor: share of
// spent essence upgraded one quality (doubles its nourishment) [I: Liquor Worm];
// relics: Relic Gu per rank, each skips the Upper->Peak wall [C?]; site: recovery
// multiplier for cultivating at a spring [A]; aid: breakthrough success bonus [A].
const INVEST = {
  poor:     { hours: 3, stonesPerDay: 0,   bank: 0,   liquor: 0,    relics: 0, site: 1.0,  aid: 0 },
  ordinary: { hours: 4, stonesPerDay: 0.5, bank: 10,  liquor: 0,    relics: 0, site: 1.0,  aid: 0 },
  wealthy:  { hours: 6, stonesPerDay: 3,   bank: 60,  liquor: 0.25, relics: 1, site: 1.25, aid: 0.10 },
  lavish:   { hours: 8, stonesPerDay: 6,   bank: 120, liquor: 0.5,  relics: 1, site: 1.25, aid: 0.15 },
};
const PROFILES = [
  { name: "Poorly resourced", grade: "D", invest: "poor" },
  { name: "Ordinary",         grade: "C", invest: "ordinary" },
  { name: "Wealthy",          grade: "B", invest: "wealthy" },
  { name: "Exceptional",      grade: "A", invest: "lavish" },
];

// ---------- Schemes under comparison ----------
// m: multiplier on the Rank 1 walls; k: per-rank multiplier; nourish(r): raw units
// per hour a cultivator can pour into the walls at rank r; stone: raw units per
// stone; absorb: stones absorbable per Cultivate hour; legacy: nourishment value
// of essence left from the previous rank after a breakthrough (Ch. 92 per review);
// btCost: share of a full sea spent on each breakthrough attempt; pBase: success
// chance by grade; pRank: chance lost per rank above 1; strainDays: setback length.
const BASE = {
  stone: 15, absorb: 2, legacy: 0.5, btCost: 1.0,
  pBase: { D: 0.55, C: 0.65, B: 0.75, A: 0.85 }, pRank: 0.05, strainDays: 3,
};
const SCHEMES = [
  { id: "S0", label: "Q8 sketch extrapolated: Rank 1 walls unchanged, k = 4, flat nourishment 10/h",
    m: 1, k: 4, nourish: () => 10 },
  { id: "S1", label: "Rank 1 walls unchanged, k = 4, nourishment 30/h (essence-limited)",
    m: 1, k: 4, nourish: () => 30 },
  { id: "S2", label: "Rank 1 walls unchanged, k = 3, nourishment 10/h rising ×1.5 per rank",
    m: 1, k: 3, nourish: (r) => 10 * Math.pow(1.5, r - 1) },
];

// ---------- Calibration targets [A], informed by early-canon expectations [C?] ----------
// Owner-adjustable. S3 searches the wall multiplier m and per-rank multiplier k so
// that the medians land on these two anchors, with nourishment fast enough that
// essence (aptitude, stones, aids), not hours, is the usual limit.
const TARGETS = {
  ordinaryRank2Years: 1.0,   // an ordinary C-grade clan member reaches Rank 2 in about a year
  wealthyPeak5Years: 15.0,   // a wealthy B-grade reaches Rank 5 Peak within a twenty-year campaign
  nourish: 40,               // raw units per Cultivate hour
};

// ---------- RNG (deterministic) ----------
function rng(seed) {
  let s = seed >>> 0;
  return () => { s = (s * 1664525 + 1013904223) >>> 0; return s / 4294967296; };
}

// ---------- One run ----------
function run(scheme, grade, inv, rand, horizonDays) {
  const g = GRADES[grade];
  // siteNourish (Q8 schemes): a spring site improves wall nourishment instead of recovery,
  // because overnight recovery is already capped by the sea's size [A].
  const cap = g.cap, rec = g.rec * (scheme.siteNourish ? 1 : inv.site);
  const wallGain = (1 + inv.liquor) * (scheme.siteNourish ? inv.site : 1);
  const reached = { 2: null, 3: null, 4: null, 5: null, peak5: null };
  let r = 1, s = 0, wall = 0, E = cap / 2, bank = inv.bank, strain = 0;
  let relicsLeft = inv.relics, attempts = 0, failures = 0, stonesUsedTotal = 0;
  let essenceLimitedDays = 0, timeLimitedDays = 0;
  // Q8 extensions, each off unless the scheme enables it (the Amendment 1 results stay reproducible):
  //  gradeRank   per-grade growth of wall requirements with rank: lower aptitude meets
  //              increasingly significant limits, without any absolute ceiling [A];
  //  proficiency cultivation proficiency from days of practice raises wall efficiency [A];
  //  opportunities  rare events (finds, special sites, insights) worth half the current wall,
  //              or a breakthrough bonus at Peak; rate per year comes from the profile [A];
  //  failRepair  a failed breakthrough damages the walls: this share of the Upper->Peak
  //              wall must be re-nourished before the next attempt, so preparation matters [A].
  let cultDays = 0, repairDebt = 0, oppAid = 0, opportunitiesTaken = 0;
  const gradeRank = scheme.gradeRank ? scheme.gradeRank[grade] : 1;
  const req = (rank, stage) => RANK1_WALL_RAW[stage] * scheme.m * (scheme.pace || 1) * Math.pow(scheme.k * gradeRank, rank - 1);
  const prof = () => (scheme.proficiency ? 1 + scheme.proficiency.max * Math.min(1, cultDays / scheme.proficiency.days) : 1);
  const stoneValue = BASE.stone * (scheme.aptitude ? (scheme.stoneYield || APT_STONE_YIELD)[grade] : 1);
  const absorbPerHour = BASE.absorb * (scheme.aptitude ? cap / 70 : 1);

  for (let day = 1; day <= horizonDays; day++) {
    bank += inv.stonesPerDay;
    const h = inv.hours;

    if (strain > 0) { strain--; E = Math.min(cap, E + rec * DAY_HOURS); continue; }

    if (r === 5 && s === 3) { reached.peak5 = day; break; }

    if (scheme.opportunities && inv.opps && rand() < inv.opps / RW_YEAR_DAYS) {
      opportunitiesTaken++;
      if (s === 3) oppAid = 0.15;
      // Worth half the rank's standard wall (not the grade-inflated one), so slower cultivators
      // do not gain more per rank simply by waiting longer.
      else { wall += 0.5 * req(r, s) / Math.pow(gradeRank, r - 1); while (s < 3 && wall >= req(r, s)) { wall -= req(r, s); s++; } }
      if (r === 5 && s === 3) { reached.peak5 = day; break; }   // an opportunity can complete the last wall
    }

    if (s === 3 && repairDebt > 0) {
      // Re-nourish walls damaged by a failed breakthrough.
      let supply = E + rec * h;
      const want = scheme.nourish(r) * h;
      const stones = Math.min(Math.floor(bank), Math.floor(absorbPerHour * h),
        Math.max(0, Math.ceil((want - supply) / stoneValue)));
      bank -= stones; stonesUsedTotal += stones; supply += stones * stoneValue;
      const spend = Math.min(want, supply);
      repairDebt -= spend * wallGain * prof(); cultDays++;
      E = Math.min(cap, Math.min(cap, supply - spend) + rec * (DAY_HOURS - h));
      continue;
    }

    if (s === 3) {
      // At Peak: fill the sea (recovery plus stones), then attempt the breakthrough.
      const need = cap * BASE.btCost;
      let supply = E + rec * h;
      const stones = Math.min(Math.floor(bank), Math.floor(absorbPerHour * h),
        Math.max(0, Math.ceil((need - supply) / stoneValue)));
      bank -= stones; stonesUsedTotal += stones; supply += stones * stoneValue;
      if (supply >= need) {
        attempts++;
        const p = Math.min(0.95, Math.max(0.05,
          (scheme.pBase || BASE.pBase)[grade] + inv.aid + oppAid - (scheme.pRank ?? BASE.pRank) * (r - 1)));
        oppAid = 0;
        const left = Math.min(cap, supply) - need;
        if (rand() < p) {
          r++; s = 0; wall = 0; relicsLeft += inv.relics;   // fractional = rarer (e.g. 0.5 = every other rank)
          E = left * BASE.legacy;          // lower-rank essence remains and mixes (review: Ch. 92)
          reached[r] = day;
        } else {
          failures++; E = left; strain = scheme.strainDays ?? BASE.strainDays;
          if (scheme.failRepair) repairDebt = scheme.failRepair * req(r, 2);
        }
      } else {
        E = Math.min(cap, supply);
      }
      E = Math.min(cap, E + rec * (DAY_HOURS - h));
      continue;
    }

    if (s === 2 && relicsLeft >= 1) { relicsLeft--; s = 3; wall = 0; continue; }

    // Nourish walls for h hours.
    const rate = scheme.nourish(r);
    const want = rate * h;
    let supply = E + rec * h;
    const stones = Math.min(Math.floor(bank), Math.floor(absorbPerHour * h),
      Math.max(0, Math.ceil((want - supply) / stoneValue)));
    bank -= stones; stonesUsedTotal += stones; supply += stones * stoneValue;
    const spend = Math.min(want, supply);
    if (spend < want) essenceLimitedDays++; else timeLimitedDays++;
    E = Math.min(cap, supply - spend);
    wall += spend * wallGain * prof(); cultDays++;
    while (s < 3 && wall >= req(r, s)) { wall -= req(r, s); s++; }
    E = Math.min(cap, E + rec * (DAY_HOURS - h));
  }
  return { reached, attempts, failures, stonesUsedTotal, essenceLimitedDays, timeLimitedDays, opportunitiesTaken };
}

// ---------- Statistics ----------
function pct(arr, q, horizon) {
  const v = arr.map((x) => (x == null ? Infinity : x)).sort((a, b) => a - b);
  const x = v[Math.min(v.length - 1, Math.floor(q * (v.length - 1)))];
  return x === Infinity ? `>${(horizon / RW_YEAR_DAYS).toFixed(0)} y` : (x / RW_YEAR_DAYS).toFixed(1);
}
function simulate(scheme, grade, invName, runs = 400, horizon = 3000) {
  const inv = INVEST[invName];
  const rand = rng(12345 + grade.charCodeAt(0) * 7 + invName.length * 131);
  const out = { 2: [], 3: [], 4: [], 5: [], peak5: [], att: 0, fail: 0, stones: 0, eDays: 0, tDays: 0 };
  for (let i = 0; i < runs; i++) {
    const res = run(scheme, grade, inv, rand, horizon);
    for (const key of [2, 3, 4, 5, "peak5"]) out[key].push(res.reached[key]);
    out.att += res.attempts; out.fail += res.failures; out.stones += res.stonesUsedTotal;
    out.eDays += res.essenceLimitedDays; out.tDays += res.timeLimitedDays;
  }
  return { out, runs, horizon };
}

// ---------- Calibration (two one-dimensional searches) ----------
function median(arr) {
  const v = arr.map((x) => (x == null ? Infinity : x)).sort((a, b) => a - b);
  return v[Math.floor((v.length - 1) / 2)];
}
function calibrate() {
  const n = TARGETS.nourish;
  let best = null;
  for (let m = 1; m <= 80; m += 0.5) {             // Rank 1 sets m (k does not affect Rank 2)
    const sc = { m, k: 3, nourish: () => n };
    const { out } = simulate(sc, "C", "ordinary", 60, 400);
    const err = Math.abs(median(out[2]) / RW_YEAR_DAYS - TARGETS.ordinaryRank2Years);
    if (!best || err < best.err) best = { m, err };
  }
  let bestK = null;
  for (let k = 1.5; k <= 5.0001; k += 0.05) {
    const sc = { m: best.m, k, nourish: () => n };
    const { out } = simulate(sc, "B", "wealthy", 60, 3000);
    const err = Math.abs(median(out.peak5) / RW_YEAR_DAYS - TARGETS.wealthyPeak5Years);
    if (!bestK || err < bestK.err) bestK = { k, err };
  }
  return { m: best.m, k: Math.round(bestK.k * 100) / 100 };
}
const cal = calibrate();
const S3 = {
  id: "S3",
  label: `Calibrated to the targets: Rank 1 walls ×${cal.m}, k = ${cal.k}, nourishment ${TARGETS.nourish}/h`,
  m: cal.m, k: cal.k, nourish: () => TARGETS.nourish,
};
SCHEMES.push(S3);

const MODE = process.argv[2] || "a1";
if (MODE === "a1") {
// ---------- Report: Amendment 1 schemes (default mode) ----------
const lines = [];
const P = (s = "") => lines.push(s);
P("# 10. Balance model results (generated)");
P("");
P("Generated by `tools/balance-model.js`. Do not edit by hand; see [09-BALANCE-MODEL.md](09-BALANCE-MODEL.md) for the model, assumptions and findings.");
P("");
P(`Calibration targets for S3: ordinary C-grade reaches Rank 2 in ${TARGETS.ordinaryRank2Years} y; wealthy B-grade reaches Rank 5 Peak in ${TARGETS.wealthyPeak5Years} y.`);
P("");
P("Times are **RimWorld years** (60 days) from awakening, median of 400 seeded runs, with the 10th–90th percentile range for Rank 5 Peak. `>50 y` means not reached within 50 years. *Limit* is the share of cultivation days on which essence, not hours, was the constraint.");
P("");
for (const sc of SCHEMES) {
  P(`## ${sc.id}: ${sc.label}`);
  P("");
  P("| Profile | Grade | Rank 2 | Rank 3 | Rank 4 | Rank 5 | Rank 5 Peak (P10–P90) | Attempts / failures | Stones used | Essence-limited days |");
  P("|---|---|---:|---:|---:|---:|---|---|---:|---:|");
  for (const pf of PROFILES) {
    const { out, runs, horizon } = simulate(sc, pf.grade, pf.invest);
    const lim = out.eDays + out.tDays === 0 ? 0 : (100 * out.eDays) / (out.eDays + out.tDays);
    P(`| ${pf.name} | ${pf.grade} | ${pct(out[2], 0.5, horizon)} | ${pct(out[3], 0.5, horizon)} | ${pct(out[4], 0.5, horizon)} | ${pct(out[5], 0.5, horizon)} | ${pct(out.peak5, 0.5, horizon)} (${pct(out.peak5, 0.1, horizon)}–${pct(out.peak5, 0.9, horizon)}) | ${(out.att / runs).toFixed(1)} / ${(out.fail / runs).toFixed(1)} | ${Math.round(out.stones / runs)} | ${lim.toFixed(0)}% |`);
  }
  P("");
}

P("## Aptitude against investment (scheme S3)");
P("");
P("Median RimWorld years to **Rank 3** / **Rank 5 Peak**. Rows are aptitude grades; columns are investment levels, so wealth and talent can be compared directly.");
P("");
P("| Grade | Poor | Ordinary | Wealthy | Lavish |");
P("|---|---|---|---|---|");
for (const gr of ["D", "C", "B", "A"]) {
  const cells = ["poor", "ordinary", "wealthy", "lavish"].map((iv) => {
    const { out, horizon } = simulate(S3, gr, iv);
    return `${pct(out[3], 0.5, horizon)} / ${pct(out.peak5, 0.5, horizon)}`;
  });
  P(`| ${gr} | ${cells.join(" | ")} |`);
}
P("");

P("## Per-rank multiplier with the calibrated Rank 1 (S3 walls and nourishment)");
P("");
P("Median RimWorld years to **Rank 5 Peak** as *k* varies, with S3's Rank 1 walls and nourishment held fixed.");
P("");
P("| k | Ordinary C | Wealthy B | Exceptional A |");
P("|---:|---:|---:|---:|");
for (const k of [2.2, 2.6, 3.0, 3.5, 4.0]) {
  const sc = { m: S3.m, k, nourish: S3.nourish };
  const cells = PROFILES.slice(1).map((pf) => {
    const { out, horizon } = simulate(sc, pf.grade, pf.invest);
    return pct(out.peak5, 0.5, horizon);
  });
  P(`| ${k} | ${cells.join(" | ")} |`);
}
P("");

P("## Sensitivity (scheme S3, Wealthy B-grade, median years to Rank 5 Peak)");
P("");
P("| Change | Rank 5 Peak |");
P("|---|---:|");
const sens = [
  ["Baseline", {}, {}],
  ["Cultivate 4 h instead of 6 h", {}, { hours: 4 }],
  ["Cultivate 10 h instead of 6 h", {}, { hours: 10 }],
  ["No stone income", {}, { stonesPerDay: 0, bank: 0 }],
  ["Stone income doubled (6/day)", {}, { stonesPerDay: 6 }],
  ["Stone worth 30 instead of 15", { stone: 30 }, {}],
  ["No Liquor Worm", {}, { liquor: 0 }],
  ["No Relic Gu", {}, { relics: 0 }],
  ["Lower-rank essence discarded at breakthrough", { legacy: 0 }, {}],
  ["Setback 10 days instead of 3", { strainDays: 10 }, {}],
];
for (const [label, baseOv, invOv] of sens) {
  const saved = { ...BASE };
  Object.assign(BASE, baseOv);
  const savedInv = INVEST.wealthy;
  INVEST.wealthy = { ...savedInv, ...invOv };
  const { out, horizon } = simulate(S3, "B", "wealthy");
  P(`| ${label} | ${pct(out.peak5, 0.5, horizon)} |`);
  INVEST.wealthy = savedInv;
  Object.assign(BASE, saved);
}
P("");
process.stdout.write(lines.join("\n"));
}


// =====================================================================================
// Q8 mode: recalibration to the owner's Q8 decision (P3, 2026-12-14; accelerated default pacing).
// Run: node balance-model.js q8 > ../13-Q8-RECALIBRATION-RESULTS.md
// Targets come from the owner's Q8 decision (DECISIONS.md P3, 2026-12-14). They are
// proposals under deliberation, not ratified values.
// =====================================================================================
if (MODE === "q8") {
  // Q8 adjustments [A], applied only in this mode (the Amendment 1 results stay reproducible):
  // Relic Gu are rarer for a wealthy clan (one every other rank; lavish backing keeps one per
  // rank); a spring site gives +25 % wall nourishment; aptitude scales stone yield more steeply.
  INVEST.wealthy.relics = 0.5;
  INVEST.wealthy.site = 1.25; INVEST.lavish.site = 1.25;
  const Q8_STONE_YIELD = { D: 0.5, C: 0.75, B: 1.0, A: 1.25 };
  // Opportunities per RimWorld year (finds, special sites, insights): reach grows with means [A].
  INVEST.poor.opps = 0.5; INVEST.ordinary.opps = 1; INVEST.wealthy.opps = 1.5; INVEST.lavish.opps = 2;
  // Preparation (protectors, a quiet formation, aids, timing) adds to breakthrough success;
  // unprepared attempts are risky [A].
  INVEST.poor.aid = 0.05; INVEST.ordinary.aid = 0.10; INVEST.wealthy.aid = 0.20; INVEST.lavish.aid = 0.25;
  const Q8_FEATURES = {
    aptitude: true, siteNourish: true, stoneYield: Q8_STONE_YIELD,
    gradeRank: { D: 1.25, C: 1.15, B: 1.0, A: 1.0 },   // limits grow with rank below B-grade [A]
    pBase: { D: 0.45, C: 0.55, B: 0.65, A: 0.75 },     // unprepared breakthrough success by grade [A]
    pRank: 0.07,                                       // success lost per rank above 1 [A]
    strainDays: 7,                                     // aperture strain after a failure [A]
    proficiency: { max: 0.35, days: 120 },             // up to +35 % after two years of practice [A]
    opportunities: true,
    failRepair: 1.0,                                   // a failure costs the whole Upper->Peak wall: back to Upper in effect [A]
  };
  const Q8 = {
    exceptionalPeak5: [1, 2],   // exceptional A-grade to Rank 5 Peak, RimWorld years
    wealthyPeak5: [2, 4],       // wealthy B-grade to Rank 5 Peak
    ordinaryRank2Soft: 0.25,    // [A] my soft anchor: an ordinary C-grade reaches Rank 2 in about a quadrum
    nourish: 40,                // raw units per Cultivate hour: essence, not hours, limits pace
  };
  const mid = (r) => Math.sqrt(r[0] * r[1]);
  const yrs = (arr) => median(arr) / RW_YEAR_DAYS;
  const ln = Math.log;

  // Joint search over the Rank 1 wall multiplier m and per-rank multiplier k.
  let best = null;
  for (let m = 0.5; m <= 8.0001; m += 0.25) {
    for (let k = 1.6; k <= 5.0001; k += 0.1) {
      const sc = { m, k, nourish: () => Q8.nourish, ...Q8_FEATURES };
      const a = yrs(simulate(sc, "A", "lavish", 30, 1500).out.peak5);
      const b = yrs(simulate(sc, "B", "wealthy", 30, 1500).out.peak5);
      const c = yrs(simulate(sc, "C", "ordinary", 30, 400).out[2]);
      if (!isFinite(a) || !isFinite(b) || !isFinite(c)) continue;
      const err = ln(a / mid(Q8.exceptionalPeak5)) ** 2 + ln(b / mid(Q8.wealthyPeak5)) ** 2
        + 0.25 * ln(c / Q8.ordinaryRank2Soft) ** 2;
      if (!best || err < best.err) best = { m: Math.round(m * 100) / 100, k: Math.round(k * 100) / 100, err };
    }
  }
  const ACC = { id: "Q8-A", label: "Accelerated default", m: best.m, k: best.k, nourish: () => Q8.nourish, ...Q8_FEATURES };

  // Canon-inspired preset: the same rules with one pace multiplier on every wall, chosen
  // so that a wealthy B-grade reaches Rank 5 Peak in about 15 years (the Amendment 1 anchor).
  let bestPace = null;
  for (let pace = 1; pace <= 20.0001; pace += 0.5) {
    const sc = { ...ACC, pace };
    const b = yrs(simulate(sc, "B", "wealthy", 400, 3000).out.peak5);   // full run count: the preset is reported at 400 runs
    const err = Math.abs(ln(b / 15));
    if (!bestPace || err < bestPace.err) bestPace = { pace, err };
  }
  const CANON = { ...ACC, id: "Q8-C", label: "Slower canon-inspired preset", pace: bestPace.pace };

  const L = [];
  const P = (s = "") => L.push(s);
  const fmt = (x) => (isFinite(x) ? x.toFixed(1) : ">50");
  P("# 13. Q8 recalibration results (generated)");
  P("");
  P("Generated by `tools/balance-model.js q8`. Do not edit by hand; see [09-BALANCE-MODEL.md §9.7](09-BALANCE-MODEL.md#97-q8-recalibration-accelerated-default-pacing) for the method and findings.");
  P("");
  P(`Targets (owner decision P3, 2026-12-14; balance targets, not guaranteed times): exceptional A-grade to Rank 5 Peak in ${Q8.exceptionalPeak5[0]}–${Q8.exceptionalPeak5[1]} RimWorld years; wealthy B-grade in ${Q8.wealthyPeak5[0]}–${Q8.wealthyPeak5[1]}. Soft anchor [A]: ordinary C-grade to Rank 2 in about ${Q8.ordinaryRank2Soft} years. Nourishment ${Q8.nourish} per Cultivate hour. Stone use scales with aptitude (absorption ∝ sea capacity; yield D 0.5, C 0.75, B 1.0, A 1.25 of a stone's base value) [A]. A wealthy clan has a Relic Gu every other rank (lavish backing: every rank) [A]. A spring site gives +25 % wall nourishment [A]. Below B-grade, wall requirements grow faster with rank (C ×1.15, D ×1.25 per rank) [A]. Cultivation proficiency adds up to +35 % efficiency after two years of practice [A]. Opportunities (finds, special sites, insights) arrive 0.5 / 1 / 1.5 / 2 times a year by profile, each worth half the rank's standard wall or a +15 % breakthrough bonus at Peak [A]. Unprepared breakthrough success is D 45 %, C 55 %, B 65 %, A 75 %, minus 7 % per rank above 1; preparation adds 5 / 10 / 20 / 25 % by profile [A]. A failed breakthrough damages the walls (the whole Upper→Peak wall must be re-nourished, in effect a fall back to Upper stage) and strains the aperture for 7 days [A].`);
  P("");
  P(`**Calibrated accelerated default:** Rank 1 walls ×${ACC.m}, per-rank multiplier k = ${ACC.k}. **Canon-inspired preset:** the same rules with every wall ×${CANON.pace}.`);
  P("");

  const profTable = (sc) => {
    P("| Profile | Grade | Rank 2 | Rank 3 | Rank 4 | Rank 5 | Rank 5 Peak (P10–P90) | Attempts / failures | Stones used |");
    P("|---|---|---:|---:|---:|---:|---|---|---:|");
    for (const pf of PROFILES) {
      const { out, runs, horizon } = simulate(sc, pf.grade, pf.invest);
      P(`| ${pf.name} | ${pf.grade} | ${pct(out[2], 0.5, horizon)} | ${pct(out[3], 0.5, horizon)} | ${pct(out[4], 0.5, horizon)} | ${pct(out[5], 0.5, horizon)} | ${pct(out.peak5, 0.5, horizon)} (${pct(out.peak5, 0.1, horizon)}–${pct(out.peak5, 0.9, horizon)}) | ${(out.att / runs).toFixed(1)} / ${(out.fail / runs).toFixed(1)} | ${Math.round(out.stones / runs)} |`);
    }
    P("");
  };
  P("## Accelerated default: profiles (median RimWorld years)"); P(""); profTable(ACC);
  P("## Canon-inspired preset: profiles (median RimWorld years)"); P(""); profTable(CANON);

  // Aptitude against investment.
  const grid = {};
  P("## Aptitude against investment (accelerated default)");
  P("");
  P("Median RimWorld years to **Rank 5 Peak**. Rows are aptitude grades; columns are investment levels.");
  P("");
  P("| Grade | Poor | Ordinary | Wealthy | Lavish |");
  P("|---|---:|---:|---:|---:|");
  for (const gr of ["D", "C", "B", "A"]) {
    grid[gr] = {};
    for (const iv of ["poor", "ordinary", "wealthy", "lavish"]) grid[gr][iv] = yrs(simulate(ACC, gr, iv).out.peak5);
    P(`| ${gr} | ${["poor", "ordinary", "wealthy", "lavish"].map((iv) => fmt(grid[gr][iv])).join(" | ")} |`);
  }
  P("");

  // Criteria checks.
  const unassisted = { ...INVEST.wealthy, stonesPerDay: 0, bank: 0, liquor: 0, relics: 0, site: 1.0, aid: 0, opps: 0 };
  const withInv = (over, gr) => { const saved = INVEST.wealthy; INVEST.wealthy = { ...saved, ...over }; const y = yrs(simulate(ACC, gr, "wealthy").out.peak5); INVEST.wealthy = saved; return y; };
  const bWealthy = grid.B.wealthy, aLavish = grid.A.lavish;
  const talentRatio = grid.D.wealthy / grid.A.wealthy;           // same investment, D vs A
  const wealthRatio = grid.B.ordinary / grid.B.wealthy;          // same grade, ordinary vs wealthy
  const passiveRatio = withInv(unassisted, "B") / bWealthy;      // same grade and hours, no stones or aids
  const aid = (over) => withInv(over, "B") / bWealthy;
  const hours4 = withInv({ hours: 4 }, "B"), hours10 = withInv({ hours: 10 }, "B");
  const npcB = yrs(simulate(ACC, "B", "wealthy").out.peak5);
  const schemeRatio = (sc) => yrs(simulate(sc, "B", "wealthy").out.peak5) / bWealthy;
  const prepRatio = aid({ aid: 0 }), oppRatio = aid({ opps: 0 }), profRatio = schemeRatio({ ...ACC, proficiency: null });
  // Time per rank segment at equal (wealthy) investment, relative to B-grade.
  // Mean per-run time in each rank (Rank 1→2 … 4→5), runs that reached Rank 5 only.
  const seg = (gr, iv) => {
    const o = simulate(ACC, gr, iv).out, sums = [0, 0, 0, 0]; let n = 0;
    for (let i = 0; i < o[5].length; i++) {
      if (o[5][i] == null) continue;
      const d = [0, o[2][i], o[3][i], o[4][i], o[5][i]]; n++;
      for (let j = 0; j < 4; j++) sums[j] += d[j + 1] - d[j];
    }
    return sums.map((x) => x / Math.max(1, n));
  };
  const segRatioFor = (iv) => { const b = seg("B", iv); return { C: seg("C", iv).map((x, i) => x / b[i]), D: seg("D", iv).map((x, i) => x / b[i]) }; };
  const segRatios = segRatioFor("wealthy"), segRatiosOrd = segRatioFor("ordinary");
  // "Rising": no step falls more than 10 % (Monte Carlo noise) and the last rank is at least 20 % above the first.
  const rising = (a) => a.every((x, i) => i === 0 || x >= 0.9 * a[i - 1]) && a[a.length - 1] >= 1.2 * a[0];
  const rows = [
    ["Exceptional A-grade to Rank 5 Peak in 1–2 years", `${fmt(aLavish)} y`, aLavish >= 1 && aLavish <= 2],
    ["Wealthy B-grade to Rank 5 Peak in 2–4 years", `${fmt(bWealthy)} y`, bWealthy >= 2 && bWealthy <= 4],
    ["Aptitude is the primary intrinsic determinant: at equal (wealthy) investment, D-grade takes longer than A-grade by more than wealth alone changes a B-grade", `D/A = ${talentRatio.toFixed(1)}×; ordinary/wealthy B = ${wealthRatio.toFixed(1)}×`, talentRatio > wealthRatio],
    ["Wealth is a significant supplementary advantage (at least 1.5×, less than aptitude)", `${wealthRatio.toFixed(1)}×`, wealthRatio >= 1.5 && wealthRatio < talentRatio],
    ["Cultivation aids give meaningful acceleration (removing one slows a wealthy B-grade by at least 10 %)", `stones ${aid({ stonesPerDay: 0, bank: 0 }).toFixed(2)}×, Liquor Worm ${aid({ liquor: 0 }).toFixed(2)}×, Relic Gu ${aid({ relics: 0 }).toFixed(2)}×, spring site ${aid({ site: 1.0 }).toFixed(2)}×`, [aid({ stonesPerDay: 0, bank: 0 }), aid({ liquor: 0 }), aid({ relics: 0 }), aid({ site: 1.0 })].every((x) => x >= 1.1)],
    ["Preparation, proficiency and exceptional opportunities each influence advancement meaningfully (removing one slows a wealthy B-grade by at least 10 %)", `preparation ${prepRatio.toFixed(3)}×, proficiency ${profRatio.toFixed(3)}×, opportunities ${oppRatio.toFixed(3)}×`, prepRatio >= 1.1 && profRatio >= 1.1 && oppRatio >= 1.1],
    ["Passive replenishment and repetitive cultivation alone are insufficient: the same B-grade with the same hours but no stones, aids, preparation or opportunities is at least 2× slower", `${passiveRatio.toFixed(1)}×`, passiveRatio >= 2],
    ["C- and D-grade limits grow with rank (mean time per rank relative to a B-grade at equal investment, Ranks 1→2 … 4→5; rising = no step down beyond 10 % noise and the last at least 20 % above the first)", `wealthy: C ${segRatios.C.map((x) => x.toFixed(1)).join(", ")}; D ${segRatios.D.map((x) => x.toFixed(1)).join(", ")}. ordinary: C ${segRatiosOrd.C.map((x) => x.toFixed(1)).join(", ")}; D ${segRatiosOrd.D.map((x) => x.toFixed(1)).join(", ")}`, [segRatios.C, segRatios.D, segRatiosOrd.C, segRatiosOrd.D].every(rising)],
    ["No absolute rank ceiling: a lavishly backed D-grade still reaches Rank 5 Peak", `${fmt(grid.D.lavish)} y`, isFinite(grid.D.lavish)],
    ["Respect the player's time: Cultivate hours matter, but do not dominate (4 h vs 10 h within 1.5×)", `${fmt(hours4)} y vs ${fmt(hours10)} y`, hours4 / hours10 <= 1.5],
    ["NPC progression follows the same rules", `By construction: the model has one rule set for every cultivator (a wealthy B-grade NPC: ${fmt(npcB)} y). This is a design rule, not a test.`, null],
  ];
  P("## Criteria from the Q8 decision (P3)");
  P("");
  P("| Criterion | Result | Met |");
  P("|---|---|---|");
  for (const [c, r, ok] of rows) P(`| ${c} | ${r} | ${ok === null ? "by design" : ok ? "yes" : "**no**"} |`);
  P("");

  // Custom pacing: one multiplier on every wall.
  P("## Custom pacing: one multiplier on every wall (median years to Rank 5 Peak)");
  P("");
  P("| Pace multiplier | Exceptional A | Wealthy B | Ordinary C | Poorly resourced D |");
  P("|---:|---:|---:|---:|---:|");
  for (const pace of [0.5, 1, 2, CANON.pace]) {
    const sc = { ...ACC, pace };
    const cells = [["A", "lavish"], ["B", "wealthy"], ["C", "ordinary"], ["D", "poor"]].map(([g, iv]) => fmt(yrs(simulate(sc, g, iv).out.peak5)));
    P(`| ${pace === 1 ? "1 (accelerated default)" : pace === CANON.pace ? `${pace} (canon-inspired)` : pace} | ${cells.join(" | ")} |`);
  }
  P("");
  process.stdout.write(L.join("\n"));
}
// =====================================================================================
// Q3 mode: circumstance-driven breakthroughs (owner decision P4, 2026-12-14), on top of
// the Q8 pacing decision (P3). Run: node balance-model.js q3 > ../14-Q3-BREAKTHROUGH-RESULTS.md
//
// Differences from Q8 mode:
//  - Aptitude is an actual percentage, drawn per cultivator within the grade band
//    (D 20-39, C 40-59, B 60-79, A 80-99). Capacity = the percentage; recovery and
//    stone handling scale with it. No per-grade wall multipliers: limits must emerge.
//  - Minor stages still accumulate wall nourishment, which is never erased.
//  - A major breakthrough is an assault on the wall [C·V 91-92]: essence is spent
//    continuously and cracks the wall; cracks heal while the assault is not outpaced,
//    and an interrupted assault loses all temporary damage. It succeeds when the
//    cultivator's burst (sea) plus sustained supply (recovery and stones absorbed during
//    the assault) breaks the wall before concentration lapses. No generic success roll.
//  - Ordinary failure (lapse of concentration, premature attempt) wastes essence, stones
//    and time and causes a day of exhaustion; it never erases nourishment.
//  - Aids keep their distinct effects: Liquor Worm refines essence (nourishment and
//    assault potency); Relic Gu skips a minor-stage wall [C?]; Bone Flesh Unity-style
//    transfer adds a partner's essence to the assault [C·V 273]; Man-Beast Life Burial Gu
//    forces the Rank 2->3 wall at a permanent aptitude cost [C·V 148, 152]; an
//    aptitude-raising Gu raises the percentage itself [C·V 91, 273].
// =====================================================================================
// =====================================================================================
// c6 (Chunk 6 final decisions, 2026-12-14): the q3 rules with the Liquor Worm modelled by
// its canon conversion instead of an assistance bonus (C6-D1):
//  - it refines essence by one minor stage at 4:1 volume [C·V 29: 20 % initial -> 5 % middle];
//    refined essence is at least twice as efficient [C·V 34];
//  - it is useless beyond Rank 1 [C·V 43, 44], and Peak essence has no higher stage to reach,
//    so it gives no major-breakthrough bonus;
//  - nourishment is limited per seated hour by volume (Q3.nourish), so refining pays off only
//    when stones supply the extra volume: it turns stones and wine into time;
//  - the worm drinks wine: green bamboo wine at 2 stones a jar, 20 jars "for a long time" [C·V 29].
// =====================================================================================
if (MODE === "q3" || MODE === "c6") {
  const C6 = MODE === "c6";
  const Q3 = {
    W1: 55,       // wall integrity at Rank 1 Peak, in current-rank Peak essence; a C-grade with
                  // at least 55 % can break Rank 1->2 from a full sea [C·V 91]
    w: 1.4,       // integrity growth per rank [A]
    H1: 2.0,      // crack recovery per hour at Rank 1; the assault must outpace it [C·V 91; value A]
    hh: 1.5,      // crack recovery growth per rank [A]
    sigma: 3.6,   // essence per hour from stones absorbed during an assault at 70 %, scaled by
                  // aptitude and by skill (0.6 novice -> 1.4 expert); draining, needs experience [C·V 92; value A]
    // Longest assault a cultivator can sustain is set per profile (tMax, game hours): canon took
    // four days and three nights [C·V 92], but a RimWorld pawn must eat and sleep, so one long
    // session of 8-20 game hours stands in for it; preparation (sealed chamber, provisions,
    // protectors) lengthens it [A].
    burstHours: 4,          // a breakthrough from a full sea alone [A]
    afterSea: 0.25,         // sea left after success, mixed lower-rank essence [C·V 92, 273; value A]
    liquorQ: 0.25,          // Liquor Worm: assault potency of refined essence [C·V 91 "helps break the barrier"; value I]
    assistBurst: 30, assistRec: 3,   // essence transfer by a partner during the assault [C·V 273; values A]
    manBeastBurst: 50, manBeastAptLoss: 2,   // Rank 2->3 only [C·V 148, 152; burst A]
    aptGuPoints: 10,        // aptitude-raising Gu: a rare find, rate per year by profile (aptGu) [C·V 91, 273; values A]
    // Nourishment throughput, volume per seated hour. q3 used 40 [A], which never binds, so a
    // quality conversion could never pay. c6 uses the shipped rule: one raw essence per 250-tick
    // pulse = 10 per hour [impl: Hediff_Aperture.Cultivation.cs NourishmentPulseTicks].
    nourish: C6 ? 10 : 40, profMax: 0.35, profDays: 120,
    horizonYears: 20,       // the campaign horizon used for "natural" tendencies
    refineRatio: 4, refinePotency: 2,   // c6 Liquor Worm [C·V 29, 34]
    wineStonesPerYear: 10,  // c6: wine for one Liquor Worm, in stones a year [C·V 29 price; rate A]
    peakFind: 20,           // stones from an opportunity while waiting at Peak [A]. A potency bonus was
                            // tried and rejected: even +5 % erased the C-grade Rank 2->3 barrier.
  };
  const BANDS = { D: [20, 39], C: [40, 59], B: [60, 79], A: [80, 99] };
  const PROF3 = {   // [A]; lapse = chance per assault hour that concentration fails
    poor:     { hours: 3, stonesPerDay: 0,   bank: 0,   liquor: 0,    relics: 0,   site: 1.0,  lapse: 1 / 40,  tMax: 8,  opps: 0.5, assist: 0,    impatience: 1.0, aptGu: 0 },
    ordinary: { hours: 4, stonesPerDay: 0.5, bank: 10,  liquor: 0,    relics: 0,   site: 1.0,  lapse: 1 / 80,  tMax: 12, opps: 1,   assist: 0,    impatience: 0.5, aptGu: 0.01 },
    wealthy:  { hours: 6, stonesPerDay: 3,   bank: 60,  liquor: 0.25, relics: 0.5, site: 1.25, lapse: 1 / 200, tMax: 16, opps: 1.5, assist: 0.25, impatience: 0.2, aptGu: 0.03 },
    lavish:   { hours: 8, stonesPerDay: 6,   bank: 120, liquor: 0.5,  relics: 1,   site: 1.25, lapse: 1 / 400, tMax: 20, opps: 2,   assist: 0.5,  impatience: 0.1, aptGu: 0.05 },
  };
  const recOf = (a) => (a - 10) / 10;                 // 2/4/6/8 at 30/50/70/90 [impl at the midpoints]
  const yieldOf = (a) => 0.5 + (a - 30) / 80;         // Q8 stone yield, interpolated [A]
  const wallInt = (r) => Q3.W1 * Math.pow(Q3.w, r - 1);
  const crackHeal = (r) => Q3.H1 * Math.pow(Q3.hh, r - 1);

  // Plan an assault: hours needed and stones used, or null if it cannot succeed.
  function plan(r, a, E, q, profFrac, bank, assist, extraBurst, tMax) {
    const value = BASE.stone * yieldOf(a);
    const W = wallInt(r), H = crackHeal(r);
    const burst = E + (assist ? Q3.assistBurst : 0) + extraBurst;
    const base = recOf(a) + (assist ? Q3.assistRec : 0);
    const deficit = W - q * burst;
    if (deficit <= 0) return { t: Q3.burstHours, stones: 0 };
    let s = Q3.sigma * (a / 70) * (0.6 + 0.8 * profFrac), t = Infinity;
    for (let i = 0; i < 6; i++) {
      const net = q * (base + s) - H;
      if (net <= 0) return null;
      t = deficit / net;
      if (s * t / value <= bank + 1e-9) break;
      s = bank * value / t;                       // not enough stones: absorb what there is
    }
    const net = q * (base + s) - H;
    if (net <= 0) return null;
    t = deficit / net;
    if (t > tMax) return null;
    return { t, stones: Math.ceil(s * t / value) };
  }

  function runQ3(sc, a0, inv, rand, horizonDays, opt = {}) {
    let a = a0;
    const reached = { 2: null, 3: null, 4: null, 5: null, peak5: null };
    let r = 1, s = 0, wall = 0, E = a / 2, bank = inv.bank, skip = 0;
    let relicsLeft = inv.relics, cultDays = 0, insight = 0, assistThisRank = rand() < inv.assist;
    let attempts = 0, lapses = 0, premature = 0, stonesUsed = 0, manBeastUsed = false;
    const req = (rank, stage) => RANK1_WALL_RAW[stage] * sc.m * (sc.pace || 1) * Math.pow(sc.k, rank - 1);
    const profFrac = () => (opt.noProficiency ? 0 : Math.min(1, cultDays / Q3.profDays));
    const liquor = opt.noLiquor ? 0 : inv.liquor;
    for (let day = 1; day <= horizonDays; day++) {
      bank += inv.stonesPerDay;
      if (skip > 0) { skip--; continue; }
      if (r === 5 && s === 3) { reached.peak5 = day; break; }
      const cap = a, rec = recOf(a), h = inv.hours;
      const value = BASE.stone * yieldOf(a), absorbPerHour = BASE.absorb * a / 70;

      if (C6 && liquor > 0 && r === 1) bank -= Q3.wineStonesPerYear / RW_YEAR_DAYS;   // the worm drinks wine
      if (!opt.noOpps && inv.aptGu && rand() < inv.aptGu / RW_YEAR_DAYS) a = Math.min(99, a + Q3.aptGuPoints);
      if (!opt.noOpps && inv.opps && rand() < inv.opps / RW_YEAR_DAYS) {
        if (s === 3) bank += Q3.peakFind;          // at Peak: a find of stones, not a free breakthrough
        else { wall += 0.5 * req(r, s); while (s < 3 && wall >= req(r, s)) { wall -= req(r, s); s++; } }
        if (r === 5 && s === 3) { reached.peak5 = day; break; }
      }

      if (s === 3) {
        // Peak: fill the sea first.
        if (E < 0.95 * cap) {
          const st = Math.min(Math.floor(bank), Math.floor(absorbPerHour * h), Math.max(0, Math.ceil((cap - E - rec * DAY_HOURS) / value)));
          bank -= st; stonesUsed += st; E = Math.min(cap, E + rec * DAY_HOURS + st * value); cultDays++;
          continue;
        }
        const q = 1 + (!C6 && liquor > 0 ? Q3.liquorQ : 0) + insight;   // c6: Peak essence cannot be refined
        const assist = assistThisRank && !opt.noAssist;
        let p = plan(r, a, E, q, profFrac(), bank, assist, 0, inv.tMax);
        if (!p && opt.manBeast && r === 2 && !manBeastUsed) {
          manBeastUsed = true; a = Math.max(1, a - Q3.manBeastAptLoss);     // permanent impurity [C·V 152]
          p = plan(r, a, Math.min(E, a), q, profFrac(), bank, assist, Q3.manBeastBurst, inv.tMax);
        }
        if (p) {
          attempts++;
          const lapse = 1 - Math.exp(-inv.lapse * p.t);
          if (rand() >= lapse) {
            bank -= p.stones; stonesUsed += p.stones;
            r++; s = 0; wall = 0; E = Q3.afterSea * a; insight = 0;
            relicsLeft += inv.relics; assistThisRank = rand() < inv.assist;
            reached[r] = day; skip = Math.ceil(p.t / DAY_HOURS);           // includes a day of exhaustion
          } else {
            const u = rand();                                                 // lapse partway: temporary damage lost
            const st = Math.ceil(p.stones * u); bank -= st; stonesUsed += st; lapses++;
            E = 0.2 * a; skip = Math.ceil(u * p.t / DAY_HOURS);
          }
        } else if (rand() < inv.impatience / RW_YEAR_DAYS) {
          attempts++; premature++;                                            // premature attempt: wasted, nothing erased
          const st = Math.min(Math.floor(bank), 5); bank -= st; stonesUsed += st; E = 0.2 * a; skip = 1;
        } else {
          cultDays++;                                                         // practise and save while waiting
        }
        continue;
      }

      if (s === 2 && relicsLeft >= 1 && !opt.noRelic) { relicsLeft--; s = 3; wall = 0; continue; }

      const want = Q3.nourish * h;
      const worm = C6 && liquor > 0 && r === 1;          // c6: Liquor Worm works within Rank 1 only
      let supply = E + rec * h;
      const wantSupply = worm ? want * Q3.refineRatio : want;
      const stones = opt.noStones ? 0 : Math.min(Math.floor(bank), Math.floor(absorbPerHour * h), Math.max(0, Math.ceil((wantSupply - supply) / value)));
      bank -= stones; stonesUsed += stones; supply += stones * value;
      let spend = Math.min(want, supply), potency = spend;
      if (worm) {   // deliver the same volume, part of it refined: 4 units in, 1 unit of twice the potency out
        const ref = Math.min(want, Math.max(0, supply - want) / (Q3.refineRatio - 1));
        const raw = Math.min(want - ref, supply - Q3.refineRatio * ref);
        spend = raw + Q3.refineRatio * ref; potency = raw + Q3.refinePotency * ref;
      }
      E = Math.min(cap, supply - spend);
      const gain = (C6 ? 1 : 1 + liquor) * (opt.noSite ? 1 : inv.site) * (1 + Q3.profMax * profFrac());
      wall += potency * gain; cultDays++;
      while (s < 3 && wall >= req(r, s)) { wall -= req(r, s); s++; }
      E = Math.min(cap, E + rec * (DAY_HOURS - h));
    }
    return { reached, attempts, lapses, premature, stonesUsed, aEnd: a };
  }

  function sim3(sc, band, invName, runs = 400, horizon = 3000, opt = {}, aFixed = null, invOver = null) {
    const inv = { ...PROF3[invName], ...(invOver || {}) };
    const rand = rng(777 + band.charCodeAt(0) * 13 + invName.length * 31 + (aFixed || 0));
    const out = { 2: [], 3: [], 4: [], 5: [], peak5: [], att: 0, lapses: 0, premature: 0, stones: 0, best: [] };
    const [lo, hi] = BANDS[band];
    for (let i = 0; i < runs; i++) {
      const a = aFixed != null ? aFixed : lo + Math.floor(rand() * (hi - lo + 1));
      const res = runQ3(sc, a, inv, rand, horizon, opt);
      for (const key of [2, 3, 4, 5, "peak5"]) out[key].push(res.reached[key]);
      out.att += res.attempts; out.lapses += res.lapses; out.premature += res.premature; out.stones += res.stonesUsed;
    }
    return out;
  }
  const yrs3 = (arr) => median(arr) / RW_YEAR_DAYS;
  const H20 = Q3.horizonYears * RW_YEAR_DAYS;
  const OVER_APT = 40;   // a low C-grade for the barrier scenarios
  // Share of runs reaching each rank within the campaign horizon.
  const shareBy = (out, key, days = H20) => out[key].filter((d) => d != null && d <= days).length / out[key].length;
  const highestDist = (out, days = H20) => {
    const n = out[2].length, dist = [0, 0, 0, 0, 0, 0];   // index 1..5, 6th = Rank 5 Peak (index 0 unused)
    for (let i = 0; i < n; i++) {
      let hi = 1;
      for (const r of [2, 3, 4, 5]) if (out[r][i] != null && out[r][i] <= days) hi = r;
      dist[hi] += 1;
    }
    return dist.map((x) => x / n);
  };

  // ---- Calibration of the minor-stage walls to the P3 targets ----
  const target = { A: Math.sqrt(1 * 2), B: Math.sqrt(2 * 4) };
  let best = null;
  for (let m = 1; m <= 12.0001; m += 0.5) {
    for (let k = 1.6; k <= 4.0001; k += 0.1) {
      const sc = { m, k };
      const A = yrs3(sim3(sc, "A", "lavish", 80, 1500).peak5), B = yrs3(sim3(sc, "B", "wealthy", 80, 1500).peak5);
      if (!isFinite(A) || !isFinite(B)) continue;
      const err = Math.pow(Math.log(A / target.A), 2) + Math.pow(Math.log(B / target.B), 2);
      if (!best || err < best.err) best = { m, k: Math.round(k * 100) / 100, err };
    }
  }
  const ACC3 = { m: best.m, k: best.k };
  let canon = null;
  for (let pace = 1; pace <= 25.0001; pace += 0.5) {
    const b = yrs3(sim3({ ...ACC3, pace }, "B", "wealthy", 200, 3000).peak5);
    const err = isFinite(b) ? Math.abs(Math.log(b / 15)) : 99;
    if (!canon || err < canon.err) canon = { pace, err, b };
  }
  const CANON3 = { ...ACC3, pace: canon.pace };

  // ---- Report ----
  const L = []; const P = (x = "") => L.push(x);
  const fmt = (x) => (isFinite(x) ? x.toFixed(1) : ">50");
  const pctS = (x) => `${Math.round(x * 100)} %`;
  if (C6) {
    P("# 22. Chunk 6 balance results after the final implementation decisions (generated)");
    P("");
    P("Generated by `tools/balance-model.js c6`. Do not edit by hand; see [09-BALANCE-MODEL.md §9.9](09-BALANCE-MODEL.md#99-chunk-6-final-decisions-the-liquor-worm-recalibration) for the method, findings and the changed criteria. Same rules as [14](14-Q3-BREAKTHROUGH-RESULTS.md) except the Liquor Worm (C6-D1), which is modelled by its canon conversion instead of an assistance bonus.");
  } else {
    P("# 14. Q3 breakthrough model results (generated)");
    P("");
    P("Generated by `tools/balance-model.js q3`. Do not edit by hand; see [09-BALANCE-MODEL.md §9.8](09-BALANCE-MODEL.md#98-q3-circumstance-driven-breakthroughs) for the method and findings.");
  }
  P("");
  P(`Owner decisions: Q8 pacing (P3) and Q3 breakthroughs (P4), 2026-12-14. Aptitude is drawn per cultivator within the grade band (D 20–39 %, C 40–59 %, B 60–79 %, A 80–99 %). Labels: [C·V n] checked against an online translation of Chapter n; [C?] unverified; [I] interpretation; [A] gameplay adaptation.`);
  P("");
  P("## Parameters");
  P("");
  P("| Parameter | Value | Basis |");
  P("|---|---|---|");
  P(`| Wall integrity at Rank 1 Peak | ${Q3.W1} (current-rank Peak essence, aperture percent) | [C·V 91]: a C-grade with at least 55 % can break from a full sea |`);
  P(`| Integrity growth per rank | ×${Q3.w} (Rank 1→2 … 4→5: ${[1, 2, 3, 4].map((r) => wallInt(r).toFixed(0)).join(", ")}) | [A] |`);
  P(`| Crack recovery per hour | ${Q3.H1}, ×${Q3.hh} per rank (${[1, 2, 3, 4].map((r) => crackHeal(r).toFixed(1)).join(", ")}) | The assault must outpace it [C·V 91]; values [A] |`);
  P(`| Stones absorbed during an assault | ${Q3.sigma} essence/h at 70 %, × aptitude/70, × 0.6 (novice) to 1.4 (expert) | Draining, needs experience [C·V 92]; values [A] |`);
  if (C6) P(`| Reference session length (C6-D5) | poor 8, ordinary 12, wealthy 16, lavish 20 game hours | A balancing reference, not a rule: in play the duration emerges from essence, wall resistance, repair, concentration and circumstances, and sessions persist through needs and interruptions. Canon: four days and three nights [C·V 92] |`);
  else P(`| Longest sustainable assault (one session) | poor 8, ordinary 12, wealthy 16, lavish 20 game hours | Canon: four days and three nights [C·V 92]; a pawn must eat and sleep, so one session stands in for it [A] |`);
  P(`| Concentration lapse per assault hour | poor 1/40, ordinary 1/80, wealthy 1/200, lavish 1/400 (sealed chamber, provisions, protectors) | [A] |`);
  P(`| Sea left after success | ${Q3.afterSea * 100} % (mixed lower-rank essence) | [C·V 92, 273]; value [A] |`);
  if (C6) P(`| Liquor Worm (C6-D1) | Rank 1 only. Refines essence one minor stage at ${Q3.refineRatio}:1 volume; refined essence nourishes at ×${Q3.refinePotency}. Nourishment is limited to ${Q3.nourish} volume per seated hour, so refining pays only when stones supply the extra volume. No major-breakthrough bonus (Peak essence has no higher stage). Wine: ${Q3.wineStonesPerYear} stones a year while at Rank 1 | Conversion [C·V 29]; efficiency "at least twice" [C·V 34]; no use at Rank 2 or 3 [C·V 43, 44]; wine price [C·V 29]; wine rate [A] |`);
  else P(`| Liquor Worm | wall nourishment as Q8; assault potency +${Q3.liquorQ * 100} % | Helps break the barrier [C·V 91]; mechanism [I] |`);
  P(`| Relic Gu | skips the Upper→Peak wall (wealthy every other rank, lavish every rank) | [C?] (CR3) |`);
  P(`| Essence transfer (Bone Flesh Unity–style) | +${Q3.assistBurst} burst, +${Q3.assistRec}/h; available for ${PROF3.wealthy.assist * 100} % (wealthy) or ${PROF3.lavish.assist * 100} % (lavish) of major breakthroughs | Mechanism [C·V 273]; amounts and availability [A] |`);
  P(`| Man-Beast Life Burial Gu | Rank 2→3 only: +${Q3.manBeastBurst} burst, aptitude −${Q3.manBeastAptLoss} points permanently | [C·V 148, 152]; burst [A]; scenario only |`);
  P(`| Aptitude-raising Gu | +${Q3.aptGuPoints} points; found ${PROF3.ordinary.aptGu} (ordinary), ${PROF3.wealthy.aptGu} (wealthy), ${PROF3.lavish.aptGu} (lavish) times a year | [C·V 91, 273]; values [A] |`);
  P(`| Opportunities | ${PROF3.poor.opps} / ${PROF3.ordinary.opps} / ${PROF3.wealthy.opps} / ${PROF3.lavish.opps} a year by profile: half a standard wall, or ${Q3.peakFind} stones while waiting at Peak | [A] |`);
  P(`| Minor-stage walls (calibrated) | Rank 1 walls ×${ACC3.m}, k = ${ACC3.k}, nourishment ${Q3.nourish}/h; canon-inspired preset ×${CANON3.pace} | P3 targets |`);
  P("");

  // Natural limits, analytic.
  const reachable = (a, q, prof, assist, manBeast, bankLarge = 1e6) => {
    let r = 1, aa = a;
    for (; r < 5; r++) {
      let p = plan(r, aa, aa, q, prof, bankLarge, assist, 0, PROF3.ordinary.tMax);
      if (!p && manBeast && r === 2) { aa -= Q3.manBeastAptLoss; p = plan(r, aa, aa, q, prof, bankLarge, assist, Q3.manBeastBurst, PROF3.ordinary.tMax); }
      if (!p) break;
    }
    return r;
  };
  P("## Highest rank a cultivator can break into, by aptitude (analytic)");
  P("");
  P("Highest rank whose major breakthrough is feasible within an ordinary 12-hour session, from a full sea, with ample stones. Minor stages are not a limit here; time is. Columns add one circumstance at a time.");
  P("");
  P("| Aptitude | No stones, novice | Stones, novice | Stones, expert | + Liquor Worm | + essence transfer | Stones, novice + Man-Beast |");
  P("|---:|---:|---:|---:|---:|---:|---:|");
  for (const a of [20, 25, 30, 35, 40, 44, 45, 50, 55, 60, 65, 70, 75, 80, 85, 90, 95, 99]) {
    P(`| ${a} % | ${reachable(a, 1, 0, false, false, 0)} | ${reachable(a, 1, 0, false, false)} | ${reachable(a, 1, 1, false, false)} | ${reachable(a, C6 ? 1 : 1 + Q3.liquorQ, 1, false, false)} | ${reachable(a, C6 ? 1 : 1 + Q3.liquorQ, 1, true, false)} | ${reachable(a, 1, 0, false, true)} |`);
  }
  P("");

  // Natural tendencies in a campaign.
  P(`## Natural tendencies: highest rank within ${Q3.horizonYears} RimWorld years (accelerated default)`);
  P("");
  P("Share of cultivators whose highest rank after the campaign horizon is each value. Ordinary investment is the natural case; the other rows show what resources change.");
  P("");
  P("| Grade | Investment | Rank 1 | Rank 2 | Rank 3 | Rank 4 | Rank 5 | of which Peak |");
  P("|---|---|---:|---:|---:|---:|---:|---:|");
  const tend = {};
  for (const g of ["D", "C", "B", "A"]) {
    for (const iv of ["poor", "ordinary", "wealthy", "lavish"]) {
      const o = sim3(ACC3, g, iv, 400, H20);
      const d = highestDist(o);
      tend[g + iv] = d;
      P(`| ${g} | ${iv} | ${pctS(d[1])} | ${pctS(d[2])} | ${pctS(d[3])} | ${pctS(d[4])} | ${pctS(d[5])} | ${pctS(shareBy(o, "peak5"))} |`);
    }
  }
  P("");
  const modal = (d) => { let bi = 1; for (let i = 1; i <= 5; i++) if (d[i] > d[bi]) bi = i; return bi; };

  // Profiles.
  const profiles = [["Poorly resourced", "D", "poor"], ["Ordinary", "C", "ordinary"], ["Wealthy", "B", "wealthy"], ["Exceptional", "A", "lavish"]];
  const profTable = (sc, title) => {
    P(`## ${title}: profiles (median RimWorld years)`);
    P("");
    P("| Profile | Grade | Rank 2 | Rank 3 | Rank 4 | Rank 5 | Rank 5 Peak | Attempts / lapses / premature | Stones used |");
    P("|---|---|---:|---:|---:|---:|---:|---|---:|");
    for (const [name, g, iv] of profiles) {
      const o = sim3(sc, g, iv, 400, 3000), n = o[2].length;
      P(`| ${name} | ${g} | ${fmt(yrs3(o[2]))} | ${fmt(yrs3(o[3]))} | ${fmt(yrs3(o[4]))} | ${fmt(yrs3(o[5]))} | ${fmt(yrs3(o.peak5))} | ${(o.att / n).toFixed(1)} / ${(o.lapses / n).toFixed(1)} / ${(o.premature / n).toFixed(1)} | ${Math.round(o.stones / n)} |`);
    }
    P("");
  };
  profTable(ACC3, "Accelerated default");
  profTable(CANON3, `Canon-inspired preset (×${CANON3.pace})`);

  P("## Aptitude against investment (accelerated default)");
  P("");
  P("Median RimWorld years to **Rank 5 Peak** (>50 means most never get there in 50 years).");
  P("");
  P("| Grade | Poor | Ordinary | Wealthy | Lavish |");
  P("|---|---:|---:|---:|---:|");
  const grid = {};
  for (const g of ["D", "C", "B", "A"]) {
    grid[g] = {};
    const row = ["poor", "ordinary", "wealthy", "lavish"].map((iv) => { const v = yrs3(sim3(ACC3, g, iv, 400, 3000).peak5); grid[g][iv] = v; return fmt(v); });
    P(`| ${g} | ${row.join(" | ")} |`);
  }
  P("");

  // Overcoming natural limits: a C-grade at 45 %.
  P(`## Overcoming natural limits: a ${OVER_APT} % C-grade with ordinary means`);
  P("");
  P(`Share reaching each rank within ${Q3.horizonYears} years, one circumstance added at a time.`);
  P("");
  P("| Circumstance | Rank 3 | Rank 4 | Rank 5 |");
  P("|---|---:|---:|---:|");
  const over = [
    ["Ordinary means only", {}, null, OVER_APT],
    ["+ sealed chamber, provisions and protectors (wealthy preparation)", {}, { lapse: PROF3.wealthy.lapse, tMax: PROF3.wealthy.tMax }, OVER_APT],
    ["+ Liquor Worm", {}, { liquor: 0.25 }, OVER_APT],
    ["+ essence transfer at every major breakthrough", {}, { assist: 1 }, OVER_APT],
    ["+ Man-Beast Life Burial Gu (Rank 2→3)", { manBeast: true }, null, OVER_APT],
    ["+ aptitude-raising Gu found early (+10 points)", {}, null, OVER_APT + 10],
    ["+ wealthy means (stones, chamber, aids)", {}, { ...PROF3.wealthy }, OVER_APT],
  ];
  const overRes = {};
  for (const [label, opt, iv, aF] of over) {
    const o = sim3(ACC3, "C", "ordinary", 400, H20, opt, aF, iv);
    overRes[label] = o;
    P(`| ${label} | ${pctS(shareBy(o, 3))} | ${pctS(shareBy(o, 4))} | ${pctS(shareBy(o, 5))} |`);
  }
  P("");

  // Criteria.
  const bW = yrs3(sim3(ACC3, "B", "wealthy", 400, 3000).peak5);
  const aL = yrs3(sim3(ACC3, "A", "lavish", 400, 3000).peak5);
  const without = (opt, over2) => yrs3(sim3(ACC3, "B", "wealthy", 400, 3000, opt, null, over2).peak5) / bW;
  const effects = {
    stones: without({ noStones: true }, { stonesPerDay: 0, bank: 0 }),
    "Liquor Worm": without({ noLiquor: true }),
    "Relic Gu": without({ noRelic: true }),
    "spring site": without({ noSite: true }),
    proficiency: without({ noProficiency: true }),
    opportunities: without({ noOpps: true }),
  };
  const base3 = shareBy(overRes["Ordinary means only"], 3);
  const lift3 = (label) => shareBy(overRes[label], 3) - base3;
  const barrierLifts = {
    preparation: lift3("+ sealed chamber, provisions and protectors (wealthy preparation)"),
    "Liquor Worm": lift3("+ Liquor Worm"),
    "essence transfer": lift3("+ essence transfer at every major breakthrough"),
    "Man-Beast": lift3("+ Man-Beast Life Burial Gu (Rank 2→3)"),
    "aptitude Gu": lift3("+ aptitude-raising Gu found early (+10 points)"),
  };
  const passive = without({ noStones: true, noLiquor: true, noRelic: true, noSite: true, noAssist: true, noOpps: true }, { stonesPerDay: 0, bank: 0, lapse: PROF3.poor.lapse });
  const ordMod = { D: modal(tend.Dordinary), C: modal(tend.Cordinary), B: modal(tend.Bordinary), A: modal(tend.Aordinary) };
  const aPeakOrd = shareBy(sim3(ACC3, "A", "ordinary", 400, H20), "peak5");
  const lavishLift = ["D", "C", "B"].every((g) => modal(tend[g + "lavish"]) > ordMod[g]);
  // c6 (C6-D1): canon makes the Liquor Worm useless beyond Rank 1 [C·V 43, 44], so it cannot lift
  // the Rank 2->3 barrier or move the whole campaign by 10 %. It is held instead to a Rank 1
  // criterion fixed before the run (at least 1.25x faster to Rank 2). Its values stay printed.
  const wormScoped = (k2) => C6 && k2 === "Liquor Worm";
  const effOk = Object.entries(effects).every(([k2, x]) => wormScoped(k2) || !isFinite(x) || x >= 1.1);
  const liftOk = Object.entries(barrierLifts).every(([k2, x]) => wormScoped(k2) || x >= 0.1);
  // c6: the Liquor Worm at Rank 1, for Fang Yuan's case (a 44 % C-grade) under three means.
  let wormRows = null, wormWealthy = null;
  if (C6) {
    wormRows = ["ordinary", "wealthy", "lavish"].map((iv) => {
      const withW = sim3(ACC3, "C", iv, 400, 3000, {}, 44, { liquor: 0.25 });
      const noW = sim3(ACC3, "C", iv, 400, 3000, { noLiquor: true }, 44, { liquor: 0.25 });
      const n = withW[2].length;
      return { iv, w: median(withW[2]), n0: median(noW[2]), sW: Math.round(withW.stones / n), s0: Math.round(noW.stones / n), p5w: yrs3(withW.peak5), p50: yrs3(noW.peak5) };
    });
    wormWealthy = wormRows.find((x) => x.iv === "wealthy");
  }
  P("## Criteria (P3 pacing, P4 breakthroughs)");
  P("");
  P("| Criterion | Result | Met |");
  P("|---|---|---|");
  const C = (a, b, ok) => P(`| ${a} | ${b} | ${ok === null ? "by design" : ok ? "yes" : "**no**"} |`);
  C("P3: exceptional A-grade (lavish) to Rank 5 Peak in about 1–2 years", `${fmt(aL)} y`, aL >= 0.9 && aL <= 2.2);
  C("P3: wealthy B-grade to Rank 5 Peak in about 2–4 years", `${fmt(bW)} y`, bW >= 1.8 && bW <= 4.4);
  C(`P4: natural tendencies at ordinary investment within ${Q3.horizonYears} years (most common highest rank): D 1–2, C 2–3, B 4, A 5`, `D ${ordMod.D}, C ${ordMod.C}, B ${ordMod.B}, A ${ordMod.A}`, ordMod.D <= 2 && ordMod.C >= 2 && ordMod.C <= 3 && ordMod.B === 4 && ordMod.A === 5);
  C("P4: an A-grade has the potential to reach Rank 5 Peak with ordinary means", `${pctS(aPeakOrd)} within ${Q3.horizonYears} years`, aPeakOrd >= 0.25);
  C("P4: tendencies, not ceilings: lavish means lift the most common highest rank of D, C and B", `D ${modal(tend.Dlavish)}, C ${modal(tend.Clavish)}, B ${modal(tend.Blavish)}`, lavishLift);
  C(`P4: preparation, aids, assistance, specialized methods and opportunities each let more ${OVER_APT} % C-grades pass the Rank 2→3 barrier (at least +10 points)${C6 ? "; the Liquor Worm is shown but not required, since canon gives it no use at Rank 2 (C6-D1)" : ""}`, `base ${pctS(base3)}; ` + Object.entries(barrierLifts).map(([k2, v]) => `${k2} +${Math.round(v * 100)}`).join(", "), liftOk);
  C("P4: ordinary failure never erases accumulated nourishment", "Failures waste essence, stones and time; walls are untouched", null);
  if (C6) {
    C("C6-D1: the Liquor Worm is a meaningful Rank 1 accelerator for a stone-supplied cultivator (44 % C-grade, wealthy means: Rank 1 at least 1.25× faster; threshold fixed before the run)", `${(wormWealthy.n0 / wormWealthy.w).toFixed(2)}× faster to Rank 2`, wormWealthy.n0 / wormWealthy.w >= 1.25);
    C("C6-D1: the Liquor Worm has no effect beyond Rank 1 and no major-breakthrough bonus", "No use at Rank 2 or 3 [C·V 43, 44]; Peak essence has no higher stage", null);
  }
  C(`P3: resources and aids influence pace (removing one slows a wealthy B-grade by at least 10 %, or stops it)${C6 ? "; the Liquor Worm is shown but held to the Rank 1 criterion above (C6-D1)" : ""}`, Object.entries(effects).map(([k2, v]) => `${k2} ${isFinite(v) ? v.toFixed(2) + "×" : "never"}`).join(", "), effOk);
  C("P3: passive replenishment and repetition alone are insufficient (no stones, aids, preparation or opportunities)", isFinite(passive) ? `${passive.toFixed(1)}× slower` : "never reaches Rank 5 Peak", !isFinite(passive) || passive >= 2);
  C("P3: player and NPC cultivators follow the same rules", "One rule set for every cultivator", null);
  P("");

  if (C6) {
    P("## Liquor Worm at Rank 1 (a 44 % C-grade, as in canon)");
    P("");
    P("Median days to Rank 2 and years to Rank 5 Peak, with and without a Liquor Worm. Refined essence pays only when stones supply the extra volume; without stones the worm costs its wine and saves nothing.");
    P("");
    P("| Means | Days to Rank 2, with worm | Without | Speed-up | Stones used, with / without | Years to Rank 5 Peak, with / without |");
    P("|---|---:|---:|---:|---|---|");
    for (const x of wormRows) P(`| ${x.iv} | ${Math.round(x.w)} | ${Math.round(x.n0)} | ${(x.n0 / x.w).toFixed(2)}× | ${x.sW} / ${x.s0} | ${fmt(x.p5w)} / ${fmt(x.p50)} |`);
    P("");
  }
  P("## Custom pacing: one multiplier on every minor-stage wall (median years to Rank 5 Peak)");
  P("");
  P("| Pace multiplier | Exceptional A | Wealthy B | Ordinary C | Poorly resourced D |");
  P("|---:|---:|---:|---:|---:|");
  for (const pace of [0.5, 1, 2, CANON3.pace]) {
    const sc = { ...ACC3, pace };
    const row = profiles.slice().reverse().map(([, g, iv]) => fmt(yrs3(sim3(sc, g, iv, 400, 3000).peak5)));
    P(`| ${pace === 1 ? "1 (accelerated default)" : pace === CANON3.pace ? `${pace} (canon-inspired)` : pace} | ${row.join(" | ")} |`);
  }
  P("");
  P("Breakthrough barriers do not scale with pace: a slower preset lengthens the minor stages, not the barriers.");
  process.stdout.write(L.join("\n") + "\n");
}

module.exports = { run, simulate, rng, INVEST, GRADES, BASE, median };
