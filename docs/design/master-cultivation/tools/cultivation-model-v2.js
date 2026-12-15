#!/usr/bin/env node
// Project GU cultivation model, version 2 (successor to balance-model.js modes q3 and c6).
// Planning tool only. It never changes balance-model.js or the historical reports
// 10, 13, 14 and 22, which stay reproducible from that script.
//
// What v2 corrects (ChatGPT review of e38b956, item R1):
//  1. Paired cohorts: every scenario runs the same cultivators (same aptitude, same seeds).
//  2. Separate deterministic random streams per cultivator: attributes, opportunities,
//     assistance, interruptions and impatience. Every stream is drawn on a fixed schedule,
//     so removing an aid cannot shift the random draws of anything else.
//  3. Proficiency rules are switchable, to study how accelerated pacing interacts with
//     proficiency and breakthrough feasibility.
//  4. Two stone ablations: "no purchased stones" (no income; starting bank and finds stay)
//     and "no stone use" (no stones anywhere, including during breakthroughs and finds).
//  5. No negative stocks: stones are drawn only from what the cultivator has. Wine for the
//     Liquor Worm is bought only when affordable; an unfed worm eventually dies.
//  6. Conservation: a stone ledger and an essence ledger are closed for every run; any
//     imbalance or negative stock stops the program.
//  7. Durable breakthrough sessions (C6-D5): the assault is simulated hour by hour. Needs
//     force a pause each day, lapses of concentration force short pauses, cracks repair
//     and the sea recovers while paused, and the session resumes. It is abandoned when a
//     full day brings no net progress, or after a reference limit of four days and three
//     nights [C·V 92]. Hopeless and premature attempts use the same session.
//  8. Reports: distributions, attainment, time at each barrier, resource expenditure.
//  9. A pacing sweep to test monotonicity.
// 10. The Liquor Worm's value beyond speed: activation budget with refined essence.
//
// Usage:  node cultivation-model-v2.js            (report, about a minute)
//         node cultivation-model-v2.js --refit    (report plus a bounded coefficient refit)
// Output: Markdown on stdout. Write it to ../24-MODEL-V2-RESULTS.md as UTF-8.

"use strict";

// ---------- Constants carried over from balance-model.js (labels as there) ----------
const RANK1_WALL_RAW = [24, 40, 56];   // [impl] Rank 1 walls in raw units of their own quality
const DAY = 24, YEAR = 60;            // RimWorld: 60 days a year
const STONE = 15;                     // raw essence per stone at 70 % before yield [A]
const ABSORB = 2;                     // stones absorbable per cultivation hour at 70 % [A]
const BANDS = { D: [20, 39], C: [40, 59], B: [60, 79], A: [80, 99] };

// Adaptation coefficients ([A] unless marked). The refit may change only these.
const COEF = {
  W1: 55,      // wall integrity at Rank 1 Peak, in current-rank Peak essence [C·V 91 anchor]
  w: 1.4,      // integrity growth per rank [A]
  H1: 2.0,     // crack repair per hour at Rank 1 [C·V 91 mechanism; value A]
  hh: 1.5,     // repair growth per rank [A]
  sigma: 3.6,  // essence/h from stones absorbed during an assault at 70 %, novice 0.6 to expert 1.4 [C·V 92; A]
};
const FIXED = {
  burstHours: 4,          // a full sea can be poured in about four hours [A]
  nourish: 10,            // raw volume per seated hour [impl: one essence per 250-tick pulse]
  profMax: 0.35, profDays: 120,
  assistBurst: 30, assistRec: 3,          // partner essence transfer [C·V 273; A]
  manBeastBurst: 50, manBeastAptLoss: 2,  // Rank 2->3 only [C·V 148, 152; A]
  aptGuPoints: 10, peakFind: 20,
  refineRatio: 4, refinePotency: 2,       // Liquor Worm [C·V 29, 34]; Rank 1 only [C·V 43, 44]
  wineStonesPerYear: 10,                  // 2 stones a jar [C·V 29]; 5 jars a year [A]
  wormStarveDays: 10,                     // an unfed worm dies after this many days [A]
  interruptPauseHours: 2,                 // a lapse of concentration costs a short pause [A]
  sessionMaxDays: 4,                      // "four days and three nights" as a reference [C·V 92]
  exhaustionDays: 1,
};
// Profiles. awake = assault hours before needs force a pause (provisions, chamber,
// protectors). It replaces q3's single-session limit (C6-D5).
const PROF = {
  poor:     { hours: 3, income: 0,   bank: 0,   liquor: 0, relics: 0,   site: 1.0,  lapse: 1 / 40,  awake: 8,  opps: 0.5, assist: 0,    impatience: 1.0, aptGu: 0 },
  ordinary: { hours: 4, income: 0.5, bank: 10,  liquor: 0, relics: 0,   site: 1.0,  lapse: 1 / 80,  awake: 12, opps: 1,   assist: 0,    impatience: 0.5, aptGu: 0.01 },
  wealthy:  { hours: 6, income: 3,   bank: 60,  liquor: 1, relics: 0.5, site: 1.25, lapse: 1 / 200, awake: 16, opps: 1.5, assist: 0.25, impatience: 0.2, aptGu: 0.03 },
  lavish:   { hours: 8, income: 6,   bank: 120, liquor: 1, relics: 1,   site: 1.25, lapse: 1 / 400, awake: 20, opps: 2,   assist: 0.5,  impatience: 0.1, aptGu: 0.05 },
};

