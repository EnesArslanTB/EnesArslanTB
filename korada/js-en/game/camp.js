// Life in the travellers' camp by the coast road: three people with a day of their own, barter, peace for everyone, goats in a pen and an old gramophone.
import { mkCyl } from '../world/physics.js';
import { SPOTS } from '../world/camp.js';
import { ITEMS } from './items.js';
import { PLACES } from './quests.js';
import { T } from '../gfx/fx.js';
import { TAU, clamp, damp, dampAngle, rng, wrapAngle } from '../core/util.js';

const R = Math.random, K = 'kor', IN = 26, EDGE = 33; // IN: no weapons and no harm; EDGE: enemies and beasts turn round here
// deals: [what they want, how many, what they give, how many, how often a day]; rare: two of these a day; wish: what they need most today, paid well
const TRADERS = {
  a: {
    name: 'Granny Zehra', job: 'Food, remedies, wool', type: 'gezgin_a', like: 'raider_a',
    deals: [['odun', 120, 'konserve', 3, 4], ['lif', 80, 'bez', 5, 6], ['mantar', 10, 'sargi', 2, 3], [K, 4, 'ilkyardim', 1, 2], [K, 3, 'matara', 1, 1], [K, 2, 'tohum', 6, 3], ['et', 8, K, 3, 3], ['balik', 8, K, 3, 3], ['deri', 20, K, 3, 3]],
    rare: [[K, 7, 'posu', 1, 1], [K, 14, 'kepenek', 1, 1], [K, 6, 'dolak', 1, 1], [K, 6, 'yatak', 1, 1], [K, 5, 'ekim', 1, 1]],
    wish: [['mersin', 24, 3], ['balik_cig', 6, 4], ['et_cig', 10, 5], ['lif', 160, 4], ['yag', 18, 4], ['kokpis', 8, 4], ['deri', 24, 6]],
    first: 'Welcome. No weapons are drawn here, and nobody is sent away hungry.',
    talk: ['Hides, meat, fish: bring what you have, I pay what it is worth.', 'Don\'t spend the night outside. There is a free mattress in the tent, lie down.', 'Wolves fear fire. Keep your torch in hand after dark.', 'Wild roots grow at the foot of fiber plants. Roast them on the embers, they fill you up.', 'Ember stones keep my hands warm. That is old age for you, and why I collect them.', 'No cold gets through a felt cloak. Heavy, but worth it.'],
    bye: ['May it serve you well.', 'Use it in good health.', 'May it bring you plenty.', 'Bless your hands.'],
  },
  b: {
    name: 'Kadir the Smith', job: 'Tools, weapons, ammo', type: 'gezgin_b', like: 'raider_c',
    deals: [['demir', 40, 'm9', 12, 5], [K, 3, 'fisek', 8, 4], [K, 4, 'mtufek', 10, 4], ['odun', 60, 'ok', 14, 5], [K, 5, 'bomba', 1, 2], ['demir', 100, K, 4, 3], ['celik', 40, K, 5, 2], ['barut', 60, K, 3, 2]],
    rare: [[K, 9, 'balta', 1, 1], [K, 9, 'kazma', 1, 1], [K, 8, 'pala', 1, 1], [K, 18, 'tabanca', 1, 1], [K, 24, 'cifte', 1, 1], [K, 36, 'mavzer', 1, 1], [K, 48, 'tarama', 1, 1], [K, 16, 'arbalet', 1, 1], [K, 28, 'zirh', 1, 1]],
    wish: [['komur', 120, 4], ['demirc', 120, 5], ['kukurt', 100, 4], ['yaycelik', 3, 5], ['boru', 4, 5], ['demir', 90, 6], ['kemik', 20, 3]],
    first: 'Welcome to my anvil. If you have iron, we can talk.',
    talk: ['An Ashman chief wears the key around the neck. Find the chief before you break the door.', 'The guards at the plant wear armor. Forget buckshot, take a rifle.', 'Three powder kegs for a stone door, five for an iron one. Plan for that.', 'Throw spare guns into a breaker machine and build new ones from the parts.', 'Ember stones must be gathered before they cool. When the mountain growls, grab your pick and run.', 'Log walls stop a wolf, not an Ashman. Move up to stone.'],
    bye: ['You will get the feel of it.', 'Solid work, don\'t you worry.', 'Keep it dry.', 'A fair price.'],
  },
  c: {
    name: 'Selim', job: 'Vehicle parts, fuel, news', type: 'gezgin_c', like: 'raider_b',
    deals: [['demir', 60, 'disli', 2, 4], ['demir', 70, 'boru', 2, 3], [K, 4, 'yaycelik', 2, 2], [K, 2, 'gaz', 2, 5], [K, 5, 'sayfa', 1, 2], [K, 3, 'haber', 1, 1], ['sayfa', 2, K, 8, 2], ['yag', 12, K, 2, 3]],
    rare: [[K, 9, 'durbun', 1, 1], [K, 7, 'fener', 1, 1], [K, 8, 'maske', 1, 1], [K, 6, 'isaret', 1, 1], ['halat', 4, 'zipkin', 1, 1]],
    wish: [['disli', 4, 5], ['halat', 4, 4], ['gaz', 3, 4], ['yag', 20, 5], ['bez', 16, 4], ['konserve', 4, 5]],
    first: 'Is the road clear? You are lucky if you met no Ashmen.',
    talk: ['Some trucks by the road have a toolbox beside them. Find iron, gears, pipe and grease, and they run.', 'Don\'t drive up to the highland without a full tank. There is no kerosene up there.', 'The north road is steep. Keep the handbrake ready on the way down.', 'The crater is full of gas. Nobody who went in without a mask came back.', 'They say the lighthouse lens is in the observatory, under the dome.', 'Stay away from places with black flags. Or arm yourself well.'],
    bye: ['Safe travels.', 'That will come in handy.', 'Come by again.', 'Done deal.'],
  },
};
const WAY = { // from every place out into the open yard, so that nobody walks through a table
  a: [[-8.93, -1.35], [-7.2, -0.8]], a2: [[-1.95, 0.1]], b: [[8.96, -4.35], [7.6, -4.2], [6.1, -2.5]], b1: [[6.05, -4.9], [5.7, -3.0]], b2: [[2.6, 1.9]], c: [[4.6, 5.8]], c2: [[2.7, 0.7]],
};
const step = (n) => (n >= 50 ? Math.round(n / 5) * 5 : Math.max(1, Math.round(n)));

