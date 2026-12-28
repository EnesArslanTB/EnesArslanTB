// Things one can point at and use, items lying on the ground, and models of items in the world.
import { ITEMS } from './items.js';
import { itemGeo } from './models.js';
import { clamp, qaxis, qmul, TAU } from '../core/util.js';

const C = 8, key = (x, z) => (Math.floor(x / C) + 512) * 1024 + Math.floor(z / C) + 512;
export class Usables {
  constructor(G) { this.G = G; this.cells = new Map(); }
  add(u) { u.k = key(u.x, u.z); let l = this.cells.get(u.k); if (!l) this.cells.set(u.k, (l = [])); l.push(u); return u; }
  remove(u) { const l = this.cells.get(u?.k), i = l ? l.indexOf(u) : -1; if (i >= 0) l.splice(i, 1); }
  moved(u) { if (key(u.x, u.z) !== u.k) { this.remove(u); this.add(u); } }
  near(x, z, r) { const o = []; for (let i = Math.floor((x - r) / C); i <= Math.floor((x + r) / C); i++) for (let j = Math.floor((z - r) / C); j <= Math.floor((z + r) / C); j++) { const l = this.cells.get((i + 512) * 1024 + j + 512); if (l) for (const u of l) o.push(u); } return o; }
  look() { // what the crosshair rests on: {name, hint, act, alt, altHint, u}
    const G = this.G, P = G.player, e = P.eyePos, d = P.dir, R = 3.1; if (P.car) return G.trucks.look(P); if (P.dead || P.swim && P.under && 0) return null; const h = G.phys.ray(e, d, R + 0.4, (c) => !c.water && !c.pass), lim = h ? h.t : R + 0.4; let best = null, bs = 1; const test = (x, y, z, r, o) => { const v = [x - e[0], y - e[1], z - e[2]], t = v[0] * d[0] + v[1] * d[1] + v[2] * d[2], l = Math.hypot(...v); if (l > R + 0.5 || t < 0) return; const q = Math.hypot(v[0] - d[0] * t, v[1] - d[1] * t, v[2] - d[2] * t); if (q > r + 0.12 + l * 0.05 || t - r - 0.35 > lim) return; const s = q / (r + 0.12 + l * 0.05) + l * 0.02; if (s < bs) { bs = s; best = o; } };
    for (const u of this.near(e[0], e[2], R + 1)) if (!u.off) test(u.x, u.y, u.z, u.r ?? 0.25, u); const g = G.nat.grid; for (let i = (e[0] - 4) >> 4; i <= (e[0] + 4) >> 4; i++) for (let j = (e[2] - 4) >> 4; j <= (e[2] + 4) >> 4; j++) { const l = g.get((i + 512) * 1024 + j + 512); if (l) for (const n of l) if (!n.gone && PICK[n.kind] && Math.abs(n.x - e[0]) < 4 && Math.abs(n.z - e[2]) < 4) test(n.x, n.gy + (n.kind === 'berry' ? 0.45 : 0.15), n.z, n.kind === 'mush' ? 0.22 : 0.4, n); }
    const p = h?.c?.piece; if (p && (p.type === 'kapik' || p.type === 'kapi') && (!best || h.t < 2.8)) { const q = p.type === 'kapik' ? p : null; if (q?.foe) return G.forts.doorUse(q); if (q) return { name: 'Kapı', hint: q.open ? 'Kapat' : 'Aç', act: () => G.build.toggle(q), u: q }; } const o = h?.c?.dep; if (o && (!best || best.dep === o)) best = o.use || best;
    if (best && PICK[best.kind] && !best.act) { const n = best, k = PICK[n.kind]; return { name: k[0], hint: 'Topla', act: () => this.gather(n), u: n }; } if (best) return { name: call(best.name), hint: call(best.hint), act: best.act, alt: best.alt, altHint: call(best.altHint), u: best, info: call(best.info) };
    const wy = G.isl.water(e[0] + d[0] * 2, e[2] + d[2] * 2); if (d[1] < -0.12 && wy > 0.6) { const t = (wy - e[1]) / d[1]; if (t > 0 && t < 3.4 && t < lim + 0.4) { const x = e[0] + d[0] * t, z = e[2] + d[2] * t; if (G.isl.water(x, z) > G.isl.height(x, z)) { const m = G.inv.belt.s.concat(G.inv.bag.s).find((s) => s?.id === 'matara' && s.w < 100); return { name: 'Tatlı su', hint: 'İç', act: () => G.drink(12), alt: m ? () => { m.w = 100; G.inv.changed(); G.audio.play('doldur'); } : null, altHint: m ? 'Matarayı doldur' : '', u: 'su' }; } } } return null;
  }
  gather(n) { const G = this.G, k = PICK[n.kind], R = (a, b) => a + Math.floor(Math.random() * (b - a + 1)); for (const [id, a, b, p] of k[1]) if (Math.random() < (p ?? 1)) G.inv.give(id, R(a, b)); G.audio.play('topla', [n.x, n.y, n.z]); G.fx.impact('leaves', [n.x, n.gy + 0.25, n.z], [0, 1, 0], 0.6); G.takeNode(n); G.emit('gathered', n.kind); G.hands?.('tap'); }
}
const call = (f) => (typeof f === 'function' ? f() : f), PICK = { mush: ['Mantar', [['mantar', 1, 3]]], berry: ['Yaban mersini', [['mersin', 3, 7], ['tohum', 1, 2, 0.35]]], fibre: ['Sazlık ot', [['lif', 9, 16], ['tohum', 1, 1, 0.12], ['kok', 1, 2, 0.3]]] };
export { PICK };

