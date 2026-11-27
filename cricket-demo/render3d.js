// 3D view: stadium, lighting, shadows, players and cameras.
// It only draws what it is told; it holds no match rules.
import * as THREE from 'three';

const S = window.CricketSim, C = window.CricketCharacters, D = window.CricketData;
const UP = new THREE.Vector3(0, 1, 0);
const CZ = S.PITCH.contactZ;          // the ground is centred on the bat, matching the match model
const BATTER_Z = S.PITCH.stumpsZ - 1.25;

function canvasTexture(w, h, draw) {
  const c = document.createElement('canvas');
  c.width = w; c.height = h;
  draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace;
  t.anisotropy = 8;
  return t;
}

// Small repeatable random source so every stadium looks the same on every device.
function noise(seed) { const r = S.rng(seed); return () => r(); }

const GEO = {
  limb: new THREE.CylinderGeometry(0.8, 1, 1, 12),
  ball: new THREE.SphereGeometry(1, 18, 14),
  box: new THREE.BoxGeometry(1, 1, 1),
  dome: new THREE.SphereGeometry(1, 18, 10, 0, Math.PI * 2, 0, Math.PI * 0.52),
  torso: new THREE.CylinderGeometry(1, 0.76, 1, 18),
  grille: new THREE.CylinderGeometry(1, 1, 1, 7, 2, true, -Math.PI / 2.3, Math.PI / 1.15),
};

const _a = new THREE.Vector3(), _b = new THREE.Vector3(), _x = new THREE.Vector3(), _y = new THREE.Vector3(), _z = new THREE.Vector3();
const _m = new THREE.Matrix4(), _q = new THREE.Quaternion();

function segment(mesh, a, b, radius) {
  _a.set(b.x - a.x, b.y - a.y, b.z - a.z);
  const len = _a.length() || 1e-4;
  mesh.position.set((a.x + b.x) / 2, (a.y + b.y) / 2, (a.z + b.z) / 2);
  mesh.scale.set(radius, len, radius);
  mesh.quaternion.setFromUnitVectors(UP, _a.divideScalar(len));
}
function joint(mesh, p, radius) { mesh.position.set(p.x, p.y, p.z); mesh.scale.setScalar(radius); }

// One rig class for every person on the field. Only colours and accessories differ.
class Rig {
  constructor(scene) {
    this.group = new THREE.Group();
    scene.add(this.group);
    const mat = (color, rough) => new THREE.MeshStandardMaterial({ color, roughness: rough == null ? 0.85 : rough });
    this.mat = { shirt: mat('#888'), trousers: mat('#666'), skin: mat('#b9825a', 0.7), trim: mat('#ccc', 0.5), hair: mat('#1c1512'),
                 white: mat('#f1f0ea'), shoe: mat('#f6f6f6'), bat: mat('#dcbf85', 0.6), handle: mat('#22262e'),
                 grille: new THREE.MeshStandardMaterial({ color: '#2a2e36', wireframe: true }) };
    const mk = (geo, m) => { const x = new THREE.Mesh(geo, m); x.castShadow = true; this.group.add(x); return x; };
    const p = this.part = {};
    for (const s of ['l', 'r']) {
      p[s + 'Thigh'] = mk(GEO.limb, this.mat.trousers); p[s + 'Shin'] = mk(GEO.limb, this.mat.trousers);
      p[s + 'Knee'] = mk(GEO.ball, this.mat.trousers); p[s + 'Pad'] = mk(GEO.limb, this.mat.white);
      p[s + 'Upper'] = mk(GEO.limb, this.mat.shirt); p[s + 'Fore'] = mk(GEO.limb, this.mat.skin);
      p[s + 'Shoulder'] = mk(GEO.ball, this.mat.shirt); p[s + 'Elbow'] = mk(GEO.ball, this.mat.skin);
      p[s + 'Hand'] = mk(GEO.ball, this.mat.skin); p[s + 'Foot'] = mk(GEO.box, this.mat.shoe);
    }
    p.torso = mk(GEO.torso, this.mat.shirt); p.pelvis = mk(GEO.ball, this.mat.trousers);
    p.neck = mk(GEO.limb, this.mat.skin); p.head = mk(GEO.ball, this.mat.skin);
    p.hair = mk(GEO.dome, this.mat.hair); p.hat = mk(GEO.dome, this.mat.trim); p.peak = mk(GEO.box, this.mat.trim);
    p.grille = mk(GEO.grille, this.mat.grille);
    p.blade = mk(GEO.box, this.mat.bat); p.handle = mk(GEO.limb, this.mat.handle);
  }

