// Run with: node tests/sim.test.js
const assert = require('assert');
const S = require('../sim.js');

const pace = { paceMin: 128, paceMax: 145, swing: 2.5, turn: 0.6, type: 'pace', releaseX: -0.6 };
const spin = { paceMin: 78, paceMax: 92, swing: 0.5, turn: 1.2, type: 'spin', releaseX: -0.5 };
const batter = { timing: 1, power: 1 };
const N = 20000;

// 1. Same seed and input give the same result, every time.
for (let i = 0; i < 500; i++) {
  const seed = S.ballSeed(1234, i);
  const d1 = S.makeDelivery(seed, pace), d2 = S.makeDelivery(seed, pace);
  assert.deepStrictEqual(d1, d2);
  const input = { shot: 'cover', loft: i % 2 === 0, tapT: d1.tc - S.SWING_LEAD + 0.03 };
  assert.deepStrictEqual(S.resolveShot(d1, input, batter), S.resolveShot(d2, input, batter));
}

// 2. Every delivery is physically sensible.
for (const bowler of [pace, spin]) {
  for (let i = 0; i < N; i++) {
    const d = S.makeDelivery(S.ballSeed(99, i), bowler);
    assert(d.zb < S.PITCH.contactZ, 'ball must bounce before the bat');
    assert(d.tc > d.tb && d.ts > d.tc);
    const c = S.ballPos(d, d.tc);
    assert(c.y >= 0 && c.y < 2.2, 'contact height out of range: ' + c.y);
    assert(Math.abs(c.x) < 1.5, 'ball too wide: ' + c.x);
    assert(Math.abs(S.ballPos(d, d.tb).y) < 1e-6, 'ball must be on the ground at the bounce');
  }
}

// 3. Outcome mix for three kinds of player.
const rand = S.rng(7);
function run(label, tapFor, shotFor) {
  const tally = { runs: 0, balls: 0, wickets: 0, fours: 0, sixes: 0, dots: 0 };
  for (let i = 0; i < N; i++) {
    const d = S.makeDelivery(S.ballSeed(555, i), i % 3 === 0 ? spin : pace);
    const res = S.resolveShot(d, tapFor(d) == null ? null : { shot: shotFor(d), loft: false, tapT: tapFor(d) }, batter);
    tally.balls++;
    tally.runs += res.runs;
    if (res.outcome === 'bowled' || res.outcome === 'caught') tally.wickets++;
    if (res.runs === 4) tally.fours++;
    if (res.runs === 6) tally.sixes++;
    if (res.runs === 0) tally.dots++;
  }
  const perOver = (tally.runs / tally.balls * 6).toFixed(2);
  const ballsPerWicket = tally.wickets ? (tally.balls / tally.wickets).toFixed(1) : 'never out';
  console.log(`${label.padEnd(28)} runs/over ${perOver}  balls/wicket ${ballsPerWicket}  fours ${tally.fours}  sixes ${tally.sixes}  dots ${tally.dots}`);
  return tally;
}

// Picks a shot that suits the ball, like a competent player would.
function sensibleShot(d) {
  const c = S.ballPos(d, d.tc);
  if (c.y > 0.9) return 'pull';
  if (c.x > 0.15 && c.y > 0.55) return 'cut';
  if (c.x < 0) return 'flick';
  return c.x > 0.1 ? 'cover' : 'straight';
}

const perfect = run('perfect timing, right shot', d => d.tc - S.SWING_LEAD, sensibleShot);
const human = run('human timing (+-70 ms)', d => d.tc - S.SWING_LEAD + (rand() * 2 - 1) * 0.07, sensibleShot);
const masher = run('random timing (+-300 ms)', d => d.tc - S.SWING_LEAD + (rand() * 2 - 1) * 0.3, () => 'straight');
const leaver = run('never plays a shot', () => null, () => 'straight');

assert(perfect.runs > human.runs && human.runs > masher.runs, 'better timing must score more');
assert(perfect.wickets < human.wickets && human.wickets < masher.wickets, 'better timing must lose fewer wickets');
assert(leaver.runs === 0 && leaver.wickets > 0, 'leaving every ball scores nothing and gets bowled sometimes');

console.log('All simulation checks passed.');
