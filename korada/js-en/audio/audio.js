// Sound: loads the two packs in snd/, plays hits with distance and direction, keeps the ambience of the place running and feeds the music.
import { Music } from './music.js';
import { clamp, smooth } from '../core/util.js';
import { loadPack } from '../core/pack.js';
import { VOLCANO } from '../world/island.js';

// how far away (in metres) a sound has lost half of its loudness
const REACH = { mavzer: 95, tabanca: 70, zimba: 80, cifte: 90, tarama: 92, patla: 130, ulu: 120, boru: 110, dudu: 600, kukre: 42, havla: 26, geyik: 45, mele: 34, bagir: 30, marti: 60, baykus: 45, devril: 38, agacdus: 26, balta: 26, kazma: 28, yikodun: 30, yiktas: 34, yikdemir: 34, zeplin: 85, motor: 26, kamyon_: 24, otojir_: 60, korna: 60, islik: 60, homur: 14, telsizses: 16, l_ates: 6, l_buhar: 16, l_dere: 9, dalga: 24, sek: 9, vizilti: 4 };
const PLAIN = new Set(['gorev', 'ogren', 'bitti', 'boru', 'dudu', 'telsizses', 'gurleme', 'patlama_dag', 'baykus', 'olmaz']); // played at their own pitch every time
const STEP = { tahta: 's_tahta', metal: 's_metal', tas: 's_tas', sand: 's_sand', grass: 's_grass', leaves: 's_leaves', dirt: 's_dirt', ash: 's_ash', rock: 's_rock', water: 's_water' };
const TALK = { ulu: 'Wolf howling', kukre: 'Bear roaring', havla: 'Wolf growling', bagir: 'A man shouting', boru: 'War horn', dudu: 'Ship\'s whistle', gurleme: 'The mountain rumbles', patlama_dag: 'The mountain erupts', islik: 'A stone falls from the sky', telsizses: 'Radio static', patla: 'Explosion', mavzer: 'Rifle shot', cifte: 'Shotgun blast', tabanca: 'Pistol shot', zimba: 'Gunshot', tarama: 'Gunshot', devril: 'A tree comes down', yikodun: 'Wood breaking', yiktas: 'Stone wall collapsing' };
const R = Math.random;