  // role: batter | keeper | bowler | fielder | umpire
  setLook(player, kit, role) {
    this.role = role; this.build = player.build;
    this.mat.shirt.color.set(kit.shirt); this.mat.trousers.color.set(kit.trousers); this.mat.trim.color.set(kit.trim);
    this.mat.skin.color.set(player.skin); this.mat.hair.color.set(player.hair);
    const padded = role === 'batter' || role === 'keeper';
    const p = this.part;
    p.lPad.visible = p.rPad.visible = padded;
    p.lHand.material = p.rHand.material = padded ? this.mat.white : this.mat.skin;
    this.helmet = role === 'batter';
    p.hat.visible = p.peak.visible = role !== 'bowler';
    p.grille.visible = this.helmet;
    p.hair.visible = !this.helmet;
    p.blade.visible = p.handle.visible = role === 'batter';
  }

  // J: joints from CricketCharacters.solve. face: optional {x, z} direction the head looks.
  update(J, face) {
    const p = this.part, s = J.scale, w = this.build;
    for (const k of ['l', 'r']) {
      segment(p[k + 'Thigh'], J[k + 'Hip'], J[k + 'Kn'], 0.085 * w * s);
      segment(p[k + 'Shin'], J[k + 'Kn'], J[k + 'Ft'], 0.062 * w * s);
      joint(p[k + 'Knee'], J[k + 'Kn'], 0.068 * w * s);
      if (p[k + 'Pad'].visible) segment(p[k + 'Pad'], { x: J[k + 'Kn'].x, y: J[k + 'Kn'].y + 0.09 * s, z: J[k + 'Kn'].z }, J[k + 'Ft'], 0.09 * s);
      segment(p[k + 'Upper'], J[k + 'Sh'], J[k + 'El'], 0.058 * w * s);
      segment(p[k + 'Fore'], J[k + 'El'], J[k + 'Ha'], 0.044 * w * s);
      joint(p[k + 'Shoulder'], J[k + 'Sh'], 0.066 * w * s);
      joint(p[k + 'Elbow'], J[k + 'El'], 0.045 * w * s);
      joint(p[k + 'Hand'], J[k + 'Ha'], (p[k + 'Hand'].material === this.mat.white ? 0.062 : 0.045) * s);
    }

    // Torso: oriented by the spine and the line of the shoulders.
    _y.set(J.chest.x - J.hips.x, J.chest.y - J.hips.y, J.chest.z - J.hips.z);
    const spine = _y.length(); _y.divideScalar(spine);
    _x.set(J.lSh.x - J.rSh.x, J.lSh.y - J.rSh.y, J.lSh.z - J.rSh.z).normalize();
    _x.addScaledVector(_y, -_x.dot(_y)).normalize();
    _z.crossVectors(_x, _y);
    p.torso.quaternion.setFromRotationMatrix(_m.makeBasis(_x, _y, _z));
    p.torso.position.set((J.hips.x + J.chest.x) / 2, (J.hips.y + J.chest.y) / 2, (J.hips.z + J.chest.z) / 2);
    p.torso.scale.set(0.2 * w * s, spine * 1.06, 0.125 * w * s);
    p.pelvis.position.set(J.hips.x, J.hips.y, J.hips.z);
    p.pelvis.quaternion.copy(p.torso.quaternion);
    p.pelvis.scale.set(0.165 * w * s, 0.13 * s, 0.125 * w * s);

    // Feet point where the body faces.
    const fx = _z.x, fz = _z.z, fl = Math.hypot(fx, fz) || 1;
    _b.set(fx / fl, 0, fz / fl);
    _x.crossVectors(UP, _b);
    _q.setFromRotationMatrix(_m.makeBasis(_x, UP, _b));
    for (const k of ['l', 'r']) {
      const f = p[k + 'Foot'];
      f.position.set(J[k + 'Ft'].x + _b.x * 0.07 * s, J[k + 'Ft'].y + 0.005, J[k + 'Ft'].z + _b.z * 0.07 * s);
      f.quaternion.copy(_q); f.scale.set(0.1 * s, 0.075 * s, 0.26 * s);
    }

    // Head and headgear look along `face`, or along the body.
    if (face) { const l = Math.hypot(face.x, face.z) || 1; _b.set(face.x / l, 0, face.z / l); _x.crossVectors(UP, _b); _q.setFromRotationMatrix(_m.makeBasis(_x, UP, _b)); }
    segment(p.neck, J.chest, J.head, 0.05 * s);
    const hr = 0.108 * s;
    p.head.position.set(J.head.x, J.head.y, J.head.z); p.head.quaternion.copy(_q); p.head.scale.set(hr * 0.9, hr * 1.1, hr);
    p.hair.position.copy(p.head.position); p.hair.scale.setScalar(hr * 1.07);
    p.hair.quaternion.copy(_q).multiply(_tiltBack);
    p.hat.position.set(J.head.x, J.head.y + hr * 0.12, J.head.z); p.hat.quaternion.copy(_q);
    p.hat.scale.setScalar(hr * (this.helmet ? 1.3 : 1.1));
    p.peak.position.set(J.head.x + _b.x * hr * 1.25, J.head.y + hr * 0.22, J.head.z + _b.z * hr * 1.25);
    p.peak.quaternion.copy(_q); p.peak.scale.set(hr * (this.helmet ? 2.3 : 1.7), hr * 0.12, hr * 0.9);
    if (this.helmet) {
      p.grille.position.set(J.head.x, J.head.y - hr * 0.45, J.head.z); p.grille.quaternion.copy(_q);
      p.grille.scale.set(hr * 1.2, hr * 0.9, hr * 1.3);
    }

    if (J.batTip && p.blade.visible) {
      _y.set(J.batTip.x - J.grip.x, J.batTip.y - J.grip.y, J.batTip.z - J.grip.z).normalize();
      const hl = 0.28 * s, bl = 0.58 * s;
      segment(p.handle, J.grip, { x: J.grip.x + _y.x * hl, y: J.grip.y + _y.y * hl, z: J.grip.z + _y.z * hl }, 0.019 * s);
      _z.set(0, 0, -1); _z.addScaledVector(_y, -_z.dot(_y));
      if (_z.lengthSq() < 0.01) { _z.set(1, 0, 0); _z.addScaledVector(_y, -_z.dot(_y)); }
      _z.normalize(); _x.crossVectors(_y, _z);
      p.blade.quaternion.setFromRotationMatrix(_m.makeBasis(_x, _y, _z));
      const c = hl + bl / 2;
      p.blade.position.set(J.grip.x + _y.x * c, J.grip.y + _y.y * c, J.grip.z + _y.z * c);
      p.blade.scale.set(0.108 * s, bl, 0.05 * s);
    }
  }
}
const _tiltBack = new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(1, 0, 0), -0.38);

