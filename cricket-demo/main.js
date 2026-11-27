// Client: menus, input, HUD and the ball-by-ball loop.
// It never decides an outcome itself; it asks sim.js, exactly as it would ask a server.
import { createView } from './render3d.js';

const S = window.CricketSim, C = window.CricketCharacters, D = window.CricketData;
const el = id => document.getElementById(id);
const all = sel => Array.from(document.querySelectorAll(sel));

const RUNUP = 1.7;
const MAX_WKTS = 10;
const SHOT_POSE = { straight: 'drive', cover: 'offside', cut: 'offside', flick: 'legside', pull: 'legside', defend: 'block' };
const LINES = {
  six: ['That is enormous, deep into the stands.', 'Clean strike, all the way.', 'No need to run for those.'],
  four: ['Races away to the rope.', 'Timed beautifully, four more.', 'Found the gap, nobody near it.'],
  two: ['Good running between the wickets.', 'Pushed into the gap, they come back.'],
  one: ['Worked away for a single.', 'Rotates the strike.'],
  dot: ['Good ball, no run.', 'Well bowled, dot ball.'],
  bowled: ['Through the gate, the stumps are a mess!', 'Knocked him over!'],
  caught: ['Up in the air... and taken!', 'Straight down the fielder\'s throat.'],
};

// ---------- icons ----------
const svg = body => `<svg viewBox="0 0 32 32" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">${body}</svg>`;
const ICONS = {
  logo: svg('<circle cx="16" cy="16" r="13" fill="#b3161c" stroke="#fff"/><path d="M8 6c5 6 5 14 0 20M24 6c-5 6-5 14 0 20" stroke="#fff" stroke-dasharray="1.5 3"/>'),
  bat: svg('<path d="M20 4l8 8-13 13-6 1 1-6z"/><path d="M9 23l-5 5"/><circle cx="24.5" cy="24.5" r="3.2" fill="currentColor"/>'),
  nets: svg('<path d="M4 27V7l12-3 12 3v20"/><path d="M4 12h24M4 18h24M10 6v21M16 4v23M22 6v21"/>'),
  trophy: svg('<path d="M10 5h12v7a6 6 0 01-12 0z"/><path d="M10 7H5c0 5 2 7 5 7M22 7h5c0 5-2 7-5 7M16 18v5M11 27h10M13 23h6"/>'),
  career: svg('<circle cx="16" cy="10" r="5"/><path d="M6 28c1-7 5-9 10-9s9 2 10 9"/>'),
  online: svg('<circle cx="16" cy="16" r="12"/><path d="M4 16h24M16 4c-5 4-5 20 0 24M16 4c5 4 5 20 0 24"/>'),
  back: svg('<path d="M19 6l-10 10 10 10"/>'),
  pause: svg('<path d="M11 7v18M21 7v18"/>'),
  coin: svg('<circle cx="16" cy="16" r="13"/><circle cx="16" cy="16" r="9" stroke-dasharray="2 3"/><path d="M13 20v-8l6 8v-8"/>'),
  loft: svg('<path d="M4 26C8 8 20 6 27 14"/><path d="M27 6v8h-8"/>'),
  defend: svg('<path d="M16 4l10 4v7c0 7-4 11-10 13C10 26 6 22 6 15V8z"/>'),
};
const shotIcon = phi => svg(`<circle cx="16" cy="16" r="13" opacity="0.45"/><rect x="14.6" y="12" width="2.8" height="9" rx="1" fill="currentColor" stroke="none" opacity="0.5"/><g transform="rotate(${phi} 16 16)"><path d="M16 17V5M11.5 9.5L16 5l4.5 4.5" stroke-width="2.8"/></g>`);
all('[data-icon]').forEach(n => (n.innerHTML = ICONS[n.dataset.icon]));
all('[data-shot-icon]').forEach(n => (n.innerHTML = shotIcon(n.dataset.shotIcon)));

