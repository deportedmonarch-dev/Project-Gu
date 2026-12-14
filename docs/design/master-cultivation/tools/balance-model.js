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
module.exports = { run, simulate, rng, INVEST, GRADES, BASE, median };
