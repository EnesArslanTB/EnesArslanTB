// Strongholds of the ash people. They are built from the same pieces the player uses, with locked doors, guards and chests.
// The leader carries the key; without it one breaks in. Whoever puts out their hearth owns the place, walls and all.
import { ITEMS, rollLoot } from './items.js';
import { mk } from './inventory.js';
import { Kit } from '../gfx/kit.js';
import { PAL } from '../gfx/materials.js';
import { HIGH, DROP } from '../gfx/pieces.js';
import { DOORS } from './build.js';
import { Place } from '../world/sites.js';
import { mkBox } from '../world/physics.js';
import { TAU, clamp, hash2, qaxis, qmul } from '../core/util.js';

const R = Math.random, yq = (a) => qaxis([], 0, 1, 0, a), WALL = { W: 'duvar', P: 'pencere', K: 'kapi', D: 'kapi', C: 'kapig', Y: 'yarim' };
const SEE = 335, FAR = 415, ZONE = 24; // metres: raised from here on, taken down again, no building by others inside

// ---- plans: cells of three metres, i to the right, j towards the front; sides: 0 front, 1 right, 2 back, 3 left
class Draft {
  constructor(w, d) { this.w = w; this.d = d; this.gates = [0]; this.p = []; this.dep = []; this.men = []; this.flag = null; }
  cell(i, j) { return [(i - (this.w - 1) / 2) * 3, (j - (this.d - 1) / 2) * 3]; }
  add(type, t, i, j, s, l, o) { const [x, z] = this.cell(+i, +j), a = (+s * Math.PI) / 2, e = o?.edge ? 1.5 : 0; this.p.push({ type, t, x: x + Math.sin(a) * e, y: l * HIGH, z: z + Math.cos(a) * e, a, bars: !!o?.bars }); }
  base(t, s) { for (const [i, j] of s.split(' ')) this.add('temel', t, i, j, 0, 0); return this; }
  ceil(t, l, s) { for (const [i, j] of s.split(' ')) this.add('tavan', t, i, j, 0, l); return this; }
  stair(t, l, s) { this.add('merdiven', t, s[0], s[1], s[2], l); return this; } // third figure: the side it climbs to
  roof(t, l, s) { for (const [i, j, k] of s.split(' ')) this.add('cati', t, i, j, k, l); return this; }
  walls(t, l, s, door = t) { for (const [i, j, k, c] of s.split(' ')) { this.add(WALL[c], t, i, j, k, l, { edge: true, bars: c === 'P' }); if (c === 'D') this.add('kapik', door, i, j, k, l, { edge: true }); if (c === 'C') this.add('kapic', 3, i, j, k, l, { edge: true }); } return this; }
  put(id, i, j, x, z, a = 0, o = {}) { const [u, v] = this.cell(i, j); this.dep.push({ id, x: u + x, y: (o.l || 0) * HIGH, z: v + z, a, ...o }); return this; } // furniture inside
  out(id, x, z, a = 0, o = {}) { this.dep.push({ id, x, z: z + this.d * 1.5, a, ground: true, ...o }); return this; } // in front of the house
  man(i, j, x, z, l, gun, o = {}) { const [u, v] = this.cell(i, j); this.men.push({ x: u + x, y: l * HIGH, z: v + z, gun, post: true, ...o }); return this; }
  walk(x, z, gun, o = {}) { this.men.push({ x, z: z + this.d * 1.5, gun, ground: true, r: 9, ...o }); return this; }
}
const spikes = (D, l) => { for (const [x, z, a] of l) D.out('kazik', x, z, a); return D; };
const PLANS = [
  () => { // a log house with a deck and a covered lookout: hall and stairs on the left, workshop and store on the right
    const D = new Draft(3, 2); D.gates = [-3, 3]; D.base(1, '00 10 20 01 11 21').walls(1, 0, '010D 110P 210D 211P 201W 202W 102W 002W 003W 013P 011K 111W 112W 200D 203W').stair(1, 0, '101').ceil(1, 1, '00 20 01 11 21').walls(1, 1, '010Y 110Y 013Y 003Y 002Y 102Y 001Y 112Y 210P 211P 201W 202P 213K').roof(1, 2, '212 200');
    D.put('ocak', 1, 1, 0.2, 0, 0).put('sandikb', 2, 0, 0, -0.95, 0, { loot: 'us1' }).put('tezgah1', 2, 1, 1.0, 0.1, -Math.PI / 2).put('sandik', 2, 1, -1.05, 0.55, Math.PI / 2, { loot: 'us0' }).put('uyku', 0, 1, -0.95, 0.2, 0).put('sandik', 0, 0, -0.9, -1.05, 0, { loot: 'us0' }).put('sandik', 2, 0, 1.05, -0.3, -Math.PI / 2, { l: 1, loot: 'us0' });
    D.out('ates', -0.4, 5.6).out('fici', 5.4, -0.9); spikes(D, [[-5.9, 1.6, 0.7], [6.1, 2.4, -0.6], [0.2, 2.2, 0.05]]);
    D.man(0, 1, -0.4, 0.5, 1, 'yay').man(2, 1, 0, 0.3, 1, 'tabanca').man(0, 1, 0.5, -0.3, 0, 'balta').walk(-3.6, 5.2, 'pala').walk(3.4, 6.8, 'cifte', { boss: true, r: 13 }); D.flag = [0, 1, -1.3, 1.3, 1]; return D;
  },
  () => { // basalt, two floors
    const D = tower(new Draft(3, 3), 2, 2); D.roof(2, 2, '102 202');
    D.out('ates', 2.9, 5.6).out('fici', -5.2, -0.6); spikes(D, [[-5.6, 2.6, 0.6], [6.2, 1.8, -0.7], [-1.6, 8.6, 0.1], [6.4, -5.2, 1.4]]);
    D.walk(-3.8, 5, 'balta').walk(4.4, 7.4, 'tabanca').walk(0.8, 8.8, 'zimba', { boss: true, r: 14 }); return D;
  },
  () => { // iron around basalt, a walled yard, a harpoon on the roof behind a gap in the parapet: it covers the gate side only
    const D = tower(new Draft(3, 3), 2, 3), L = '102Y 202Y 201Y 100Y 103Y'; D.ceil(3, 2, '10 20').walls(3, 2, L);
    D.base(2, '03 13 23').walls(3, 0, '030W 130C 230W 231P 033P'); D.put('nobetci', 2, 0, 0.1, 0.25, 0, { l: 2, ammo: 20 }).put('sandikb', 0, 3, -0.75, 0.55, Math.PI / 2, { loot: 'us2' }).put('ekim', 2, 3, 0.7, 0.3, 0);
    D.out('ates', -3.1, 8.8).out('fici', 5.4, 2.6); spikes(D, [[-6, 4.6, 0.6], [6.2, 5.6, -0.6], [-2.4, 12, 0.1], [2.8, 12.2, -0.1], [-6.6, -4, 1.5], [6.6, -4, 1.6]]);
    D.man(1, 0, -0.5, 0.3, 2, 'mavzer').man(2, 3, -0.3, -0.5, 0, 'cifte').walk(-4.4, 7, 'zimba').walk(4.8, 9.5, 'balta').walk(0.6, 11, 'tarama', { boss: true, r: 14 }); return D;
  },
];
function tower(D, t, u) { // the house of the two bigger plans: t outer material, u of the core and the doors
  D.base(t, '00 10 20 01 11 21 02 12 22').walls(t, 0, '020P 120D 220W 221P 211W 201W 202W 102W 002W 003W 013W 023P', u).walls(1, 0, '123K 001K').walls(t, 0, '121D 101D 200W', u).walls(u, 0, '110W 111W 113W 112D', u);
  D.stair(1, 0, '212').ceil(t, 1, '02 12 22 01 11 00 10 20').walls(t, 1, '020Y 120Y 220Y 221Y 023Y 013Y 003Y 002Y 211Y 222Y 111Y 201P 202P 102P 103W 100K', u);
  D.put('sandikb', 1, 1, -0.62, 0.86, Math.PI, { loot: u > 2 ? 'us3' : 'us2' }).put('sandikb', 1, 1, 0.78, 0.86, Math.PI, { loot: u > 2 ? 'us2' : 'us1' }).put('ocak', 2, 0, 0.05, 0.0, -Math.PI / 2).put(u > 2 ? 'tezgah2' : 'tezgah1', 2, 2, 0, 0.95, Math.PI).put('sandik', 0, 0, -0.85, -0.7, Math.PI / 2, { loot: 'us1' }).put('yatak', 1, 0, -0.65, -0.15, 0, { l: 1 }).put('sandik', 2, 0, 1.0, -0.9, -Math.PI / 2, { l: 1, loot: 'us1' }).put('uyku', 0, 1, -0.9, 0.1, 0).put('uyku', 0, 2, -0.9, -0.2, 0);
  D.man(0, 2, 0.1, 0.4, 1, 'yay').man(2, 2, 0.2, 0.4, 1, u > 2 ? 'zimba' : 'tabanca').man(1, 0, 0.7, 0.2, 1, 'cifte').man(0, 1, 0.3, 0.5, 0, u > 2 ? 'zimba' : 'cifte'); D.flag = [0, 2, -1.3, 1.3, 1]; return D;
}
const BASES = [['Heather Post', -42, 314, 0], ['Coast Post', 468, 518, 0], ['Forest Redoubt', -360, 140, 1], ['Steam Redoubt', 384, 26, 1], ['East Fort', 660, 62, 2], ['Highland Fort', -510, -184, 2]];