// ---------- view ----------
let view;
try {
  view = createView(el('view'));
} catch (err) {
  el('fatal').hidden = false;
  el('fatal').textContent = 'This device or browser could not start 3D graphics (WebGL). ' + err.message;
  throw err;
}

// ---------- menus ----------
const cfg = { mode: 'quick', team: 0, opp: 1, stadium: 0, overs: 5, diff: 1 };
const SCREENS = ['home', 'setup', 'toss', 'hud', 'inter', 'pause', 'result'];
function show(...ids) { SCREENS.forEach(s => (el(s).hidden = !ids.includes(s))); }

function chips(host, items, selected, render, onPick, disabledIndex) {
  host.innerHTML = '';
  items.forEach((item, i) => {
    const b = document.createElement('button');
    b.className = 'chip' + (i === selected ? ' on' : '');
    b.innerHTML = render(item);
    b.disabled = i === disabledIndex;
    b.addEventListener('click', () => { onPick(i); renderSetup(); });
    host.appendChild(b);
  });
}
const kitDot = kit => `<span class="kit" style="background:${kit.shirt};border-color:${kit.trim}"></span>`;

function renderSetup() {
  const nets = cfg.mode === 'nets';
  el('setupTitle').textContent = nets ? 'Practice Nets' : 'Quick Match';
  el('oversBlock').hidden = nets;
  el('startBtn').textContent = nets ? 'Start practice' : 'Go to toss';
  chips(el('pickTeam'), D.TEAMS, cfg.team, t => kitDot(t.kit) + `<span>${t.name}</span>`, i => { cfg.team = i; if (cfg.opp === i) cfg.opp = (i + 1) % D.TEAMS.length; });
  chips(el('pickOpp'), D.TEAMS, cfg.opp, t => kitDot(t.kit) + `<span>${t.name}</span>`, i => (cfg.opp = i), cfg.team);
  el('oppBlock').querySelector('h3').textContent = nets ? 'Bowlers from' : 'Opponent';
  chips(el('pickStadium'), D.STADIUMS, cfg.stadium, s => `<span><b>${s.name}</b> · ${s.time}<small>${s.pitchName} · ${s.boundary} m boundary · ${s.pitchNote}</small></span>`, i => { cfg.stadium = i; view.setStadium(D.STADIUMS[i]); });
  chips(el('pickOvers'), [2, 5, 10], [2, 5, 10].indexOf(cfg.overs), o => `<span>${o} overs</span>`, i => (cfg.overs = [2, 5, 10][i]));
  chips(el('pickDiff'), D.DIFFICULTY, cfg.diff, d => `<span>${d.name}</span>`, i => (cfg.diff = i));
}

all('[data-go]').forEach(b => b.addEventListener('click', () => {
  const go = b.dataset.go;
  if (go === 'home') { game = null; cur = null; show('home'); return; }
  cfg.mode = go; renderSetup(); show('setup');
}));

// ---------- match ----------
let game = null, cur = null, loft = false, paused = false;

el('startBtn').addEventListener('click', () => {
  const stadium = D.STADIUMS[cfg.stadium];
  game = {
    mode: cfg.mode, stadium, diff: D.DIFFICULTY[cfg.diff], overs: cfg.mode === 'nets' ? Infinity : cfg.overs,
    user: D.TEAMS[cfg.team], opp: D.TEAMS[cfg.opp], seed: (Date.now() & 0x7fffffff) >>> 0,
    target: null, first: null, userBatsFirst: true, inn: null,
  };
  view.setStadium(stadium);
  if (game.mode === 'nets') { beginUserInnings(); return; }
  el('tossText').textContent = 'Call it.';
  el('tossCall').hidden = false; el('tossChoice').hidden = true; el('tossGo').hidden = true;
  show('toss');
});