// ---------- Deterministic random streams ----------
function lcg(seed) { let s = seed >>> 0; return () => { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; return s / 4294967296; }; }
function mix(a, b, c) {
  let x = (Math.imul(a, 2654435761) ^ Math.imul(b + 1, 2246822519) ^ Math.imul(c + 7, 3266489917)) >>> 0;
  x ^= x >>> 15; x = Math.imul(x, 2246822507) >>> 0; x ^= x >>> 13; x = Math.imul(x, 3266489909) >>> 0; x ^= x >>> 16;
  return x >>> 0;
}
const STREAM = { attr: 1, opp: 2, assist: 3, intr: 4, imp: 5 };
function streamsFor(seed, i) {
  const o = {};
  for (const [k, id] of Object.entries(STREAM)) o[k] = lcg(mix(seed, i, id));
  return o;
}
// A cohort: the same cultivators for every scenario of a grade.
function cohort(grade, n, seed = 20261214) {
  const [lo, hi] = BANDS[grade];
  return Array.from({ length: n }, (_, i) => {
    const attr = lcg(mix(seed, i, STREAM.attr));
    return { i, a: lo + Math.floor(attr() * (hi - lo + 1)), seed };
  });
}

// ---------- M1 options (default off, so report 24 reproduces exactly) ----------
// --form vc,vr,pq  continuous feasibility: per-attempt concentration in [1-vc, 1+vc] scales the
//                  damage poured; hourly crack repair varies in [1-vr, 1+vr]; a cultivator attempts
//                  when the session would succeed at concentration quantile pq (a "good day").
//                  Draws come from a stream keyed by (cultivator, rank, attempt), so paired
//                  scenarios see the same luck for the same attempt.
// --yield impl     stone yield as implemented in Track A (0.3 + aptitude/100) instead of v2's.
const argOf = (k) => { const i = process.argv.indexOf(k); return i > 0 ? process.argv[i + 1] : null; };
const FORM = (() => { const v = argOf("--form"); if (!v) return null; const [vc, vr, pq] = v.split(",").map(Number); return { vc, vr, pq }; })();
const YIELD_IMPL = argOf("--yield") === "impl";
const recOf = (a) => (a - 10) / 10;
const yieldOf = YIELD_IMPL ? (a) => 0.3 + a / 100 : (a) => 0.5 + (a - 30) / 80;
const wallInt = (c, r) => c.W1 * Math.pow(c.w, r - 1);
const repair = (c, r) => c.H1 * Math.pow(c.hh, r - 1);
const EPS = 1e-6;

// ---------- One breakthrough session, hour by hour (C6-D5) ----------
// Pure: returns what would happen. rand = null gives the cultivator's own expectation
// (no lapses), used to judge whether an attempt is worth making.
function session(c, x, rand) {
  const W = wallInt(c, x.r), H0 = repair(c, x.r), cap = x.a, rec = recOf(x.a);
  const conc = x.conc == null ? 1 : x.conc, formRand = x.formRand || null;
  const value = STONE * yieldOf(x.a);
  const sRate = x.noStoneUse ? 0 : c.sigma * (x.a / 70) * (0.6 + 0.8 * x.prof);
  let sea = x.E, extra = x.extraBurst, bank = x.bank, damage = 0;
  let poured = 0, stonesUsed = 0, overflow = 0, recovered = 0, assistIn = 0, lapses = 0, awakeHours = 0;
  let pauseLeft = 0, hourOfDay = 0, dayStartDamage = 0;
  const pourCap = cap / FIXED.burstHours;
  for (let hour = 0; hour < FIXED.sessionMaxDays * DAY; hour++) {
    const H = formRand ? H0 * (1 + FORM.vr * (2 * formRand() - 1)) : H0;   // drawn every hour: fixed schedule
    const awake = hourOfDay < x.awake && pauseLeft === 0;
    if (awake && rand && rand() < x.lapse) { lapses++; pauseLeft = FIXED.interruptPauseHours; }
    if (awake && pauseLeft === 0) {
      awakeHours++;
      const wantStone = Math.min(sRate / value, bank);            // stones absorbed this hour
      bank -= wantStone; stonesUsed += wantStone;
      const assistNow = x.assist ? FIXED.assistRec : 0; assistIn += assistNow;
      const inflow = rec + wantStone * value + assistNow; recovered += rec;
      sea += inflow;
      if (sea > cap) { overflow += sea - cap; sea = cap; }
      let pour = Math.min(sea + extra, pourCap + inflow);
      const fromExtra = Math.min(extra, pour); extra -= fromExtra; sea -= pour - fromExtra;
      poured += pour;
      damage = Math.max(0, damage + x.q * conc * pour - H);
      if (damage >= W) return { success: true, hours: hour + 1, poured, stonesUsed, overflow, recovered, assistIn, lapses, awakeHours, E: sea, bank, dissipated: extra };
    } else {
      if (pauseLeft > 0) pauseLeft--;
      damage = Math.max(0, damage - H);
      sea += rec; recovered += rec;
      if (sea > cap) { overflow += sea - cap; sea = cap; }
    }
    hourOfDay = (hourOfDay + 1) % DAY;
    if (hourOfDay === 0) {                                     // a full day: any net progress?
      if (damage <= dayStartDamage + EPS) break;
      dayStartDamage = damage;
    }
  }
  return { success: false, hours: FIXED.sessionMaxDays * DAY, poured, stonesUsed, overflow, recovered, assistIn, lapses, awakeHours, E: sea, bank, dissipated: extra };
}

