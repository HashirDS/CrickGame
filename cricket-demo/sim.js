// Match simulation: pure functions, no rendering, no clock, no Math.random.
// Given the same seed and the same player input it always returns the same result,
// so a server can re-run every ball and reject results a modified client invents.
// Units: metres, seconds. x = across the pitch (+x is the off side for a right-hander),
// y = up, z = along the pitch from the bowler's release point (0) to the batter's stumps.
(function (root) {
  'use strict';

  const G = 9.81;
  const PITCH = {
    stumpsZ: 18.9,      // batter's stumps, measured from the release point
    contactZ: 17.5,     // plane where bat meets ball
    releaseH: 2.1,
    stumpH: 0.71,
    stumpHalfW: 0.115,
    ballR: 0.036,
  };
  const BOUNDARY = 65;        // metres from the bat
  const SWING_LEAD = 0.10;    // seconds from pressing a shot to the bat reaching the ball
  const WINDOW = { perfect: 0.022, good: 0.05, edge: 0.085 };   // timing error, seconds
  const ROLL_DECEL = 2.6;     // outfield friction, m/s^2
  const ROLL_KEEP = 0.6;      // share of horizontal speed kept after landing

  const TIERS = ['perfect', 'good', 'mistimed', 'miss'];

  // phi: direction of the hit in degrees. 0 = straight back past the bowler,
  // +90 = square on the off side, -90 = square on the leg side.
  const SHOTS = {
    straight: { phi: 0,   power: 31, el: 5,  elLoft: 30, minH: 0,    maxH: 1.0 },
    cover:    { phi: 50,  power: 30, el: 5,  elLoft: 28, minH: 0.15, maxH: 1.0, minX: -0.05 },
    cut:      { phi: 95,  power: 29, el: 6,  elLoft: 26, minH: 0.55, maxH: 1.6, minX: 0.12 },
    flick:    { phi: -45, power: 28, el: 5,  elLoft: 28, minH: 0,    maxH: 1.0, maxX: 0.2 },
    pull:     { phi: -95, power: 31, el: 7,  elLoft: 30, minH: 0.85, maxH: 1.9 },
    defend:   { phi: 0,   power: 4,  el: 0,  elLoft: 0,  minH: 0,    maxH: 1.2 },
  };

  // mulberry32: small seeded generator, identical in every JavaScript runtime.
  function rng(seed) {
    let a = seed >>> 0;
    return function () {
      a = (a + 0x6D2B79F5) >>> 0;
      let t = a;
      t = Math.imul(t ^ (t >>> 15), t | 1);
      t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
      return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
  }

  function ballSeed(matchSeed, ballIndex) {
    let h = (matchSeed ^ Math.imul(ballIndex + 1, 0x9E3779B1)) >>> 0;
    h = Math.imul(h ^ (h >>> 16), 0x85EBCA6B) >>> 0;
    return (h ^ (h >>> 13)) >>> 0;
  }

  const lerp = (a, b, t) => a + (b - a) * t;

  // Builds one delivery from the seed and the bowler's ratings.
  // The whole flight is closed-form, so there is no physics-engine tunnelling to worry about.
  function makeDelivery(seed, bowler) {
    const r = rng(seed);
    const speed = lerp(bowler.paceMin, bowler.paceMax, r()) / 3.6;
    const pick = r();
    let type, length;
    if (pick < 0.1) { type = 'yorker'; length = lerp(2.0, 3.0, r()); }
    else if (pick < 0.4) { type = 'full'; length = lerp(3.0, 5.5, r()); }
    else if (pick < 0.8) { type = 'good length'; length = lerp(5.5, 8.0, r()); }
    else { type = 'short'; length = lerp(8.0, 11.0, r()); }
    const line = lerp(-0.25, 0.45, r());
    const swing = bowler.swing * (r() * 2 - 1);      // sideways acceleration in the air
    const deviation = bowler.turn * (r() * 2 - 1);   // sideways speed change off the pitch
    const spinner = bowler.type === 'spin';
    const bounce = spinner ? 0.45 : lerp(0.5, 0.58, r());
    const x0 = bowler.releaseX;
    const h = PITCH.releaseH;

    const vz0 = speed;
    const zb = PITCH.stumpsZ - length;
    const tb = zb / vz0;
    const vy0 = (0.5 * G * tb * tb - h) / tb;
    const vy1 = -bounce * (vy0 - G * tb);
    const vz1 = vz0 * (spinner ? 0.9 : 0.82);

    // 'line' is where a ball with no swing and no movement off the pitch would reach the bat.
    const vx0 = (line - x0) / (tb + (PITCH.contactZ - zb) / vz1);
    const bounceX = x0 + vx0 * tb + 0.5 * swing * tb * tb;
    const vx1 = vx0 + swing * tb + deviation;

    return {
      seed, type, speedKmh: speed * 3.6, length, line, swing, deviation,
      x0, h, vx0, vy0, vz0, zb, tb, bounceX, vx1, vy1, vz1,
      tc: tb + (PITCH.contactZ - zb) / vz1,   // time the ball reaches the bat
      ts: tb + (PITCH.stumpsZ - zb) / vz1,    // time the ball reaches the stumps
    };
  }

  function ballPos(d, t) {
    if (t <= d.tb) {
      return {
        x: d.x0 + d.vx0 * t + 0.5 * d.swing * t * t,
        y: Math.max(0, d.h + d.vy0 * t - 0.5 * G * t * t),
        z: d.vz0 * t,
      };
    }
    const u = t - d.tb;
    return {
      x: d.bounceX + d.vx1 * u,
      y: Math.max(0, d.vy1 * u - 0.5 * G * u * u),
      z: d.zb + d.vz1 * u,
    };
  }

  function hitsStumps(d) {
    const p = ballPos(d, d.ts);
    return Math.abs(p.x) < PITCH.stumpHalfW + PITCH.ballR && p.y < PITCH.stumpH + PITCH.ballR;
  }

  function flight(origin, phiDeg, V, elDeg) {
    const el = elDeg * Math.PI / 180;
    const vh = V * Math.cos(el), vv = V * Math.sin(el);
    const T = (vv + Math.sqrt(vv * vv + 2 * G * origin.y)) / G;
    const carry = vh * T;
    const v0 = vh * ROLL_KEEP;
    const total = carry + (v0 * v0) / (2 * ROLL_DECEL);
    return { origin, phi: phiDeg, V, el: elDeg, vh, vv, T, carry, total };
  }

  // Position of a hit ball t seconds after contact (flight, then roll).
  function hitPos(hit, t) {
    const phi = hit.phi * Math.PI / 180;
    let s, y;
    if (t < hit.T) {
      s = hit.vh * t;
      y = hit.origin.y + hit.vv * t - 0.5 * G * t * t;
    } else {
      const v0 = hit.vh * ROLL_KEEP;
      const u = Math.min(t - hit.T, v0 / ROLL_DECEL);
      s = hit.carry + v0 * u - 0.5 * ROLL_DECEL * u * u;
      y = 0;
    }
    if (hit.stopAt != null) s = Math.min(s, hit.stopAt);
    return { x: hit.origin.x + Math.sin(phi) * s, y: Math.max(0, y), z: hit.origin.z - Math.cos(phi) * s, s };
  }

  // input: { shot, loft, tapT } where tapT is seconds since release, or null for no shot.
  function resolveShot(d, input, batter, opts) {
    const boundary = (opts && opts.boundary) || BOUNDARY;
    const windowScale = batter.timing * ((opts && opts.assist) || 1);
    const r = rng((d.seed ^ 0xA5A5A5A5) >>> 0);
    const c = ballPos(d, d.tc);
    const noShot = !input || input.tapT == null || !SHOTS[input.shot];

    if (noShot) {
      return hitsStumps(d)
        ? { outcome: 'bowled', runs: 0, tier: 'miss', err: null, text: 'Bowled! No shot offered' }
        : { outcome: 'dot', runs: 0, tier: 'miss', err: null, text: 'Left alone' };
    }

    const spec = SHOTS[input.shot];
    const err = input.tapT + SWING_LEAD - d.tc;     // negative = early, positive = late
    const a = Math.abs(err) / windowScale;
    let tier = a <= WINDOW.perfect ? 0 : a <= WINDOW.good ? 1 : a <= WINDOW.edge ? 2 : 3;

    // A shot that does not suit the ball costs one timing grade.
    const wrongHeight = c.y < spec.minH || c.y > spec.maxH;
    const wrongLine = (spec.minX != null && c.x < spec.minX) || (spec.maxX != null && c.x > spec.maxX);
    const unsuited = wrongHeight || wrongLine;
    if (unsuited && tier < 3) tier += 1;

    if (tier === 3) {
      return hitsStumps(d)
        ? { outcome: 'bowled', runs: 0, tier: 'miss', err, unsuited, text: 'Bowled!' }
        : { outcome: 'dot', runs: 0, tier: 'miss', err, unsuited, text: 'Played and missed' };
    }

    if (input.shot === 'defend') {
      const single = tier === 0 && r() < 0.2;
      const hit = flight(c, r() * 60 - 30, single ? 9 : 4, 0);
      return { outcome: 'runs', runs: single ? 1 : 0, tier: TIERS[tier], err, unsuited, hit, text: single ? 'Pushed for one' : 'Defended' };
    }

    // Thin edge: only possible when mistimed.
    if (tier === 2 && r() < 0.35) {
      const side = r() < 0.7 ? 1 : -1;
      const hit = flight(c, side * lerp(150, 175, r()), lerp(12, 18, r()), lerp(4, 14, r()));
      if (c.y > 0.3 && r() < 0.5) {
        hit.stopAt = 4;
        return { outcome: 'caught', runs: 0, tier: 'edge', err, unsuited, hit, text: 'Edged and caught behind!' };
      }
      const four = r() < 0.3;
      if (!four) hit.stopAt = 30;
      return { outcome: 'runs', runs: four ? 4 : 1, tier: 'edge', err, unsuited, hit, text: four ? 'Edged for four' : 'Edged for one' };
    }

    const powerFactor = [1, 0.82, 0.5][tier];
    const V = spec.power * powerFactor * batter.power;
    const phi = spec.phi + err * 400 + (r() * 8 - 4);   // early drags to leg, late slices to off
    let el = input.loft ? spec.elLoft : spec.el;
    if (tier === 2) el += 18 + r() * 15;                 // mistimed balls go up
    const hit = flight(c, phi, V, el);
    const base = { tier: TIERS[tier], err, unsuited, hit };

    if (hit.carry >= boundary) return { ...base, outcome: 'runs', runs: 6, text: 'Six!' };

    const inTheAir = hit.T > 1.1 && hit.carry > 15 && hit.carry < boundary - 3;
    if (inTheAir && r() < [0.12, 0.3, 0.65][tier]) {
      hit.stopAt = hit.carry;
      return { ...base, outcome: 'caught', runs: 0, text: 'Caught in the deep!' };
    }

    if (hit.total >= boundary) {
      // A boundary rider cuts some of these off.
      if (r() < [0.35, 0.6, 0.8][tier]) {
        hit.stopAt = boundary - 4;
        return { ...base, outcome: 'runs', runs: 2, text: 'Cut off on the rope, two runs' };
      }
      return { ...base, outcome: 'runs', runs: 4, text: 'Four!' };
    }

    let runs;
    if (hit.total < 18) runs = 0;
    else if (hit.total < 32) runs = 1;
    else if (hit.total < 48) runs = r() < 0.6 ? 1 : 2;
    else runs = r() < 0.5 ? 2 : 3;
    return { ...base, outcome: 'runs', runs, text: runs === 0 ? 'Straight to the fielder' : runs + (runs === 1 ? ' run' : ' runs') };
  }

  // The shot a competent batter would choose for this ball. Used by shot assist and by the AI.
  function suggestShot(d) {
    const c = ballPos(d, d.tc);
    if (c.y > 0.9) return 'pull';
    if (c.x > 0.15 && c.y > 0.55) return 'cut';
    if (c.x < 0) return 'flick';
    return c.x > 0.1 ? 'cover' : 'straight';
  }

  // Pitch conditions change how much the ball swings and turns.
  function applyPitch(bowler, pitch) {
    return Object.assign({}, bowler, { swing: bowler.swing * pitch.swing, turn: bowler.turn * pitch.turn });
  }

  // An AI batter: right shot most of the time, human-like timing error.
  const AI_SPREAD = 3.4;   // higher = AI times the ball worse
  function aiInput(d, batter, r) {
    const spread = 0.05 / batter.timing;
    const err = (r() + r() + r() - 1.5) / 1.5 * spread * AI_SPREAD;
    return { shot: r() < 0.85 ? suggestShot(d) : 'straight', loft: r() < 0.18, tapT: d.tc - SWING_LEAD + err };
  }

  // Plays a whole AI innings instantly. cfg: { seed, batters, bowlers, overs, pitch, boundary, target }
  function simulateInnings(cfg) {
    const r = rng((cfg.seed ^ 0x51ED270B) >>> 0);
    const out = { runs: 0, wkts: 0, balls: 0, fours: 0, sixes: 0 };
    const maxWkts = cfg.batters.length - 1;
    for (let i = 0; i < cfg.overs * 6; i++) {
      const bowler = applyPitch(cfg.bowlers[Math.floor(i / 6) % cfg.bowlers.length], cfg.pitch);
      const d = makeDelivery(ballSeed(cfg.seed, i), bowler);
      const batter = cfg.batters[out.wkts];
      const res = resolveShot(d, aiInput(d, batter, r), batter, { boundary: cfg.boundary });
      out.balls++; out.runs += res.runs;
      if (res.runs === 4) out.fours++;
      if (res.runs === 6) out.sixes++;
      if (res.outcome === 'bowled' || res.outcome === 'caught') out.wkts++;
      if (out.wkts >= maxWkts || (cfg.target != null && out.runs >= cfg.target)) break;
    }
    return out;
  }

  const api = { suggestShot, applyPitch, aiInput, simulateInnings, G, PITCH, BOUNDARY, SWING_LEAD, WINDOW, SHOTS, rng, ballSeed, makeDelivery, ballPos, hitPos, resolveShot };
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
  else root.CricketSim = api;
})(typeof self !== 'undefined' ? self : this);