all('[data-call]').forEach(b => b.addEventListener('click', () => {
  const r = S.rng((game.seed ^ 0x70555) >>> 0);
  const side = r() < 0.5 ? 'heads' : 'tails', won = side === b.dataset.call;
  el('coin').classList.remove('spin'); void el('coin').offsetWidth; el('coin').classList.add('spin');
  el('tossCall').hidden = true;
  setTimeout(() => {
    if (won) { el('tossText').textContent = `It is ${side}. You won the toss.`; el('tossChoice').hidden = false; }
    else {
      game.userBatsFirst = r() < 0.5;
      el('tossText').textContent = `It is ${side}. ${game.opp.name} won the toss and chose to ${game.userBatsFirst ? 'bowl' : 'bat'} first.`;
      el('tossGo').hidden = false;
    }
  }, 1000);
}));
all('[data-choice]').forEach(b => b.addEventListener('click', () => { game.userBatsFirst = b.dataset.choice === 'bat'; startAfterToss(); }));
el('tossGo').addEventListener('click', startAfterToss);

function aiInnings(target) {
  // The opposition's innings is played out by the same match model, with the user's bowlers.
  return S.simulateInnings({ seed: (game.seed ^ 0x0A11CE) >>> 0, batters: game.opp.players, bowlers: game.user.bowlers, overs: game.overs,
                             pitch: game.stadium.pitch, boundary: game.stadium.boundary, target });
}
const oversOf = balls => Math.floor(balls / 6) + '.' + (balls % 6);

function startAfterToss() {
  if (game.userBatsFirst) { beginUserInnings(); return; }
  game.first = aiInnings(null);
  game.target = game.first.runs + 1;
  el('interTitle').textContent = `${game.opp.name} ${game.first.runs}/${game.first.wkts}`;
  el('interText').textContent = `They batted ${oversOf(game.first.balls)} overs. You need ${game.target} runs to win from ${game.overs} overs.`;
  show('inter');
}
el('interGo').addEventListener('click', beginUserInnings);

function beginUserInnings() {
  game.inn = { runs: 0, wkts: 0, ball: 0, striker: 0, over: [], shots: [], fours: 0, sixes: 0, perfect: 0 };
  view.setSides(game.user, game.opp);
  el('kitDot').style.cssText = `background:${game.user.kit.shirt};border-color:${game.user.kit.trim}`;
  el('scTeam').textContent = game.user.short;
  el('groundInfo').textContent = `${game.stadium.name} · ${game.stadium.pitchName}`;
  paused = false;
  show('hud');
  drawWheel();
  startBall();
}

function startBall() {
  const inn = game.inn;
  const bowler = game.opp.bowlers[Math.floor(inn.ball / 6) % game.opp.bowlers.length];
  const batter = game.user.players[Math.min(inn.striker, game.user.players.length - 1)];
  const d = S.makeDelivery(S.ballSeed(game.seed, inn.ball), S.applyPitch(bowler, game.stadium.pitch));
  const rel = C.solve(C.blend('release', 'release', 0), bowler, { x: 0, y: 0, z: 0 }, 0).rHa;
  cur = { d, bowler, batter, t: -RUNUP, input: null, res: null, phase: 'bowling', hitT: 0, wait: 0, broken: 0, stopped: 0,
          bowlerRoot: { x: d.x0 - rel.x, z: -rel.z } };
  view.setBatter(batter); view.setBowler(bowler); view.clearTrail();
  el('banner').hidden = true; el('meterMark').hidden = true; el('meterText').textContent = 'Timing';
  all('.round.hint').forEach(n => n.classList.remove('hint'));
  updateHud();
}

function press(shot) {
  if (!cur || paused || cur.phase !== 'bowling' || cur.input || cur.t < -0.25) return;
  cur.input = { shot, loft, tapT: cur.t };
}