// ---------- One cultivator ----------
function runOne(c, sc, inv, person, horizon, opt = {}) {
  const st = streamsFor(person.seed, person.i);
  let a = person.a;
  const noStoneUse = !!opt.noStoneUse;
  const income = noStoneUse || opt.noPurchase ? 0 : inv.income;
  let bank = noStoneUse ? 0 : inv.bank;
  const L = { s0: bank, sIncome: 0, sFinds: 0, sNourish: 0, sFill: 0, sAssault: 0, sWine: 0,
              eInit: a / 2, eRec: 0, eStone: 0, eAssist: 0, eManBeast: 0,
              eWall: 0, eAssault: 0, eOverflow: 0, eDissipated: 0, refineIn: 0, refineOut: 0 };
  let E = a / 2;
  const add = (amt, src) => { L[src] += amt; E += amt; if (E > a) { L.eOverflow += E - a; E = a; } };
  let r = 1, s = 0, wall = 0, skip = 0, practiceDays = 0, practiceHours = 0;
  let relicsLeft = opt.noRelic ? 0 : inv.relics, worm = inv.liquor > 0 && !opt.noLiquor, unfed = 0, wormDied = false;
  let assistThisRank = st.assist() < inv.assist && !opt.noAssist, manBeastUsed = false;
  const out = { reached: { 2: null, 3: null, 4: null, 5: null, peak5: null }, peakDay: {}, attempts: {}, abandons: {},
                premature: 0, lapses: 0, profAtBreak: {}, wormDied: false };
  const req = (rank, stage) => RANK1_WALL_RAW[stage] * sc.m * (sc.pace || 1) * Math.pow(sc.k, rank - 1);
  const prof = () => {
    if (opt.prof === "none") return 0;
    if (opt.prof === "expert") return 1;
    if (opt.prof === "hours") return Math.min(1, practiceHours / (FIXED.profDays * 4));
    return Math.min(1, practiceDays / FIXED.profDays);          // q3 rule: per cultivation day
  };
  for (let day = 1; day <= horizon; day++) {
    const uApt = st.opp(), uOpp = st.opp(), uImp = st.imp();   // fixed schedule, always drawn
    bank += income; L.sIncome += income;
    if (worm && r === 1) {                                       // the worm drinks while it is useful
      const cost = FIXED.wineStonesPerYear / YEAR;
      if (bank >= cost) { bank -= cost; L.sWine += cost; unfed = 0; }
      else if (++unfed >= FIXED.wormStarveDays) { worm = false; wormDied = true; }
    }
    if (!opt.noAptGu && inv.aptGu && uApt < inv.aptGu / YEAR) a = Math.min(99, a + FIXED.aptGuPoints);
    if (!opt.noOpps && inv.opps && uOpp < inv.opps / YEAR) {
      if (s === 3) { if (!noStoneUse) { bank += FIXED.peakFind; L.sFinds += FIXED.peakFind; } }
      else { wall += 0.5 * req(r, s); while (s < 3 && wall >= req(r, s)) { wall -= req(r, s); s++; if (s === 3) out.peakDay[r] = day; } }
    }
    const cap = a, rec = recOf(a), h = inv.hours, value = STONE * yieldOf(a), absorbH = ABSORB * a / 70;
    if (E > cap) { L.eOverflow += E - cap; E = cap; }
    if (r === 5 && s === 3) { out.reached.peak5 = day; break; }
    if (skip > 0) { skip--; add(rec * DAY, "eRec"); continue; }

    if (s === 3) {
      if (out.peakDay[r] == null) out.peakDay[r] = day;
      if (E < 0.95 * cap) {                                       // fill the sea first
        const st2 = noStoneUse ? 0 : Math.min(bank, absorbH * h, Math.max(0, (cap - E - rec * DAY) / value));
        bank -= st2; L.sFill += st2; add(rec * DAY, "eRec"); add(st2 * value, "eStone");
        practiceDays++; practiceHours += h; continue;
      }
      const base = { r, a, E, bank, prof: prof(), q: 1, assist: assistThisRank, extraBurst: assistThisRank ? FIXED.assistBurst : 0,
                     awake: inv.awake, lapse: inv.lapse, noStoneUse };
      const attemptNo = (out.attempts[r] || 0) + 1;
      const fr = FORM ? lcg(mix(person.seed, person.i, 1000 + 100 * r + attemptNo)) : null;
      if (FORM) { base.conc = 1 + FORM.vc * (2 * FORM.pq - 1); }
      let x = base, plan = session(COEFS(c), x, null);
      if (!plan.success && opt.manBeast && r === 2 && !manBeastUsed) {
        const a2 = a - FIXED.manBeastAptLoss;
        const x2 = { ...base, a: a2, E: Math.min(E, a2), extraBurst: base.extraBurst + FIXED.manBeastBurst };
        const p2 = session(COEFS(c), x2, null);
        if (p2.success) {                                        // permanent impurity [C·V 152]
          manBeastUsed = true; if (E > a2) { L.eOverflow += E - a2; E = a2; } a = a2;
          L.eManBeast += FIXED.manBeastBurst; x = { ...x2, E }; plan = p2;
        }
      }
      const premature = !plan.success && uImp < inv.impatience / YEAR;
      if (plan.success || premature) {
        if (premature) out.premature++;
        out.attempts[r] = (out.attempts[r] || 0) + 1;
        const res = session(COEFS(c), FORM ? { ...x, conc: 1 + FORM.vc * (2 * fr() - 1), formRand: fr } : x, st.intr);
        // apply the session's flows
        bank = res.bank; L.sAssault += res.stonesUsed; L.eStone += res.stonesUsed * STONE * yieldOf(x.a);
        L.eRec += res.recovered; L.eAssist += res.assistIn + (x.assist ? FIXED.assistBurst : 0);
        // the partner's burst is part of extraBurst
        L.eAssault += res.poured; L.eOverflow += res.overflow; L.eDissipated += res.dissipated; out.lapses += res.lapses;
        E = res.E;
        practiceDays++; practiceHours += 2 * res.awakeHours;     // assaults are intense practice [A]
        const days = Math.ceil(res.hours / DAY);
        if (res.success) {
          out.profAtBreak[r] = prof();
          r++; s = 0; wall = 0;
          if (!opt.noRelic) relicsLeft += inv.relics;
          assistThisRank = st.assist() < inv.assist && !opt.noAssist;
          out.reached[r] = day; skip = days - 1 + FIXED.exhaustionDays;
        } else {
          out.abandons[r] = (out.abandons[r] || 0) + 1; skip = days - 1 + FIXED.exhaustionDays;
        }
        // the session itself spans days: recovery during them is inside res; skipped days add more
        continue;
      }
      practiceDays++; practiceHours += h; add(rec * DAY, "eRec");    // practise and save while waiting
      continue;
    }

    if (s === 2 && relicsLeft >= 1 && !opt.noRelic) { relicsLeft--; s = 3; wall = 0; out.peakDay[r] = day; continue; }

    // A nourishment day.
    const want = FIXED.nourish * h;
    const useWorm = worm && r === 1;
    const wantSupply = useWorm ? want * FIXED.refineRatio : want;
    let supply = E + rec * h; L.eRec += rec * h;
    const stones = noStoneUse ? 0 : Math.min(bank, absorbH * h, Math.max(0, (wantSupply - supply) / value));
    bank -= stones; L.sNourish += stones; L.eStone += stones * value; supply += stones * value;
    let spend = Math.min(want, supply), potency = spend;
    if (useWorm) {
      const ref = Math.min(want, Math.max(0, supply - want) / (FIXED.refineRatio - 1));
      const raw = Math.min(want - ref, supply - FIXED.refineRatio * ref);
      spend = raw + FIXED.refineRatio * ref; potency = raw + FIXED.refinePotency * ref;
      L.refineIn += FIXED.refineRatio * ref; L.refineOut += ref;
    }
    L.eWall += spend; E = supply - spend;
    if (E > cap) { L.eOverflow += E - cap; E = cap; }
    const gain = (opt.noSite ? 1 : inv.site) * (1 + FIXED.profMax * prof());
    wall += potency * gain; practiceDays++; practiceHours += h;
    while (s < 3 && wall >= req(r, s)) { wall -= req(r, s); s++; if (s === 3) out.peakDay[r] = day; }
    add(rec * (DAY - h), "eRec");
  }
  // ---- invariants ----
  if (bank < -EPS) throw new Error(`negative stone bank ${bank}`);
  const sIn = L.s0 + L.sIncome + L.sFinds, sOut = L.sNourish + L.sFill + L.sAssault + L.sWine + bank;
  if (Math.abs(sIn - sOut) > 1e-6 * Math.max(1, sIn)) throw new Error(`stone ledger open: in ${sIn} out ${sOut}`);
  const eIn = L.eInit + L.eRec + L.eStone + L.eAssist + L.eManBeast;
  const eOut = L.eWall + L.eAssault + L.eOverflow + L.eDissipated + E;
  if (Math.abs(eIn - eOut) > 1e-6 * Math.max(1, eIn)) throw new Error(`essence ledger open: in ${eIn} out ${eOut}`);
  for (const k of Object.keys(L)) if (L[k] < -EPS) throw new Error(`negative flow ${k}`);
  out.ledger = L; out.bankEnd = bank; out.wormDied = wormDied; out.aEnd = a;
  return out;
}
let COEF_OVERRIDE = null;
const COEFS = (c) => c;   // sessions take the coefficients passed in