class Person {
  constructor(C, k) { this.C = C; this.k = k; this.T = TRADERS[k]; this.pos = [0, 0, 0]; this.yaw = 0; this.at = null; this.path = null; this.wait = 4 + R() * 9; this.turn = 30 + R() * 30; this.hit = 1; this.use = C.G.use.add({ x: 0, y: -99, z: 0, r: 0.62, off: true, name: this.T.name, info: this.T.job, hint: 'Trade', act: () => C.G.ui.show(C.G.ui.trade, this) }); }
  spot() { // where one belongs at this hour
    const h = this.C.G.wx.hour, eve = h > 20.1 || h < 5.9; if (eve) return this.k + '2'; if (this.k === 'b') return this.work ? 'b1' : 'b'; return this.k;
  }
  put(s) { const C = this.C, q = SPOTS[s]; this.path = null; this.at = s; this.pos[0] = C.x + q[0]; this.pos[2] = C.z + q[1]; this.pos[1] = C.ground(this.pos[0], this.pos[2]); this.yaw = q[2]; this.settle(); }
  settle() { const G = this.C.G, p = this.pos, sit = this.at.endsWith('2'); if (this.col) G.phys.remove(this.col); this.col = G.phys.add(mkCyl(p[0], p[1], p[2], sit ? 0.36 : 0.3, sit ? 1.1 : 1.75, { mat: 'flesh', site: 'kervan' })); this.use.off = false; this.use.x = p[0]; this.use.y = p[1] + (sit ? 0.75 : 1.35); this.use.z = p[2]; G.use.moved(this.use); this.clip(); }
  clip() { const a = this.a; if (!a) return; const s = this.path ? 'walk' : this.at.endsWith('2') ? 'sit-ground-idle' : this.k === 'b' ? 'idle-a' : 'idle-subtle'; a.play(s, { fade: 0.35, speed: s === 'walk' ? 0.9 : 0.85 + this.k.charCodeAt(0) * 0.0005 }); this.C.G.hold(a, this.at === 'b1' && !this.path ? 'cekic' : null); }
  show() { const G = this.C.G, T = this.T; if (this.a) return; const a = this.a = G.chars.spawn(G.chars.types[T.type] ? T.type : T.like); a.pos = this.pos; a.yaw = this.yaw; this.put(this.spot()); }
  hide() { const G = this.C.G; if (!this.a) return; G.hold(this.a, null); G.chars.remove(this.a); this.a = null; if (this.col) { G.phys.remove(this.col); this.col = null; } this.use.off = true; this.path = null; }
  go(s) { const C = this.C, w = (q) => [C.x + q[0], C.z + q[1]]; this.path = [...(WAY[this.at] || []), ...[...(WAY[s] || [])].reverse(), SPOTS[s]].map(w); this.at = s; if (this.col) { C.G.phys.remove(this.col); this.col = null; } this.a.stopAct(); this.clip(); }
  update(dt) {
    const C = this.C, G = C.G, a = this.a, P = G.player, p = this.pos, dx = P.pos[0] - p[0], dz = P.pos[2] - p[2], d = this.d = Math.hypot(dx, dz), busy = G.ui.panel === G.ui.trade && G.ui.trade.p === this, sit = this.at.endsWith('2');
    if (!busy) { this.turn -= dt; if (this.k === 'b' && this.turn < 0 && d > 4) { this.turn = this.work ? 45 + R() * 40 : 60 + R() * 50; this.work = !this.work; } const s = this.spot(); if (s !== this.at) { if (d > 95 || G.jump || Math.abs(G.wx.hour - (this.h ?? G.wx.hour)) > 0.4) this.put(s); else if (!this.path || this.goal !== s) { this.goal = s; this.go(s); } } } this.h = G.wx.hour;
    if (this.path) { // on the way from one place to the other
      const q = this.path[0], x = q[0] - p[0], z = q[1] - p[2], l = Math.hypot(x, z), v = d < 0.75 ? 0 : 1.05; if (l < 0.12 + v * dt) { this.path.shift(); if (!this.path.length) { this.path = null; p[0] = q[0]; p[2] = q[1]; this.settle(); } } else { this.yaw = dampAngle(this.yaw, Math.atan2(x, z), 6, dt); p[0] += (x / l) * v * dt; p[2] += (z / l) * v * dt; p[1] = damp(p[1], C.ground(p[0], p[2]), 12, dt); } this.use.x = p[0]; this.use.y = p[1] + 1.35; this.use.z = p[2]; G.use.moved(this.use);
    } else { const home = SPOTS[this.at][2], to = Math.atan2(dx, dz), near = busy || d < 5.5, w = near && !sit ? home + clamp(wrapAngle(to - home), -0.6, 0.6) : home; this.yaw = dampAngle(this.yaw, w, 3.2, dt); if (this.at === 'b1') this.forge(dt, near); else if (!sit && !busy && (this.wait -= dt) < 0) { this.wait = 9 + R() * 16; if (R() < 0.6) a.act('interact', { speed: 0.7, fade: 0.3 }); } }
    const see = d < 11 && !this.path, ly = see ? clamp(wrapAngle(Math.atan2(dx, dz) - this.yaw), -1.05, 1.05) : 0, lp = see ? clamp(Math.atan2(P.eyePos[1] - (p[1] + (sit ? 0.95 : 1.6)), Math.max(0.6, d)), -0.4, 0.45) : 0; a.lookYaw = damp(a.lookYaw, ly, 4, dt); a.lookPitch = damp(a.lookPitch, lp, 4, dt); a.pos = p; a.yaw = this.yaw;
  }
  forge(dt, near) { // hammer on the anvil; he stops when somebody comes to talk
    const G = this.C.G, a = this.a; if (near) { if (a.over) a.stopAct(); this.hit = 0.6; return; } if (!a.over) a.act('hammering', { loop: true, speed: 1, fade: 0.3 }); if ((this.hit -= dt) < 0) { this.hit = 0.94; const p = [this.C.x + 6.95, this.C.y + 0.82, this.C.z - 4.87]; if (this.d < 60) { G.audio.play('demir', p, 0.5, 1.15 + R() * 0.12); if (this.d < 30) for (let i = 0; i < 4; i++) G.fx.add([...p], [(R() - 0.5) * 2.4, 0.8 + R() * 1.6, (R() - 0.5) * 2.4], { t: T.spark, s: 0.012, l: 0.35, c: [5, 2.2, 0.6], grav: 9 }); } }
  }
}

