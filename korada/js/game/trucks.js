// Trucks that can be made to run again: the model taken apart, repairs, petrol, driving, the load bed and the sound of the engine.
import { Box, mk } from './inventory.js';
import { ITEMS } from './items.js';
import { propArrays, propGeo } from '../gfx/kit.js';
import { mkBox } from '../world/physics.js';
import { KINDS } from '../world/cars.js';
import { T } from '../gfx/fx.js';
import { clamp, damp, dampAngle, lerp, qaxis, qlook, qmul, qrot, smooth, wrapAngle, TAU } from '../core/util.js';

// the truck in metres: wheel radius, half track, axles, the driver's eye
const WR = 0.42, SIDE = 0.81, FRONT = 1.92, REAR = -1.45, BASE = FRONT - REAR, EYE = [0.42, 1.71, 0.12], FEET = 1.63;
const SPOT = [[SIDE, FRONT], [-SIDE, FRONT], [SIDE, REAR], [-SIDE, REAR]], ROUND = [1.8, 0.1, -1.75], UP = [0, 1, 0];
export const COST = [['demir', 80], ['disli', 5], ['boru', 2], ['yag', 10]]; // what a repair takes
const CAN = 25; // a can of petrol fills a quarter of the tank
const NEAR = [[-60, 505], [500, 360], [404, -300], [-300, 105]]; // broken trucks wait on the road close to these points
const SOIL = { sand: [0.42, 0.37, 0.3], dirt: [0.36, 0.28, 0.2], ash: [0.2, 0.19, 0.19], grass: [0.3, 0.27, 0.17], leaves: [0.32, 0.23, 0.14], rock: [0.3, 0.28, 0.26] };

function apart(pack) { // body, one wheel and the steering wheel out of the truck's single mesh
  const wheel = (p, i) => { const x = p[i * 3], a = Math.abs(x), y = p[i * 3 + 1] - WR, z = p[i * 3 + 2], f = z > 0; return a > (f ? 0.56 : 0.66) && a < (f ? 1.06 : 0.95) && Math.hypot(y, z - (f ? FRONT : REAR)) < 0.438 ? (f ? 1 : 2) + (x > 0 ? 2 : 0) : 0; };
  const rim = (p, i) => { const x = p[i * 3], y = p[i * 3 + 1], z = p[i * 3 + 2]; return x > 0.14 && x < 0.71 && y > 1.05 && y < 1.56 && z > 0.5 && z < 0.79; };
  const take = (a, t, c = [0, 0, 0]) => { const m = new Map(), i = []; for (const v of t) { let k = m.get(v); if (k === undefined) m.set(v, (k = m.size)); i.push(k); } const n = m.size, p = new Float32Array(n * 3), q = new a.n.constructor(n * 4), u = new a.u.constructor(n * 2), l = new a.l.constructor(n); for (const [v, k] of m) { for (let j = 0; j < 3; j++) p[k * 3 + j] = a.p[v * 3 + j] - c[j]; for (let j = 0; j < 4; j++) q[k * 4 + j] = a.n[v * 4 + j]; u[k * 2] = a.u[v * 2]; u[k * 2 + 1] = a.u[v * 2 + 1]; l[k] = a.l[v]; } return propGeo({ p, n: q, u, l, i }); };
  const body = [], wh = []; let helm = null, c = null, up = null, r = 0;
  for (let l = 0; l < 3; l++) {
    const a = propArrays(pack, 'kamyon', l), p = a.p, B = [], W = [], H = []; for (let t = 0; t < a.i.length; t += 3) { const i = a.i[t], j = a.i[t + 1], k = a.i[t + 2], w = wheel(p, i); if (w && w === wheel(p, j) && w === wheel(p, k)) { if (w === 4) W.push(i, j, k); } else if (!l && rim(p, i) && rim(p, j) && rim(p, k)) H.push(i, j, k); else B.push(i, j, k); }
    body.push(take(a, B)); if (l < 2) wh.push(take(a, W, [SIDE + 0.005, WR, REAR])); if (!l) { let hi = -1, lo = -1; for (const v of H) { if (hi < 0 || p[v * 3 + 1] > p[hi * 3 + 1]) hi = v; if (lo < 0 || p[v * 3 + 1] < p[lo * 3 + 1]) lo = v; } const d = [0, p[hi * 3 + 1] - p[lo * 3 + 1], p[hi * 3 + 2] - p[lo * 3 + 2]], L = Math.hypot(d[1], d[2]); up = [0, d[1] / L, d[2] / L]; r = L / 2 - 0.012; c = [0.425, (p[hi * 3 + 1] + p[lo * 3 + 1]) / 2, (p[hi * 3 + 2] + p[lo * 3 + 2]) / 2]; helm = take(a, H, c); }
  }
  return { body, wh, helm, c, up, n: [0, up[2], -up[1]], r }; // n: the axis of the steering wheel, towards the driver
}