// ---------- Cohort runs and statistics ----------
function runCohort(c, sc, grade, invName, n, horizon, opt = {}, invOver = null, aFixed = null) {
  const inv = { ...PROF[invName], ...(invOver || {}) };
  return cohort(grade, n).map((p) => runOne(c, sc, inv, aFixed == null ? p : { ...p, a: aFixed }, horizon, opt));
}
const yrs = (d) => (d == null ? Infinity : d / YEAR);
function pct(arr, p) {
  const v = arr.map((x) => (x == null ? Infinity : x)).sort((x, y) => x - y);
  return v[Math.min(v.length - 1, Math.floor(p * (v.length - 1)))];
}
const med = (arr) => pct(arr, 0.5);
const f1 = (x) => (isFinite(x) ? x.toFixed(1) : ">50");
const pc = (x) => `${Math.round(x * 100)} %`;
const col = (runs, key) => runs.map((o) => o.reached[key]);
function share(runs, key, days) { return runs.filter((o) => o.reached[key] != null && o.reached[key] <= days).length / runs.length; }
function highest(o, days) { let hi = 1; for (const r of [2, 3, 4, 5]) if (o.reached[r] != null && o.reached[r] <= days) hi = r; return hi; }
function modal(runs, days) { const d = [0, 0, 0, 0, 0, 0]; for (const o of runs) d[highest(o, days)]++; let b = 1; for (let i = 1; i <= 5; i++) if (d[i] > d[b]) b = i; return { b, d: d.map((x) => x / runs.length) }; }

