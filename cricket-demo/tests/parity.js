// Prints one line per delivery, shot and innings. unity/Tools/ParityCheck.cs prints the same lines
// from the C# port; the two outputs must be identical. Run: node tests/parity.js
const S = require('../sim.js');
const D = require('../data.js');
const F = v => { const s = v.toFixed(6); return s === '-0.000000' ? '0.000000' : s; };
const SHOTS = ['straight', 'cover', 'cut', 'flick', 'pull', 'defend'];
const pace = { paceMin: 132, paceMax: 146, swing: 1.2, turn: 0.5, type: 'pace', releaseX: -0.6 };
const spin = { paceMin: 78, paceMax: 92, swing: 0.4, turn: 1.2, type: 'spin', releaseX: -0.5 };
const batter = { timing: 1.04, power: 1.02 };
const offsets = [0.0, 0.03, -0.07, 0.012], bounds = [65, 60, 72];
const out = [];

for (let i = 0; i < 5000; i++) {
  const d = S.makeDelivery(S.ballSeed(777, i), i % 3 === 0 ? spin : pace);
  out.push(`D ${i} ${d.type} ${F(d.speedKmh)} ${F(d.tc)} ${F(d.ts)} ${F(d.bounceX)} ${F(d.vy1)} ${S.suggestShot(d)}`);
  for (let k = 0; k < 5; k++) {
    const input = k === 4 ? null : { shot: SHOTS[(i + k) % 6], loft: (i + k) % 2 === 0, tapT: d.tc - S.SWING_LEAD + offsets[k] };
    const r = S.resolveShot(d, input, batter, { boundary: bounds[i % 3], assist: k === 1 ? 1.5 : 1 });
    let line = `R ${r.outcome} ${r.runs} ${r.tier} ${r.err == null ? '-' : F(r.err)} ${r.unsuited ? 1 : 0}`;
    if (r.hit) {
      const p = S.hitPos(r.hit, 1.3);
      line += ` ${F(r.hit.carry)} ${F(r.hit.total)} ${r.hit.stopAt == null ? '-' : F(r.hit.stopAt)} ${F(p.x)} ${F(p.y)} ${F(p.z)}`;
    }
    out.push(line + ' ' + r.text);
  }
}

for (let s = 1; s <= 400; s++) {
  const bat = D.TEAMS[s % 4], bowl = D.TEAMS[(s + 1) % 4], st = D.STADIUMS[s % 3];
  const o = S.simulateInnings({ seed: s * 7919, batters: bat.players, bowlers: bowl.bowlers, overs: s % 2 === 0 ? 5 : 10, pitch: st.pitch, boundary: st.boundary, target: s % 5 === 0 ? 40 : null });
  out.push(`I ${s} ${o.runs} ${o.wkts} ${o.balls} ${o.fours} ${o.sixes}`);
}
process.stdout.write(out.join('\n') + '\n');
