// Abandoned vehicles on the old road: how they stand, what blocks the way and what has been left in and around them.
import { defineProps } from './nature.js';
import { makeMat, LOOK } from '../gfx/materials.js';
import { mkBox } from './physics.js';
import { T } from '../gfx/fx.js';
import { TAU, qbetween, qeuler, qmul, qrot, rng } from '../core/util.js';

// box: [x, y, z, half sizes] in the vehicle's own frame, nose along +z. spots: places to search. bed: where cargo stands on the floor of the truck
export const KINDS = {
  burnt: { name: 'Burnt car', w: 0.92, l: 2.3, scrap: 60, box: [[0, 0.52, 0, 0.9, 0.42, 2.26], [0, 1.1, -0.32, 0.7, 0.22, 0.95]], spots: [['bagaj', 'Search the trunk', 0, 0.72, -2.2], ['torpido', 'Search inside', 0.86, 0.95, -0.1]] },
  rusty: { name: 'Rusty car', w: 0.83, l: 2.2, scrap: 50, box: [[0, 0.54, 0, 0.8, 0.42, 2.18], [0, 1.18, -0.2, 0.68, 0.27, 1.05]], spots: [['bagaj', 'Search the trunk', 0, 0.75, -2.12], ['torpido', 'Search inside', 0.78, 0.98, 0]] },
  old: { name: 'Old convertible', w: 0.9, l: 2.28, scrap: 50, box: [[0, 0.55, -1.72, 0.84, 0.4, 0.46], [0.82, 0.6, -0.55, 0.08, 0.38, 0.75], [-0.82, 0.6, -0.55, 0.08, 0.38, 0.75], [0, 0.24, -0.55, 0.8, 0.12, 0.75], [0, 0.62, 1.15, 0.72, 0.52, 0.98], [0, 1.3, 0.08, 0.66, 0.18, 0.05]], spots: [['bagaj', 'Search the trunk', 0, 0.72, -2.15], ['torpido', 'Look under the seats', 0.25, 0.75, -0.55]] },
  wreck: { name: 'Wrecked car', w: 0.88, l: 2.26, scrap: 50, box: [[0, 0.42, -0.04, 0.82, 0.38, 2.14], [0, 0.98, -0.25, 0.66, 0.2, 0.95]], spots: [['bagaj', 'Search the trunk', 0, 0.6, -2.14], ['torpido', 'Search inside', 0.82, 0.8, -0.1]] },
  kamyon: { name: 'Abandoned truck', w: 1.02, l: 2.78, scrap: 90, box: [[0, 0.86, -1.68, 0.95, 0.15, 1.1], [0.98, 1.2, -1.68, 0.05, 0.25, 1.1], [-0.98, 1.2, -1.68, 0.05, 0.25, 1.1], [0, 1.22, -2.74, 0.95, 0.24, 0.05], [0, 0.45, -1.6, 0.92, 0.3, 0.9], [0, 1.3, 0.3, 0.88, 0.76, 0.82], [0, 0.95, 1.8, 0.6, 0.5, 0.78], [0, 0.5, 1.75, 1.0, 0.45, 0.62]], spots: [['kabin', 'Search the cab', 0.95, 1.35, 0.3]], bed: [1.01, [[0.38, -1.25, 0.1], [-0.42, -2.0, 0.35], [0.4, -2.25, 1.5]]] },
  pikap: { name: 'Old pickup', w: 0.88, l: 2.24, scrap: 70, box: [[0, 0.66, -1.42, 0.62, 0.18, 0.8], [0.62, 1.16, -1.42, 0.05, 0.34, 0.8], [-0.62, 1.16, -1.42, 0.05, 0.34, 0.8], [0, 1.1, -2.2, 0.6, 0.26, 0.05], [0, 0.5, -1.35, 0.86, 0.42, 0.5], [0, 1.2, 0.05, 0.7, 0.85, 0.68], [0, 0.9, 1.35, 0.42, 0.5, 0.62], [0, 0.48, 1.4, 0.86, 0.42, 0.6]], spots: [['kabin', 'Search the cab', 0.78, 1.3, 0.1]], bed: [0.85, [[0.0, -1.2, 1.57], [0.05, -1.8, 1.4]]] },
  ambulans: { name: 'Field ambulance', w: 1.05, l: 2.58, scrap: 80, box: [[0, 1.33, -0.72, 1.02, 0.98, 1.84], [0, 0.82, 1.82, 0.98, 0.46, 0.72]], spots: [['saglik', 'Open the back door', 0, 1.15, -2.62], ['kabin', 'Search the cab', 1.03, 1.35, 0.75]] },
  asker: { name: 'Army truck', w: 1.1, l: 3.08, scrap: 100, box: [[0, 0.85, -1.45, 1.06, 0.15, 1.52], [1.09, 1.3, -1.45, 0.04, 0.3, 1.52], [-1.09, 1.3, -1.45, 0.04, 0.3, 1.52], [0, 1.28, -3.02, 1.05, 0.28, 0.05], [0, 0.45, -1.5, 1.0, 0.3, 1.3], [0, 1.36, 0.86, 0.98, 0.84, 0.72], [0, 0.9, 2.3, 0.6, 0.56, 0.74], [0, 0.6, 2.3, 1.06, 0.45, 0.62]], spots: [['kabin', 'Search the cab', 1.02, 1.4, 0.9]], bed: [1.0, [[0.45, -0.7, 0.05], [-0.42, -1.55, 1.5], [0.42, -2.3, 0.2]]] },
};
// what one meets along the way, in turn. m: how it was left; bed and near: crates (table name) or loose things
const SCENES = [
  { v: 'kamyon', m: 'kenar', bed: ['yol', 'drum'], near: ['yol', 'tyre'] },
  { v: 'burnt', m: 'yan', near: ['bavul', 'tyre'] },
  { v: 'rusty', m: 'serit', near: ['yol'] },
  { v: 'asker', m: 'serit', bed: ['asker', 'yol'], near: ['drum', 'drum', 'jerrycan'], guard: 'surgun' },
  { v: 'wreck', m: 'kenar', near: ['alet', 'tyre'] },
  { v: 'old', m: 'serit', near: ['bavul'], crash: 'burnt' },
  { v: 'pikap', m: 'kenar', bed: ['yol'], near: ['drum'] },
  { v: 'rusty', m: 'yan', near: ['bavul', 'yol'] },
  { v: 'ambulans', m: 'serit', near: ['saglik', 'bavul'], guard: 'surgun' },
  { v: 'burnt', m: 'serit', near: ['drum', 'drum'] },
  { v: 'kamyon', m: 'yan', bed: ['alet', 'yol'], near: ['yol', 'yol', 'drum'] },
  { v: 'wreck', m: 'yan', near: ['yol', 'jerrycan'] },
  { v: 'old', m: 'kenar', near: ['tyre', 'yol'] },
];
const LOOSE = { drum: 1, tyre: 1, jerrycan: 1 }, LYING = { pitch: Math.PI / 2, dy: 0.08 };