// Calibrate the minor-stage walls (m, k) to the P3 targets, as q3 did.
function calibrate(c, n = 80) {
  const target = { A: Math.sqrt(2), B: Math.sqrt(8) };
  let best = null;
  for (let m = 1; m <= 12.0001; m += 0.5) for (let k = 1.6; k <= 4.0001; k += 0.1) {
    const sc = { m, k };
    const A = yrs(med(col(runCohort(c, sc, "A", "lavish", n, 1500), "peak5")));
    const B = yrs(med(col(runCohort(c, sc, "B", "wealthy", n, 1500), "peak5")));
    if (!isFinite(A) || !isFinite(B)) continue;
    const err = Math.log(A / target.A) ** 2 + Math.log(B / target.B) ** 2;
    if (!best || err < best.err) best = { m, k: Math.round(k * 100) / 100, err };
  }
  return best;
}

// ---------- Criteria (unchanged owner targets; Liquor Worm scoped as in c6, C6-D1) ----------
function criteria(c, sc, n = 300) {
  const H20 = 20 * YEAR, H50 = 50 * YEAR;
  const res = {};
  const aL = runCohort(c, sc, "A", "lavish", n, H50), bW = runCohort(c, sc, "B", "wealthy", n, H50);
  res.aL = yrs(med(col(aL, "peak5"))); res.bW = yrs(med(col(bW, "peak5")));
  res.ord = {}; res.lav = {};
  for (const g of ["D", "C", "B", "A"]) { res.ord[g] = modal(runCohort(c, sc, g, "ordinary", n, H20), H20).b; }
  for (const g of ["D", "C", "B"]) res.lav[g] = modal(runCohort(c, sc, g, "lavish", n, H20), H20).b;
  res.aPot = share(runCohort(c, sc, "A", "ordinary", n, H20), "peak5", H20);
  const OV = 40, base3 = share(runCohort(c, sc, "C", "ordinary", n, H20, {}, null, OV), 3, H20);
  const lift = (opt, over, a = OV) => share(runCohort(c, sc, "C", "ordinary", n, H20, opt, over, a), 3, H20) - base3;
  res.base3 = base3;
  res.lifts = {
    preparation: lift({}, { lapse: PROF.wealthy.lapse, awake: PROF.wealthy.awake }),
    "essence transfer": lift({}, { assist: 1 }),
    "Man-Beast": lift({ manBeast: true }),
    "aptitude Gu": lift({}, null, OV + 10),
    "Liquor Worm (shown only)": lift({}, { liquor: 1 }),
  };
  const bMed = med(col(bW, "peak5"));
  const abl = (opt, over) => med(col(runCohort(c, sc, "B", "wealthy", n, H50, opt, over), "peak5")) / bMed;
  res.effects = {
    "all stone use": abl({ noStoneUse: true }),
    "purchased stones only": abl({ noPurchase: true }),
    "Relic Gu": abl({ noRelic: true }), "spring site": abl({ noSite: true }),
    proficiency: abl({ prof: "none" }), opportunities: abl({ noOpps: true }),
    "aptitude Gu": abl({ noAptGu: true }), "essence transfer": abl({ noAssist: true }),
    "Liquor Worm (shown only)": abl({ noLiquor: true }),
  };
  const passiveOpt = { noStoneUse: true, noLiquor: true, noRelic: true, noSite: true, noAssist: true, noOpps: true, noAptGu: true };
  res.passive = abl(passiveOpt, { lapse: PROF.poor.lapse, awake: PROF.poor.awake });
  const w = runCohort(c, sc, "C", "wealthy", n, 3000, {}, null, 44), w0 = runCohort(c, sc, "C", "wealthy", n, 3000, { noLiquor: true }, null, 44);
  res.worm = med(col(w0, 2)) / med(col(w, 2));
  const ok = {
    aL: res.aL >= 0.9 && res.aL <= 2.2, bW: res.bW >= 1.8 && res.bW <= 4.4,
    tend: res.ord.D <= 2 && res.ord.C >= 2 && res.ord.C <= 3 && res.ord.B === 4 && res.ord.A === 5,
    aPot: res.aPot >= 0.25, lav: ["D", "C", "B"].every((g) => res.lav[g] > res.ord[g]),
    lifts: Object.entries(res.lifts).every(([k, v]) => k.includes("shown only") || v >= 0.1),
    effects: Object.entries(res.effects).every(([k, v]) => k.includes("shown only") || k.includes("purchased") || !isFinite(v) || v >= 1.1),
    passive: !isFinite(res.passive) || res.passive >= 2, worm: res.worm >= 1.25,
  };
  res.ok = ok; res.pass = Object.values(ok).filter(Boolean).length; res.total = Object.keys(ok).length;
  return res;
}