export class Audio {
  constructor(G) {
    this.G = G; this.raw = {}; this.per = {}; this.bufs = new Map(); this.last = {}; this.when = {}; this.live = 0; this.log = []; this.keep = new Map(); this.beds = {}; this.t = 0; this.slow = 0; this.shore = null; this.foot = 1; this.inn = 0; this.wave = 1; this.gull = 9; this.owl = 20; this.beat = 0; this.trees = 0;
    const go = () => this.wake(); for (const e of ['pointerdown', 'keydown', 'touchend']) addEventListener(e, go, { passive: true });
    document.addEventListener('visibilitychange', () => { if (this.ctx) document.hidden ? this.ctx.suspend() : this.ctx.resume(); });
  }
  async fetch() { // after the first picture, so that sound never delays the start
    if (this.asked) return; this.asked = true;
    for (const f of ['effects', 'music']) try { const p = await loadPack(new URL(`../../snd/${f}.png`, import.meta.url)); for (const [k, l] of Object.entries(p.head.clips)) this.raw[k] = l.map((q) => p.get(q)); Object.assign(this.per, p.head.loops); this.have = f; if (this.ctx) this.warm(); } catch (e) { console.warn('sound could not be loaded', f, e?.message); }
  }
  wake() { // browsers allow sound only after a key or a click
    if (this.ctx) { if (this.ctx.state === 'suspended' && !document.hidden) this.ctx.resume(); return; }
    const C = window.AudioContext || window.webkitAudioContext; if (!C) return; let c; try { c = this.ctx = new C({ latencyHint: 'interactive' }); } catch { return; }
    this.build(c); this.warm();
  }
  build(c) {
    const g = (v, to) => { const n = c.createGain(); n.gain.value = v; if (to) n.connect(to); return n; }; const comp = this.comp = c.createDynamicsCompressor(); comp.threshold.value = -13; comp.ratio.value = 5; comp.attack.value = 0.004; comp.release.value = 0.22; const end = this.end = g(0.72, c.destination); comp.connect(end);
    this.master = g(0, comp); this.world = c.createBiquadFilter(); this.world.type = 'lowpass'; this.world.frequency.value = 20000; this.world.Q.value = 0.3; this.world.connect(this.master); this.sfx = g(1, this.world); this.amb = g(1, this.world); this.mus = g(1, this.master); this.hands = g(1, this.master);
    const n = Math.floor(c.sampleRate * 2.4), ir = c.createBuffer(2, n, c.sampleRate); for (let k = 0; k < 2; k++) { const d = ir.getChannelData(k); let v = 0; for (let i = 0; i < n; i++) { const t = i / c.sampleRate, a = 0.12 + 0.5 * Math.exp(-t * 3); v += (R() * 2 - 1 - v) * a; d[i] = v * Math.exp(-t * 3.1) * Math.min(1, t * 90); } }
    this.rev = c.createConvolver(); this.rev.buffer = ir; this.wet = g(0.08, this.rev); this.rev.connect(this.world); this.sfx.connect(this.wet); this.mwet = g(0.35, null); const r2 = c.createConvolver(); r2.buffer = ir; this.mwet.connect(r2); r2.connect(this.mus); this.levels(true); this.music = new Music(this);
  }
  levels(now) { if (!this.ctx) return; const S = this.G.settings, t = this.ctx.currentTime, set = (n, v) => (now ? (n.gain.value = v) : n.gain.setTargetAtTime(v, t, 0.05)); this.master.gain.cancelScheduledValues(t); this.master.gain.setTargetAtTime(S.master ** 1.5 * 1.5, t, now ? 0.5 : 0.05); set(this.sfx, S.sfx); set(this.amb, S.sfx); set(this.hands, S.sfx); set(this.mus, S.music ** 1.4 * 1.1); }
  warm() { for (const k in this.raw) this.get(k); }
  get(k) { // decoded clips of one name; starts decoding on first use
    let b = this.bufs.get(k); if (b) return b; if (k === 'tarama') return this.rifle(); const l = this.raw[k]; if (!l || !this.ctx) return null; b = []; this.bufs.set(k, b);
    for (const s of l) this.ctx.decodeAudioData(s.buffer, (a) => b.push(a), () => {}); this.raw[k] = null; delete this.raw[k]; return b;
  }
  rifle() { // the automatic rifle: the long rifle's crack cut short over the bark of the small gun
    const c = this.ctx, a = this.get('mavzer'), z = this.get('zimba'); if (!c || !a || !z || a.length < 3 || z.length < 3) return null; const sr = c.sampleRate, n = Math.floor(sr * 0.62), at = (s, x) => { const i = x | 0; return i + 1 < s.length ? s[i] + (s[i + 1] - s[i]) * (x - i) : 0; }, out = [];
    for (let v = 0; v < 3; v++) { const b = c.createBuffer(1, n, sr), d = b.getChannelData(0), A = a[v].getChannelData(0), Z = z[v].getChannelData(0), ra = 1.14 + v * 0.03, rz = 0.82 + v * 0.02; for (let i = 0; i < n; i++) { const t = i / sr; d[i] = Math.tanh((at(A, i * ra) * (0.22 + 0.78 * Math.exp(-t / 0.08)) * 0.95 + at(Z, i * rz) * 0.75) * 1.2) * 0.8 * Math.min(1, (0.62 - t) * 12); } out.push(b); } this.bufs.set('tarama', out); return out;
  }
  pick(k) { const b = this.get(k); if (!b?.length) return null; let i = Math.floor(R() * b.length); if (b.length > 1 && i === this.last[k]) i = (i + 1) % b.length; this.last[k] = i; return b[i]; }
  place(p, reach) { // loudness, side and dullness for a sound at p
    const c = this.G.cam, e = c.matrixWorld.elements, dx = p[0] - c.position.x, dy = p[1] - c.position.y, dz = p[2] - c.position.z, d = Math.hypot(dx, dy, dz), side = d > 0.05 ? (dx * e[0] + dy * e[1] + dz * e[2]) / d : 0, back = d > 0.05 ? (dx * e[8] + dy * e[9] + dz * e[10]) / d : 0; let f = 19000 * Math.exp(-d / (reach * 3.2)) + 260; if (back > 0) f *= 1 - 0.45 * back * clamp(d / 3); if (this.inn && d > 5) f = Math.min(f, 1500);
    return { d, g: 1 / (1 + (d / reach) ** 2) * (this.inn && d > 5 ? 0.6 : 1), pan: side * clamp(d / 2.5) * 0.85, f };
  }
  play(k, pos = null, vol = 1, rate = 1) {
    this.log.push(k); if (this.log.length > 60) this.log.shift(); const c = this.ctx; if (TALK[k] && this.G.settings.subtitles) this.caption(k, pos); if (!c || c.state !== 'running' || this.live > 34) return; const t = c.currentTime; if (t - (this.when[k] ?? -9) < 0.035) return; const b = this.pick(k); if (!b) return;
    const at = pos && (pos.length ? pos : [pos.x, pos.y, pos.z]), P = at ? this.place(at, REACH[k] || 16) : null, g0 = vol * (P ? P.g : 1); if (g0 < 0.004) return; this.when[k] = t;
    const s = c.createBufferSource(), g = c.createGain(); s.buffer = b; s.playbackRate.value = rate * (PLAIN.has(k) ? 1 : 0.955 + R() * 0.09); g.gain.value = Math.min(1.6, g0); let n = s; if (P && P.f < 15000) { const f = c.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = P.f; f.Q.value = 0.2; n.connect(f); n = f; } n.connect(g); n = g; if (P && Math.abs(P.pan) > 0.04 && c.createStereoPanner) { const p = c.createStereoPanner(); p.pan.value = clamp(P.pan, -1, 1); n.connect(p); n = p; } n.connect(P ? this.sfx : this.hands);
    this.live++; s.onended = () => { this.live--; g.disconnect(); }; s.start(P && P.d > 45 ? t + Math.min(2.4, P.d / 343) : 0); return s;
  }
  tread(kind, pos, vol = 1) { this.play(STEP[kind] || 's_dirt', pos, vol); } // the step of somebody else
  step(kind, vol = 1) { const k = STEP[kind] || 's_dirt', c = this.ctx; if (!c || c.state !== 'running') return; const b = this.pick(k); if (!b) return; const s = c.createBufferSource(), g = c.createGain(); s.buffer = b; s.playbackRate.value = 0.93 + R() * 0.14; g.gain.value = 0.85 * vol * (0.85 + R() * 0.3); this.foot = -this.foot; let n = g; s.connect(g); if (c.createStereoPanner) { const p = c.createStereoPanner(); p.pan.value = 0.09 * this.foot; g.connect(p); n = p; } n.connect(this.sfx); s.onended = () => n.disconnect(); s.start(); }
  caption(k, pos) { const c = this.G.cam.position, d = pos ? Math.hypot(pos[0] - c.x, pos[2] - c.z) : 0; if (d > (REACH[k] || 16) * 3.2 || (d < 1.5 && pos && k !== 'devril')) return; const now = this.G.time; if (now - (this.when['#' + k] ?? -99) < 9) return; this.when['#' + k] = now; this.G.ui?.caption?.(TALK[k] + (d > 18 ? ', far away' : ''), pos); }