function resolve() {
  const inn = game.inn;
  const res = S.resolveShot(cur.d, cur.input, cur.batter, { boundary: game.stadium.boundary, assist: game.diff.assist });
  cur.res = res;
  const out = res.outcome === 'bowled' || res.outcome === 'caught';
  inn.runs += res.runs; inn.ball += 1;
  if (out && game.mode !== 'nets') inn.wkts += 1;
  if (res.runs === 4) inn.fours++;
  if (res.runs === 6) inn.sixes++;
  if (res.tier === 'perfect') inn.perfect++;
  inn.over.push(out ? 'W' : String(res.runs));
  if (res.hit) { cur.phase = 'hit'; inn.shots.push({ hit: res.hit, runs: res.runs, out }); } else cur.phase = 'through';
  showBanner(res, out);
  showMeter(res);
  updateHud();
  drawWheel();
}

function finishBall() {
  const inn = game.inn;
  const out = cur.res.outcome === 'bowled' || cur.res.outcome === 'caught';
  if (out && game.mode !== 'nets') inn.striker += 1;
  if (inn.ball % 6 === 0) inn.over = [];
  const chased = game.target != null && inn.runs >= game.target;
  if (inn.ball >= game.overs * 6 || inn.wkts >= MAX_WKTS || chased) { endMatch(); return; }
  startBall();
}

function endMatch() {
  const inn = game.inn;
  let title, text;
  const mine = `${game.user.name} ${inn.runs}/${inn.wkts} (${oversOf(inn.ball)})`;
  if (game.userBatsFirst) {
    const chase = aiInnings(inn.runs + 1);
    const theirs = `${game.opp.name} ${chase.runs}/${chase.wkts} (${oversOf(chase.balls)})`;
    if (chase.runs > inn.runs) title = `${game.opp.name} won by ${MAX_WKTS - chase.wkts} wickets`;
    else if (chase.runs === inn.runs) title = 'Match tied';
    else title = `You won by ${inn.runs - chase.runs} runs`;
    text = `${mine}  ·  ${theirs}`;
  } else {
    const theirs = `${game.opp.name} ${game.first.runs}/${game.first.wkts} (${oversOf(game.first.balls)})`;
    if (inn.runs >= game.target) title = `You won by ${MAX_WKTS - inn.wkts} wickets`;
    else if (inn.runs === game.target - 1) title = 'Match tied';
    else title = `${game.opp.name} won by ${game.target - 1 - inn.runs} runs`;
    text = `${theirs}  ·  ${mine}`;
  }
  el('resTitle').textContent = title; el('resText').textContent = text;
  el('resStats').innerHTML = [['Runs', inn.runs], ['Fours', inn.fours], ['Sixes', inn.sixes], ['Perfect', inn.perfect]].map(([k, v]) => `<div><b>${v}</b><span>${k}</span></div>`).join('');
  cur.phase = 'over';
  show('hud', 'result');
}
el('againBtn').addEventListener('click', () => { renderSetup(); show('setup'); });

// ---------- HUD ----------
function updateHud() {
  const inn = game.inn, nets = game.mode === 'nets';
  el('scScore').textContent = nets ? `${inn.runs} runs` : `${inn.runs}/${inn.wkts}`;
  el('scOvers').textContent = nets ? `${inn.ball} balls` : `${oversOf(inn.ball)} / ${game.overs} ov`;
  const left = game.overs * 6 - inn.ball;
  el('scTarget').textContent = nets ? 'Practice nets' : game.target != null ? (inn.runs >= game.target ? 'Target reached' : `Need ${game.target - inn.runs} from ${left} balls`) : 'Batting first';
  el('scBatter').textContent = `${cur.batter.name} · ${cur.batter.role}`;
  el('overChips').innerHTML = inn.over.map(b => `<i class="${b === 'W' ? 'w' : b === '4' ? 'r4' : b === '6' ? 'r6' : ''}">${b}</i>`).join('');
  el('bowlerName').textContent = `${cur.bowler.name} · ${cur.bowler.style}`;
  el('ballInfo').textContent = cur.res ? `${Math.round(cur.d.speedKmh)} km/h · ${cur.d.type}` : 'Bowling…';
}