// ---- things only they have
function flagGeo(own) { // a cloth on a crossbar: a hexagon with a flame, or with the sun
  const k = new Kit(), W = 0.95, L = 1.55, n = 6, m = 10, at = (u, v) => [(u - 0.5) * W * (1 - 0.12 * v * v), -v * L - 0.07 * Math.cos((u - 0.5) * 3) * v, 0.05 * Math.sin(u * 5 + v * 3) * v + 0.1 * v * v]; k.tex('caban').tint(0.05, 0.25, 0, (own ? PAL.cel : PAL.dark) / 255); const g = []; for (let j = 0; j <= m; j++) for (let i = 0; i <= n; i++) { const u = i / n, v = j / m; g.push(k.v(at(u, v), [0, 0, 1], u * 0.9, v * 1.5)); } for (let j = 0; j < m; j++) for (let i = 0; i < n; i++) { if (j === m - 1 && i % 2) continue; const a = j * (n + 1) + i; k.tri(g[a], g[a + n + 1], g[a + 1]); k.tri(g[a + 1], g[a + n + 1], g[a + n + 2]); }
  const put = (pts, z) => { for (const s of [1, -1]) { const q = pts.map(([x, y]) => { const u = x / W + 0.5, v = -y / L, p = at(u, v); return k.v([p[0], p[1], p[2] + z * s], [0, 0, s], x, y); }); for (let i = 1; i < q.length - 1; i++) s > 0 ? k.tri(q[0], q[i], q[i + 1]) : k.tri(q[0], q[i + 1], q[i]); } }, ring = (r0, r1, c, z) => { for (let i = 0; i < 6; i++) { const a = (i / 6) * TAU + Math.PI / 6, b = ((i + 1) / 6) * TAU + Math.PI / 6; put([[Math.cos(a) * r1, c + Math.sin(a) * r1], [Math.cos(b) * r1, c + Math.sin(b) * r1], [Math.cos(b) * r0, c + Math.sin(b) * r0], [Math.cos(a) * r0, c + Math.sin(a) * r0]], z); } }; k.tint(0, 0.1, 0, (own ? PAL.white : PAL.ember) / 255); ring(0.27, 0.35, -0.68, 0.008); if (own) { put(Array.from({ length: 14 }, (_, i) => [Math.cos((i / 14) * TAU) * 0.13, -0.68 + Math.sin((i / 14) * TAU) * 0.13]), 0.008); } else put([[0, -0.86], [0.11, -0.78], [0.12, -0.66], [0.05, -0.6], [0.03, -0.46], [-0.05, -0.56], [-0.12, -0.67], [-0.1, -0.79]], 0.008); return k.build();
}
function poleGeo() { const k = new Kit(); k.tex('knotted_pine_bark'); k.tube([[0, -0.1, 0], [0.015, 1.7, 0], [0, 3.5, 0]], [0.05, 0.042, 0.03], 8, { caps: true }); k.tube([[-0.56, 3.3, 0.05], [0.56, 3.32, 0.05]], 0.02, 7, { caps: true }); k.tex('hessian_380').pal(PAL.straw); for (const y of [3.29, 3.31, 3.33]) k.tube(Array.from({ length: 9 }, (_, i) => [Math.cos((i / 8) * TAU) * 0.045, y, 0.02 + Math.sin((i / 8) * TAU) * 0.05]), 0.008, 5); return k.build(); }
function stepGeo(n) { const k = new Kit(); for (let i = 0; i < n; i++) { const top = -i * 0.28, low = -n * 0.28 - 0.5; k.tex(i % 2 ? 'dark_rock' : 'dark_rock_02').tint(0.05 * i, 0.5); for (const s of [-0.42, 0.4]) { k.at(s, (top + low) / 2, 0.2 + i * 0.4, 0.02 * (i % 3 - 1)); k.box(0.8, top - low, 0.42, { bevel: 0.025 }); k.end(); } } return k.build(); } // the top step lies at height 0