export class Camp {
  constructor(G) {
    const p = G.isl.pos.kervan; this.G = G; this.x = p[0]; this.z = p[2]; this.y = p[1]; this.day = -1; this.used = {}; this.met = new Set(); this.known = new Set(); this.on = false; this.t = 0; this.goats = []; this.play = true; this.people = ['a', 'b', 'c'].map((k) => new Person(this, k)); this.told = -99; const B = SPOTS.bed, S = SPOTS.gram;
    G.use.add({ x: this.x + B[0], y: this.ground(this.x + B[0], this.z + B[1]) + 0.45, z: this.z + B[1], r: 0.8, name: 'Guest mattress', info: 'Rest here to pass the night', hint: 'Sleep', act: () => G.sleepIn({ x: this.x + B[0] + 1, y: this.y, z: this.z + B[1] + 1.4, lie: [this.x + B[0], this.y + 0.15, this.z + B[1], 0] }) });
    G.use.add({ x: this.x + S[0], y: this.y + 0.75, z: this.z + S[1], r: 0.4, name: 'Gramophone', hint: () => (this.play ? 'Stop' : 'Wind up and play'), act: () => { this.play = !this.play; G.audio.play(this.play ? 'mekanizma' : 'tik', [this.x + S[0], this.y + 0.7, this.z + S[1]], 0.4, 1.4); } });
  }
  ground(x, z) { return this.G.phys.support(x, z, this.G.isl.height(x, z) + 0.4, 0, 0.4).y; }
  dist(p) { return Math.hypot(p[0] - this.x, p[2] - this.z); }
  inside(p) { return this.dist(p) < IN; }
  edge(p) { return this.dist(p) < EDGE; }
  between(p, t) { // is the camp in the way from p to t?
    const x = p[0] - this.x, z = p[2] - this.z; if (x * x + z * z > (EDGE + 9) ** 2) return false; const dx = t.x - p[0], dz = t.z - p[2], l = dx * dx + dz * dz || 1, u = clamp(-(x * dx + z * dz) / l); return u > 0 && Math.hypot(x + dx * u, z + dz * u) < EDGE + 0.5;
  }
  round(p, t) { const x = p[0] - this.x, z = p[2] - this.z, b = Math.atan2(x, z), s = wrapAngle(Math.atan2(t.x - this.x, t.z - this.z) - b) < 0 ? -1 : 1; return b + s * (Math.PI / 2 + clamp((Math.hypot(x, z) - EDGE - 3) / 7, -0.7, 0.35)); } // which way leads around it
  // ---- what the hands may do here: weapons and tools go over the shoulder by themselves
  calm(it) { const G = this.G; if (!this.inside(G.player.pos)) { this.arms = false; return false; } const h = it?.held; if (h !== 'gun' && h !== 'bow' && h !== 'throw' && h !== 'tool') return false; if (!this.arms && G.time - this.told > 20) { this.told = G.time; G.ui.toast('No weapons in the camp, you slung yours over your shoulder'); } this.arms = true; return true; }
  // ---- barter
  today() { const d = this.G.wx.day; if (d !== this.day) { this.day = d; this.used = {}; } return d; }
  offers(k) {
    const d = this.today(), T0 = TRADERS[k], r = rng(d * 977 + k.charCodeAt(0) * 131 + 7), o = [], add = (id, q, x = {}) => { const f = q[1] >= 6 ? 0.88 + r() * 0.26 : 1; o.push({ id, k, give: q[0], a: step(q[1] * f), get: q[2], b: q[3], left: q[4] - (this.used[k + id] || 0), ...x }); }; const w = T0.wish[Math.floor(r() * T0.wish.length)]; add('w', [w[0], w[1], K, w[2], 1], { wish: true }); T0.deals.forEach((q, i) => add('d' + i, q)); const l = T0.rare.map((q, i) => [q, i]); for (let i = 0; i < 2 && l.length; i++) { const [q, j] = l.splice(Math.floor(r() * l.length), 1)[0]; add('r' + j, q, { rare: true }); }
    return o.filter((q) => q.get !== 'haber' || q.left <= 0 || this.unknown());
  }
  why(q) { const G = this.G; if (q.left <= 0) return q.wish ? 'That\'s all for today' : 'Back tomorrow'; if (G.inv.count(q.give) < q.a) return 'Not enough'; return ''; }
  trade(q) {
    const G = this.G; if (this.why(q)) return false; G.inv.take(q.give, q.a); this.used[q.k + q.id] = (this.used[q.k + q.id] || 0) + 1; if (q.get === 'haber') this.news(); else G.inv.give(q.get, q.b); G.audio.play('al', null, 0.6); if (q.get !== 'haber') G.audio.play(ITEMS[q.get].cat === 'silah' ? 'kapikapa' : 'canta', null, 0.35, 1.1); G.emit('traded', q); const m = this.people.find((x) => x.k === q.k); m?.a?.act(R() < 0.5 && m.k !== 'a' ? 'interact' : 'interact', { speed: 1, fade: 0.2 }); return true;
  }
  unknown() { const G = this.G, P = G.player.pos; let b = null, bd = 1e9; for (const s in PLACES) { if (s === 'kervan' || s === 'crater' || G.events?.found.has(s) || this.known.has(s) || !G.isl.pos[s]) continue; const p = G.isl.pos[s], d = Math.hypot(p[0] - P[0], p[2] - P[2]); if (d < bd) { bd = d; b = s; } } return b; }
  news() { const s = this.unknown(); if (!s) return; this.known.add(s); this.G.ui.toast(`Marked on your map: ${PLACES[s]}`, 'task'); this.heard = s; }
  greet(k) { const T0 = TRADERS[k]; if (!this.met.has(k)) { this.met.add(k); return T0.first; } const l = T0.talk; this.li = (this.li ?? Math.floor(R() * 9)) + 1; return l[this.li % l.length]; }
  bye(k) { const l = TRADERS[k].bye; return l[Math.floor(R() * l.length)]; }
  marks() { const G = this.G, o = [], P = G.isl.pos; if (G.events.found.has('kervan')) o.push({ k: 'takas', x: this.x, z: this.z, t: 'Trading Camp' }); for (const s of this.known) if (!G.events.found.has(s)) o.push({ k: 'haber', x: P[s][0], z: P[s][2], t: PLACES[s] }); return o; }
  // ---- once per frame
  update(dt) {
    const G = this.G, d = this.dist(G.player.pos); this.tune = this.play && d < 36; if (!this.on && d < 150) { this.on = true; for (const p of this.people) p.show(); this.herd(); } else if (this.on && d > 185) { this.on = false; for (const p of this.people) p.hide(); for (const g of this.goats) G.chars.remove(g.a); this.goats.length = 0; } if (!this.on) return; for (const p of this.people) p.update(dt); for (const g of this.goats) this.graze(g, dt);
    if (this.play && d < 70) { this.voice(); const S = SPOTS.gram; G.audio.loop('gramofon', [this.x + S[0], this.y + 1.0, this.z + S[1]], 0.62); }
    const q = G.ui.trade; if (G.ui.panel === q && q.p) { const p = q.p.pos, P = G.player, e = P.eyePos, x = p[0] - e[0], z = p[2] - e[2], wide = innerWidth > innerHeight * 1.05, want = Math.atan2(-x, -z) - (wide ? 0.34 : 0); P.yaw = dampAngle(P.yaw, want, 7, dt); P.pitch = damp(P.pitch, Math.atan2(p[1] + (q.p.at.endsWith('2') ? 0.95 : 1.5) - (wide ? 0.02 : 0.42) - e[1], Math.max(0.5, Math.hypot(x, z))), 7, dt); }
  }
  herd() { const G = this.G, [x, z] = SPOTS.goats; for (let i = 0; i < 3; i++) { const a = G.chars.spawn('goat'); if (!a) return; const g = { a, pos: [this.x + x + (i - 1) * 1.3, 0, this.z + z + (i % 2) * 0.9 - 0.3], yaw: R() * TAU, t: R() * 4, go: null, v: 0 }; g.pos[1] = G.isl.height(g.pos[0], g.pos[2]); a.pos = g.pos; a.yaw = g.yaw; a.scale = 0.82 + i * 0.09; a.play(i ? 'eating' : 'idle', { fade: 0 }); this.goats.push(g); } }
  graze(g, dt) { // slowly about the pen, mostly with the head in the hay
    const G = this.G, [x, z] = SPOTS.goats, p = g.pos; g.t -= dt; if (g.go) { const dx = g.go[0] - p[0], dz = g.go[1] - p[2], l = Math.hypot(dx, dz); if (l < 0.25 || g.t < 0) { g.go = null; g.t = 4 + R() * 12; g.a.play(R() < 0.65 ? 'eating' : 'idle', { fade: 0.4 }); if (R() < 0.12) G.audio.play('mele', p, 0.35, 1.15); } else { const w = Math.atan2(dx, dz); g.yaw = dampAngle(g.yaw, w, 2.5, dt); const v = Math.abs(wrapAngle(w - g.yaw)) < 0.7 ? 0.45 : 0.12; let nx = p[0] + Math.sin(g.yaw) * v * dt, nz = p[2] + Math.cos(g.yaw) * v * dt; for (const o of this.goats) if (o !== g && Math.hypot(o.pos[0] - nx, o.pos[2] - nz) < 0.85) { nx = p[0]; nz = p[2]; g.t -= dt * 3; } p[0] = nx; p[2] = nz; } } else if (g.t < 0) { g.go = [this.x + x + (R() - 0.5) * 3.6, this.z + z + (R() - 0.5) * 2.4]; g.t = 9; g.a.play('walk', { fade: 0.3, speed: 0.55 }); } g.a.pos = p; g.a.yaw = g.yaw;
  }
  voice() { // an old record: an original slow nine-beat dance on plucked strings, heard through a horn
    const A = this.G.audio, c = A.ctx; if (!c || A.bufs.has('gramofon')) return; const sr = 22050, e = 0.31, bar = 9 * e, N = 16, L = Math.floor(N * bar * sr), x = new Float32Array(L), r = rng(41), A0 = 146.83, cents = [0, 150, 300, 500, 700, 850, 1000, 1200, 1350, 1500], f = (n) => A0 * 2 ** (cents[n] / 1200);
    const pluck = (t, fr, v, len = 1.5) => { const n = Math.round(sr / fr - 0.5), z = new Float32Array(n), at = Math.floor(t * sr); let y = 0; for (let i = 0; i < n; i++) { y += (r() * 2 - 1 - y) * 0.62; z[i] = y; } let j = 0, last = 0; const M = Math.floor(len * sr), dk = 0.9965; for (let i = 0; i < M; i++) { const s = z[j], nx = (s + last) * 0.5 * dk; last = s; z[j] = nx; j = j + 1 < n ? j + 1 : 0; x[(at + i) % L] += s * v * (i > M - 900 ? (M - i) / 900 : 1); } };
    const A1 = [[4, 2], [4, 1], [5, 1], [4, 2], [3, 1], [2, 1], [3, 1]], B1 = [[3, 2], [2, 1], [1, 1], [2, 2], [1, 1], [0, 2]], C1 = [[7, 2], [7, 1], [6, 1], [5, 1], [6, 1], [5, 1], [4, 2]], D1 = [[5, 1], [4, 1], [3, 1], [4, 1], [2, 2], [1, 1], [2, 1], [1, 1]], E1 = [[2, 1], [3, 1], [4, 2], [3, 1], [2, 1], [1, 1], [0, 2]], F1 = [[8, 2], [7, 1], [6, 1], [7, 2], [5, 1], [6, 1], [5, 1]], form = [A1, B1, A1, E1, C1, D1, C1, B1, F1, C1, D1, E1, A1, B1, D1, E1];
    form.forEach((m, i) => { let t = i * bar; for (const [n, k] of m) { const h = (r() - 0.5) * 0.016; pluck(t + h + 0.02, f(n), 0.5); pluck(t + h + 0.027, f(n) * 1.0035, 0.4); if (k > 1 && r() < 0.6) { const q = Math.min(9, n + 1); pluck(t + h + e * 0.86, f(q), 0.24, 0.5); pluck(t + h + e * 1.02, f(n), 0.34); } t += k * e; } for (const b of [0, 2, 4, 6]) { pluck(i * bar + b * e + 0.02, A0 / 2, b ? 0.24 : 0.42, 1.8); if (!b || b === 6) pluck(i * bar + b * e + 0.032, A0 * 0.75, 0.2, 1.4); } });
    const buf = c.createBuffer(1, L + Math.floor(0.4 * sr), sr), d = buf.getChannelData(0), y = new Float32Array(L); let lo = 0, hi = 0, l2 = 0, pk = 0; for (let n = 0; n < 2; n++) for (let i = 0; i < L; i++) { const w = i + Math.sin((i / L) * TAU * 34) * 16 + 16, a = Math.floor(w), s = x[a % L] + (x[(a + 1) % L] - x[a % L]) * (w - a); lo += (s - lo) * 0.52; l2 += (lo - l2) * 0.52; hi += (l2 - hi) * 0.085; y[i] = Math.tanh((l2 - hi) * 1.7); pk = Math.max(pk, Math.abs(y[i])); } let nz = 0; for (let i = 0; i < L; i++) { nz += (r() * 2 - 1 - nz) * 0.4; y[i] = (y[i] / pk) * 0.62 + nz * 0.011 + (r() < 0.00035 ? (r() - 0.5) * 0.3 : 0); } const o = Math.floor(0.12 * sr); for (let i = 0; i < d.length; i++) d[i] = y[(((i - o) % L) + L) % L]; A.bufs.set('gramofon', [buf]); A.per.gramofon = L / sr;
  }
  // ---- keeping
  save() { return { d: this.day, u: this.used, m: [...this.met], k: [...this.known], g: this.play ? 1 : 0 }; }
  load(d) { if (!d) return; this.day = d.d ?? -1; this.used = { ...d.u }; this.met = new Set(d.m); this.known = new Set(d.k); this.play = d.g !== 0; }
}
export { TRADERS };