  // ---- loops: started when asked for, faded out as soon as nobody asks any more
  loop(k, pos, vol = 1) { if (!pos) { const l = this.keep.get(k); if (l) l.want = 0; return; } let l = this.keep.get(k); if (!l) this.keep.set(k, (l = { bed: null })); l.pos = pos; l.vol = vol; l.want = 1; l.seen = this.t; }
  bed(k, vol, o = {}) { // keeps one endless sound at the wanted loudness
    let b = this.beds[k]; const c = this.ctx; if (!b) { if (vol < 0.004) return; const a = this.pick(k); if (!a) return; const s = c.createBufferSource(), g = c.createGain(), f = c.createBiquadFilter(), p = c.createStereoPanner ? c.createStereoPanner() : null; s.buffer = a; s.loop = true; const L = this.per[k] || a.duration - 0.4; s.loopStart = 0.12; s.loopEnd = 0.12 + L; f.type = 'lowpass'; f.frequency.value = 18000; f.Q.value = 0.2; g.gain.value = 0; s.connect(f); f.connect(g); if (p) { g.connect(p); p.connect(o.to || this.amb); } else g.connect(o.to || this.amb); s.start(0, 0.12 + R() * L); b = this.beds[k] = { s, g, f, p, z: 0 }; }
    const t = c.currentTime, w = o.slow ?? 0.5; b.g.gain.setTargetAtTime(vol, t, w); b.f.frequency.setTargetAtTime(clamp(o.f ?? 18000, 80, 19000), t, w); if (b.p) b.p.pan.setTargetAtTime(clamp(o.pan ?? 0, -1, 1), t, 0.15); if (o.rate) b.s.playbackRate.setTargetAtTime(o.rate, t, w);
    if (vol < 0.004) { b.z += 0.1; if (b.z > 4) { b.s.stop(); b.g.disconnect(); delete this.beds[k]; } } else b.z = 0;
  }
  bedAt(k, pos, vol, o = {}) { if (!pos) { if (this.beds[k]) this.bed(k, 0, o); return; } const P = this.place(pos, REACH[k] || 16); this.bed(k, vol * P.g, { ...o, f: P.f, pan: P.pan, slow: o.slow ?? 0.15 }); }