function makeStumps(scene, z) {
  const g = new THREE.Group(); g.position.set(0, 0, z); scene.add(g);
  const wood = new THREE.MeshStandardMaterial({ color: '#f2e6c4', roughness: 0.5 });
  const sg = new THREE.CylinderGeometry(0.019, 0.019, S.PITCH.stumpH, 10); sg.translate(0, S.PITCH.stumpH / 2, 0);
  const stumps = [-0.115, 0, 0.115].map(x => { const m = new THREE.Mesh(sg, wood); m.position.x = x; m.castShadow = true; g.add(m); return m; });
  const bg = new THREE.CylinderGeometry(0.011, 0.011, 0.11, 8); bg.rotateZ(Math.PI / 2);
  const bails = [-0.0575, 0.0575].map(x => { const m = new THREE.Mesh(bg, wood); m.castShadow = true; g.add(m); m.userData.x = x; return m; });
  const set = k => {
    stumps.forEach((m, i) => { m.rotation.x = k * (0.55 + i * 0.2); m.rotation.z = -(i - 1) * 0.4 * k; });
    bails.forEach((m, i) => {
      m.position.set(m.userData.x * (1 + k * 3), S.PITCH.stumpH + 0.012 + Math.sin(Math.min(1, k) * Math.PI) * 0.7 - k * 0.3 * (k > 0.99 ? 2.3 : 0), k * (0.5 + i * 0.3));
      m.rotation.y = k * 5 * (i ? 1 : -1);
    });
  };
  set(0);
  return { set };
}

