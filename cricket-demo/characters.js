// Character system: ONE skeleton and ONE animation set shared by every player.
// A player is only data (height, build, skin, hair, headgear, kit, ratings), so adding
// a player never needs new rigging or new animation. The Unity build keeps this idea:
// shared humanoid rig, swappable head mesh, kit as a texture swap. Drawing lives in render3d.js.
(function (root) {
  'use strict';

  // Bone lengths in metres for a 1.80 m player.
  const BONE = { spine: 0.50, neck: 0.10, head: 0.115, upperArm: 0.30, foreArm: 0.27, thigh: 0.46, shin: 0.46, shoulder: 0.19, hip: 0.10, bat: 0.86 };

  // Poses give each limb a direction as [pitch, roll] in degrees, in the character's own space:
  // [0,0] hangs straight down, pitch swings it forward (+z), roll swings it to the character's left (+x).
  const POSES = {
    idle:      { lean: 4,  lUA: [5, 12], lFA: [15, 8], rUA: [5, -12], rFA: [15, -8], lTh: [2, 8], lSh: [-2, 6], rTh: [2, -8], rSh: [-2, -6] },
    crouch:    { lean: 34, lUA: [55, 12], lFA: [85, -8], rUA: [55, -12], rFA: [85, 8], lTh: [78, 26], lSh: [-42, 12], rTh: [78, -26], rSh: [-42, -12] },
    ready:     { lean: 22, lUA: [35, 15], lFA: [70, 5], rUA: [35, -15], rFA: [70, -5], lTh: [30, 16], lSh: [-25, 12], rTh: [30, -16], rSh: [-25, -12] },

    // Batter. The character's left side points at the bowler.
    stance:    { lean: 18, lUA: [30, -20], lFA: [55, -45], rUA: [28, 8], rFA: [60, 12], lTh: [10, 12], lSh: [-12, 10], rTh: [10, -12], rSh: [-12, -10], bat: [12, -14] },
    backlift:  { lean: 16, lUA: [40, -50], lFA: [75, -85], rUA: [22, -38], rFA: [62, -75], lTh: [10, 16], lSh: [-12, 8], rTh: [12, -12], rSh: [-14, -10], bat: [0, -150] },
    drive:     { lean: 26, lUA: [50, 60], lFA: [40, 100], rUA: [55, 40], rFA: [45, 95], lTh: [4, 36], lSh: [-4, 8], rTh: [0, -14], rSh: [-6, -26], bat: [10, 122] },
    offside:   { lean: 22, lUA: [70, 30], lFA: [80, 45], rUA: [75, 5], rFA: [85, 30], lTh: [18, 26], lSh: [-10, 8], rTh: [6, -14], rSh: [-10, -18], bat: [72, 52] },
    legside:   { lean: 10, lUA: [-25, 55], lFA: [-55, 80], rUA: [-10, 45], rFA: [-60, 75], lTh: [-6, 22], lSh: [-4, 10], rTh: [-4, -16], rSh: [-8, -12], bat: [-62, 68] },
    block:     { lean: 24, lUA: [40, 20], lFA: [35, 25], rUA: [40, 5], rFA: [38, 22], lTh: [6, 28], lSh: [-6, 8], rTh: [4, -12], rSh: [-8, -18], bat: [4, 14] },

    // Bowler. Faces the batter.
    runA:      { lean: 14, lUA: [-30, 6], lFA: [35, 6], rUA: [35, -6], rFA: [85, -6], lTh: [38, 3], lSh: [-18, 3], rTh: [-24, -3], rSh: [-72, -3] },
    runB:      { lean: 14, lUA: [35, 6], lFA: [85, 6], rUA: [-30, -6], rFA: [35, -6], lTh: [-24, 3], lSh: [-72, 3], rTh: [38, -3], rSh: [-18, -3] },
    gather:    { lean: 2,  lift: 0.28, lUA: [168, 10], lFA: [172, 10], rUA: [-45, -10], rFA: [25, -10], lTh: [45, 3], lSh: [-30, 3], rTh: [-10, -3], rSh: [-55, -3] },
    release:   { lean: 14, lUA: [25, 12], lFA: [70, 12], rUA: [176, -4], rFA: [178, -4], lTh: [26, 3], lSh: [16, 3], rTh: [-32, -3], rSh: [-62, -3] },
    follow:    { lean: 40, lUA: [-40, 14], lFA: [-10, 14], rUA: [40, 34], rFA: [20, 46], lTh: [-10, 3], lSh: [-40, 3], rTh: [40, -3], rSh: [-10, -3] },
  };

  const ANIMS = {
    bowl: [   // time in seconds relative to the moment of release
      { t: -0.48, pose: 'runA' }, { t: -0.26, pose: 'gather' }, { t: 0, pose: 'release' }, { t: 0.28, pose: 'follow' }, { t: 0.9, pose: 'idle' },
    ],
  };

  const LIMBS = ['lUA', 'lFA', 'rUA', 'rFA', 'lTh', 'lSh', 'rTh', 'rSh', 'bat'];
  const lerp = (a, b, t) => a + (b - a) * t;
  const ease = t => t * t * (3 - 2 * t);

  function blend(a, b, t) {
    if (typeof a === 'string') a = POSES[a];
    if (typeof b === 'string') b = POSES[b];
    const out = { lean: lerp(a.lean || 0, b.lean || 0, t), lift: lerp(a.lift || 0, b.lift || 0, t) };
    for (const k of LIMBS) {
      const p = a[k] || b[k], q = b[k] || a[k];
      if (p) out[k] = [lerp(p[0], q[0], t), lerp(p[1], q[1], t)];
    }
    return out;
  }

  function sample(keys, t) {
    if (t <= keys[0].t) return blend(keys[0].pose, keys[0].pose, 0);
    for (let i = 1; i < keys.length; i++) {
      if (t <= keys[i].t) return blend(keys[i - 1].pose, keys[i].pose, ease((t - keys[i - 1].t) / (keys[i].t - keys[i - 1].t)));
    }
    const last = keys[keys.length - 1].pose;
    return blend(last, last, 0);
  }

  function runCycle(phase) {
    const t = (Math.sin(phase * Math.PI * 2) + 1) / 2;
    const p = blend('runA', 'runB', t);
    p.lift = 0.06 * Math.abs(Math.cos(phase * Math.PI * 2));
    return p;
  }

  const RAD = Math.PI / 180;
  function dir(a) {
    const p = a[0] * RAD, r = a[1] * RAD;
    return [Math.sin(r) * Math.cos(p), -Math.cos(p) * Math.cos(r), Math.sin(p)];
  }
  const add = (a, d, len) => [a[0] + d[0] * len, a[1] + d[1] * len, a[2] + d[2] * len];

  // Turns a pose into joint positions in world space.
  function solve(pose, player, pos, yawDeg) {
    const s = player.height / 1.8;
    const w = player.build;
    const L = {};
    const legs = { l: [dir(pose.lTh), dir(pose.lSh)], r: [dir(pose.rTh), dir(pose.rSh)] };
    const drop = side => legs[side][0][1] * BONE.thigh + legs[side][1][1] * BONE.shin;
    const hipY = -Math.min(drop('l'), drop('r')) + 0.04 + (pose.lift || 0);   // keeps the lower foot on the ground

    const lean = (pose.lean || 0) * RAD;
    const up = [0, Math.cos(lean), Math.sin(lean)];
    L.hips = [0, hipY, 0];
    L.chest = add(L.hips, up, BONE.spine);
    L.head = add(L.chest, up, BONE.neck + BONE.head);
    for (const [side, sign] of [['l', 1], ['r', -1]]) {
      const sh = [L.chest[0] + sign * BONE.shoulder * w, L.chest[1] - 0.04, L.chest[2]];
      const el = add(sh, dir(pose[side + 'UA']), BONE.upperArm);
      L[side + 'Sh'] = sh; L[side + 'El'] = el;
      L[side + 'Ha'] = add(el, dir(pose[side + 'FA']), BONE.foreArm);
      const hip = [sign * BONE.hip * w, hipY, 0];
      const knee = add(hip, legs[side][0], BONE.thigh);
      L[side + 'Hip'] = hip; L[side + 'Kn'] = knee;
      L[side + 'Ft'] = add(knee, legs[side][1], BONE.shin);
    }
    if (pose.bat) {
      L.grip = [(L.lHa[0] + L.rHa[0]) / 2, (L.lHa[1] + L.rHa[1]) / 2, (L.lHa[2] + L.rHa[2]) / 2];
      L.batTip = add(L.grip, dir(pose.bat), BONE.bat / s);
    }

    const c = Math.cos(yawDeg * RAD), sn = Math.sin(yawDeg * RAD);
    const J = {};
    for (const k in L) {
      const [x, y, z] = L[k];
      J[k] = { x: pos.x + (x * c + z * sn) * s, y: pos.y + y * s, z: pos.z + (-x * sn + z * c) * s };
    }
    J.scale = s;
    return J;
  }

  const api = { BONE, POSES, ANIMS, blend, sample, runCycle, solve, ease };
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
  else root.CricketCharacters = api;
})(typeof self !== 'undefined' ? self : this);