export class Forts {
  constructor(G) {
    this.G = G; this.list = []; this.t = 0; this.squads = []; const I = G.isl, def = (n, geo, to) => G.inst.define(n, { lods: [{ geo, mat: G.nat.matTwo, to }], order: 10, shadow: 2, top: false, scaleFar: false, glow: 1 }); this.make = { 'us.bez0': () => def('us.bez0', flagGeo(false), 420), 'us.bez1': () => def('us.bez1', flagGeo(true), 420), 'us.direk': () => def('us.direk', poleGeo(), 420) }; for (let n = 1; n < 8; n++) this.make['us.basamak' + n] = () => def('us.basamak' + n, stepGeo(n), 160);
    BASES.forEach(([name, x, z, lv], id) => {
      const D = PLANS[lv](), F = { id, name, x, z, lv, D, up: false, busy: false, q: [], st: {}, pc: [], dc: [], men: [], g: 0, dirt: false, saidT: -99 }, hx = D.w * 1.5, hz = D.d * 1.5; F.r = lv === 2 ? 10 : Math.hypot(hx, hz) + 1.5; // the yard of the iron fort lies outside the draft's own square
      let best = null; for (let k = 0; k < 4; k++) { const yaw = (k * Math.PI) / 2 + (hash2(id, 5) - 0.5) * 0.7, s = Math.sin(yaw), c = Math.cos(yaw); let hi = -1e9, lo = 1e9; for (const q of D.p) if (q.type === 'temel') for (const [a, b] of [[0, 0], [-1.5, -1.5], [1.5, -1.5], [1.5, 1.5], [-1.5, 1.5]]) { const u = q.x + a, v = q.z + b, h = I.height(x + u * c + v * s, z - u * s + v * c); hi = Math.max(hi, h); lo = Math.min(lo, h); } const v = hz + (lv === 2 ? 3 : 0) + 1.6, g = Math.min(...D.gates.map((u) => I.height(x + u * c + v * s, z - u * s + v * c))), cost = Math.max(0, hi + 0.14 - g) + Math.max(0, hi - lo - DROP + 0.3) * 9; if (!best || cost < best.cost) best = { cost, yaw, y: hi + 0.14, g, lo }; } Object.assign(F, { yaw: best.yaw, y: best.y, s: Math.sin(best.yaw), c: Math.cos(best.yaw), gate: hz + (lv === 2 ? 3 : 0), dy: best.y - best.lo });
      for (const n of G.nat.nodes) if (!n.gone && Math.hypot(n.x - x, n.z - z) < F.r + 1.5 + (n.kind === 'pine' || n.kind === 'birch' ? 1 : 0)) { n.gone = true; G.nat.hide(n); } this.clutter(F); this.guards(F); this.list.push(F);
    });
  }
  // from the plan into the world
  at(F, x, z) { return [F.x + x * F.c + z * F.s, F.z - x * F.s + z * F.c]; }
  covers(x, z) { return this.list.some((F) => (x - F.x) ** 2 + (z - F.z) ** 2 < (F.r + 1) ** 2); }
  noBuild(x, z) { for (const F of this.list) if (!F.st.mine && (x - F.x) ** 2 + (z - F.z) ** 2 < ZONE * ZONE) return 'This is Ashmen ground, take their base first'; return ''; }
  near(p, r) { let b = null, bd = r; for (const F of this.list) { const d = Math.hypot(F.x - p[0], F.z - p[2]); if (d < bd) { bd = d; b = F; } } return b; }
  kind(n) { if (!this.G.inst.byName[n]) this.make[n](); return n; }
  clutter(F) { // what stands around it for good: steps, barrels, firewood
    const G = this.G, P = new Place(G.sites, 'us' + F.id, F.x, F.z), z0 = F.gate, W = F.D.w * 1.5, q = yq(F.yaw); for (const u of F.D.gates) {
      const g = Math.min(G.isl.height(...this.at(F, u, z0 + 0.7)), G.isl.height(...this.at(F, u, z0 + 1.6))), n = clamp(Math.ceil((F.y - g - 0.34) / 0.28), 0, 7); if (!n) continue; const [x, z] = this.at(F, u, z0); G.inst.add(this.kind('us.basamak' + n), x, F.y - 0.28, z, q, 1); for (let i = 0; i < n; i++) { const [a, b] = this.at(F, u, z0 + 0.2 + i * 0.4); G.phys.add(mkBox([a, F.y - 0.28 - i * 0.28 - 0.45, b], q, [0.82, 0.45, 0.21], { mat: 'stone', solidSite: true })); }
    }
    const f = F.D.dep.find((d) => d.id === 'ates'), rel = (x, z) => { const w = this.at(F, x, z); return [w[0] - F.x, w[1] - F.z]; }; for (const [x, z] of [[-W - 1.1, -0.4], [-W - 1.25, 0.55]]) P.drum(...rel(x, z), { dy: -0.02 });
    for (const [nm, x, z, a] of [['log1', W + 1.4, -1.4, 1.5], ['log1', W + 1.75, -1.3, 1.62], ['crate_b', W + 0.8, 1.6, 0.4], ['tyre', -W - 1, -2.6, 0.3], ['stool', f.x + 1.25, f.z - 0.35, 1], ['log2', f.x - 0.2, f.z + 1.5, 0.08]]) P.prop(nm, ...rel(x, z), F.yaw + a, { dy: -0.02 });
  }
  guards(F) { for (const m of F.D.men) { const [x, z] = this.at(F, m.x, m.z), boss = !!m.boss; F.men.push(this.G.sites.npcs.length); this.G.sites.npcs.push({ kind: 'kulcu', site: 'us', x, z, y: m.ground ? undefined : F.y + m.y, gun: m.gun, r: m.r || 0, post: !!m.post, look: boss ? 'c' : undefined, fort: F, boss, hp: boss ? 1.7 + F.lv * 0.3 : 1 + F.lv * 0.12, off: () => !F.up || F.st.mine }); } }
  // ---- raising and taking down
  loot(t) { return rollLoot(t, 1.08).map((l) => { const s = mk(l.id, l.n); if (s.hp) s.hp = Math.round(s.hp * (0.45 + R() * 0.5)); return s; }); }
  jobs(F) { // one step each, so that nothing stutters
    const G = this.G, B = G.build, S = F.st, l = []; F.D.p.forEach((q, i) => { l.push(() => { const hp = S.hp?.[i]; F.pc[i] = null; if (hp === 0) return; const [x, z] = this.at(F, q.x, q.z), was = B.loading; B.loading = true; F.pc[i] = B.add(q.type, q.t, x, F.y + q.y, z, F.yaw + q.a, { hp, foe: F, bars: q.bars, open: !!S.open?.includes(i) }); F.pc[i].no = i; B.loading = was; }); });
    F.D.dep.forEach((d, i) => l.push(() => { const s = S.dep?.[i]; F.dc[i] = null; if (s === null) return; const [x, z] = this.at(F, d.x, d.z), y = d.ground ? G.isl.height(x, z) - 0.02 : F.y + d.y, o = { foe: F, hp: s?.hp, s: s?.s }, net = G.net.live; /* on the shared island whoever looks inside first finds it for all */ if (net && d.loot) o.s = undefined; if (!s && d.loot && !net) { o.s = Array(ITEMS[d.id].slots).fill(null); this.loot(d.loot).forEach((v, k) => { o.s[k] = v; }); } if (!s && d.ammo) o.s = [mk('sis', d.ammo), null]; if (d.id === 'ocak') { o.lit = true; o.burn = 60; } F.dc[i] = G.deploy.add(d.id, x, y, z, F.yaw + d.a, o); F.dc[i].no = i; if (net && d.loot) G.net.bases.fill(F, i); })); l.push(() => { this.fly(F); F.up = true; F.busy = false; }); return l;
  }
  raise(F, now) { if (F.up || F.st.mine) return; if (!F.busy) { F.busy = true; F.pc = []; F.dc = []; F.q = this.jobs(F); } if (now) while (F.q.length) F.q.shift()(); }
  keep(F) { // what has changed since it was built
    if (!F.up || F.st.mine) return; const G = this.G, S = F.st; if (!S.hit) return; S.hp = F.pc.map((p) => (!p || p.gone ? 0 : Math.max(0.1, Math.round(p.hp * 100) / 100))); S.open = F.pc.map((p, i) => (p?.open ? i : -1)).filter((i) => i >= 0); S.dep = F.dc.map((D) => (D && G.deploy.list.has(D) ? { hp: Math.max(0.1, Math.round(D.hp * 100) / 100), s: D.box?.s } : null));
  }
  fold(F, keep = true, stay = false) { const G = this.G, B = G.build, was = B.loading; if (keep) this.keep(F); B.loading = true; for (const D of F.dc) if (D) G.deploy.remove(D); for (const p of F.pc) if (p && !p.gone) B.remove(p); B.loading = was; this.lower(F); if (!stay) for (const m of [...G.mobs]) if (m.o.fort === F) { if (!m.far) G.net.herd.leave(m); m.drop(); } F.q = []; F.up = F.busy = false; F.pc = []; F.dc = []; }
  top(F) { const [i, j, x, z, l] = F.D.flag, [u, v] = F.D.cell(i, j), [a, b] = this.at(F, u + x * 0.86, v + z * 0.86); return [a, F.y + l * HIGH + 3.3, b]; } // where the flag hangs
  fly(F) { if (F.pole !== undefined) return; const G = this.G; F.fp = this.top(F); F.pole = G.inst.add(this.kind('us.direk'), F.fp[0], F.fp[1] - 3.3, F.fp[2], yq(F.yaw), 1); F.cloth = G.inst.add(this.kind(F.st.mine ? 'us.bez1' : 'us.bez0'), ...F.fp, yq(F.yaw), 1); }
  lower(F) { const G = this.G; if (F.pole === undefined) return; G.inst.remove(F.pole); G.inst.remove(F.cloth); F.pole = F.cloth = undefined; }
  // ---- once per frame
  update(dt) {
    const G = this.G, P = G.player.pos, W = G.wx, t0 = performance.now(); for (const F of this.list) if (F.q.length) do F.q.shift()(); while (F.q.length && performance.now() - t0 < 2.5); for (const F of this.list) if (F.cloth !== undefined) { const d = Math.hypot(F.x - P[0], F.z - P[2]); if (d < 160) { const t = G.time * 1.3 + F.id * 2, a = 0.16 + 0.1 * Math.sin(t) + 0.05 * Math.sin(t * 2.7); G.inst.place(F.cloth, F.fp[0] + F.s * 0.05, F.fp[1], F.fp[2] + F.c * 0.05, qmul([], yq(F.yaw + 0.08 * Math.sin(t * 0.7)), qaxis([], 1, 0, 0, -a))); } }
    if ((this.t += dt) < 0.3) return; const step = this.t, N = G.net.bases; this.t = 0; const dusk = W.hour > 17.3 || W.hour < 6.6; for (const F of this.list) {
      const S = F.st, d = Math.hypot(F.x - P[0], F.z - P[2]); if (S.mine) { if (N.ruin(F, d)) { this.renew(F); continue; } const f = F.fp || (F.fp = this.top(F)), on = d < FAR && !!G.phys.support(f[0], f[2], f[1] - 3, 0.1, 0.6)?.c?.piece; if (on !== (F.cloth !== undefined)) { if (on) this.fly(F); else this.lower(F); } continue; } const old = S.hit && G.time > S.till && d > 200 && N.free(F, d); if (!F.up) { if (old) this.renew(F); if (d < SEE) this.raise(F, d < 130); continue; } if (d > FAR) { this.fold(F); continue; } if (old) { this.renew(F); continue; }
      for (const D of F.dc) if (D?.id === 'ates' && D.lit !== dusk && G.deploy.list.has(D)) { D.lit = dusk; G.inst.set(D.inst[0], { glow: dusk ? 1 : 0.02 }); G.deploy.light(D, dusk); } if (!S.met && d < 78 && Math.abs(F.y - P[1]) < 40) { S.met = true; G.audio.play('boru', [F.x, F.y + 4, F.z], 0.5, 1.1); G.ui.title(F.name, 'Ashmen base. The doors are locked, the chief has the key.'); G.emit('fort', F); }
      if (F.bellT > 0) F.bellT -= step;
    }
    for (let i = this.squads.length - 1; i >= 0; i--) { const q = this.squads[i]; q.t += step; if (q.t > 260 || G.player.dead) q.leave = true; if (q.m.every((m) => m.dead || !G.mobs.includes(m))) this.squads.splice(i, 1); }
  }
  renew(F) { if (F.up || F.busy) this.fold(F, false); const met = F.st.met; F.st = { met }; for (const i of F.men) { const q = this.G.ai.posts[i]; if (q) q.till = 0; } this.G.net.bases.renewed(F); } // they rebuild while nobody watches
  // ---- locks
  key(F) { const I = this.G.inv; return [...I.belt.s, ...I.bag.s].find((s) => s?.id === 'anahtar' && s.us === F.id); }
  doorUse(p) { const F = p.foe, can = F.st.free || this.key(F); return { name: can ? 'Door' : 'Locked door', hint: can ? (p.open ? 'Close' : 'Open with the key') : 'Try it', act: () => this.door(p), u: p, info: can ? '' : 'The chief has the key. Otherwise use an axe or explosives' }; }
  door(p) { const G = this.G, F = p.foe; if (F.st.free || this.key(F)) { F.st.free = true; this.touch(F); G.build.toggle(p); G.net.bases.touch(F, true); return; } G.audio.play('olmaz', [p.x, p.y + 1, p.z]); G.audio.play('demir', [p.x, p.y + 1, p.z], 0.4, 0.7); G.ui.toast('Locked. The chief has the key', 'no'); if (R() < 0.35) this.alarm(F); }
  // ---- what happens to it
  touch(F) { const S = F.st; if (S.mine) return; S.hit = true; S.till = this.G.time + 2300; this.G.net.bases.touch(F); }
  struck(p) { this.touch(p.foe); this.alarm(p.foe); if (p.gone) for (const m of this.G.mobs) if (m.o.fort === p.foe && !m.dead && m.pos[1] > p.foe.y - 1) m.fall = Math.max(m.fall || 0, 0.01); } // the floor may be gone
  alarm(F) { const G = this.G; if (F.bellT > 0 || F.st.mine || G.player.dead) return; F.bellT = 9; let n = 0; for (const m of G.mobs) if (m.o.fort === F && !m.dead) { n++; if (m.far) continue; m.last = [...G.player.pos]; m.lostT = 0; m.angry = 30; if (m.state !== 'fight') { m.set('fight'); m.wait = 0.4 + R(); } } G.net.herd.alarm(F); if (n) G.audio.play('boru', [F.x, F.y + 5, F.z], 0.8, 1.25); }
  looted(D) { const F = D.foe, G = this.G; this.touch(F); if (D.seen) return; D.seen = true; G.emit('fortloot', D); if (D.id !== 'sandikb' || F.st.called) return; F.st.called = true; G.later(26 + R() * 20, () => { const p = G.player; if (p.dead || Math.hypot(p.pos[0] - F.x, p.pos[2] - F.z) > 90) return; const S = G.ai.raid(2 + F.lv, { at: [F.x, F.z], tier: F.lv }); if (!S) return; this.squads.push(S); G.audio.play('boru', [F.x + Math.sin(S.from) * 70, F.y + 6, F.z + Math.cos(S.from) * 70], 1); G.ui.title('The Ashmen are coming back', `${S.m.length} of them are coming to retake the base.`); }); }
  hearth(F) { const n = this.G.mobs.filter((m) => (m.o.fort === F || (m.squad && Math.hypot(m.squad.x - F.x, m.squad.z - F.z) < 3)) && !m.dead && Math.hypot(m.pos[0] - F.x, m.pos[2] - F.z) < 34).length; return { n, hint: n ? `Ashmen to defeat first: ${n}` : 'Put out the hearth and take the base' }; }
  claim(F, sure) { // everything in it changes hands. sure: on the shared island it has been asked for and is ours to take
    const G = this.G, { n } = this.hearth(F); if (n) { G.ui.toast(`Ashmen nearby: ${n}. Defeat them first`, 'no'); this.alarm(F); return false; } const N = G.net; if (!sure && N.bases.claim(F)) return true; this.lower(F); F.st = { mine: N.live ? N.uid : true, met: true }; for (const p of F.pc) if (p && !p.gone) { p.foe = null; if (DOORS[p.type]) G.build.dress(p); N.touch(p, true); } for (const D of F.dc) if (D && G.deploy.list.has(D)) { N.bases.own(D); D.foe = null; if (D.id === 'sandik') D.raw = G.deploy.raws = true; /* there is room for a longer one now */ N.touch(D, true); if (D.id === 'ocak') { D.burn = 0; if (D.lit) G.deploy.toggle(D, true); } Object.assign(D.use, { alt: null, altHint: '', info: undefined }, G.deploy.actions(D)); } F.pc = []; F.dc = []; F.up = false; N.bases.taken(F); this.fly(F); for (const b of [G.inv.belt, G.inv.bag]) b.s.forEach((s, i) => { if (s?.id === 'anahtar' && s.us === F.id) b.s[i] = null; }); G.inv.changed(); G.audio.play('sonus', G.player.pos); G.audio.play('gorev'); G.ui.title('The base is yours', 'Doors, chests, walls: all of it. Keep fuel in the hearth so it does not decay.'); G.emit('claimed', F); G.save?.now?.(); return true;
  }
  marks() { const o = []; for (const F of this.list) if (F.st.met && !F.st.mine) o.push({ k: 'kale', x: F.x, z: F.z, t: F.name }); return o; }
  // ---- saving
  save() { const o = {}; for (const F of this.list) { if (F.up) this.keep(F); const S = F.st; if (Object.keys(S).length) o[F.id] = { ...S, till: S.hit ? Math.round(S.till - this.G.time) : undefined }; } return o; }
  load(d) { const G = this.G, P = G.player.pos; for (const F of this.list) { this.lower(F); F.q = []; F.up = F.busy = false; F.pc = []; F.dc = []; const S = (F.st = { ...(d?.[F.id] || {}) }); if (S.hit) S.till = G.time + (S.till || 0); if (S.mine) { this.fly(F); } else if (Math.hypot(F.x - P[0], F.z - P[2]) < 130) this.raise(F, true); } }
}
export { BASES };
