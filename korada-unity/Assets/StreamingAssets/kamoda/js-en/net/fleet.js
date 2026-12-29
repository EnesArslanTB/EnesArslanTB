// Trucks, boats, flying machines and horses for everybody. They are there in every game from the start; where each one stands and what is in it is a row of the island's table (kind v, ids vt truck, vb boat, vf flying machine, vh horse).
// Whoever sits in one has asked for its lock, moves it in their own game and tells the others about it in the same breath as about their own player; the others only put it there. Whoever gets out keeps it until it has come to rest.
//
// On the move: [id, bits, x, y, z, yaw, speed, ...]. Truck: nose, side, steering, throttle, springs. Boat: turning, stroke, right oar, left oar. Flying machine: nose, side, rotor, throttle. Horse: nose, lean, turning.
import { T as FX } from '../gfx/fx.js';
import { ROUND, when } from './link.js';
import { Riding } from './ride.js';
import { clamp, lerp, wrapAngle, TAU } from '../core/util.js';

const ON = 1, AIR = 2, SWIM = 4, SORT = { t: 'trucks', b: 'boats', f: 'flyers', h: 'horses' }, NEAR = 250, KEEP = 8000; // metres: closer than this it is seen to roll to where it belongs; ms: how often the place of one on the move is written down
const r1 = (v) => Math.round(v * 10) / 10, r2 = (v) => Math.round(v * 100) / 100, r3 = (v) => Math.round(v * 1000) / 1000, num = (v, d = 0) => (Number.isFinite(v) ? v : d), flat = (x, z, p) => Math.hypot(x - p[0], z - p[2]);
const good = (s) => Array.isArray(s) && s.length > 9 && s.length < 14 && s.every((v, i) => !i || Number.isFinite(v));
const mix = (A, B, u, e) => { // the moment between two that were told, or a little past the last one
  const s = [...A], ph = A[0][1] === 'b' ? 8 : 0; if (B && B[0] === A[0] && B.length === A.length && Math.hypot(B[2] - A[2], B[4] - A[4]) < 60) { for (let i = 2; i < s.length; i++) s[i] = i === 5 ? wrapAngle(A[5] + wrapAngle(B[5] - A[5]) * u) : i === ph ? (A[8] + ((B[8] - A[8] + 1.5) % 1 - 0.5) * u + 1) % 1 : lerp(A[i], B[i], u); } else if (e > 0) { s[2] += Math.sin(s[5]) * s[6] * e; s[4] += Math.cos(s[5]) * s[6] * e; } return s;
};

