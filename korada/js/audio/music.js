// The music of Kamoda. Original tunes written for this game, in the makams Hüseyni, Hicaz and Kürdi, played live on
// a plucked saz, a reed flute, a frame drum and two low drones. Long rests are part of it.
import { clamp } from '../core/util.js';

const SCALE = { huseyni: [0, 150, 300, 500, 700, 870, 1000], hicaz: [0, 105, 385, 500, 700, 800, 1000], kurdi: [0, 95, 300, 500, 700, 800, 1000] }; // cents above A
const SAZ = [['t_A2', 110], ['t_D3', 146.83], ['t_G3', 196], ['t_C4', 261.63], ['t_F4', 349.23], ['t_A4', 440], ['t_D5', 587.33]], REED = [['n_A3', 220], ['n_D4', 293.66], ['n_A4', 440]];
const _ = null; // a rest

// each phrase: [step of the scale (0 = A below middle C), length in beats, ornament]; ornaments: g grace note from above, t tremolo, s slide
const TUNE = [ // the island's own song, 9/8
  [[4, 2], [5, 1], [4, 1], [3, 2], [2, 3, 'g']], [[3, 2], [4, 2], [2, 2], [1, 3]], [[2, 2], [3, 1], [2, 1], [1, 2, 'g'], [0, 3]], [[1, 1], [2, 1], [1, 2], [-1, 2], [0, 3]],
  [[4, 2], [7, 2], [6, 1], [5, 1], [4, 3, 't']], [[5, 2], [6, 1], [5, 1], [4, 2, 'g'], [3, 3]], [[4, 2], [3, 2], [2, 1], [3, 1], [1, 3]], [[2, 1], [1, 1], [-1, 2], [1, 2, 'g'], [0, 3]],
];
const DUSK = [[[4, 3, 's'], [3, 1], [2, 2, 'g'], [3, 1], [2, 1]], [[1, 4, 't'], [_, 2], [0, 2]], [[1, 1], [2, 1], [3, 3, 'g'], [2, 1], [1, 2]], [[0, 6], [_, 2]], [[7, 3, 's'], [6, 1], [5, 2], [4, 2]], [[5, 1], [4, 1], [3, 2, 'g'], [4, 4]], [[3, 2], [2, 2], [1, 2, 'g'], [2, 1], [1, 1]], [[0, 6], [_, 2]]];
const NIGHT = [[[0, 5], [_, 4], [-3, 5], [_, 6]], [[2, 3, 's'], [1, 1], [0, 6], [_, 8]], [[4, 4], [3, 2, 'g'], [1, 5], [_, 7]], [[-3, 3], [-1, 1], [0, 7], [_, 6]], [[7, 4], [5, 2], [4, 6, 's'], [_, 8]]];
const BASS = { raid: [[0, _, 0, 0, _, 1, 0], [0, _, 0, 0, _, -2, -1], [0, _, 0, 3, _, 1, 0], [-3, _, -3, -2, _, -1, 0]], fin: [[0, _, 0, _, 0, _, 0, 1, 0], [-1, _, -1, _, -1, _, -1, 0, -1], [-2, _, -2, _, -2, _, -2, -1, -2], [-3, _, -3, _, -3, _, -1, _, -2]] };
const DRUM = { raid: 'D.TD.T.', raid2: 'D.TDKTK', fin: 'D.T.D.TKT', fin2: 'DKT.DKTKT', slow: 'D.....T.D...T...' };

