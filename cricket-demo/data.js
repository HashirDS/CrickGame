// Game content as data: teams, players, stadiums, difficulty levels.
// Every team, player, stadium and sponsor name here is invented. Licensed names and
// likenesses would replace this file's contents without touching any other code.
(function (root) {
  'use strict';

  const SKINS = ['#b9825a', '#a06a43', '#8f5e3c', '#c4946c', '#9a6843', '#b07a52', '#7d5236'];
  const HAIR = ['#1c1512', '#241a14', '#3a2a1e', '#15110f'];

  // Line-up order: 6 batters, 1 wicketkeeper, 4 bowlers (pace, pace, swing, spin).
  function squad(names) {
    return names.map((name, i) => {
      const p = {
        name, number: 3 + ((i * 17 + name.length * 5) % 96),
        height: 1.70 + ((i * 7 + name.length) % 9) * 0.025,
        build: 0.94 + ((i * 5 + name.length) % 5) * 0.04,
        skin: SKINS[(i * 3 + name.length) % SKINS.length],
        hair: HAIR[(i + name.length) % HAIR.length],
        role: i < 6 ? 'batter' : i === 6 ? 'keeper' : 'bowler',
        timing: i < 7 ? 1.12 - i * 0.03 : 0.86 - (i - 7) * 0.03,
        power: i < 7 ? 0.98 + ((i * 3) % 4) * 0.04 : 0.9,
      };
      if (i === 7) Object.assign(p, { type: 'pace', style: 'Fast', paceMin: 134, paceMax: 148, swing: 1.1, turn: 0.5, releaseX: -0.6 });
      if (i === 8) Object.assign(p, { type: 'pace', style: 'Fast-medium', paceMin: 128, paceMax: 140, swing: 1.6, turn: 0.6, releaseX: -0.6 });
      if (i === 9) Object.assign(p, { type: 'pace', style: 'Swing', paceMin: 120, paceMax: 132, swing: 2.6, turn: 0.4, releaseX: -0.6 });
      if (i === 10) Object.assign(p, { type: 'spin', style: 'Spin', paceMin: 78, paceMax: 92, swing: 0.4, turn: 1.2, releaseX: -0.5 });
      return p;
    });
  }

  const team = (id, name, short, kit, names) => {
    const players = squad(names);
    return { id, name, short, kit, players, bowlers: players.filter(p => p.role === 'bowler') };
  };

  const TEAMS = [
    team('falcons', 'Indus Falcons', 'IFL', { shirt: '#17824a', trousers: '#126338', trim: '#f2c230' },
      ['Arsalan Qadri', 'Danyal Soomro', 'Hamza Lodhi', 'Rayan Tareen', 'Usman Brohi', 'Zain Khoso', 'Fahad Memon', 'Sarmad Jatoi', 'Talha Mazari', 'Bilal Chandio', 'Noman Bugti']),
    team('kites', 'Delta Kites', 'DKT', { shirt: '#c8372d', trousers: '#9c2a22', trim: '#ffe9a8' },
      ['Tanvir Mridha', 'Rakib Talukdar', 'Sajid Howlader', 'Mahin Sikder', 'Nayeem Bepari', 'Ashik Gazi', 'Rifat Majumder', 'Shuvo Paramanik', 'Imon Shikdar', 'Jubair Akanda', 'Sohan Pramanik']),
    team('mariners', 'Malabar Mariners', 'MMR', { shirt: '#1f5fbf', trousers: '#184a94', trim: '#ff8a2a' },
      ['Vikram Menon', 'Arjun Kurup', 'Nikhil Warrier', 'Rohan Pisharody', 'Dev Nambiar', 'Kiran Thampi', 'Anand Kaimal', 'Sidharth Poduval', 'Varun Marar', 'Aditya Panicker', 'Gautham Unnithan']),
    team('lynx', 'Khyber Lynx', 'KLX', { shirt: '#5b2d91', trousers: '#44216d', trim: '#7fe3d2' },
      ['Shayan Marwat', 'Ibrahim Bangash', 'Kamran Wazir', 'Adeel Mohmand', 'Junaid Shinwari', 'Waleed Orakzai', 'Rehan Mahsud', 'Asfand Daur', 'Salman Turi', 'Haris Bettani', 'Owais Gandapur']),
  ];

  // Each ground differs in boundary size, pitch behaviour and lighting, as in the leading games.
  const STADIUMS = [
    { id: 'indus', name: 'Indus Arena', time: 'Day', boundary: 65, pitchName: 'Hard pitch', pitchNote: 'True bounce, balanced', pitch: { swing: 1, turn: 1 },
      look: { skyTop: '#2f7fd6', skyHorizon: '#cfe6f7', sun: '#fff4dc', sunPower: 3.0, ambient: 1.0, sunPos: [40, 70, 30], grass: ['#3f9c48', '#358c3f'], pitchColor: '#cbb786', seats: '#3f6fb0', fog: '#cfe6f7', night: false } },
    { id: 'delta', name: 'Delta Bowl', time: 'Evening', boundary: 60, pitchName: 'Green pitch', pitchNote: 'Short boundaries, more swing', pitch: { swing: 1.5, turn: 0.7 },
      look: { skyTop: '#3b4f8f', skyHorizon: '#f6b37a', sun: '#ffc48a', sunPower: 2.4, ambient: 0.75, sunPos: [-70, 28, -30], grass: ['#3b9440', '#2f8236'], pitchColor: '#b9bb84', seats: '#b0553f', fog: '#f0b98c', night: false } },
    { id: 'harbour', name: 'Harbour Oval', time: 'Night', boundary: 72, pitchName: 'Dusty pitch', pitchNote: 'Long boundaries, more turn', pitch: { swing: 0.6, turn: 1.7 },
      look: { skyTop: '#060b1a', skyHorizon: '#16223f', sun: '#eef3ff', sunPower: 2.6, ambient: 0.55, sunPos: [30, 60, 45], grass: ['#2f8a3c', '#277a33'], pitchColor: '#c9aa78', seats: '#4a4f66', fog: '#101a33', night: true } },
  ];

  // assist widens the timing window; aiSkill scales how well the opposition bats.
  const DIFFICULTY = [
    { id: 'easy', name: 'Easy', assist: 1.5, speed: 0.5, shotAssist: true },
    { id: 'medium', name: 'Medium', assist: 1.15, speed: 0.6, shotAssist: true },
    { id: 'hard', name: 'Hard', assist: 0.9, speed: 0.72, shotAssist: false },
  ];

  const SPONSORS = ['ZENITH', 'NOVA TEA', 'PEAK SPORTS', 'ORBIT MOBILE', 'KESTREL AIR', 'LUMEN BANK'];

  const api = { TEAMS, STADIUMS, DIFFICULTY, SPONSORS };
  if (typeof module !== 'undefined' && module.exports) module.exports = api;
  else root.CricketData = api;
})(typeof self !== 'undefined' ? self : this);