export class Fleet {
  constructor(N) {
    this.N = N; this.G = N.G; this.l = new Map(); this.busyT = -9; this.sayT = 0; this.herdT = 4; this.hearT = 0; const L = (this.L = N.others), G = this.G; this.along = new Riding(this);
    L.riding = (P) => { const V = P.car, T = V.rec || V; if (V.V) return [[V.nid, V.k]]; return T.nid && this.body(T) === V ? [this.state(T)] : null; }; L.ride = (O, r) => this.ride(O, r); L.ticks.push((dt) => this.update(dt));
    L.acts.V = (O, id, c, ...s) => this.rolls(O, id, c, s); L.acts.H = (O, id) => { const T = this.l.get(id); if (T?.p) { G.trucks.voice(); G.audio.play('korna', T.p, 1); } };
    L.hears.d = (O, id, n) => { const T = this.l.get(id); if (T?.ours && T.own?.harm) T.own.harm(T, clamp(num(n), 0, 500)); };
  }
  list() { const G = this.G; for (const k in SORT) G[SORT[k]].list.forEach((T, i) => { if (T.nid) return; T.nid = `v${k}${i}`; T.fleet = true; T.by = 0; T.man = T.ours = T.fix = false; T.goal = T.roll = null; T.seen = T.goalT = T.rowT = T.colT = 0; T.box.car = T; T.box.touched = () => this.N.touch(T); this.l.set(T.nid, T); }); } // by: who else is moving it, man: somebody else sits in it, ours: we hold its lock
  body(T) { return T.nid[1] === 'h' ? T.m : T; }
  // ---- written down and read again
  at(T) { const m = T.nid[1] === 'h' ? T.m : null; return m && !m.dead ? [m.pos[0], m.pos[2]] : T.p ? [T.p[0], T.p[2]] : [T.x, T.z]; }
  data(T) {
    const k = T.nid[1], now = this.N.link.now(); T.rowT = now; if (k === 'h') { T.m?.keep(); return { a: r3(T.yaw), h: Math.round(T.hp), t: Math.round(T.trust), m: T.tame ? 1 : 0, e: T.saddle ? 1 : 0, w: T.who || '', n: T.till > this.G.time ? Math.round(now + (T.till - this.G.time) * 1000) : 0 }; }
    const d = { y: r2(T.p[1]), a: r3(T.yaw) }; if (k !== 'b') { d.o = T.ok ? 1 : 0; d.g = Math.round(T.gas); d.h = Math.round(T.hp); if (T.done) d.d = 1; if (T.air === true) d.f = 1; } return d;
  }
  change(r, still) { // somebody has left it, moved it, mended it or taken something out
    const T = this.l.get(r[0]), d = r[8], P = this.G.player.pos; if (!T || !d || T.ours) return; if (r[0][1] === 'h') { this.horse(T, r, still); return; } const way = flat(r[2], r[3], T.p), near = flat(r[2], r[3], P) < NEAR || flat(T.p[0], T.p[2], P) < NEAR;
    if (r[0][1] !== 'b') { const was = T.ok; T.ok = !!d.o; T.gas = clamp(num(d.g), 0, 100); T.hp = clamp(num(d.h), 0, 100); if (d.d) T.done = T.flown = true; if (was && !T.ok && !still && near) this.smoke(T); } if (T.roll) { T.roll = null; if (!T.man) T.by = 0; } if (!still && !near && way > 20) T.met = false; /* gone from where we knew it */ T.goal = [num(r[2]), num(d.y, T.p[1]), num(r[3]), num(d.a, T.yaw), d.f ? 1 : 0]; T.goalT = r[7]; if (!T.man && (still || !near || way > 40)) this.jump(T, still);
  }
  smoke(T) { const p = T.to([0, 1.25, 1.7]); this.G.audio.play('yikdemir', p); this.G.fx.burst(14, p, 2, { t: FX.smoke, s: 0.4, g: 0.8, l: 3, c: [0.12, 0.12, 0.12], a: 0.7, d: 1.4, wind: 0.5 }); }
  horse(T, r, still) {
    const G = this.G, d = r[8], m = T.m, now = this.N.link.now(), was = T.saddle; T.trust = clamp(num(d.t), 0, 100); T.tame = !!d.m; T.saddle = !!d.e; T.who = d.w || ''; T.till = d.n > now ? G.time + (d.n - now) / 1000 : 0; if (m && !m.far && !m.ridden && !m.dead && !still && flat(r[2], r[3], m.pos) > 30) { this.N.quiet++; m.drop(); this.N.quiet--; } /* its owner has called it to somewhere else */ if (!T.m || T.m.dead) { T.hp = clamp(num(d.h, 190), 1, 190); T.x = num(r[2]); T.z = num(r[3]); T.yaw = num(d.a); if (!T.m) return; } T.m.name = T.tame ? T.name : 'Wild horse'; if (was !== T.saddle) T.m.dress();
  }
  jump(T, now) { // stands where the row says
    const g = T.goal, G = this.G, p = T.p; T.goal = null; p[0] = g[0]; p[1] = g[1]; p[2] = g[2]; T.yaw = g[3]; T.fix = flat(p[0], p[2], G.player.pos) > 120 || !this.N.full; if (T.nid[1] === 'f') { if (g[4] && !now) { T.fix = true; T.own.show(T); } /* in the air, somewhere far away */ else G.flyers.ground(T); } else { if (T.nid[1] === 't') p[1] = Math.max(p[1], G.isl.height(p[0], p[2])); T.own.settle(T); }
  }
  glide(T, dt) { // the last bit of the way
    const g = T.goal, p = T.p, k = 1 - Math.exp(-5 * dt), a = wrapAngle(g[3] - T.yaw); if (Math.hypot(g[0] - p[0], g[2] - p[2]) < 0.03 && Math.abs(a) < 0.01) { this.jump(T); return; } for (let i = 0; i < 3; i++) p[i] += (g[i] - p[i]) * k; T.yaw = wrapAngle(T.yaw + a * k); T.own.settle(T);
  }
  // ---- asking for it
  ask(T, f) { // one question at a time; f runs when it is ours
    const N = this.N, G = this.G; if (G.time - this.busyT < 3) return; this.busyT = G.time; N.ask('l', T.nid, (ok, r) => { this.busyT = -9; if (!ok) { G.ui.toast('Somebody else is using it', 'no'); G.audio.play('olmaz', null, 0.5); return; } if (r && r[7] !== N.rows.get(T.nid)?.[7] && !N.sent.has(T.nid)) { N.store(r); N.change(r); } f(); });
  }
  board(V, f) { // true: it is being asked for, f (else: getting in) follows by itself a moment later
    const N = this.N, G = this.G, P = G.player, T = V.rec || V; if (!N.ready || !T.nid || T.ours) return false; if (T.by) { const k = V.rec ? -1 : this.along.free(T); if (k < 0) this.busy(); else this.along.join(T, k); return true; } const go = f || (() => V.own.enter(V)); if (V.rec) N.herd.want(V); /* the horse itself comes over to us first */ const n = N.dirty.has(T); if (n) { N.dirty.delete(T); N.write(T); }
    this.ask(T, () => { if (T.goal) this.jump(T, true); const p = V.rec ? V.pos : V.p; if ((P.car && P.car.V !== V) || P.dead || flat(p[0], p[2], P.pos) > 7 || (V.rec && (V.dead || V.far || T.m !== V))) { N.say('u', T.nid); return; } T.ours = true; T.goal = T.roll = null; T.by = 0; T.rowT = N.link.now(); go(); }); return true;
  }
  look(b) { // the bed of a truck, the chest of a boat, the saddle bag: only one at a time looks inside. true: it opens by itself a moment later
    const N = this.N, G = this.G, T = b.car; if (!N.ready || T.ours || N.held === T.nid) return false; if (N.asked) return true; if (N.dirty.has(T)) { N.dirty.delete(T); N.write(T); } N.asked = T.nid; N.ask('l', T.nid, (ok, r) => { N.asked = null; if (!ok) { G.ui.toast('Somebody else is using it', 'no'); G.audio.play('olmaz', null, 0.5); return; } if (r && r[7] !== N.rows.get(T.nid)?.[7] && !N.sent.has(T.nid)) { N.store(r); N.change(r); } N.held = T.nid; G.ui.openBox(b); if (G.ui.panel !== G.ui.roll || G.ui.roll.box !== b) N.closed(b); }); return true;
  }
  release(T) { // it stands: everybody may have it now
    const N = this.N, G = this.G; T.ours = false; N.dirty.delete(T); N.write(T); if (G.ui.panel === G.ui.roll && G.ui.roll.box === T.box && !N.held) { N.held = T.nid; return; } N.say('u', T.nid); // we are still looking inside: then the lock goes when that is closed
  }
  busy() { this.G.ui.toast('Somebody else is using it', 'no'); this.G.audio.play('olmaz', null, 0.5); }
  through(V, it, p) { if (it?.dmg > 0 && it.id !== 'cekic') for (const O of this.L.l.values()) if (O.actor && (O.T === V || O.car?.V === V)) { const h = O.actor.headAt(); if (Math.hypot(h[0] - p[0], h[1] - 0.25 - p[1], h[2] - p[2]) < 0.95) O.hurt(it.dmg, { kind: 'mermi' }); } } // a shot through the window of a cab
  foot(p) { // where somebody stands who comes back after leaving from inside a vehicle
    const V = this.G.player.car, I = this.G.isl, k = V && (V.rec || V).nid?.[1], q = k === 't' || k === 'f' ? V.to([1.7, 0.1, 0.3]) : p; return k === 'f' && V.air ? [q[0], Math.max(I.height(q[0], q[2]), I.water(q[0], q[2]) - 1.2), q[2]] : q;
  }
  park() { const P = this.G.player, V = P.car; if (V && this.N.ready) { const q = this.foot(P.pos), air = V.air === true; V.own.leave(P, true); if (air) for (let i = 0; i < 3; i++) P.pos[i] = q[i]; } for (const T of this.l.values()) if (T.ours) this.release(T); } // on leaving the island
  again() { for (const T of this.l.values()) if (T.ours) { const V = this.body(T); this.N.ask('l', T.nid, (ok) => { if (ok) { this.N.touch(T); return; } T.ours = false; const P = this.G.player; if (V && P.car === V) V.own.leave(P, true); }); } } // after a cut line
  hit(V, n) { if (!this.N.ready || !V.by) return false; this.N.say('q', V.by, 'd', V.nid, r1(n)); return true; } // damage to one that somebody else is moving: true when they have been told
  rests(T) { const V = T; switch (T.nid[1]) { case 't': return !V.awake; case 'b': return !(V.push > 0) && Math.hypot(...V.v) <= 0.03; case 'f': return !V.air && Math.hypot(V.v[0], V.v[2]) <= 0.05; default: return true; } }
  state(T) {
    const V = this.body(T), k = T.nid[1]; if (k === 'h') return [T.nid, (V.air > 0.05 ? AIR : 0) | (V.swim ? SWIM : 0), ...V.pos.map(r2), r3(V.yaw), r2(V.f), r2(V.nose), r2(V.lean), r2(V.w || 0)]; const p = V.p.map(r2), a = r3(V.yaw), f = r2(V.f || 0);
    if (k === 't') return [T.nid, (V.on ? ON : 0) | (V.air > 0.05 ? AIR : 0), ...p, a, f, r3(V.nose + V.dive), r3(V.side + V.lean), r2(V.steer), r2(V.thr || 0), r2(V.sus)]; if (k === 'b') return [T.nid, 0, ...p, a, f, r2(V.w), r3(V.ph), r2(V.arm[0]), r2(V.arm[1])]; return [T.nid, (V.on ? ON : 0) | (V.air ? AIR : 0), ...p, a, f, r3(V.nose), r3(V.side), r2(V.rr), r2(V.thr)];
  }
  // ---- somebody else sits in it
  ride(O, r) { // the picture of another player reaches a moment in which they ride (r), or do not
    if (r?.length === 2) { this.along.hear(O, r); return; } if (O.car?.V) this.along.off(O); const G = this.G, T = good(r) ? this.l.get(r[0]) : null; if (O.T && O.T !== T) this.off(O); O.ride = T ? r : null; if (!T || O.T === T || T.ours) return; for (const o of this.L.l.values()) if (o.T === T) this.off(o); let V = T; if (T.nid[1] === 'h') { V = T.m && !T.m.dead ? T.m : G.horses.wake(T); if (!V) return; const H = this.N.herd; if (!V.far || V.pid !== O.pid) H.let(V, O.pid, V.far ? V.gen : V.gen + 1); V.buf = []; V.ridden = true; V.held = !!T.saddle; V.bob = 0; V.a.stopAct(); V.a.lookYaw = 0; }
    O.T = T; O.car = V; O.stance = null; T.by = O.pid; T.man = true; T.goal = T.roll = null; if (!O.fresh && O.d < 60) G.audio.play(T.nid[1] === 't' ? 'kapikapa' : T.nid[1] === 'h' ? 'giy' : 'dus', O.pos, 0.8, 0.8);
  }
  off(O) { // they get out: it stays where it was seen last, until there is word where it came to rest
    const T = O.T, V = O.car, a = O.actor; O.T = O.car = O.ride = O.stance = null; if (a) { a.reach = null; a.pitch = a.roll = 0; } T.man = false; T.by = 0; if (T.nid[1] === 'h') { if (V && T.m === V) { V.ridden = V.held = false; V.heard = this.N.link.now(); V.buf = []; V.fresh = true; V.f = V.vel = V.lean = 0; V.place(); } return; }
    T.on = false; T.thr = T.f = 0; for (let i = 0; i < T.v.length; i++) T.v[i] = 0; if (T.nid[1] === 'b') { T.arm = [0, 0]; T.w = 0; } if (T.goal && T.goalT < T.seen - 300) T.goal = null; T.own.show(T); T.own.solid(T);
  }
  rolls(O, id, c, s) { // nobody sits in it any more, but it still moves
    const T = this.l.get(id), r = [id, ...s]; if (!T || !O || T.ours || !good(r) || id[1] === 'h') return; const t = when(this.N.link.now(), num(c)), B = T.roll || (T.roll = []); if (B.length && t <= B[B.length - 1].t) return; B.push({ t, r }); if (B.length > 20) B.shift(); T.rollBy = O.pid; T.goal = null; if (!T.man) T.by = O.pid;
  }
  play(T, now, dt) { const O = this.L.l.get(T.rollBy), B = T.roll; if (T.man) return; if (!O || now - B[B.length - 1].t > 3000) { T.roll = null; T.by = 0; if (T.nid[1] !== 'f') T.own.settle(T); return; } const t = now - O.lag; while (B.length > 1 && B[1].t <= t) B.shift(); const s = B[0], n = B[1]; if (t < s.t - 1500) return; this.put(T, s.r, n?.r, n ? clamp((t - s.t) / (n.t - s.t)) : 0, dt, s.t, n ? 0 : clamp((t - s.t) / 1000, 0, 0.25)); }
  put(T, A, B, u, dt, t, e) { // into the place told for this moment
    const G = this.G, s = mix(A, B, u, e), k = T.nid[1], V = this.body(T), me = G.player.pos, d = Math.hypot(s[2] - me[0], s[3] - me[1], s[4] - me[2]), b = A[1]; if (!V) return; T.seen = t; if (k === 'h') { this.gallop(V, s, b, d, dt); return; } const p = V.p; p[0] = s[2]; p[2] = s[4]; V.yaw = s[5]; const f = (V.f = s[6]), sn = Math.sin(V.yaw), cs = Math.cos(V.yaw); V.on = !!(b & ON);
    if (k === 't') { p[1] = s[3]; V.air = b & AIR ? 1 : 0; V.nose = s[7]; V.side = s[8]; V.dive = V.lean = 0; V.steer = s[9]; V.thr = s[10]; V.sus = s[11]; V.v = [sn * f, cs * f]; V.spin = V.spin.map((x) => (x + (f / 0.42) * dt) % TAU); V.own.under(V, V.own.around(V)); V.own.show(V); if (d < 140) { V.kind = G.isl.road(p[0], p[2]) < 3.3 ? 'road' : G.isl.groundKind(p[0], p[2]); V.own.stir(V, dt); } }
    else if (k === 'b') { const ph = V.ph; V.v = [sn * f, cs * f]; V.w = s[7]; V.ph = s[8]; V.arm = [s[9], s[10]]; V.jet = 0; V.own.float(V, dt); if (V.man && d < 60) V.own.strokes(V, ph, false); V.own.show(V); }
    else { p[1] = s[3]; V.air = !!(b & AIR); V.nose = s[7]; V.side = s[8]; V.rr = clamp(s[9], 0, 1); V.thr = s[10]; V.v = [sn * f, 0, cs * f]; V.ra = (V.ra + dt * (V.rr > 0.45 ? 23 * V.rr * V.rr : 15 * V.rr)) % TAU; V.pa = V.on && V.rr > 0.12 ? Math.random() * TAU : V.pa + dt * V.rr * 9; V.alt = p[1] - Math.max(G.isl.height(p[0], p[2]), G.isl.water(p[0], p[2])); V.own.show(V); if (d < 160) V.own.stir(V, dt); }
    if ((T.colT -= dt) <= 0) { T.colT = d < 45 ? 0 : 0.35; V.own.solid(V); }
  }
  gallop(m, s, b, d, dt) { const p = m.pos; for (let i = 0; i < 3; i++) p[i] = s[2 + i]; m.yaw = m.dir = s[5]; m.f = s[6]; m.vel = Math.abs(s[6]); m.nose = s[7]; m.lean = s[8]; m.w = s[9]; m.air = b & AIR ? 0.2 : 0; m.swim = !!(b & SWIM); m.d = d; m.heard = this.N.link.now(); m.own.dt = dt; m.place(); m.hoofs(dt, m.f); }
  alone(T, dt) { if (T.nid[1] === 'h' && T.m) T.m.own.gait(T.m, Math.min(dt, 0.1)); } // the rider is not drawn, the horse has to run all the same
  left(pid) { return [...this.l.values()].filter((T) => T.by === pid && T.nid[1] !== 'h').map((T) => ({ T, f: T.f || 0, air: T.air, rr: T.rr || 0 })); } // what somebody was moving who is just going
  orphans(l) { // they have gone without a word: the nearest of us lets these come to rest and writes down where
    for (const { T, f, air, rr } of l) { const r = this.N.rows.get(T.nid); if ((r && r[7] > T.seen - 400 && air !== true) || !this.L.first(T.p[0], T.p[2])) continue; this.G.later(5, () => { if (!T.by && !T.ours && this.N.ready) this.N.ask('l', T.nid, (ok) => { if (!ok) return; if (T.ours || T.by) { if (!T.ours) this.N.say('u', T.nid); return; } T.ours = true; T.goal = T.roll = null; T.on = false; const s = Math.sin(T.yaw) * f, c = Math.cos(T.yaw) * f; if (T.nid[1] === 'f') { T.v = [s, 0, c]; T.air = air; T.rr = rr; } else { T.v = [s, c]; T.awake = true; } }); }); }
  }
  // ---- once per frame
  move(T, now, dt) { // nobody drives it, but it still rolls or has been set down somewhere else
    const N = this.N; if (T.roll) this.play(T, now, dt); else if (T.goal && !T.by) this.glide(T, dt); else if (T.fix && !T.by && N.full && flat(T.p[0], T.p[2], this.G.player.pos) < 110) { const r = N.rows.get(T.nid); T.fix = false; if (r) { T.goal = [r[2], r[8].y, r[3], r[8].a]; this.jump(T); T.fix = false; } } // the floor it stands on has been built by now
  }
  update(dt) {
    const N = this.N, G = this.G, P = G.player, L = this.L, now = N.link.now(), say = (this.sayT -= dt) <= 0; if (say) this.sayT = 0.15; for (const T of this.l.values()) {
      const V = this.body(T); if (T.ours) { if (V && P.car === V) { const r = N.rows.get(T.nid), [x, z] = this.at(T); if (now - T.rowT > KEEP && (!r || Math.hypot(r[2] - x, r[3] - z) > 3)) N.touch(T); } else if (this.rests(T)) this.release(T); else if (say && L.hz >= 1.5) L.act(450, 'V', T.nid, Math.round(now) % ROUND, ...this.state(T).slice(1)); continue; }
      if (T.nid[1] === 'h') continue; if (T.early) T.early = false; else this.move(T, now, dt);
    }
    if ((this.herdT -= dt) < 0) { this.herdT = 5; for (const T of G.horses.list) { const m = T.m; if (!m || m.far || m.dead || m.ridden) continue; const r = N.rows.get(T.nid), d = r?.[8]; if (flat(r ? r[2] : T.home[0], r ? r[3] : T.home[2], m.pos) > (T.tame ? 6 : 25) || Math.abs((d ? d.h : 190) - m.hp) > 20 || (d ? d.t !== Math.round(T.trust) || !!d.m !== T.tame || !!d.e !== T.saddle : T.trust > 0 || T.tame)) N.touch(T); } } // where the horses are, now and then
    if ((this.hearT -= dt) < 0) { this.hearT = 0.05; this.sounds(); }
  }
  sounds() { // the engines of others, the nearest of each sort
    const G = this.G, A = G.audio, me = G.player.pos; if (!A.ctx || A.ctx.state !== 'running') return; const close = (l, r) => { let b = null; for (const V of l) if (V.by && V.on) { const d = Math.hypot(V.p[0] - me[0], V.p[1] - me[1], V.p[2] - me[2]); if (d < r) { r = d; b = V; } } return b; }, t = close(G.trucks.list, 170), f = close(G.flyers.list, 330);
    if (t && !A.bufs.has('kamyon_')) { G.trucks.voice(); if (A.bufs.has('kamyon')) { A.bufs.set('kamyon_', A.bufs.get('kamyon')); A.per.kamyon_ = 2; } } if (t) { t.rpm = lerp(t.rpm || 0, G.trucks.rev(t), 0.22); A.bedAt('kamyon_', t.p, 0.75 + 0.35 * Math.abs(t.thr), { to: A.sfx, rate: 0.62 + t.rpm * 1.25, slow: 0.08 }); } else A.bedAt('kamyon_', null, 0);
    if (f && !A.bufs.has('otojir_')) { G.flyers.voice(); if (A.bufs.has('otojir')) { A.bufs.set('otojir_', A.bufs.get('otojir')); A.per.otojir_ = 2; } } if (f) A.bedAt('otojir_', f.p, 0.7 + 0.3 * f.thr, { to: A.sfx, rate: 0.7 + (0.28 + 0.72 * f.thr) * 0.72, slow: 0.09 }); else A.bedAt('otojir_', null, 0);
  }
}