// every item can appear in the world as an instance: lying down, in someone's hand, flying
export function itemKind(G, id) { const n = 'it.' + id; if (!G.inst.byName[n]) { const g = itemGeo(id), s = g.boundingSphere.radius; G.inst.define(n, { lods: [{ geo: g, mat: G.nat.matTwo, to: clamp(s * 150, 40, 260) }], order: 11, shadow: s > 0.7 ? 3 : s > 0.25 ? 2 : 1, top: s > 0.8, scaleFar: false, glow: 1 }); } return n; }
const FLAT = qaxis([], 0, 0, 1, Math.PI / 2);
export class Drops {
  constructor(G) { this.G = G; this.list = []; }
  drop(st, pos, vel) {
    const G = this.G, P = G.player; if (!pos) { const d = P.dir; pos = [P.pos[0] + d[0] * 0.7, P.pos[1] + 1.15, P.pos[2] + d[2] * 0.7]; vel = [d[0] * 2.4 + P.vel[0] * 0.6, 1.6, d[2] * 2.4 + P.vel[2] * 0.6]; } for (const o of this.list) if (o.rest && o.st.id === st.id && ITEMS[st.id].stack > 1 && Math.hypot(o.p[0] - pos[0], o.p[2] - pos[2]) < 1.3 && Math.abs(o.p[1] - pos[1]) < 2 && o.st.n + st.n <= ITEMS[st.id].stack) { o.st.n += st.n; o.t = 0; return o; }
    const g = itemGeo(st.id), b = g.boundingBox, tall = b.max.y - b.min.y > (b.max.x - b.min.x) * 1.4 && b.max.y - b.min.y > 0.3, held = ITEMS[st.id].held && ITEMS[st.id].held !== 'place'; const lie = held || tall, low = lie ? (ITEMS[st.id].held === 'gun' ? b.min.x : b.min.x) : b.min.y; const o = { st, p: [...pos], v: vel ? [...vel] : [0, 0, 0], yaw: Math.random() * TAU, spin: (Math.random() - 0.5) * 7, lie, low, rest: false, t: 0 }; o.q = this.quat(o); o.inst = G.inst.add(itemKind(G, st.id), ...o.p, o.q, 1); o.use = G.use.add({ x: o.p[0], y: o.p[1], z: o.p[2], r: 0.2, name: () => ITEMS[o.st.id].name + (o.st.n > 1 ? ' × ' + o.st.n : ''), hint: 'Al', act: () => this.pick(o) }); this.list.push(o); if (this.list.length > 160) this.kill(this.list[0]); return o;
  }
  quat(o) { const y = qaxis([], 0, 1, 0, o.yaw); return o.lie ? qmul([], y, FLAT) : y; }
  pick(o) { const G = this.G, id = o.st.id, left = G.inv.add(o.st); G.audio.play('al'); if (left > 0) { o.st.n = left; G.ui.toast('Çantanda yer yok', 'no'); } else this.kill(o); G.emit('picked', id); }
  kill(o) { const i = this.list.indexOf(o); if (i < 0) return; this.list.splice(i, 1); this.G.inst.remove(o.inst); this.G.use.remove(o.use); }
  update(dt) { const G = this.G; for (const o of [...this.list]) { o.t += dt; if (o.t > 1500) { this.kill(o); continue; } if (o.rest) { if (o.t - (o.chk || 0) > 1.5) { o.chk = o.t; const s = G.phys.support(o.p[0], o.p[2], o.p[1] + 0.1, 0, 0.2).y; if (o.p[1] - s > 0.35) o.rest = false; } continue; } o.v[1] -= 12 * dt; const n = [0, 1, 2].map((k) => o.p[k] + o.v[k] * dt), l = Math.hypot(o.v[0], o.v[1], o.v[2]) * dt; if (l > 0.001) { const h = G.phys.ray(o.p, o.v.map((x) => (x * dt) / l), l + 0.05, (c) => !c.pass && !c.water); if (h && !h.ground && Math.abs(h.n[1]) < 0.5) { o.v[0] = o.v[2] = 0; n[0] = o.p[0]; n[2] = o.p[2]; } } o.p = n; o.yaw += o.spin * dt; const s = G.phys.support(n[0], n[2], Math.max(n[1], n[1] - o.v[1] * dt) + 0.15, 0, 0.1).y, w = G.isl.water(n[0], n[2]); if (n[1] <= s + 0.02) { n[1] = s; if (o.v[1] < -2.5) { o.v[1] *= -0.22; o.v[0] *= 0.5; o.v[2] *= 0.5; G.audio.play('dus', n, 0.4); } else { o.rest = true; o.v = [0, 0, 0]; } } else if (n[1] < w - 0.05) { o.v[1] = Math.max(o.v[1], -0.6); o.v[0] *= 0.94; o.v[2] *= 0.94; } G.inst.place(o.inst, n[0], n[1] - (o.lie ? o.low : o.low) + 0.005, n[2], (o.q = this.quat(o))); o.use.x = n[0]; o.use.y = n[1] + 0.08; o.use.z = n[2]; G.use.moved(o.use); } }
  save() { return this.list.map((o) => [o.st, o.p.map((x) => +x.toFixed(2)), +o.yaw.toFixed(2)]); }
  load(l) { for (const o of [...this.list]) this.kill(o); for (const [st, p, y] of l || []) if (ITEMS[st.id]) { const o = this.drop(st, p, [0, 0, 0]); o.yaw = y; o.spin = 0; } }
}
