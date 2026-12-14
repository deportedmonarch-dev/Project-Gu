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
  const cap = g.cap, rec = g.rec * inv.site;
  const reached = { 2: null, 3: null, 4: null, 5: null, peak5: null };
  let r = 1, s = 0, wall = 0, E = cap / 2, bank = inv.bank, strain = 0;
  let relicsLeft = inv.relics, attempts = 0, failures = 0, stonesUsedTotal = 0;
  let essenceLimitedDays = 0, timeLimitedDays = 0;
  const req = (rank, stage) => RANK1_WALL_RAW[stage] * scheme.m * Math.pow(scheme.k, rank - 1);

  for (let day = 1; day <= horizonDays; day++) {
    bank += inv.stonesPerDay;
    const h = inv.hours;

    if (strain > 0) { strain--; E = Math.min(cap, E + rec * DAY_HOURS); continue; }

    if (r === 5 && s === 3) { reached.peak5 = day; break; }

    if (s === 3) {
      // At Peak: fill the sea (recovery plus stones), then attempt the breakthrough.
      const need = cap * BASE.btCost;
      let supply = E + rec * h;
      const stones = Math.min(Math.floor(bank), Math.floor(BASE.absorb * h),
        Math.max(0, Math.ceil((need - supply) / BASE.stone)));
      bank -= stones; stonesUsedTotal += stones; supply += stones * BASE.stone;
      if (supply >= need) {
        attempts++;
        const p = Math.min(0.95, Math.max(0.05,
          BASE.pBase[grade] + inv.aid - BASE.pRank * (r - 1)));
        const left = Math.min(cap, supply) - need;
        if (rand() < p) {
          r++; s = 0; wall = 0; relicsLeft = inv.relics;
          E = left * BASE.legacy;          // lower-rank essence remains and mixes (review: Ch. 92)
          reached[r] = day;
        } else {
          failures++; E = left; strain = BASE.strainDays;
        }
      } else {
        E = Math.min(cap, supply);
      }
      E = Math.min(cap, E + rec * (DAY_HOURS - h));
      continue;
    }

    if (s === 2 && relicsLeft > 0) { relicsLeft--; s = 3; wall = 0; continue; }

    // Nourish walls for h hours.
    const rate = scheme.nourish(r);
    const want = rate * h;
    let supply = E + rec * h;
    const stones = Math.min(Math.floor(bank), Math.floor(BASE.absorb * h),
      Math.max(0, Math.ceil((want - supply) / BASE.stone)));
    bank -= stones; stonesUsedTotal += stones; supply += stones * BASE.stone;
    const spend = Math.min(want, supply);
    if (spend < want) essenceLimitedDays++; else timeLimitedDays++;
    E = Math.min(cap, supply - spend);
    wall += spend * (1 + inv.liquor);
    while (s < 3 && wall >= req(r, s)) { wall -= req(r, s); s++; }
    E = Math.min(cap, E + rec * (DAY_HOURS - h));
  }
  return { reached, attempts, failures, stonesUsedTotal, essenceLimitedDays, timeLimitedDays };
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

// ---------- Report ----------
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
