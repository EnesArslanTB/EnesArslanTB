// The raiders' airship for everybody. There is only one: when it comes follows from the hour of the island, and one of the games flies it, its keeper. The others are told where it is and let their picture of it follow.
// Every game sees for itself whether the gunners can see its own player and has them fire at that one; the keeper says whom each of the two guns is after. A hit is told to the keeper, who counts.
// Where it falls and what lies in its wreck are rows of the island's table (kind g) from the moment it goes down, so everybody sees it fall in the same place, and whoever comes later finds the wreck.
//
// The wreck: { y: the ground, a: yaw at the end, t: when it lands (ms), T: seconds of falling, f: from where, w: yaw at the beginning, s: side, p: tilt, n: which one it was }. Its chests, <wreck>.<0 to 2>: { s: what is in it }.
import { ROUND, when } from './link.js';
import { clamp, damp, dampAngle, hash2, wrapAngle } from '../core/util.js';

const GONE = 3500, LIES = 1700, MODES = ['gez', 'av', 'git'], OUT0 = 4, OUT1 = 8, BURN = 16; // ms without a word until its keeper is taken to be gone; seconds a wreck lies there; what the bits mean
const r1 = (v) => Math.round(v * 10) / 10, r2 = (v) => Math.round(v * 100) / 100, r3 = (v) => Math.round(v * 1000) / 1000, num = (v, d = 0) => (Number.isFinite(v) ? v : d);