export function createView(canvas) {
  const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFShadowMap;
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.05;

  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(30, 1, 0.4, 900);
  const look = new THREE.Vector3(0, 0.55, 11.5);
  camera.position.set(0.6, 3.3, 24.6);

  let stadiumGroup = null, stadium = null, portrait = false, orbitAngle = 0;

  const batterRig = new Rig(scene), bowlerRig = new Rig(scene);
  const others = Array.from({ length: 11 }, () => new Rig(scene));   // 9 fielders, keeper, umpire
  const nearStumps = makeStumps(scene, S.PITCH.stumpsZ);
  makeStumps(scene, -1.22);

  const ball = new THREE.Mesh(GEO.ball, new THREE.MeshStandardMaterial({ color: '#b3161c', roughness: 0.35 }));
  ball.scale.setScalar(0.047); ball.castShadow = true; scene.add(ball);
  const seam = new THREE.Mesh(new THREE.TorusGeometry(1.0, 0.07, 6, 20), new THREE.MeshStandardMaterial({ color: '#f4efe2' }));
  ball.add(seam);
  const trail = Array.from({ length: 8 }, (_, i) => {
    const m = new THREE.Mesh(GEO.ball, new THREE.MeshBasicMaterial({ color: '#d0262c', transparent: true, opacity: 0.32 * (1 - i / 8), depthWrite: false }));
    m.scale.setScalar(0.04 * (1 - i / 10)); m.visible = false; scene.add(m); return m;
  });
  const history = [];
  const mark = new THREE.Mesh(new THREE.CircleGeometry(0.085, 20), new THREE.MeshBasicMaterial({ color: '#3a2a18', transparent: true, opacity: 0.55, depthWrite: false }));
  mark.rotation.x = -Math.PI / 2; mark.visible = false; scene.add(mark);

  function setStadium(st) {
    stadium = st;
    if (stadiumGroup) {
      scene.remove(stadiumGroup);
      stadiumGroup.traverse(o => { if (o.geometry) o.geometry.dispose(); if (o.material) { if (o.material.map) o.material.map.dispose(); o.material.dispose(); } });
    }
    const g = stadiumGroup = new THREE.Group(); scene.add(g);
    const L = st.look, R = st.boundary, rnd = noise(R * 131 + st.name.length);
    const add = (geo, mat, x, y, z) => { const m = new THREE.Mesh(geo, mat); m.position.set(x || 0, y || 0, z || 0); g.add(m); return m; };
    const flat = m => { m.rotation.x = -Math.PI / 2; return m; };

    // Sky dome and fog.
    const sky = canvasTexture(4, 256, (c, w, h) => {
      const gr = c.createLinearGradient(0, 0, 0, h);
      gr.addColorStop(0, L.skyTop); gr.addColorStop(0.5, L.skyHorizon); gr.addColorStop(1, L.skyHorizon);
      c.fillStyle = gr; c.fillRect(0, 0, w, h);
      if (L.night) { c.fillStyle = 'rgba(255,255,255,0.5)'; for (let i = 0; i < 40; i++) c.fillRect(rnd() * w, rnd() * h * 0.4, 1, 1); }
    });
    add(new THREE.SphereGeometry(700, 24, 16), new THREE.MeshBasicMaterial({ map: sky, side: THREE.BackSide, fog: false }), 0, 0, CZ);
    scene.fog = new THREE.Fog(L.fog, 180, 620);

    // Outfield with mowing rings.
    const grass = canvasTexture(1024, 1024, (c, w, h) => {
      c.fillStyle = L.grass[0]; c.fillRect(0, 0, w, h);
      for (let i = 26; i > 0; i--) { c.fillStyle = L.grass[i % 2]; c.beginPath(); c.arc(w / 2, h / 2, i / 26 * w / 2, 0, Math.PI * 2); c.fill(); }
      for (let i = 0; i < 14000; i++) { c.fillStyle = rnd() < 0.5 ? 'rgba(255,255,255,0.03)' : 'rgba(0,0,0,0.04)'; c.fillRect(rnd() * w, rnd() * h, 2, 2); }
    });
    const ground = flat(add(new THREE.CircleGeometry(R + 5, 128), new THREE.MeshStandardMaterial({ map: grass, roughness: 1 }), 0, 0, CZ));
    ground.receiveShadow = true;
    flat(add(new THREE.CircleGeometry(R + 60, 64), new THREE.MeshStandardMaterial({ color: '#6c7078', roughness: 1 }), 0, -0.05, CZ));

    // Pitch and creases.
    const pitchTex = canvasTexture(128, 1024, (c, w, h) => {
      c.fillStyle = L.pitchColor; c.fillRect(0, 0, w, h);
      for (let i = 0; i < 5000; i++) { c.fillStyle = rnd() < 0.5 ? 'rgba(255,255,255,0.05)' : 'rgba(60,40,10,0.06)'; c.fillRect(rnd() * w, rnd() * h, 2, 3); }
      for (const y of [h * 0.1, h * 0.9]) { const gr = c.createRadialGradient(w / 2, y, 4, w / 2, y, 90); gr.addColorStop(0, 'rgba(70,50,20,0.28)'); gr.addColorStop(1, 'rgba(70,50,20,0)'); c.fillStyle = gr; c.fillRect(0, y - 100, w, 200); }
    });
    const mid = (S.PITCH.stumpsZ - 1.22) / 2;
    flat(add(new THREE.PlaneGeometry(3.05, 24), new THREE.MeshStandardMaterial({ map: pitchTex, roughness: 0.95 }), 0, 0.012, mid)).receiveShadow = true;
    const white = new THREE.MeshBasicMaterial({ color: '#f7f7f2' });
    const line = (x, z, w, d) => flat(add(new THREE.PlaneGeometry(w, d), white, x, 0.022, z));
    for (const [stumpsZ, dir] of [[-1.22, 1], [S.PITCH.stumpsZ, -1]]) {
      line(0, stumpsZ, 2.64, 0.05); line(0, stumpsZ + dir * 1.22, 3.66, 0.05);
      line(-1.32, stumpsZ, 0.05, 2.44); line(1.32, stumpsZ, 0.05, 2.44);
    }

    // Boundary rope and advertising boards.
    flat(add(new THREE.TorusGeometry(R, 0.13, 8, 160), new THREE.MeshStandardMaterial({ color: '#ffffff', roughness: 0.6 }), 0, 0.12, CZ));
    const ads = canvasTexture(2048, 64, (c, w, h) => {
      const colors = ['#0d3b8c', '#b3261e', '#0f7a4a', '#f2b90c', '#3a2a7a', '#111a2b'];
      D.SPONSORS.forEach((name, i) => {
        const bw = w / D.SPONSORS.length;
        c.fillStyle = colors[i % colors.length]; c.fillRect(i * bw, 0, bw, h);
        c.fillStyle = i === 3 ? '#1a1a1a' : '#ffffff'; c.font = 'bold 40px system-ui, sans-serif'; c.textAlign = 'center'; c.textBaseline = 'middle';
        c.fillText(name, i * bw + bw / 2, h / 2 + 2);
      });
    });
    ads.wrapS = THREE.RepeatWrapping; ads.repeat.x = -5;
    add(new THREE.CylinderGeometry(R + 4.2, R + 4.2, 1.15, 160, 1, true), new THREE.MeshBasicMaterial({ map: ads, side: THREE.BackSide }), 0, 0.58, CZ);

    // Stands with a painted crowd, a back wall and a roof.
    const shirts = ['#e8e8e8', '#d94b3d', '#2f6fd0', '#f2c230', '#2a9d5c', '#f08a24', '#7d4bc0', '#1d1f26'];
    const crowd = canvasTexture(256, 256, (c, w, h) => {
      c.fillStyle = L.seats; c.fillRect(0, 0, w, h);
      for (let row = 0; row < 16; row++) for (let col = 0; col < 16; col++) {
        if (rnd() < 0.13) continue;
        const x = col * 16 + 8, y = row * 16 + 9;
        c.fillStyle = shirts[Math.floor(rnd() * shirts.length)]; c.fillRect(x - 5, y - 2, 10, 8);
        c.fillStyle = ['#b9825a', '#8f5e3c', '#c4946c'][Math.floor(rnd() * 3)]; c.beginPath(); c.arc(x, y - 5, 3.4, 0, Math.PI * 2); c.fill();
      }
      for (let row = 0; row < 16; row++) { c.fillStyle = 'rgba(0,0,0,0.25)'; c.fillRect(0, row * 16, w, 2); }
    });
    crowd.wrapS = crowd.wrapT = THREE.RepeatWrapping; crowd.repeat.set(56, 3);
    const standMat = new THREE.MeshStandardMaterial({ map: crowd, roughness: 1, side: THREE.DoubleSide });
    if (L.night) { standMat.emissive = new THREE.Color('#ffffff'); standMat.emissiveMap = crowd; standMat.emissiveIntensity = 0.3; }
    add(new THREE.LatheGeometry([new THREE.Vector2(R + 5, 1.2), new THREE.Vector2(R + 36, 21)], 160), standMat, 0, 0, CZ);
    add(new THREE.CylinderGeometry(R + 36, R + 36, 8, 96, 1, true), new THREE.MeshStandardMaterial({ color: '#8a91a0', roughness: 1, side: THREE.BackSide }), 0, 25, CZ);
    add(new THREE.LatheGeometry([new THREE.Vector2(R + 20, 31), new THREE.Vector2(R + 38, 28.5)], 96), new THREE.MeshStandardMaterial({ color: '#e7eaf0', roughness: 0.7, side: THREE.DoubleSide }), 0, 0, CZ);

    // Sight screens and floodlight towers.
    for (const sign of [-1, 1]) add(GEO.box, new THREE.MeshStandardMaterial({ color: sign < 0 ? '#f4f4f0' : '#20242c', roughness: 0.9 }), 0, 3.4, CZ + sign * (R + 4.4)).scale.set(12, 6.8, 0.4);
    for (let i = 0; i < 4; i++) {
      const a = Math.PI / 4 + i * Math.PI / 2, x = Math.sin(a) * (R + 44), z = CZ + Math.cos(a) * (R + 44);
      add(new THREE.CylinderGeometry(0.7, 1.1, 52, 10), new THREE.MeshStandardMaterial({ color: '#9aa1ad', roughness: 0.6 }), x, 26, z);
      const panel = add(GEO.box, new THREE.MeshBasicMaterial({ color: L.night ? '#ffffff' : '#c9ced8', fog: false }), x, 55, z);
      panel.scale.set(13, 8, 1.2); panel.lookAt(0, 0, CZ);
    }

    // Lighting: sky light plus one shadow-casting key light. Night adds fill from the other towers.
    g.add(new THREE.HemisphereLight(L.night ? '#56648c' : L.skyHorizon, '#3d5a36', L.ambient));
    const sun = new THREE.DirectionalLight(L.sun, L.sunPower);
    sun.position.set(L.sunPos[0], L.sunPos[1], L.sunPos[2] + 9);
    sun.target.position.set(0, 0, 9);
    sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); sun.shadow.bias = -0.0004; sun.shadow.normalBias = 0.02;
    Object.assign(sun.shadow.camera, { left: -26, right: 26, top: 26, bottom: -26, near: 1, far: 260 });
    g.add(sun, sun.target);
    if (L.night) for (const [x, z] of [[-60, 60], [60, -60], [-60, -60]]) {
      const fill = new THREE.DirectionalLight('#dfe8ff', 0.7); fill.position.set(x, 55, z + 9); fill.target.position.set(0, 0, 9); g.add(fill, fill.target);
    }
    placeFielders();
  }

  // Field placings. Close fielders have fixed spots; deep fielders stand near the rope at a hit angle
  // (0 = straight, positive = off side), so they move out as the ground gets bigger.
  const SPOTS = [{ x: 2.3, z: 22.6 }, { x: 22, z: 16 }, { x: 19, z: 2 }, { x: 9, z: -11 }, { x: -9, z: -11 }, { x: -21, z: 5 }, { x: -20, z: 20 }, { deep: 0.3 }, { deep: -0.3 }];
  let fieldSide = null;
  function placeFielders() {
    if (!fieldSide || !stadium) return;
    const R = stadium.boundary, ready = C.blend('ready', 'ready', 0);
    const squad = fieldSide.players.filter(p => p.role !== 'keeper');
    SPOTS.forEach((spot, i) => {
      const px = spot.deep != null ? Math.sin(spot.deep) * R * 0.86 : spot.x;
      const pz = spot.deep != null ? CZ - Math.cos(spot.deep) * R * 0.86 : spot.z;
      const yaw = Math.atan2(-px, CZ - pz) * 180 / Math.PI;
      others[i].setLook(squad[i % squad.length], fieldSide.kit, 'fielder');
      others[i].update(C.solve(ready, squad[i % squad.length], { x: px, y: 0, z: pz }, yaw));
    });
    const keeper = fieldSide.players.find(p => p.role === 'keeper');
    others[9].setLook(keeper, fieldSide.kit, 'keeper');
    others[9].update(C.solve(C.blend('crouch', 'crouch', 0), keeper, { x: 0.25, y: 0, z: S.PITCH.stumpsZ + 2.1 }, 180));
    const umpire = { name: 'Umpire', height: 1.78, build: 1.05, skin: '#b07a52', hair: '#555' };
    others[10].setLook(umpire, { shirt: '#f3f3f3', trousers: '#1d2026', trim: '#1d2026' }, 'umpire');
    others[10].update(C.solve(C.blend('idle', 'idle', 0), umpire, { x: 0, y: 0, z: -3.6 }, 0));
  }

  function setSides(battingTeam, fieldingTeam) { api.battingKit = battingTeam.kit; fieldSide = fieldingTeam; placeFielders(); }
  const api = {
    battingKit: null, setStadium, setSides,
    setBatter(player) { batterRig.setLook(player, api.battingKit, 'batter'); },
    setBowler(player) { bowlerRig.setLook(player, fieldSide.kit, 'bowler'); },
    resize() {
      const w = canvas.clientWidth, h = canvas.clientHeight;
      renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
      renderer.setSize(w, h, false);
      portrait = h > w;
      camera.aspect = w / h; camera.updateProjectionMatrix();
    },

    // state: { orbit, batterJ, bowlerJ, ball, follow, bounce, brokenK }
    frame(state, dt) {
      const k = 1 - Math.exp(-dt * 4.5);
      let eyeGoal, lookGoal, fov;
      const playersVisible = !state.orbit && !!state.batterJ;
      batterRig.group.visible = bowlerRig.group.visible = playersVisible;
      ball.visible = playersVisible && !!state.ball;

      if (state.orbit) {
        orbitAngle += dt * 0.07;
        eyeGoal = _a.set(Math.sin(orbitAngle) * 52, 17, CZ + Math.cos(orbitAngle) * 52);
        lookGoal = _b.set(0, 6, CZ); fov = portrait ? 70 : 50;
        camera.position.copy(eyeGoal); look.copy(lookGoal);
      } else {
        fov = portrait ? 50 : 32;
        eyeGoal = portrait ? _a.set(0.4, 4.6, 28.4) : _a.set(0.6, 3.4, 25.8);
        lookGoal = _b.set(0, 0.55, 11.5);
        if (state.follow && state.ball) {
          const b = state.ball, dist = Math.hypot(b.x, b.z - CZ);
          lookGoal.set(b.x, Math.max(0.5, b.y * 0.7), b.z);
          eyeGoal.set(0.6 + b.x * 0.22, 5 + dist * 0.1, 27 + Math.max(0, b.z - CZ) * 0.6);
          fov = (portrait ? 50 : 32) - Math.min(8, dist * 0.12);
        }
        camera.position.lerp(eyeGoal, k); look.lerp(lookGoal, k);
      }
      camera.fov += (fov - camera.fov) * k; camera.updateProjectionMatrix();
      camera.lookAt(look);

      if (playersVisible) {
        batterRig.update(state.batterJ, { x: -0.15, z: -1 });
        bowlerRig.update(state.bowlerJ);
        nearStumps.set(state.brokenK || 0);
        if (state.ball) {
          ball.position.set(state.ball.x, Math.max(0.047, state.ball.y), state.ball.z);
          ball.rotation.x -= dt * 22;
          history.unshift(ball.position.clone()); if (history.length > trail.length * 2) history.pop();
          trail.forEach((m, i) => { const h = history[(i + 1) * 2 - 1]; m.visible = !!h; if (h) m.position.copy(h); });
        } else { history.length = 0; trail.forEach(m => (m.visible = false)); }
        mark.visible = !!state.bounce;
        if (state.bounce) mark.position.set(state.bounce.x, 0.026, state.bounce.z);
      } else { trail.forEach(m => (m.visible = false)); mark.visible = false; }

      renderer.render(scene, camera);
    },
    clearTrail() { history.length = 0; },
    BATTER_Z,
  };
  return api;
}