// ---------- Report ----------
function report(c, sc, label) {
  const L = []; const P = (x = "") => L.push(x);
  const n = 400, H20 = 20 * YEAR, H50 = 50 * YEAR;
  P(`## ${label}`); P("");
  P(`Coefficients: W1 ${c.W1}, w ${c.w}, H1 ${c.H1}, hh ${c.hh}, σ ${c.sigma}; walls ×${sc.m}, k = ${sc.k} (calibrated to the P3 targets).`); P("");

  P("### Progression distributions (years; p10 / median / p90; >50 = not within 50 years)"); P("");
  P("| Profile | Grade | Rank 2 | Rank 3 | Rank 4 | Rank 5 | Rank 5 Peak | Reached Rank 5 Peak in 20 y |");
  P("|---|---|---|---|---|---|---|---:|");
  const profiles = [["Poorly resourced", "D", "poor"], ["Ordinary", "C", "ordinary"], ["Wealthy", "B", "wealthy"], ["Exceptional", "A", "lavish"]];
  const store = {};
  for (const [name, g, iv] of profiles) {
    const runs = runCohort(c, sc, g, iv, n, H50); store[iv] = runs;
    const cell = (k) => `${f1(yrs(pct(col(runs, k), 0.1)))} / ${f1(yrs(med(col(runs, k))))} / ${f1(yrs(pct(col(runs, k), 0.9)))}`;
    P(`| ${name} | ${g} | ${cell(2)} | ${cell(3)} | ${cell(4)} | ${cell(5)} | ${cell("peak5")} | ${pc(share(runs, "peak5", H20))} |`);
  }
  P("");
  P("### Attainment within 20 years at ordinary means (share whose highest rank is each value)"); P("");
  P("| Grade | Rank 1 | Rank 2 | Rank 3 | Rank 4 | Rank 5 |"); P("|---|---:|---:|---:|---:|---:|");
  for (const g of ["D", "C", "B", "A"]) { const d = modal(runCohort(c, sc, g, "ordinary", n, H20), H20).d; P(`| ${g} | ${pc(d[1])} | ${pc(d[2])} | ${pc(d[3])} | ${pc(d[4])} | ${pc(d[5])} |`); }
  P("");

  P("### Barriers: where time goes (median days from reaching Peak to breaking through; attempts and abandoned sessions per cultivator; proficiency at the break)"); P("");
  P("| Profile | Rank 1→2 | Rank 2→3 | Rank 3→4 | Rank 4→5 | Stalled at a barrier after 50 y |"); P("|---|---|---|---|---|---:|");
  for (const [name, , iv] of profiles) {
    const runs = store[iv];
    const cell = (r) => {
      const waits = runs.map((o) => (o.peakDay[r] != null && o.reached[r + 1] != null ? o.reached[r + 1] - o.peakDay[r] : null)).filter((x) => x != null);
      if (!waits.length) return "—";
      const att = runs.reduce((t, o) => t + (o.attempts[r] || 0), 0) / runs.length, ab = runs.reduce((t, o) => t + (o.abandons[r] || 0), 0) / runs.length;
      const pr = runs.map((o) => o.profAtBreak[r]).filter((x) => x != null);
      return `${Math.round(med(waits))} d; ${att.toFixed(1)} / ${ab.toFixed(1)}; prof ${pr.length ? med(pr).toFixed(2) : "—"}`;
    };
    const stalled = runs.filter((o) => o.reached.peak5 == null && Object.values(o.peakDay).length && o.peakDay[Math.max(...Object.keys(o.peakDay).map(Number))] != null).length / runs.length;
    P(`| ${name} | ${cell(1)} | ${cell(2)} | ${cell(3)} | ${cell(4)} | ${pc(stalled)} |`);
  }
  P("");

  P("### Resource expenditure per cultivator over 50 years (median)"); P("");
  P("| Profile | Stones: nourishment / filling the sea / breakthroughs / wine | Essence lost to refining (raw) | Essence overflowing a full sea | Liquor Worms that starved |");
  P("|---|---|---:|---:|---:|");
  for (const [name, , iv] of profiles) {
    const runs = store[iv], m = (k) => med(runs.map((o) => o.ledger[k]));
    P(`| ${name} | ${m("sNourish").toFixed(0)} / ${m("sFill").toFixed(0)} / ${m("sAssault").toFixed(0)} / ${m("sWine").toFixed(1)} | ${(m("refineIn") - m("refineOut") * FIXED.refinePotency).toFixed(0)} | ${m("eOverflow").toFixed(0)} | ${pc(runs.filter((o) => o.wormDied).length / runs.length)} |`);
  }
  P("");
  return { text: L.join("\n"), store };
}