export function strew(S, P) { // P: a Place whose origin is the middle of the map
  const G = S.G, I = G.isl, R = rng(5077), tex = G.tex.v, all = Object.keys(KINDS), mat = makeMat({ a: tex.a, n: tex.n, ...LOOK.two }); if (!G.inst.byName.kamyon) defineProps(G.inst, G.packs.cars, G.tex, all, { mat }); const cars = S.cars = [];
  const at = (r, s) => { const L = r.p; s = r.loop ? ((s % r.len) + r.len) % r.len : Math.max(0, Math.min(r.len - 0.01, s)); let i = 0; while (i < L.length - 2 && L[i + 1][3] <= s) i++; const a = L[i], b = L[i + 1], l = b[3] - a[3] || 1, t = (s - a[3]) / l; return { x: a[0] + (b[0] - a[0]) * t, z: a[1] + (b[1] - a[1]) * t, dx: (b[0] - a[0]) / l, dz: (b[1] - a[1]) / l }; };
  const free = (x, z, r) => !cars.some((c) => (c.x - x) ** 2 + (c.z - z) ** 2 < (r + c.k.l) ** 2) && !S.crates.some((c) => (c.x - x) ** 2 + (c.z - z) ** 2 < r * r) && I.water(x, z) < -99;
  function park(kind, x, z, yaw, bare) { // stands on its four wheels, whatever the ground does; bare: somebody's own, nothing to search or strip
    const k = KINDS[kind], f = [Math.sin(yaw), Math.cos(yaw)], r = [Math.cos(yaw), -Math.sin(yaw)], a = k.w * 0.8, b = k.l * 0.62, h = (i, j) => I.height(x + r[0] * a * i + f[0] * b * j, z + r[1] * a * i + f[1] * b * j), A = h(-1, 1), B = h(1, 1), C = h(-1, -1), D = h(1, -1), gz = (A + B - C - D) / (4 * b), gx = (B + D - A - C) / (4 * a), n = [-(gx * r[0] + gz * f[0]), 1, -(gx * r[1] + gz * f[1])], l = Math.hypot(...n), q = qmul([], qbetween([], [0, 1, 0], n.map((v) => v / l)), qeuler([], 0, yaw, 0)), y = (A + B + C + D) / 4 - 0.035, V = { kind, k, x, y, z, yaw, q, scrap: k.scrap, till: 0 };
    V.to = (p) => { const o = qrot([], q, p); return [x + o[0], y + o[1], z + o[2]]; }; V.i = G.inst.add(kind, x, y, z, q, 1, { glow: 1, tint: [0.5 + (R() - 0.5) * 0.08, 0.5 + (R() - 0.5) * 0.05, 0.5 + (R() - 0.5) * 0.05] });
    for (const c of k.box) { const p = V.to(c); G.phys.add(mkBox(p, q, c.slice(3), { mat: 'metal', site: 'yol', onHit: (it, h) => { if (!bare) strip(V, it, h); } })); } S.cover(G.flora.grass.pad(x, z, k.w * 0.95, k.l * 0.95, yaw));
    if (!bare) for (const [table, hint, sx, sy, sz] of k.spots) { const p = V.to([sx, sy, sz]); S.spot(table, p[0], p[1], p[2], { name: k.name, hint, car: V, r: 0.5 }); } V.no = cars.length; cars.push(V); return V;
  }
  function strip(V, it, p) { // a hammer, axe or pick breaks usable iron off the body until nothing is left
    const f = Math.max(it.stone || 0, it.wood || 0, it.id === 'cekic' ? 1 : 0); if (!f || !G.inv) return; if (V.scrap <= 0 && G.time > V.till && V.till && !G.net.live) V.scrap = V.k.scrap; if (V.scrap <= 0) { if ((V.say = (V.say || 0) + 1) % 5 === 1) G.ui.toast('No iron left to strip here', 'no'); return; } const n = Math.min(V.scrap, 2 + Math.round(Math.random() * 2 + Math.min(2, f))); V.scrap -= n; G.inv.give('demir', n); for (let i = 0; i < 2; i++) G.fx.add([...p], [(Math.random() - 0.5) * 3, 1 + Math.random() * 2, (Math.random() - 0.5) * 3], { t: T.spark, s: 0.02, l: 0.4, c: [6, 3, 1], grav: 9 }); if (V.scrap <= 0) { V.till = G.time + 1800; G.ui.toast('Vehicle stripped'); } G.net.mark('w' + V.no, 'w', V.x, V.z, 1800, { r: V.scrap });
  }
  function thing(id, x, z, yaw, o = {}) { if (id === 'drum') return S.barrel(P, x, z, o); if (LOOSE[id]) return id === 'tyre' ? P.prop(id, x, z, yaw, { ...LYING, mat: 'wood', ...o }) : P.prop(id, x, z, yaw, { solid: false, mat: 'metal', ...o }); return S.crate(P, id, x, z, yaw, { pitch: 0, roll: 0, ...o }); }
  function scene(r, s, c, side) {
    const g = at(r, s), k = KINDS[c.v]; let yaw = Math.atan2(g.dx, g.dz) + (side < 0 ? Math.PI : 0); const right = [-Math.cos(yaw), Math.sin(yaw)], fw = [Math.sin(yaw), Math.cos(yaw)], off = c.m === 'kenar' ? 3.35 : c.m === 'serit' ? 1.5 : 1.95; if (c.m === 'yan') yaw += (R() < 0.5 ? 1 : -1) * (0.85 + R() * 0.55); else yaw += (R() - 0.5) * (c.m === 'kenar' ? 0.3 : 0.12); const x = g.x + right[0] * off, z = g.z + right[1] * off; if (!free(x, z, 5)) return null; const V = park(c.v, x, z, yaw);
    if (c.crash) { const o = at(r, s + side * (k.l + KINDS[c.crash].l + 0.1)), y2 = yaw + Math.PI - 0.5; park(c.crash, o.x + right[0] * 0.5, o.z + right[1] * 0.5, y2); }
    if (k.bed && c.bed) c.bed.forEach((id, i) => { const b = k.bed[1][i]; if (!b) return; const p = V.to([b[0], k.bed[0], b[1]]), q = qmul([], V.q, qeuler([], 0, b[2], 0)); thing(id, p[0], p[2], 0, { y: p[1], q }); });
    (c.near || []).forEach((id, i) => { for (let t = 0; t < 14; t++) { const a = R() * TAU, d = i % 2 ? 1 : -1, e = k.w + 0.75 + R() * 1.5, m = (R() - 0.3) * k.l * 1.5, f = [Math.sin(V.yaw), Math.cos(V.yaw)], X = V.x + f[1] * e * d - f[0] * m, Z = V.z - f[0] * e * d - f[1] * m; const lat = (X - g.x) * right[0] + (Z - g.z) * right[1]; if (I.slope(X, Z) > 0.35 || (lat > -3.2 && lat < (c.m === 'kenar' ? 2.5 : 0.5)) || S.crates.some((q) => (q.x - X) ** 2 + (q.z - Z) ** 2 < 0.9) || S.barrels.some((q) => (q.x - X) ** 2 + (q.z - Z) ** 2 < 0.7)) continue; thing(id, X, Z, a); break; } });
    if (c.guard && Math.hypot(x - 95, z - 557) > 260 && !S.at([x, 0, z])) { P.npc(c.guard, x + fw[0] * 5, z + fw[1] * 5, { r: 10 }); if (R() < 0.6) P.npc(c.guard, x - fw[0] * 6 + 2, z - fw[1] * 6, { r: 10 }); } return V;
  }
  function roadside(r, s, side) { // something small between two vehicles: a crate, a suitcase or a couple of barrels
    const g = at(r, s), e = 3.4 + R() * 1.1, x = g.x - g.dz * e * side, z = g.z + g.dx * e * side; if (I.slope(x, z) > 0.4 || !free(x, z, 4)) return; const u = R(); if (u < 0.45) thing('yol', x, z, R() * TAU); else if (u < 0.6) thing('bavul', x, z, R() * TAU); else { thing('drum', x, z, 0); if (R() < 0.6) thing('drum', x + g.dx * 0.75, z + g.dz * 0.75, 0); }
  }
  for (const c of S.parked || []) park(c.kind, c.x, c.z, c.yaw, true);
  let n = 0; for (const r of I.roads) { let s = r.loop ? 0 : 38, end = r.loop ? r.len - 60 : r.len - 14; if (r.loop) { let b = 1e9; for (const p of r.p) { const d = (p[0] - 95) ** 2 + (p[1] - 557) ** 2; if (d < b) { b = d; s = p[3] - 6; } } end += s; } while (s < end) { const g = at(r, s), knot = I.roads.some((o) => !o.loop && Math.hypot(o.p[0][0] - g.x, o.p[0][1] - g.z) < 13 && !(o === r)); if (knot) { s += 14; continue; } const c = SCENES[n % SCENES.length], side = n === 0 ? 1 : R() < 0.5 ? 1 : -1, ok = scene(r, s, c, side); if (ok) n++; const step = 88 + R() * 40; if (ok) { roadside(r, s + step * 0.5, R() < 0.5 ? 1 : -1); s += step; } else s += 9; } }
}