export class Ash {
  constructor(N) {
    this.N = N; this.G = N.G; this.pid = 0; this.gen = 0; this.no = 0; this.done = 0; this.heard = 0; this.r = null; this.sayT = 0; this.seenT = 0; this.lateT = 0; this.sweepT = 0; this.blows = new Map(); this.blowT = 0; const L = N.others;
    L.acts.G = (O, w, ...m) => { if (!O) return; if (w === 's') this.state(O, ...m); else if (w === 'x') this.away(O, m[0]); else if (w === 'b') this.G.ash.burst(m[0] ? 1 : 0, O); }; // to everybody: where it is; that it has left; that a gun fires at them
    L.hears.G = (O, w, ...m) => { if (!O) return; if (w === 'd') { this.G.ash.drop(O.pid === this.pid); return; } if (!this.mine) { if (w === 'h' && !m[3] && this.pid !== O.pid && this.G.ash.s) this.N.say('q', this.pid, 'G', 'h', m[0], m[1], m[2], 1); return; } /* a hit for somebody who flies it by now is passed on, once */ if (w === 'v') this.G.ash.seen(O.pid, m.slice(0, 3).map((v) => num(v))); else if (w === 'h') this.G.ash.harm(clamp(num(m[0]), 0, 2000), String(m[1]), !!m[2]); else if (w === 'o') this.G.ash.lose(O.pid); }; // to us alone: a bomb is dropped on us; and to the keeper: it sees them, they have hit it, they are out of it
    L.ticks.push((dt) => this.update(dt));
  }
  get mine() { return !this.N.live || this.pid === this.N.pid; } // do we fly it?
  get me() { return this.N.live ? this.N.pid : 0; }
  rank(but) { let n = 0; for (const k of this.N.others.l.keys()) if (k < this.N.pid && k !== but) n++; return Math.min(n, 9); } // how many are asked before us
  // ---- when it comes
  due(t) { for (let d = Math.floor(t / 24); ; d++) if (hash2(d, 91) < 0.55 || !(d < t / 24 + 40)) { const a = d * 24 + 7.6 + 7 * hash2(d, 92); if (!(a <= t)) return a; } } // for everybody the same: on more than every second day, between half past seven and half past two
  wait(dt) { // it is not there: is it time?
    const A = this.G.ash, t = this.G.wx.time; if (t < A.next) { this.lateT = 0; return; } this.lateT += dt; const no = Math.round(A.next * 10); if (this.lateT > 60 || t - A.next > 1 || no === this.done) { A.next = this.due(t); this.lateT = 0; return; } if (this.lateT > this.rank(0) * 2.5) this.start(no);
  }
  start(no) { const A = this.G.ash; this.no = no; this.gen = 0; this.pid = this.N.pid; this.blows.clear(); A.come(); A.next = this.due(this.G.wx.time); this.lateT = 0; this.sayT = 0; }
  // ---- the keeper tells
  tell(S) {
    const b = Math.max(0, MODES.indexOf(S.mode)) + (S.out[0] ? OUT0 : 0) + (S.out[1] ? OUT1 : 0) + (S.burn > 0 ? BURN : 0); this.N.say('a', 0, 'G', 's', this.no, this.gen, Math.round(this.N.link.now()) % ROUND, r1(S.p[0]), r1(S.p[1]), r1(S.p[2]), r3(S.yaw), r3(S.w), r2(S.v), r2(S.vy), Math.round(S.hp), b, S.tg[0], S.tg[1], Math.round(S.t), Math.round(S.eng[0]), Math.round(S.eng[1]));
  }
  left(S) { if (this.N.live) { this.done = this.no; if (this.mine && this.N.ready && S.mode !== 'dus') this.N.say('a', 0, 'G', 'x', this.no); } } // it has flown away
  // ---- the others hear
  state(O, no, gen, c, x, y, z, yaw, w, v, vy, hp, b, g0, g1, t, e0, e1) {
    const G = this.G, A = G.ash, now = this.N.link.now(); let S = A.s; if (!this.N.ready || no === this.done || ![x, y, z, yaw, gen].every(Number.isFinite)) return; if (S) { if (S.mode === 'dus') return; const his = this.pid; if (O.pid !== his && (gen < this.gen || (gen === this.gen && O.pid > his))) return; /* two fly it: the one who took it over last keeps it */ if (no !== this.no) { this.pid = O.pid; A.gone(); S = null; } /* a new one already */ }
    const fresh = !S; this.no = no; this.pid = O.pid; this.gen = gen; this.heard = now; this.r = { t: when(now, num(c)), p: [x, y, z], yaw, w: clamp(num(w), -1, 1), v: clamp(num(v), 0, 40), vy: clamp(num(vy), -20, 20) }; if (fresh) { S = A.come({ at: [x, y, z], yaw, quiet: !(num(t, 99) < 25) }); A.next = this.due(G.wx.time); }
    S.t = num(t); S.hp = num(hp, S.hp); S.v = this.r.v; S.w = this.r.w; S.vy = this.r.vy; S.tg = [num(g0), num(g1)]; S.eng = [num(e0), num(e1)]; S.burn = b & BURN ? 2.5 : 0; [OUT0, OUT1].forEach((k, i) => { if (b & k && !S.out[i]) { if (fresh) { S.out[i] = true; S.tip = (S.tip || 0) + (i ? 0.06 : -0.06); } else A.stall(S, i); } }); A.turn(S, MODES[b & 3] || 'gez', fresh);
  }
  away(O, no) { const A = this.G.ash; if (no !== this.no || this.mine) return; this.done = no; if (A.s && A.s.mode !== 'dus') A.gone(); }
  follow(S, dt) { // our picture of it: on its way, and drawn towards where it is said to be
    const r = this.r; if (!r) return; /* nobody has said yet where it is */ const u = clamp((this.N.link.now() - r.t) / 1000, 0, 6), m = r.yaw + (r.w * u) / 2, to = [r.p[0] + Math.sin(m) * r.v * u, r.p[1] + r.vy * u, r.p[2] + Math.cos(m) * r.v * u], far = Math.hypot(to[0] - S.p[0], to[2] - S.p[2]) > 120; S.yaw = far ? r.yaw : dampAngle(wrapAngle(S.yaw + r.w * dt), r.yaw + r.w * u, 1.8, dt);
    const v = [Math.sin(S.yaw) * r.v, r.vy, Math.cos(S.yaw) * r.v]; for (let i = 0; i < 3; i++) S.p[i] = far ? to[i] : damp(S.p[i] + v[i] * dt, to[i], 1.8, dt);
  }
  // ---- what our player has to do with it
  sight(p, now) { const t = this.G.time; if (this.mine) this.G.ash.seen(this.me, [...p]); else if (now || t - this.seenT > 0.5) { this.seenT = t; this.N.say('q', this.pid, 'G', 'v', r1(p[0]), r1(p[1]), r1(p[2])); } } // it sees us
  hit(n, part, fire) { if (this.mine) { this.G.ash.harm(n, part, fire); return; } const h = this.blows.get(part) || [0, false]; h[0] += n; h[1] ||= fire; this.blows.set(part, h); } // several in a tenth of a second are told as one
  out() { if (this.mine) this.G.ash.lose(this.me); else this.N.say('q', this.pid, 'G', 'o'); } // our player is dead
  fires(i) { if (this.N.live) this.N.others.act(500, 'G', 'b', i); }
  bomb(pid) { if (pid === this.me) this.G.ash.drop(true); else this.N.say('q', pid, 'G', 'd'); }
  // ---- going down
  fell(S) { // we have flown it: the place, the hour and what is in the chests are settled now. true: it falls when the island has said so
    const N = this.N, G = this.G; if (!N.live) return false; this.done = this.no; const id = `g${N.tag}.${(N.n++).toString(36)}`, sec = S.T + LIES, [x, y, z] = S.spot; for (let i = 0; i < 3; i++) N.mark(`${id}.${i}`, 'g', x, z, sec, { s: N.sky.short(G.ash.loot()) });
    N.mark(id, 'g', x, z, sec, { y: r2(y), a: r3(S.yaw + 0.12 * S.side * S.T), t: Math.round(N.link.now() + S.T * 1000), T: r2(S.T), f: S.p.map(r1), w: r3(S.yaw), s: S.side, p: r2(S.tip || 0), n: this.no }); this.change(N.rows.get(id)); return true;
  }
  boxes(id) { return [0, 1, 2].map((i) => this.N.fill({ s: Array(12).fill(null) }, this.N.rows.get(`${id}.${i}`)?.[8]?.s)); }
  change(r) { // a row of the wreck
    const [id, , x, z, , , who, , d] = r, A = this.G.ash, i = id.split('.')[2]; if (!d || d.m) return; /* m: something newer than this game */ if (i !== undefined) { const w = A.w; if (w?.id && id.startsWith(w.id + '.') && this.N.held !== id) { const C = w.box[+i]; if (C) { C.box.s = this.N.fill(C.box, d.s); if (this.G.deploy.open === C.box) this.G.ui.dirty(); } } return; } if (A.w?.id === id || A.s?.id === id) return;
    const rest = (num(d.t) - this.N.link.now()) / 1000; this.done = Math.max(this.done, num(d.n)); if (rest > 0.3) A.tumble({ id, who, x, y: num(d.y), z, rest, T: clamp(num(d.T, 8), 1, 30), from: Array.isArray(d.f) ? d.f.map((v) => num(v)) : [x, 80, z], yaw: num(d.w), side: d.s < 0 ? -1 : 1, tip: clamp(num(d.p), -1, 1) }); else { if (A.s) A.gone(); A.clear(); A.rest(x, num(d.y), z, num(d.a), -rest, this.boxes(id), id); }
  }
  gone(id) { const A = this.G.ash; if (A.w?.id === id) A.clear(); }
  row(o, id, was, who, now) { return [id, 'g', was[2], was[3], 1, was[5], who, now, { s: this.N.sky.short(o.box.s) }]; }
  look(C) { // true: the chest is being asked for and opens by itself a moment later
    const N = this.N, G = this.G, w = G.ash.w; if (!N.ready || !C.nid) return false; if (N.held === C.nid) return false; if (N.dirty.has(C)) { N.dirty.delete(C); N.write(C); } N.peek(C.nid, C.box, 'Somebody else is looking in it', (r) => { if (!r || G.ash.w !== w) return false; N.store(r); C.box.s = N.fill(C.box, r[8].s); C.open = true; G.audio.play('sandik', C.p); G.emit('supply'); return true; }); return true;
  }
  near(x, z) { const N = this.N, p = this.G.player.pos; return !N.live || (N.ready && Math.hypot(p[0] - x, p[2] - z) < 260 && N.others.first(x, z)); } // is it for us to see to what happens there?
  // ---- coming to the island, somebody leaving, and once per frame
  land() { const A = this.G.ash; if (A.s) A.gone(); if (!A.w?.id) A.clear(); A.next = this.due(this.G.wx.time); this.lateT = 0; }
  lost(pid) { const S = this.G.ash.s; if (!S) return; S.T.delete(pid); if (pid === this.pid) this.heard = Math.min(this.heard, this.N.link.now() - GONE); }
  again(was) { if (!this.G.ash.s) return; const now = this.N.link.now(); if (this.pid === was) { this.pid = 0; this.r = null; this.heard = now - GONE + 1600; } else this.heard = now; } // after a cut line. was: our number before it. If we flew the ship, somebody else may do so by now: we listen for a moment, and go on when nobody says anything
  update(dt) {
    const N = this.N, G = this.G, A = G.ash, S = A.s; if (!N.ready) return; if ((this.sweepT -= dt) < 0) { this.sweepT = 2; this.sweep(); } if (!S || S.mode === 'dus') { this.blows.clear(); return; } if (this.blows.size && (this.blowT -= dt) < 0) { this.blowT = 0.1; const l = [...this.blows]; this.blows.clear(); for (const [part, h] of l) if (this.mine) A.harm(h[0], part, h[1]); else N.say('q', this.pid, 'G', 'h', r1(h[0]), part, h[1] ? 1 : 0); if (A.s !== S || S.mode === 'dus') return; }
    if (this.mine) { if ((this.sayT -= dt) < 0) { this.sayT = S.mode === 'av' ? 0.5 : 1; this.tell(S); } return; } if (N.link.now() - this.heard > GONE + this.rank(this.pid) * 900) { this.pid = N.pid; this.gen++; this.sayT = 0; A.adopt(S); } // nobody flies it any more: we do
  }
  sweep() { // a wreck that is empty goes when nobody is about
    const N = this.N, w = this.G.ash.w, p = this.G.player.pos; if (!w?.id || w.t < 90 || Math.hypot(p[0] - w.x, p[2] - w.z) < 75 || N.others.about([w.x, 0, w.z], 75) || !this.near(w.x, w.z)) return; const l = [0, 1, 2].map((i) => `${w.id}.${i}`); if (l.some((id) => N.rows.get(id)?.[8]?.s?.some((s) => s))) return; for (const id of [w.id, ...l]) if (N.rows.has(id)) { N.drop(id); N.sent.delete(id); N.say('d', id, 3); } this.G.ash.clear();
  }
}