  // ---- once per frame
  update(dt) {
    const G = this.G; if (G.ready && !this.asked) this.fetch(); const c = this.ctx; if (!c || c.state !== 'running' || !G.ready || !this.have) return; this.t += dt; if (G.paused && !this.hush) { this.hush = true; this.world.frequency.setTargetAtTime(700, c.currentTime, 0.1); this.amb.gain.setTargetAtTime(G.settings.sfx * 0.4, c.currentTime, 0.2); } if (!G.paused && this.hush) { this.hush = false; this.amb.gain.setTargetAtTime(G.settings.sfx, c.currentTime, 0.2); }
    this.music.update(dt); if (G.paused || (this.slow -= dt) > 0) return; this.slow = 0.1; const p = G.cam.position; if ((this.scan = (this.scan || 0) - 0.1) <= 0) { this.scan = 0.6; this.survey(p); } this.ambience(p);
  }
  survey(p) { // what lies around: shore, stream, fire, trees, a roof
    const G = this.G, I = G.isl; let sh = null, sd = 1e9; for (const r of [6, 14, 30, 60, 110]) { for (let a = 0; a < 12; a++) { const x = p.x + Math.cos(a * 0.5236) * r, z = p.z + Math.sin(a * 0.5236) * r; if (I.height(x, z) < -0.2 && r < sd) { sd = r; sh = [x, 0.2, z]; } } if (sh) break; } if (I.height(p.x, p.z) < -0.4) { sd = 2; sh = [p.x, 0, p.z]; } this.shore = sh; this.shoreD = sd;
    let st = null, bd = 34 * 34; for (const s of I.streams) for (const q of s) { const d = (q[0] - p.x) ** 2 + (q[2] - p.z) ** 2; if (d < bd) { bd = d; st = q; } } this.stream = st && [st[0], st[1], st[2]];
    let fi = null, fd = 26; const see = (x, y, z) => { const d = Math.hypot(x - p.x, y - p.y, z - p.z); if (d < fd) { fd = d; fi = [x, y + 0.2, z]; } }; for (const D of G.deploy.list) if (D.lit) see(D.x, D.y, D.z); for (const f of G.sites.fires) if (f.l) see(f.x, f.y, f.z); this.fire = fi;
    let v = null, vd = 60; for (const q of G.sites.vents) { const d = Math.hypot(q.x - p.x, q.z - p.z); if (d < vd) { vd = d; v = [q.x, q.y, q.z]; } } this.vent = v; const k = I.groundKind(p.x, p.z); this.trees += ((k === 'leaves' ? 1 : k === 'grass' ? 0.55 : k === 'dirt' ? 0.35 : 0) - this.trees) * 0.35; const q = G.player.pos; this.inn = G.shelter(q) || (G.sites.inside?.(q) ?? 0); this.deep = I.height(p.x, p.z) - p.y > 3 ? 1 : 0;
  }
  ambience(p) {
    const G = this.G, c = this.ctx, t = c.currentTime, pl = G.player, wx = G.wx, night = wx.night, inn = this.inn || this.deep, under = p.y < G.isl.water(p.x, p.z) - 0.03, up = smooth(20, 170, p.y), shoreK = this.shore ? 1 / (1 + (this.shoreD / 26) ** 2) : 0;
    this.world.frequency.setTargetAtTime(under ? 420 : pl.dead ? 900 : pl.hp < 20 ? 3200 : 20000, t, under ? 0.05 : 0.4); this.wet.gain.setTargetAtTime(this.deep ? 0.55 : inn ? 0.3 : 0.07, t, 0.3);
    this.bed('l_ruzgar', (0.16 + 0.34 * up + 0.22 * wx.wind + 0.1 * shoreK) * (inn ? 0.22 : 1), { slow: 1.2, f: inn ? 500 : 900 + 2600 * up + 1500 * wx.wind, rate: 0.9 + 0.25 * up });
    const day = clamp((wx.hour - 5) * 1.4) * clamp((19 - wx.hour) * 1.2); this.bed('l_kus', 0.75 * day * this.trees * (1 - up) * (inn ? 0.3 : 1), { slow: 1.5, f: inn ? 2200 : 9000 }); this.bed('l_circir', 0.8 * night * clamp(this.trees * 1.4) * (1 - up) * (inn ? 0.35 : 1), { slow: 1.5, f: inn ? 2600 : 12000 });
    const vol = Math.hypot(p.x - VOLCANO.x, p.z - VOLCANO.z); this.bed('l_krater', 0.9 * smooth(330, 90, vol) + 0.5 * wx.breath, { slow: 1 }); this.bedAt('l_buhar', this.vent, 0.8); this.bedAt('l_dere', this.stream, 0.9); this.bedAt('l_ates', this.fire, 1.1, {}); if (G.torchOn && !this.fire) this.bed('l_ates', 0.16, { f: 5000, slow: 0.3 });
    for (const [k, l] of this.keep) { const on = l.want && this.t - l.seen < 0.6; this.bedAt(k, l.pos, on ? l.vol : 0, { slow: on ? 0.2 : 0.8 }); if (!on && !this.beds[k]) this.keep.delete(k); }
    if (this.shore && (this.wave -= 0.1) <= 0) { this.wave = 1.5 + R() * 2.4; const a = R() * 6.28, r = 3 + R() * 9; this.play('dalga', [this.shore[0] + Math.cos(a) * r, 0.2, this.shore[2] + Math.sin(a) * r], 0.75 + R() * 0.35, 0.85 + R() * 0.3); }
    if (this.shoreD < 70 && day > 0.4 && (this.gull -= 0.1) <= 0) { this.gull = 9 + R() * 26; const a = R() * 6.28; this.play('marti', [p.x + Math.cos(a) * 45, p.y + 18, p.z + Math.sin(a) * 45], 0.4 + R() * 0.4, 0.9 + R() * 0.2); }
    if (night > 0.7 && this.trees > 0.3 && (this.owl -= 0.1) <= 0) { this.owl = 25 + R() * 55; const a = R() * 6.28; this.play('baykus', [p.x + Math.cos(a) * 38, p.y + 9, p.z + Math.sin(a) * 38], 0.8, 0.92 + R() * 0.12); }
    if (pl.hp < 25 && !pl.dead && (this.beat -= 0.1) <= 0) { this.beat = 0.75 + pl.hp * 0.012; this.play('b_dum', null, 0.42, 0.62); setTimeout(() => this.play('b_ka', null, 0.3, 0.42), 230); }
  }
}