function showBanner(res, out) {
  const key = res.outcome === 'bowled' ? 'bowled' : res.outcome === 'caught' ? 'caught' : res.runs === 6 ? 'six' : res.runs === 4 ? 'four' : res.runs >= 2 ? 'two' : res.runs === 1 ? 'one' : 'dot';
  const lines = LINES[key];
  el('bannerMain').textContent = res.text;
  el('bannerLine').textContent = lines[cur.d.seed % lines.length];
  el('banner').className = out ? 'out' : res.runs >= 4 ? 'boundary' : '';
  el('banner').hidden = false;
}

function showMeter(res) {
  if (res.err == null) { el('meterText').textContent = 'No shot'; return; }
  const edge = S.WINDOW.edge * cur.batter.timing * game.diff.assist;
  const v = Math.max(-1.3, Math.min(1.3, res.err / edge));
  el('meterMark').style.left = (50 + v * 38) + '%';
  el('meterMark').hidden = false;
  const ms = Math.round(Math.abs(res.err) / game.diff.speed * 1000);
  const tier = res.tier[0].toUpperCase() + res.tier.slice(1);
  el('meterText').textContent = `${tier} · ${ms} ms ${res.err < 0 ? 'early' : 'late'}` + (res.unsuited ? ' · wrong shot' : '');
}

function drawWheel() {
  const c = el('wheel'), g = c.getContext('2d'), R = 100, cx = 110, cy = 110, k = R / game.stadium.boundary;
  g.clearRect(0, 0, 220, 220);
  g.fillStyle = 'rgba(30,110,50,0.85)'; g.strokeStyle = '#fff'; g.lineWidth = 3;
  g.beginPath(); g.arc(cx, cy, R, 0, Math.PI * 2); g.fill(); g.stroke();
  g.fillStyle = '#d2bd8c'; g.fillRect(cx - 4, cy - 30, 8, 34);
  g.lineWidth = 4; g.lineCap = 'round';
  for (const s of game.inn.shots) {
    const end = S.hitPos(s.hit, 99);
    let dx = (end.x - s.hit.origin.x) * k, dy = (end.z - s.hit.origin.z) * k;
    const len = Math.hypot(dx, dy); if (len > R) { dx *= R / len; dy *= R / len; }
    g.strokeStyle = s.out ? '#ef4d43' : s.runs === 6 ? '#ffc233' : s.runs === 4 ? '#5da0ff' : 'rgba(255,255,255,0.75)';
    g.beginPath(); g.moveTo(cx, cy); g.lineTo(cx + dx, cy + dy); g.stroke();
  }
}

// ---------- update ----------
function update(dt) {
  if (!cur || paused || cur.phase === 'over') return;
  if (cur.phase === 'result') {
    cur.wait += dt;
    if (cur.res.outcome === 'bowled') cur.broken = Math.min(1, cur.broken + dt * 3.5);
    if (cur.wait > 1.7) finishBall();
    return;
  }
  cur.t += dt * game.diff.speed;
  if (game.diff.shotAssist && !cur.input && !cur.hinted && cur.t > 0) {
    cur.hinted = true;
    const hint = document.querySelector(`[data-shot="${S.suggestShot(cur.d)}"]`);
    if (hint) hint.classList.add('hint');
  }
  if (!cur.res && cur.t >= cur.d.tc) resolve();
  if (cur.phase === 'hit') {
    cur.hitT += dt;
    const h = cur.res.hit;
    if (h.stopAt != null && S.hitPos(h, cur.hitT).s >= h.stopAt) cur.stopped += dt;
    const settle = h.T + (h.vh * 0.6) / 2.6;
    if (cur.hitT > Math.min(settle, 4) || cur.stopped > 0.5) { cur.phase = 'result'; cur.wait = 0; }
  } else if (cur.phase === 'through') {
    if (cur.res.outcome === 'bowled' && cur.t >= cur.d.ts) cur.broken = Math.min(1, cur.broken + dt * 3.5);
    if (cur.t > cur.d.ts + 0.25) { cur.phase = 'result'; cur.wait = 0; }
  }
}