export class Trucks {
  constructor(G) {
    this.G = G; const I = G.inst, mat = I.byName.kamyon.lods[0].main.mesh.material, g = this.g = apart(G.packs.cars); this.list = [];
    I.define('tk.body', { lods: [56, 140, 420].map((to, l) => ({ geo: g.body[l], mat, to })), order: 10, shadow: 3, shLod: 1, fade: true, glow: 1 }); I.define('tk.wheel', { lods: [46, 220].map((to, l) => ({ geo: g.wh[l], mat, to })), order: 10, shadow: 3, top: false, glow: 1 }); I.define('tk.helm', { lods: [{ geo: g.helm, mat, to: 26 }], order: 10, shadow: 1, top: false, glow: 1 });
    for (const [x, z] of NEAR) { const s = this.berth(x, z); if (s) this.camp(this.add(...s)); }
    G.on('dead', () => { if (G.player.car) this.leave(G.player, true); });
  }
  berth(x, z, clear = true) { // a free place beside the road, as close as possible to the point
    const G = this.G, I = G.isl; let R = null, i0 = 0, b = 1e9; for (const r of I.roads) r.p.forEach((p, i) => { const d = (p[0] - x) ** 2 + (p[1] - z) ** 2; if (d < b) { b = d; R = r; i0 = i; } }); if (!R) return null; const L = R.p, n = L.length;
    for (let k = 0; k < n * 2; k++) { let i = i0 + (k & 1 ? 1 : -1) * ((k + 1) >> 1); if (R.loop) i = ((i % n) + n) % n; if (i < 1 || i > n - 2) continue; const a = L[i - 1], c = L[i + 1], l = Math.hypot(c[0] - a[0], c[1] - a[1]) || 1, dx = (c[0] - a[0]) / l, dz = (c[1] - a[1]) / l; for (const s of [1, -1]) { const off = 3.5 * s, X = L[i][0] - dz * off, Z = L[i][1] + dx * off; if (I.slope(X, Z) > 0.28 || I.water(X, Z) > -99 || Math.abs(I.height(X, Z) - I.height(L[i][0], L[i][1])) > 0.7) continue; if (clear && ((G.sites.cars || []).some((q) => Math.hypot(q.x - X, q.z - Z) < 15) || G.sites.crates.some((q) => Math.hypot(q.x - X, q.z - Z) < 4.6) || G.sites.barrels.some((q) => Math.hypot(q.x - X, q.z - Z) < 4) || this.list.some((q) => Math.hypot(q.p[0] - X, q.p[2] - Z) < 20))) continue; return [X, Z, Math.atan2(dx, dz) + (s > 0 ? 0 : Math.PI) + (clear ? 0.06 : 0)]; } }
    return null;
  }
  add(x, z, yaw) {
    const G = this.G, V = { p: [x, G.isl.height(x, z), z], yaw, q: [0, 0, 0, 1], v: [0, 0], vy: 0, nose: 0, side: 0, dive: 0, lean: 0, sus: 0, susV: 0, steer: 0, spin: [0, 0], air: 0, gy: null, hs: [0, 0, 0, 0], ok: false, gas: 0, hp: 0, on: false, rpm: 0, thr: 0, load: 0, jam: 0, met: false, awake: false, box: new Box(18, { name: 'Kamyon kasası' }), cols: [], use: [], i: [], hitT: new Map(), puff: 0 };
    V.to = (p) => { const o = qrot([], V.q, p); return [V.p[0] + o[0], V.p[1] + V.sus + o[1], V.p[2] + o[2]]; }; V.i = [G.inst.add('tk.body', x, 0, z), ...SPOT.map(() => G.inst.add('tk.wheel', x, 0, z)), G.inst.add('tk.helm', x, 0, z)];
    const cans = () => V.ok && V.gas < 100 - CAN * 0.4 && G.inv.count('gaz') > 0, door = (sx) => ({ at: [sx, 1.2, 0.35], r: 0.72, name: () => (V.ok ? 'Kamyon' : 'Bozuk kamyon'), hint: () => (V.ok ? (this.lost(V) ? 'Yola çek' : 'Bin') : 'Tamir et'), info: () => (V.ok ? `Yakıt % ${Math.round(V.gas)}, gövde % ${Math.round(V.hp)}` : COST.map(([id, n]) => `${ITEMS[id].name} ${Math.min(G.inv.count(id), n)} / ${n}`).join(', ')), act: () => { if (!V.ok) this.mend(V); else if (this.lost(V)) this.tow(V); else this.enter(V); }, get alt() { return cans() ? () => G.trucks.fill(V) : null; }, altHint: () => (cans() ? 'Yakıt koy' : '') });
    for (const u of [door(1.02), door(-1.02), { at: [0, 1.15, -2.75], r: 0.62, name: 'Kamyon kasası', hint: 'Aç', act: () => G.ui.openBox(V.box) }]) { u.x = x; u.y = 0; u.z = z; V.use.push(G.use.add(u)); }
    this.list.push(V); this.settle(V); return V;
  }
  camp(V) { // tools left beside a broken truck show from afar that somebody was working on it
    const G = this.G, I = G.isl; for (const [n, x, z, yaw] of [['toolbox', 0.9, 3.7, 0.5], ['jerrycan', -0.55, 3.95, 1.3], ['tyre', -1.55, 2.2, 0]]) { G.sites.need(n); const p = V.to([x, 0, z]), flat = n === 'tyre'; G.inst.add(n, p[0], I.height(p[0], p[2]) + (flat ? 0.08 : 0), p[2], flat ? qaxis([], 1, 0, 0, Math.PI / 2) : qaxis([], 0, 1, 0, V.yaw + yaw), 1, { glow: 1 }); }
  }
  // ---- standing on the ground
  under(V, list) { const s = Math.sin(V.yaw), c = Math.cos(V.yaw), ph = this.G.phys; for (let i = 0; i < 4; i++) { const [x, z] = SPOT[i]; V.hs[i] = ph.support(V.p[0] + c * x + s * z, V.p[2] - s * x + c * z, V.p[1] + 0.15, 0, 0.5, list).y; } const f = (V.hs[0] + V.hs[1]) / 2, r = (V.hs[2] + V.hs[3]) / 2; return [r + ((f - r) * -REAR) / BASE, Math.atan2(f - r, BASE), Math.atan2(V.hs[0] + V.hs[2] - V.hs[1] - V.hs[3], 4 * SIDE)]; }
  around(V) { const p = V.p, l = this.G.phys.near(p[0] - 4.6, p[2] - 4.6, p[0] + 4.6, p[2] + 4.6, []); return l.filter((c) => c.tk !== V && !c.pass && !c.water); }
  settle(V) { V.v = [0, 0]; V.vy = V.nose = V.side = V.sus = V.susV = V.dive = V.lean = 0; for (let k = 0; k < 2; k++) { const [y, a, b] = this.under(V, this.around(V)); V.p[1] = y; V.gy = y; V.nose = a; V.side = b; } V.air = 0; V.awake = false; this.show(V); this.solid(V); }
  show(V) { // hands the new places to the drawing side
    const I = this.G.inst, q = V.q; qmul(q, qaxis([], 0, 1, 0, V.yaw), qmul([], qaxis([], 1, 0, 0, -(V.nose + V.dive)), qaxis([], 0, 0, 1, V.side + V.lean))); const b = V.to([0, 0, 0]); I.place(V.i[0], b[0], b[1], b[2], q); const h = V.to(this.g.c), hq = qmul([], q, qaxis([], ...this.g.n, -this.turn(V))); I.place(V.i[5], h[0], h[1], h[2], hq);
    const g = qmul([], qaxis([], 0, 1, 0, V.yaw), qmul([], qaxis([], 1, 0, 0, -V.nose), qaxis([], 0, 0, 1, V.side))); for (let i = 0; i < 4; i++) { const [x, z] = SPOT[i], o = qrot([], g, [x, WR, z]), y = V.p[1] + o[1], gy = V.hs[i] + WR, w = qmul([], g, qaxis([], 0, 1, 0, (i < 2 ? -V.steer : 0))); qmul(w, w, qaxis([], 1, 0, 0, V.spin[i >> 1])); if (x < 0) qmul(w, w, qaxis([], 0, 1, 0, Math.PI)); I.place(V.i[i + 1], V.p[0] + o[0], V.air > 0.05 ? y - 0.1 : clamp(gy, y - 0.16, y + 0.16), V.p[2] + o[2], w); }
    for (const u of V.use) { const p = V.to(u.at); u.x = p[0]; u.y = p[1]; u.z = p[2]; this.G.use.moved(u); }
  }
  solid(V) { const ph = this.G.phys, ghost = this.G.player?.car === V; for (const c of V.cols) ph.remove(c); V.cols = KINDS.kamyon.box.map((c) => ph.add(mkBox(V.to(c), V.q, c.slice(3), { mat: 'metal', site: 'yol', tk: V, ghost, onHit: (it, p) => this.struck(V, it, p) }))); }
  turn(V) { return (V.steer / 0.62) * 1.5; } // how far the steering wheel is turned
  lost(V) { return this.G.isl.water(V.p[0], V.p[2]) - V.p[1] > 0.75 || Math.abs(V.side) > 0.62 || Math.abs(V.nose) > 0.75 || V.jam > 7; }
  // ---- care
  mend(V) {
    const G = this.G, I = G.inv, miss = COST.filter(([id, n]) => I.count(id) < n); V.met = true; if (miss.length && !G.freeBuild) { G.ui.toast('Tamir için gerekli: ' + miss.map(([id, n]) => `${n - I.count(id)} ${ITEMS[id].name.toLocaleLowerCase('tr')}`).join(', '), 'no'); G.audio.play('olmaz'); return; }
    if (!G.freeBuild) for (const [id, n] of COST) I.take(id, n); V.ok = true; V.hp = 100; V.gas = Math.max(V.gas, 20); I.changed(); G.audio.play('gelisdemir', V.p); G.audio.play('demir', V.p); for (let i = 0; i < 3; i++) G.later(0.25 * i, () => { const p = V.to([Math.random() - 0.5, 1.1, 2.1]); G.audio.play('onar', p); G.fx.impact('metal', p, UP, 0.8); }); G.ui.toast('Kamyon çalışıyor. Depoda biraz yakıt var.', 'task'); G.emit('fixed', V);
  }
  fill(V) { const G = this.G, n = Math.min(G.inv.count('gaz'), Math.max(1, Math.round((100 - V.gas) / CAN))); if (!n) return; G.inv.take('gaz', n); G.inv.changed(); V.gas = Math.min(100, V.gas + n * CAN); G.audio.play('doldur', V.p); G.ui.toast(`Depo % ${Math.round(V.gas)} dolu`); }
  struck(V, it, p) { // blows and bullets; the hammer beats dents out as long as there is iron
    const G = this.G; if (it?.id === 'cekic' && V.ok && V.hp < 100) { if (G.inv.count('demir') < 2) { G.ui.toast('Kaportayı düzeltmek için demir gerek', 'no'); return; } G.inv.take('demir', 2); G.inv.changed(); V.hp = Math.min(100, V.hp + 8); G.audio.play('onar', p); G.ui.toast(`Gövde % ${Math.round(V.hp)}`); return; } if (V.ok && it?.dmg && it.id !== 'cekic') this.harm(V, it.dmg * 0.12);
  }
  harm(V, n) { const G = this.G; if (!V.ok || n <= 0) return; V.hp -= n; if (V.hp > 0) return; V.hp = 0; V.ok = false; V.on = false; const p = V.to([0, 1.2, 1.9]); G.audio.play('yikdemir', p); G.fx.burst(14, p, 2, { t: T.smoke, s: 0.4, g: 0.8, l: 3, c: [0.12, 0.12, 0.12], a: 0.7, d: 1.4, wind: 0.5 }); G.ui.toast('Kamyon bozuldu, yeniden tamir gerek', 'no'); if (G.player.car === V) G.later(1.1, () => { if (G.player.car === V) this.leave(G.player); }); }
  shield(V, n, o) { if (o.kind === 'isirik') { this.harm(V, n * 0.03); o.bleed = 0; return 0.05; } if (o.kind === 'darbe') { this.harm(V, n * 0.2); o.bleed = 0; return 0.15; } if (o.kind === 'mermi') { this.harm(V, n * 0.2); return 0.6; } return 1; } // the cab takes most of a blow
  tow(V) { const s = this.berth(V.p[0], V.p[2], false); if (!s) return; V.p = [s[0], this.G.isl.height(s[0], s[1]), s[1]]; V.yaw = s[2]; V.jam = 0; this.settle(V); this.G.audio.play('demir', V.p); this.G.ui.toast('Kamyon yola çekildi'); }
  // ---- getting in and out
  enter(V) {
    const G = this.G, P = G.player; if (P.car || P.dead) return; P.car = V; P.crouch = 0; P.lad = null; P.yaw = wrapAngle(V.yaw + Math.PI); P.pitch = -0.06; V.met = true; V.on = V.gas > 0 && V.ok; V.since = 0; V.jam = 0; this.voice(); this.solid(V); G.audio.play('kapikapa', V.p, 0.9, 0.8); if (V.on) G.audio.play('mars', null, 0.8); else G.ui.toast('Depo boş, gaz yağı koy', 'no'); if (!this.told) { this.told = true; G.ui.toast(G.input.touch.on ? 'Çubukla sür, zıpla düğmesi el freni' : 'W ve S gaz ve fren, A ve D direksiyon, Boşluk el freni, sol tık korna'); } G.emit('drove', V);
  }
  leave(P, quiet) {
    const G = this.G, V = P.car, l = this.around(V); P.car = null; V.on = false; V.thr = 0; V.awake = true; this.solid(V); let at = null; for (const [x, z] of [[1.7, 0.3], [-1.7, 0.3], [1.7, -1.7], [-1.7, -1.7], [0, -3.5], [0, 3.6]]) { const w = V.to([x, 0, z]), y = G.phys.support(w[0], w[2], V.p[1] + 0.7, 0.2, 0.7, l).y; if (Math.abs(y - V.p[1]) > 1.5) continue; const q = [w[0], y, w[2]]; G.phys.push(q, 0.32, y + 0.42, y + 1.7, l); if (Math.hypot(q[0] - w[0], q[2] - w[2]) > 0.3) continue; at = [q[0], y, q[2]]; break; }
    if (!at) at = V.to([0, 1.05, -1.6]); const yaw = P.yaw, dead = P.dead; P.spawn(at[0], at[2], yaw, at[1]); P.dead = dead; P.vel = [V.v[0] * 0.5, 0, V.v[1] * 0.5]; if (!quiet) G.audio.play('kapikapa', V.p, 0.9, 0.8); G.audio.bed('kamyon', 0, { to: G.audio.sfx }); G.audio.bed('lastik', 0, { to: G.audio.sfx }); G.vm.raise = 0;
  }
  look(P) { // what E and F do for the driver
    const G = this.G, V = P.car, f = Math.hypot(...V.v), can = V.gas < 100 - CAN * 0.4 && G.inv.count('gaz') > 0, bad = this.lost(V) && f < 1; if (bad) return { name: 'Kamyon', info: 'Kamyon sıkıştı', hint: 'İn', act: () => this.leave(P), alt: () => { this.tow(V); P.yaw = wrapAngle(V.yaw + Math.PI); V.on = V.ok && V.gas > 0; }, altHint: 'Yola çek', u: V }; return { name: 'Kamyon', hint: 'İn', act: () => { if (f > 7) { G.ui.toast('Önce yavaşla', 'no'); return; } this.leave(P); }, alt: can ? () => { this.fill(V); if (V.gas > 0 && V.ok) V.on = true; } : null, altHint: can ? 'Yakıt koy' : '', u: V, quiet: V.since > 5 && f > 0.6 && V.gas > 6 };
  }
  // ---- driving
  drive(dt, P) {
    const G = this.G, V = P.car, I = G.input, ui = G.busyUI || P.sleepT > 0, [mx, mz] = ui ? [0, 0] : I.axis(), hand = !ui && (I.k.Space || I.touch.jump), y0 = V.yaw; V.since += dt; if (!ui && (I.hit.has('M0') || I.touch.fireHit)) { G.audio.play('korna', V.p, 1); P.noise = 60; }
    this.roll(V, dt, Math.abs(mx) > 0.05 ? mx : 0, Math.abs(mz) > 0.05 ? mz : 0, hand); P.yaw = wrapAngle(P.yaw + wrapAngle(V.yaw - y0)); this.solid(V); if (V.on) { V.gas = Math.max(0, V.gas - dt * (0.02 + 0.2 * Math.abs(V.thr))); if (V.gas <= 0) { V.on = false; G.ui.toast('Yakıt bitti', 'no'); G.audio.play('olmaz'); } }
    const e = V.to([EYE[0], EYE[1] - FEET, EYE[2]]); P.pos[0] = e[0]; P.pos[1] = e[1]; P.pos[2] = e[2]; P.camY = e[1]; P.eye = FEET; P.vel = [V.v[0], V.vy, V.v[1]]; P.speed = 0; P.ground = true; P.floor = null; P.swim = false; P.run = false; P.wet = 0; P.stam = Math.min(100, P.stam + dt * 14); P.under = e[1] + FEET < G.isl.water(e[0], e[2]) - 0.04; P.stat.dist += Math.hypot(...V.v) * dt; if (V.on) P.noise = Math.max(P.noise, 34);
    this.sound(V, dt); this.stir(V, dt);
  }
  roll(V, dt, mx, mz, hand) { // moves a truck for one frame, in small steps
    const G = this.G, I = G.isl, p = V.p, list = this.around(V), rd = I.road(p[0], p[2]) < 3.3, kind = rd ? 'road' : I.groundKind(p[0], p[2]), grip = rd ? 1 : kind === 'sand' || kind === 'ash' ? 0.62 : 0.78, drag = rd ? 0.4 : kind === 'sand' || kind === 'ash' ? 1.7 : 1.05, top = rd ? 17.5 : kind === 'sand' ? 9 : 11.5; V.kind = kind; let t = Math.min(dt, 0.1), hit = 0, who = null, at = null;
    while (t > 1e-5) {
      const h = Math.min(t, 1 / 90); t -= h; let s = Math.sin(V.yaw), c = Math.cos(V.yaw), f = V.v[0] * s + V.v[1] * c, u = V.v[0] * c - V.v[1] * s; const gr = V.air > 0.05 ? 0 : 1, dep = Math.max(0, I.water(p[0], p[2]) - p[1]), run = V.on && dep < 1.2; if (V.on && dep > 1.35) { V.on = false; G.ui.toast('Motor su aldı', 'no'); } const f0 = f; let a = 0; V.thr = 0;
      if (mz && f * mz < -0.5) a = mz * 9.5 * grip; else if (mz && run) { V.thr = mz; a = mz > 0 ? (5.2 + 3 * clamp(1 - f / 6)) * grip * mz * (1 - f / top) : 3.8 * grip * mz * (1 + f / 5.5); } f += (a * gr - 9.8 * Math.sin(V.nose) * gr) * h; const slow = (drag + 0.0035 * f * f + dep * 2.4 * Math.abs(f) + (hand ? 10 * grip : 0) + (!mz ? 0.9 : 0)) * h * gr; f = Math.abs(f) < slow ? 0 : f - Math.sign(f) * slow; if (!mz && Math.abs(f) < 0.5 && Math.abs(V.nose) < 0.4) f = 0;
      const lim = Math.min(0.62, Math.atan((BASE * 6.4 * grip) / Math.max(1, f * f))); V.steer = damp(V.steer, mx * lim, mx ? 5.5 : 8, h); u *= Math.exp(-h * gr * (hand ? 1.5 : 8 * grip)); V.v[0] = f * s + u * c; V.v[1] = f * c - u * s; V.yaw = wrapAngle(V.yaw - ((f * Math.tan(V.steer)) / BASE) * h * (gr || 0.12)); V.dive = damp(V.dive, clamp(((f - f0) / h) * 0.0045, -0.035, 0.03) * gr, 6, h); V.lean = damp(V.lean, clamp(((f * f * Math.tan(V.steer)) / BASE) * 0.0055, -0.05, 0.05), 5, h);
      p[0] += V.v[0] * h; p[2] += V.v[1] * h; const D = Math.hypot(p[0], p[2]); if (D > 960) { p[0] *= 960 / D; p[2] *= 960 / D; V.v = [0, 0]; } s = Math.sin(V.yaw); c = Math.cos(V.yaw);
      { const e = f >= 0 ? 2.7 : -2.7, n = I.normal(p[0] + s * e, p[2] + c * e, this.nn || (this.nn = [0, 1, 0])), up = -(V.v[0] * n[0] + V.v[1] * n[2]); if (n[1] < 0.8 && up > 0 && gr) { const l = Math.hypot(n[0], n[2]) || 1, nx = n[0] / l, nz = n[2] / l, vn = V.v[0] * nx + V.v[1] * nz, k = smooth(0.8, 0.68, n[1]); if (vn < 0) { V.v[0] -= nx * vn * k; V.v[1] -= nz * vn * k; if (k > 0.8 && -vn > hit) { hit = -vn * 0.6; at = [p[0] + s * e, p[1] + 0.8, p[2] + c * e]; who = null; } } } } // too steep to climb
      for (const o of ROUND) { const q = [p[0] + s * o, 0, p[2] + c * o], x0 = q[0], z0 = q[2]; for (const k of list) { if (k.off) continue; const x1 = q[0], z1 = q[2]; if (!G.phys.push(q, 0.98, p[1] + 0.52, p[1] + 1.95, [k])) continue; const dx = q[0] - x1, dz = q[2] - z1, d = Math.hypot(dx, dz); if (d < 1e-5) continue; const nx = dx / d, nz = dz / d, vn = V.v[0] * nx + V.v[1] * nz; if (k.soft && vn < -2.2) { k.onHit({ id: 'kamyon', dmg: 200 }, [q[0] - nx * 0.95, p[1] + 0.7, q[2] - nz * 0.95]); V.v[0] *= 0.88; V.v[1] *= 0.88; q[0] = x1; q[2] = z1; V.susV += 0.15; this.harm(V, 1.5); k.off = true; continue; } if (vn < 0) { if (-vn > hit) { hit = -vn; who = k; at = [q[0] - nx * 0.95, p[1] + 0.9, q[2] - nz * 0.95]; } V.v[0] -= nx * vn * 1.15; V.v[1] -= nz * vn * 1.15; } } const dx = q[0] - x0, dz = q[2] - z0; if (dx || dz) { p[0] += dx * 0.75; p[2] += dz * 0.75; V.yaw += clamp(((dx * c - dz * s) * o) / 7, -0.05, 0.05); } }
      const [gy, ga, gb] = this.under(V, list), vg = clamp((gy - (V.gy ?? gy)) / h, -9, 3.6); V.gy = gy; V.vy -= 12 * h; let y = p[1] + V.vy * h; if (y <= gy + 0.003) { const fall = vg - V.vy; if (V.air > 0.1 && fall > 1.6) { V.susV -= Math.min(1.4, fall * 0.16); G.audio.play('demir', p, clamp(fall / 9, 0.2, 1), 0.7); if (G.player.car === V) G.player.shake = Math.max(G.player.shake, clamp(fall * 0.05, 0, 0.6)); if (fall > 7.5) { this.harm(V, (fall - 7.5) * 9); if (G.player.car === V) G.player.hurt((fall - 7.5) * 6, { kind: 'dusme' }); } } if (gy - y > 0.35) y = p[1] + 0.35 * Math.min(1, h * 30); else y = gy; V.vy = vg; V.air = 0; } else V.air += h; p[1] = y;
      const k = V.air > 0.05 ? 1.1 : 12; V.nose = damp(V.nose, ga, k, h); V.side = damp(V.side, gb, k, h); const rough = (rd ? 0.12 : 0.5) * clamp(Math.abs(f) / 9) * gr; V.susV += (-V.sus * 210 - V.susV * 15 + (Math.random() - 0.5) * rough * 60) * h; V.sus = clamp(V.sus + V.susV * h, -0.12, 0.1); V.spin[0] = (V.spin[0] + (f / WR) * h) % TAU; V.spin[1] = (V.spin[1] + ((hand && gr ? 0 : f) / WR) * h) % TAU;
    }
    const f = V.v[0] * Math.sin(V.yaw) + V.v[1] * Math.cos(V.yaw); V.f = f; V.jam = V.thr && Math.abs(f) < 0.35 ? V.jam + dt : Math.abs(f) > 1.5 ? 0 : V.jam; V.awake = Math.abs(f) > 0.05 || V.air > 0 || Math.abs(V.susV) > 0.02; if (hit > 1.4) this.crash(V, hit, who, at); this.meet(V, f); this.show(V);
  }
  crash(V, s, c, at) { // ran into something
    const G = this.G, P = G.player; if ((V.bang || -9) > G.time - 0.22) return; V.bang = G.time; G.audio.play(s > 6 ? 'yikdemir' : 'demir', at, clamp(s / 8, 0.25, 1), s > 6 ? 1 : 0.75); G.fx.impact(c ? (c.mat === 'wood' ? 'wood' : c.mat === 'metal' ? 'metal' : 'stone') : 'rock', at, [0, 1, 0], clamp(s / 5, 0.5, 2)); if (P.car === V) { P.shake = Math.max(P.shake, clamp(s * 0.05, 0.08, 0.6)); if (s > 8.5) P.hurt((s - 8.5) * 4, { kind: 'darbe' }); } V.susV += clamp(s * 0.06, 0, 0.5);
    if (c?.piece) G.build.hurt(c.piece, s * s * 1.4, 'alet'); else if (c?.dep) { if (s > 2.5) G.deploy.hurt(c.dep, s * 10); } else if (c?.onHit && !c.tk && s > 2) c.onHit({ id: 'kamyon', dmg: s * 22, wood: 0, stone: 0, flesh: 0 }, at); if (s > 3.4) this.harm(V, (s - 3.4) * 5);
  }
  meet(V, f) { // animals and people in the way
    const G = this.G, p = V.p, s = Math.sin(V.yaw), c = Math.cos(V.yaw), v = Math.abs(f); for (const m of G.mobs) { if (m.dead) continue; const dx = m.pos[0] - p[0], dz = m.pos[2] - p[2]; if (dx * dx + dz * dz > 14 || Math.abs(m.pos[1] - p[1]) > 1.8) continue; const lz = dx * s + dz * c, lx = dx * c - dz * s, W = 1.05 + 0.3, L = 2.95; if (Math.abs(lx) > W || Math.abs(lz) > L) continue; const o = (W - Math.abs(lx) + 0.03) * (lx < 0 ? -1 : 1); m.pos[0] += c * o; m.pos[2] -= s * o; if (v < 2.6 || G.time - (V.hitT.get(m) ?? -9) < 0.7) continue; V.hitT.set(m, G.time); const at = [m.pos[0], m.pos[1] + 0.8, m.pos[2]]; m.hurt(v * v * 1.1 + v * 3, { kind: 'darbe', from: p, src: 'player', p: at }); G.fx.impact('flesh', at, [s * Math.sign(f), 0.5, c * Math.sign(f)], 1.4); G.audio.play('et', at, 1, 0.8); if (G.player.car === V) G.player.shake = Math.max(G.player.shake, 0.16); V.v[0] *= 0.9; V.v[1] *= 0.9; this.harm(V, v * 0.35); }
  }
  stir(V, dt) { // dust behind the wheels, breath of the exhaust, smoke from a dying engine
    const G = this.G, v = Math.abs(V.f || 0); V.puff -= dt; if (V.puff > 0) return; V.puff = v > 3 ? 0.05 : 0.22; const water = G.isl.water(V.p[0], V.p[2]) - V.p[1] > 0.05; if (v > 2.5 && V.air < 0.05) for (const x of [SIDE, -SIDE]) { const p = V.to([x, 0.12, REAR - 0.35]); if (water) { G.fx.impact('water', p, UP, clamp(v / 8, 0.3, 1)); continue; } const c = SOIL[V.kind] || [0.34, 0.31, 0.27], a = V.kind === 'road' ? 0.05 : 0.2; G.fx.add(p, [V.v[0] * 0.12 + (Math.random() - 0.5), 0.5 + Math.random() * 0.5, V.v[1] * 0.12 + (Math.random() - 0.5)], { t: T.smoke, s: 0.22, g: 0.75, l: 1.5, c, a: a * clamp(v / 9), d: 1.1, wind: 0.5, soft: 0.6, inn: 0.12 }); }
    if (V.on && (v < 4 || Math.random() < 0.3)) { const p = V.to([-0.62, 0.32, -2.75]); G.fx.add(p, [V.v[0] * 0.3, 0.35, V.v[1] * 0.3], { t: T.smoke, s: 0.07, g: 0.3, l: 1.1, c: [0.3, 0.3, 0.31], a: 0.16 + 0.12 * Math.abs(V.thr), d: 0.8, wind: 0.6, soft: 0.3 }); } if (V.ok && V.hp < 35) G.fx.smoke(V.to([0, 1.35, 2.1]), 1.3, [0.12, 0.12, 0.12], 0.35);
  }
  update(dt) { // trucks that still roll without a driver
    const P = this.G.player; for (const V of this.list) { if (V === P.car) continue; if (V.awake) { this.roll(V, dt, 0, 0, true); this.solid(V); } if (!V.met && Math.abs(V.p[0] - P.pos[0]) + Math.abs(V.p[2] - P.pos[2]) < 26) V.met = true; }
  }
  // ---- the driver's view
  view(P, dt) {
    const G = this.G, V = P.car, cam = G.cam, t = performance.now() / 1000, sh = P.shake, v = Math.abs(V.f || 0); P.shake = damp(P.shake, 0, 6, dt); P.hurtT = Math.max(0, P.hurtT - dt * 1.6); P.kick[0] = damp(P.kick[0], 0, 8, dt); P.kick[1] = damp(P.kick[1], 0, 8, dt); P.landK = 0; if (P.dyaw || P.dpitch) P.idle = 0; else P.idle = (P.idle || 0) + dt; P.camD = damp(P.camD, P.third ? 1 : 0, 8, dt);
    const px = P.pitch + P.kick[0] + (Math.sin(t * 47) * 0.02 + Math.sin(t * 31) * 0.015) * sh + Math.sin(t * 61) * 0.0005 * (V.on ? 1 : 0), py = P.yaw + P.kick[1] + Math.sin(t * 41) * 0.02 * sh;
    if (P.camD > 0.04) { if (P.idle > 1.4 && v > 2) { P.yaw = dampAngle(P.yaw, wrapAngle(V.yaw + Math.PI), 1.8, dt); P.pitch = damp(P.pitch, -0.2, 1.5, dt); } const cp = Math.cos(px), d = [Math.sin(py) * cp, -Math.sin(px), Math.cos(py) * cp], o = V.to([0, 1.7, 0]), D0 = 7.4 * P.camD, h = G.phys.ray(o, d, D0 + 0.3, (c) => !c.pass && c.tk !== V), D = h ? Math.max(0.6, h.t - 0.3) : D0, e = [o[0] + d[0] * D, o[1] + d[1] * D, o[2] + d[2] * D]; e[1] = Math.max(e[1], G.isl.height(e[0], e[2]) + 0.35); cam.position.set(...e); cam.rotation.set(px, py, 0, 'YXZ'); }
    else { const e = V.to(EYE), k = 0.75, q = qmul([], qaxis([], Math.cos(V.yaw), 0, -Math.sin(V.yaw), -(V.nose + V.dive) * k), qaxis([], Math.sin(V.yaw), 0, Math.cos(V.yaw), (V.side + V.lean) * k)); qmul(q, q, qmul([], qaxis([], 0, 1, 0, py), qaxis([], 1, 0, 0, px))); cam.position.set(...e); cam.quaternion.set(...q); }
    P.fov(dt, 1);
  }
  sit(P, a) { const V = P.car, s = V.to([EYE[0], 0.88, EYE[2] + 0.06]); a.pos[0] = s[0]; a.pos[1] = s[1]; a.pos[2] = s[2]; a.yaw = V.yaw; a.shown = P.third; a.shadow = false; a.lookYaw = clamp(wrapAngle(P.yaw + Math.PI - V.yaw), -1.2, 1.2); a.lookPitch = 0; a.aim = 0; a.play('sit-ground-idle', { loop: true, fade: 0.1 }); if (P.stance !== 'wheel' || !a.over) { P.stance = 'wheel'; a.act('pistol-idle-aim', { loop: true }); } }
  hands(V) { // both hands on the rim: [right, left], each a place and a turn in the world
    const g = this.g, w = this.turn(V) * 0.92, fw = qrot([], V.q, g.n.map((v) => -v)); return [-1.12, 1.12].map((b) => { const f = b - w, s = Math.sin(f), c = Math.cos(f), k = b < 0 ? 1 : -1, r = [s, g.up[1] * c, g.up[2] * c], tan = [k * c, k * -g.up[1] * s, k * -g.up[2] * s]; return { p: V.to(g.c.map((v, i) => v + r[i] * g.r)), q: qlook([], fw, qrot([], V.q, tan)), s: V.to([EYE[0] - k * 0.2, EYE[1] - 0.3, EYE[2] - 0.03]), e: qrot([], V.q, [-k * 0.55, -1, -0.15]) }; });
  }
  // ---- sound: an eight-cylinder made of pulses, tyres, starter and horn
  voice() {
    const A = this.G.audio, c = A.ctx; if (!c || A.bufs.has('kamyon')) return; const sr = 22050, make = (sec, f) => { const b = c.createBuffer(1, Math.floor(sec * sr), sr), d = b.getChannelData(0); f(d); return b; }, R = Math.random, fold = (d, L, x, o = Math.floor(0.12 * sr)) => { for (let i = 0; i < d.length; i++) d[i] = x[(((i - o) % L) + L) % L]; };
    A.bufs.set('kamyon', [make(2.4, (d) => { const L = 2 * sr, x = new Float32Array(L), n = 120, amp = Array.from({ length: 8 }, () => 0.75 + R() * 0.5); for (let k = 0; k < n; k++) { const t0 = Math.floor((k / n) * L + (R() - 0.5) * 18), a = amp[k % 8] * (0.93 + R() * 0.14); for (let i = 0; i < 2600; i++) { const t = i / sr, v = Math.exp(-t * 46) * Math.sin(TAU * 72 * t) + 0.42 * Math.exp(-t * 80) * Math.sin(TAU * 151 * t + 0.4) + 0.2 * Math.exp(-t * 170) * (R() * 2 - 1); x[(t0 + i + L) % L] += v * a; } } let m = 0; for (let i = 0; i < L; i++) { x[i] = Math.tanh(x[i] * 0.9) * 0.6; m += x[i] / L; } for (let i = 0; i < L; i++) x[i] -= m; fold(d, L, x); })]); A.per.kamyon = 2;
    A.bufs.set('lastik', [make(2.4, (d) => { const L = 2 * sr, x = new Float32Array(L); let a = 0, b = 0; for (let i = 0; i < L * 2; i++) { const w = R() * 2 - 1; a += (w - a) * 0.11; b += (a - b) * 0.02; const v = (a - b) * 1.6; if (i < L) x[i] = v; else { const k = Math.min(1, (i - L) / 4000); if (k < 1) x[i - L] = x[i - L] * k + v * (1 - k); else break; } } fold(d, L, x); })]); A.per.lastik = 2;
    A.bufs.set('mars', [make(0.95, (d) => { let a = 0; for (let i = 0; i < d.length; i++) { const t = i / sr, m = 0.45 + 0.55 * Math.abs(Math.sin(TAU * 5.2 * t)), w = R() * 2 - 1; a += (w - a) * 0.3; d[i] = (a * 0.5 + 0.25 * Math.sin(TAU * (190 + 40 * Math.sin(TAU * 10.4 * t)) * t) + 0.12 * Math.sign(Math.sin(TAU * 95 * t))) * m * Math.min(1, t * 30) * Math.min(1, (0.95 - t) * 9) * 0.55; } })]);
    A.bufs.set('korna', [make(0.75, (d) => { for (let i = 0; i < d.length; i++) { const t = i / sr, e = Math.min(1, t * 40) * Math.min(1, (0.75 - t) * 10), s = (f) => { let v = 0; for (let h = 1; h < 9; h++) v += Math.sin(TAU * f * h * t) / h ** 0.9 * (h % 2 ? 1 : 0.6); return v; }; d[i] = Math.tanh((s(311) + s(392) * 0.9) * 0.42) * e * 0.5; } })]);
  }
  sound(V, dt) {
    if ((this.st = (this.st || 0) - dt) > 0) return; this.st = 0.05; const A = this.G.audio; if (!A.ctx || A.ctx.state !== 'running') return; this.voice(); const v = Math.abs(V.f || 0), g = v < 5 ? [0, 5.6] : v < 10.5 ? [3.4, 11.2] : [7, 18.5], r = 0.16 + 0.84 * clamp((v - g[0]) / (g[1] - g[0])) * (v > 0.3 ? 1 : 0) + 0.16 * Math.abs(V.thr); V.rpm = lerp(V.rpm, V.since < 0.75 ? 0.02 : r, 0.22); const third = this.G.player.third;
    A.bed('kamyon', V.on && V.since > 0.55 ? 0.5 + 0.28 * Math.abs(V.thr) + 0.14 * V.rpm : 0, { to: A.sfx, rate: 0.62 + V.rpm * 1.25, f: third ? 5200 : 1500 + 1500 * V.rpm, slow: 0.07 }); A.bed('lastik', V.air > 0.05 ? 0 : clamp(v / 16) * (V.kind === 'road' ? 0.34 : 0.62), { to: A.sfx, rate: 0.6 + v / 20, f: third ? 6000 : 2400, slow: 0.1 });
  }
  // ---- keeping
  marks() { return this.list.filter((V) => V.met && V !== this.G.player.car).map((V) => ({ k: 'arac', x: V.p[0], z: V.p[2], t: V.ok ? 'Kamyon' : 'Bozuk kamyon' })); }
  save() { return this.list.map((V) => [V.p.map((v) => +v.toFixed(2)), +V.yaw.toFixed(3), V.ok ? 1 : 0, Math.round(V.gas), Math.round(V.hp), V.met ? 1 : 0, V.box.s]); }
  load(l) { if (!Array.isArray(l)) return; l.forEach((d, i) => { const V = this.list[i]; if (!V) return; V.p = [...d[0]]; V.yaw = d[1]; V.ok = !!d[2]; V.gas = d[3] || 0; V.hp = d[4] || 0; V.met = !!d[5]; (d[6] || []).forEach((s, k) => { V.box.s[k] = s && ITEMS[s.id] ? { ...s } : null; }); V.p[1] = Math.max(V.p[1], this.G.isl.height(V.p[0], V.p[2])); this.settle(V); }); }
}
void mk;