function main() {
  const t0 = Date.now();
  const refit = process.argv.includes("--refit");
  const L = []; const P = (x = "") => L.push(x);
  P("# 24. Cultivation model v2 results (generated)"); P("");
  P("Generated by `tools/cultivation-model-v2.js" + process.argv.slice(2).map((a) => " " + a).join("") + "`" + ". Do not edit by hand. Method and findings: [09 §9.10](09-BALANCE-MODEL.md#910-model-v2-corrections-before-m1). Historical reports 10, 13, 14 and 22 are unchanged and still reproduce from `balance-model.js`."); P("");
  P("Every run closes a stone ledger and an essence ledger and has no negative stock; a violation stops the program, so this report exists only if all checks passed."); P("");

  // --coef w=1.3,H1=2.6 runs the report with other coefficients (labelled in the output).
  const ci = process.argv.indexOf("--coef");
  const over = ci > 0 ? Object.fromEntries(process.argv[ci + 1].split(",").map((kv) => { const [k, v] = kv.split("="); if (!(k in COEF)) throw new Error(`unknown coefficient ${k}`); return [k, Number(v)]; })) : {};
  const c = { ...COEF, ...over };
  const sc = calibrate(c);
  const scc = { m: sc.m, k: sc.k };
  const base = report(c, scc, ci > 0 ? `A. Coefficients overridden (${process.argv[ci + 1]}), corrected mechanics` : "A. Current coefficients (q3 values), corrected mechanics");
  P(base.text);

  P("### Criteria with the current coefficients (owner targets unchanged)"); P("");
  const cr = criteria(c, scc);
  const yn = (b) => (b ? "yes" : "**no**");
  P("| Criterion | Result | Met |"); P("|---|---|---|");
  P(`| P3: exceptional A-grade (lavish) to Rank 5 Peak in about 1–2 years | ${f1(cr.aL)} y | ${yn(cr.ok.aL)} |`);
  P(`| P3: wealthy B-grade to Rank 5 Peak in about 2–4 years | ${f1(cr.bW)} y | ${yn(cr.ok.bW)} |`);
  P(`| P4: most common highest rank at ordinary means in 20 y: D 1–2, C 2–3, B 4, A 5 | D ${cr.ord.D}, C ${cr.ord.C}, B ${cr.ord.B}, A ${cr.ord.A} | ${yn(cr.ok.tend)} |`);
  P(`| P4: an A-grade can reach Rank 5 Peak with ordinary means (at least 25 % in 20 y) | ${pc(cr.aPot)} | ${yn(cr.ok.aPot)} |`);
  P(`| P4: lavish means lift D, C and B | D ${cr.lav.D}, C ${cr.lav.C}, B ${cr.lav.B} | ${yn(cr.ok.lav)} |`);
  P(`| P4: each circumstance lifts 40 % C-grades past Rank 2→3 by at least 10 points (Liquor Worm shown only, C6-D1) | base ${pc(cr.base3)}; ${Object.entries(cr.lifts).map(([k, v]) => `${k} ${v >= 0 ? "+" : ""}${Math.round(v * 100)}`).join(", ")} | ${yn(cr.ok.lifts)} |`);
  P(`| P3: removing one aid slows a wealthy B-grade by at least 10 % (stones = all stone use; purchased-only and Liquor Worm shown only) | ${Object.entries(cr.effects).map(([k, v]) => `${k} ${isFinite(v) ? v.toFixed(2) + "×" : "never"}`).join(", ")} | ${yn(cr.ok.effects)} |`);
  P(`| P3: passive replenishment alone is insufficient | ${isFinite(cr.passive) ? cr.passive.toFixed(1) + "× slower" : "never reaches Rank 5 Peak"} | ${yn(cr.ok.passive)} |`);
  P(`| C6-D1: Liquor Worm makes Rank 1 at least 1.25× faster for a 44 % C-grade with wealthy means | ${cr.worm.toFixed(2)}× | ${yn(cr.ok.worm)} |`);
  P(""); P(`${cr.pass} of ${cr.total} criteria met.`); P("");

  // Item 3 and 9: pacing and proficiency.
  P("### Pacing sweep and proficiency rules (median years to Rank 5 Peak, wealthy B-grade / exceptional A-grade)"); P("");
  P("Same cohort in every cell. *Per day* is the q3 rule; *per hour* counts practice hours, with assault hours counting double; *expert* fixes proficiency at its maximum; *none* at zero.");
  P(""); P("| Pace | Per day (base) | Per hour | Expert | None |"); P("|---:|---|---|---|---|");
  for (const pace of [0.5, 1, 1.5, 2, 3, 5]) {
    const s2 = { ...scc, pace };
    const cell = (prof) => `${f1(yrs(med(col(runCohort(c, s2, "B", "wealthy", 200, 3000, { prof }), "peak5"))))} / ${f1(yrs(med(col(runCohort(c, s2, "A", "lavish", 200, 3000, { prof }), "peak5"))))}`;
    P(`| ${pace} | ${cell("days")} | ${cell("hours")} | ${cell("expert")} | ${cell("none")} |`);
  }
  P("");

  // Item 10: Liquor Worm beyond speed.
  P("### Liquor Worm: value beyond advancement speed (Rank 1, analytic)"); P("");
  P("Refined essence is at least twice as efficient [C·V 34] and makes activation \"far stronger\". Under MC8, an ability costing *c* units of current-stage essence costs *c*/2 of refined essence. Filling the sea with refined essence costs four times its volume [C·V 29].");
  P(""); P("| Aptitude | Activations of a 4-unit ability per full sea: plain / refined | Raw essence to fill the sea with refined essence | In stones |"); P("|---:|---|---:|---:|");
  for (const a of [25, 44, 60, 80]) { const v = STONE * yieldOf(a); P(`| ${a} % | ${Math.floor(a / 4)} / ${Math.floor(a / 2)} | ${a * 4} | ${(a * 4 / v).toFixed(1)} |`); }
  P(""); P("The production activation tests must show this species-appropriate advantage (Chunk 6 plan 16.5)."); P("");

  if (refit) {
    P("## B. Bounded refit of adaptation coefficients (owner targets unchanged)"); P("");
    P("Grid over wall growth w, crack repair H1 and repair growth hh. Persistent sessions let recovery during pauses outpace repair, so repair is the lever that keeps barriers meaningful. W1 stays anchored to canon and σ at 3.6. Each point recalibrates the walls. Ranked by criteria met, then by distance from the B-grade target."); P("");
    P("| w | hh | H1 | walls | Criteria met | A-lavish | B-wealthy | Tendencies D/C/B/A | Rank 2→3 base and lifts | Failed |"); P("|---:|---:|---:|---|---:|---:|---:|---|---|---|");
    const rows = [];
    const fine = process.argv.includes("--fine");               // the transition between H1 2.6 and 3.2
    const ws = fine ? [1.3, 1.4] : [1.3, 1.4, 1.5], hhs = fine ? [1.5] : [1.5, 1.7], h1s = fine ? [2.7, 2.8, 2.9, 3.0, 3.1] : [2.0, 2.6, 3.2];
    // M1: --ws and --h1s override the grid (comma lists); default grids unchanged.
    if (argOf("--ws")) ws.splice(0, ws.length, ...argOf("--ws").split(",").map(Number));
    if (argOf("--h1s")) h1s.splice(0, h1s.length, ...argOf("--h1s").split(",").map(Number));
    for (const w of ws) for (const hh of hhs) for (const H1 of h1s) {
      const cc = { ...COEF, w, hh, H1 }, s3 = calibrate(cc, 60);
      if (!s3) { rows.push({ w, sigma: hh, H1, none: true }); continue; }
      const r2 = criteria(cc, { m: s3.m, k: s3.k }, 200);
      rows.push({ w, sigma: hh, H1, s3, r2 });
    }
    rows.sort((x, y) => (y.r2 ? y.r2.pass : -1) - (x.r2 ? x.r2.pass : -1) || (x.r2 && y.r2 ? Math.abs(Math.log(x.r2.bW / 3)) - Math.abs(Math.log(y.r2.bW / 3)) : 0));
    for (const o of rows) {
      if (o.none) { P(`| ${o.w} | ${o.sigma} | ${o.H1} | no calibration | — | — | — | — | — | — |`); continue; }
      const r2 = o.r2, failed = Object.entries(r2.ok).filter(([, v]) => !v).map(([k]) => k).join(", ") || "none";
      P(`| ${o.w} | ${o.sigma} | ${o.H1} | ×${o.s3.m}, k ${o.s3.k} | ${r2.pass}/${r2.total} | ${f1(r2.aL)} | ${f1(r2.bW)} | ${r2.ord.D}/${r2.ord.C}/${r2.ord.B}/${r2.ord.A} | ${pc(r2.base3)}; ${Object.entries(r2.lifts).filter(([k]) => !k.includes("shown")).map(([, v]) => Math.round(v * 100)).join("/")} | ${failed} |`);
    }
    P("");
  }
  P(`Run time ${((Date.now() - t0) / 1000).toFixed(0)} s.`);
  process.stdout.write(L.join("\n") + "\n");
}

if (require.main === module) main();
module.exports = { runOne, session, cohort, streamsFor, COEF, FIXED, PROF, calibrate, criteria };