function batterPose() {
  const t = cur.t;
  if (t < 0) return C.blend('stance', 'stance', 0);
  if (!cur.input) return C.blend('stance', 'backlift', C.ease(Math.min(1, t / 0.2)));
  const lifted = C.blend('stance', 'backlift', C.ease(Math.min(1, Math.max(0, cur.input.tapT) / 0.2)));
  const k = Math.min(1, Math.max(0, (t - cur.input.tapT) / S.SWING_LEAD));
  return C.blend(lifted, SHOT_POSE[cur.input.shot], C.ease(k));
}

function bowlerJoints() {
  const t = cur.t;
  const pose = t < -0.48 ? C.runCycle(t * 2.4) : C.sample(C.ANIMS.bowl, t);
  const z = cur.bowlerRoot.z + (t < 0 ? t * 5.2 : Math.min(t, 0.7) * 2.4);
  return C.solve(pose, cur.bowler, { x: cur.bowlerRoot.x, y: 0, z }, 0);
}

function sceneState() {
  if (!cur || !game) return { orbit: true };
  const bowlerJ = bowlerJoints();
  let ball;
  if (cur.t < 0) ball = bowlerJ.rHa;
  else if (cur.res && cur.res.hit) ball = S.hitPos(cur.res.hit, cur.hitT);
  else if (cur.res && cur.res.outcome === 'bowled') ball = S.ballPos(cur.d, Math.min(cur.t, cur.d.ts));
  else ball = S.ballPos(cur.d, cur.t);
  return {
    orbit: false, bowlerJ, ball,
    batterJ: C.solve(batterPose(), cur.batter, { x: -0.42, y: 0, z: view.BATTER_Z }, 90),
    follow: !!(cur.res && cur.res.hit),
    bounce: cur.t > cur.d.tb ? { x: cur.d.bounceX, z: cur.d.zb } : null,
    brokenK: cur.broken,
  };
}

// ---------- wiring ----------
all('[data-shot]').forEach(b => b.addEventListener('pointerdown', e => { e.preventDefault(); press(b.dataset.shot); }));
function toggleLoft() { loft = !loft; el('loft').classList.toggle('on', loft); }
el('loft').addEventListener('pointerdown', e => { e.preventDefault(); toggleLoft(); });
el('pauseBtn').addEventListener('click', () => { if (cur && cur.phase !== 'over') { paused = true; show('hud', 'pause'); } });
el('resumeBtn').addEventListener('click', () => { paused = false; show('hud'); });

const KEYS = { a: 'pull', s: 'flick', w: 'straight', d: 'cover', e: 'cut', ' ': 'defend' };
window.addEventListener('keydown', e => {
  if (e.repeat || el('hud').hidden) return;
  const k = e.key.toLowerCase();
  if (k === 'l') toggleLoft();
  else if (k === 'escape') el(paused ? 'resumeBtn' : 'pauseBtn').click();
  else if (KEYS[k]) { e.preventDefault(); press(KEYS[k]); }
});
window.addEventListener('resize', () => view.resize());

let last = performance.now();
function frame(now) {
  const dt = Math.min(0.05, (now - last) / 1000);
  last = now;
  update(dt);
  view.frame(sceneState(), dt);
  requestAnimationFrame(frame);
}

view.resize();
view.setStadium(D.STADIUMS[cfg.stadium]);
show('home');
requestAnimationFrame(frame);

// Test hook: lets an automated check advance time and inspect state.
window.__cricket = { get game() { return game; }, get cur() { return cur; }, press, step(dt) { update(dt); view.frame(sceneState(), dt); } };