export class Music {
  constructor(A) { this.A = A; this.c = A.ctx; this.G = A.G; this.mood = 'sus'; this.wait = 3; this.q = []; this.hold = 0; this.i = 0; this.part = 0; this.dr = { d_A: 0, d_D: 0 }; this.played = 0; this.at = 0; }
  want() { // the mood that fits what is happening
    const G = this.G, p = G.player, E = G.events; if (G.ending || G.title) return 'son'; if (p.dead) return 'olum'; if (E?.siege) return 'final'; if (E?.squad || G.ai.danger(p.pos, 30)) return 'tehlike'; if (G.wx.breath > 0.25) return 'dag'; if (G.camp.tune) return 'sus'; const h = G.wx.hour; if (h > 19.2 || h < 5) return 'gece'; if (h > 16.6) return 'aksam'; return 'gun';
  }
  update(dt) {
    const c = this.c, w = this.want(); this.hold -= dt; if (w !== this.mood && (this.hold <= 0 || w === 'tehlike' || w === 'final' || w === 'olum' || w === 'son')) { const fast = w === 'tehlike' || w === 'final' || w === 'olum' || w === 'son' || w === 'sus'; if (fast || (this.mood !== 'gun' && this.mood !== 'aksam' && this.mood !== 'gece') || !this.q.length) { if (fast || this.mood === 'tehlike' || this.mood === 'final') this.q.length = 0; this.mood = w; this.hold = w === 'tehlike' ? 9 : 3; this.i = 0; this.part = 0; this.wait = fast ? 0.05 : this.mood === 'gun' && !this.played ? 1.5 : 5 + Math.random() * 8; } }
    if (!this.q.length && this.mood !== 'sus') { this.wait -= dt; if (this.wait <= 0) this.write(); }
    const t = c.currentTime; while (this.q.length && this.q[0].t < t + 0.35) { const e = this.q.shift(); if (e.t < t - 0.2) continue; e.f(Math.max(t, e.t)); }
    const D = { gun: [0.16, 0], aksam: [0.3, 0.12], gece: [0.36, 0.2], tehlike: [0.5, 0], final: [0.55, 0.2], dag: [0.5, 0.3], olum: [0.4, 0], son: [0.4, 0.25], sus: [0, 0] }[this.mood]; const on = this.q.length || ['gece', 'dag', 'tehlike', 'final', 'son', 'olum'].includes(this.mood) ? 1 : 0; this.A.bed('d_A', D[0] * on, { to: this.A.mus, slow: 2.5, f: 1200 }); this.A.bed('d_D', D[1] * on, { to: this.A.mus, slow: 3.5, f: 1200 });
  }
  // ---- instruments
  freq(sc, d) { const o = Math.floor(d / 7); return 220 * 2 ** (SCALE[sc][d - o * 7] / 1200 + o); }
  voice(list, f, t, vel, o = {}) {
    let k = list[0]; for (const e of list) if (Math.abs(Math.log2(e[1] / f)) < Math.abs(Math.log2(k[1] / f))) k = e; const b = this.A.pick(k[0]); if (!b) return null; const c = this.c, s = c.createBufferSource(), g = c.createGain(), l = c.createBiquadFilter(), r = f / k[1]; s.buffer = b; s.start(t); s.playbackRate.setValueAtTime(r * (o.from || 1), t); if (o.from) s.playbackRate.linearRampToValueAtTime(r, t + 0.16); l.type = 'lowpass'; l.frequency.value = 900 + 6500 * vel; l.Q.value = 0.3; g.gain.setValueAtTime(o.att ? 0 : vel, t); if (o.att) g.gain.linearRampToValueAtTime(vel, t + o.att); if (o.len) { g.gain.setValueAtTime(vel, t + o.len); g.gain.setTargetAtTime(0, t + o.len, o.rel || 0.12); s.stop(t + o.len + (o.rel || 0.12) * 6); }
    s.connect(l); l.connect(g); let n = g; if (c.createStereoPanner) { const p = c.createStereoPanner(); p.pan.value = o.pan || 0; g.connect(p); n = p; } n.connect(this.A.mus); n.connect(this.A.mwet); s.onended = () => n.disconnect(); return s;
  }
  saz(f, t, v, len, orn) {
    const vv = v * (0.86 + Math.random() * 0.2); if (orn === 'g') { this.voice(SAZ, f * 2 ** (170 / 1200), t, vv * 0.6, { len: 0.055, rel: 0.02, pan: -0.16 }); this.voice(SAZ, f, t + 0.075, vv, { len, pan: -0.16 }); } else if (orn === 't') { const n = Math.max(2, Math.round(len / 0.125)); for (let i = 0; i < n; i++) this.voice(SAZ, f, t + i * (len / n) + Math.random() * 0.008, vv * (i ? 0.45 + 0.3 * (i / n) : 1), { len: len / n + 0.1, pan: -0.16 }); } else this.voice(SAZ, f, t, vv, { len, pan: -0.16, from: orn === 's' ? 2 ** (-180 / 1200) : 0 });
  }
  ney(f, t, v, len, orn) { this.voice(REED, f, t, v, { att: 0.09, len: Math.min(len, 2.7), rel: 0.22, pan: 0.22, from: orn === 's' ? 0.93 : orn === 'g' ? 1.06 : 0 }); }
  hit(k, t, v) { const b = this.A.pick(k === 'D' ? 'b_dum' : k === 'T' ? 'b_tek' : 'b_ka'); if (!b) return; const c = this.c, s = c.createBufferSource(), g = c.createGain(); s.buffer = b; s.playbackRate.value = 0.97 + Math.random() * 0.06; g.gain.value = v * (k === 'D' ? 1 : 0.7) * (0.85 + Math.random() * 0.25); s.connect(g); g.connect(this.A.mus); g.connect(this.A.mwet); s.onended = () => g.disconnect(); s.start(t); }
  add(t, f) { this.q.push({ t, f }); }
  // ---- writes the next stretch of music into the queue
  line(ph, sc, t, beat, o) { // one phrase; returns its end
    for (const [d, n, orn] of ph) { const len = n * beat; if (d !== _) { const f = this.freq(sc, d + (o.oct || 0) * 7), at = t + (o.loose ? Math.random() * o.loose : 0), v = o.v * (0.9 + Math.random() * 0.15); this.add(at, (T) => (o.reed ? this.ney(f, T, v, len * 0.96, orn) : this.saz(f, T, v, len * 1.25, orn))); if (o.deep && n >= 2 && Math.random() < o.deep) { const b = this.freq(sc, d < 1 ? -7 : d > 3 ? -3 : -7); this.add(at + 0.02, (T) => this.saz(b, T, v * 0.55, len * 1.6)); } } t += len; } return t;
  }
  beats(pat, t, beat, v) { [...pat].forEach((k, i) => { if (k !== '.') this.add(t + i * beat, (T) => this.hit(k, T, v)); }); return t + pat.length * beat; }
  low(row, sc, t, beat, v) { row.forEach((d, i) => { if (d !== _) this.add(t + i * beat, (T) => this.saz(this.freq(sc, d - 7), T, v * (i ? 0.75 : 1), beat * 1.5)); }); }
  write() {
    let t = this.c.currentTime + 0.15; const R = Math.random, m = this.mood; this.part++;
    if (m === 'gun') { const reed = R() < 0.35, slow = 0.34 + R() * 0.08, a = this.played ? Math.floor(R() * 4) * 2 : 0, n = this.played ? (R() < 0.5 ? 2 : 4) : 4; for (let i = 0; i < n; i++) { t = this.line(TUNE[(a + i) % 8], 'huseyni', t, slow, { v: reed ? 0.55 : 0.75, reed, deep: 0.6, loose: 0.02, oct: reed ? 0 : 0 }); t += i % 2 ? slow * 3 : 0; } this.wait = 26 + R() * 46; }
    else if (m === 'aksam') { const reed = this.part % 2 === 0, a = R() < 0.5 ? 0 : 4; for (let i = 0; i < 4; i++) t = this.line(DUSK[a + i], 'hicaz', t, 0.52, { v: reed ? 0.6 : 0.7, reed, deep: 0.7, loose: 0.03 }); this.wait = 12 + R() * 26; }
    else if (m === 'gece') { t = this.line(NIGHT[Math.floor(R() * NIGHT.length)], R() < 0.6 ? 'huseyni' : 'kurdi', t, 0.62, { v: 0.5, reed: R() < 0.4, deep: 0.35, loose: 0.05, oct: R() < 0.3 ? -1 : 0 }); this.wait = 10 + R() * 24; }
    else if (m === 'dag') { for (let i = 0; i < 4; i++) { this.add(t, (T) => this.hit('D', T, 0.8)); this.add(t + 0.9, (T) => this.hit('D', T, 0.45)); if (i % 2) this.add(t + 1.8, (T) => this.ney(this.freq('kurdi', [1, 0, 4, 1][this.part % 4]), T, 0.4, 2.6, 's')); t += 3.6; } this.wait = 0; }
    else if (m === 'tehlike') { const b = 0.19; for (let i = 0; i < 4; i++) { this.low(BASS.raid[i], 'kurdi', t, b, 0.8); this.beats(this.part > 1 && i > 1 ? DRUM.raid2 : DRUM.raid, t, b, 0.85); if (this.part > 1 && this.part % 3 !== 1) this.line([[[4, 3, 't'], [3, 2], [1, 2]], [[2, 2, 'g'], [1, 1], [0, 4]], [[4, 2], [5, 1], [4, 2], [3, 2]], [[1, 3, 't'], [0, 4]]][i], 'kurdi', t, b, { v: 0.62 }); t += 7 * b; } this.wait = 0; this.q.sort((x, y) => x.t - y.t); }
    else if (m === 'final') { const b = 0.165; for (let i = 0; i < 4; i++) { this.low(BASS.fin[i], 'huseyni', t, b, 0.85); this.beats(i % 2 ? DRUM.fin2 : DRUM.fin, t, b, 0.95); if (this.part % 2 === 0) this.line(TUNE[(this.part * 2 + i) % 8], 'huseyni', t, b, { v: 0.8 }); if (this.part % 4 === 3) this.line(TUNE[(i + 4) % 8], 'huseyni', t, b, { v: 0.55, reed: true }); t += 9 * b; } this.wait = 0; }
    else if (m === 'olum') { this.line([[2, 3, 's'], [1, 2], [-1, 2, 'g'], [0, 7]], 'kurdi', t, 0.6, { v: 0.6, reed: true }); this.wait = 14; }
    else if (m === 'son') { for (let i = 0; i < 8; i++) { const b = 0.36, e = this.line(TUNE[i], 'huseyni', t, b, { v: 0.62, reed: i < 4, deep: 0 }); if (i > 1) this.line(TUNE[i], 'huseyni', t, b, { v: 0.5, oct: i < 4 ? -1 : 0 }); this.low([0, _, _, _, 4, _, 7, _, 4], 'huseyni', t, b, 0.5); this.beats(i > 3 ? 'D.T.K.TKT' : 'D...K.T..', t, b, 0.42); t = e; } this.wait = 1; }
    else this.wait = 5; this.q.sort((x, y) => x.t - y.t); this.played++; void clamp;
  }
}
