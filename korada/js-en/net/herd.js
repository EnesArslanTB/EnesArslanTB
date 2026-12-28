// The animals and the ash people are the same ones for everybody. Each of them is looked after by one game, that of the player nearest to it: there it sees, walks and bites as if nobody else were on the island, and a few
// times a second the others are told where it is and what it does. In their games it is a far one (m.far): it goes where it is said to be, a little behind the time, and a hit on it is told to the game that looks after it.
// When somebody else comes nearer it goes over to them, and when its keeper leaves, the nearest of those left takes it. So whoever fights a bear has it at home and waits for nobody.
//
// One of them written down: [id, how often it has changed hands, kind, x, y, z, yaw, speed, bits, hit points, { what it is and carries }, sideways, aim, deeds...]. Once the others know it, the short form without kind and { } will do.
import { KIND, GUN } from '../game/ai.js';
import { ITEMS } from '../game/items.js';
import { ROUND, when } from './link.js';
import { clamp, damp, lerp, wrapAngle } from '../core/util.js';

const DEAD = 1, FIGHT = 2, AIM = 4, EATS = 8, ALERT = 16, STILL = 32, FIRE = 64, SIDE = 128, HOW = 256; // HOW: times 0 to 3, which way it has fallen
const TICK = 0.15, NEAR = 260, REACH = 170, SIGHT = 265, LOST = 300, QUIET = 3000; // seconds between two words at least; metres: from another player that a word is worth, one looks after it, it is made, it is put away; ms without a word until its keeper is taken to be gone
const MOODS = { idle: 1, look: 1, fight: 1, flee: 1, back: 1, raid: 1 }, r1 = (v) => Math.round(v * 10) / 10, r2 = (v) => Math.round(v * 100) / 100, num = (v) => (Number.isFinite(v) ? v : 0), away = (a, b) => Math.hypot(a[0] - b[0], a[2] - b[2]);

export class Herd {
  constructor(L) {
    this.L = L; this.N = L.N; this.G = L.G; this.by = new Map(); this.squads = new Map(); this.lostL = []; this.t = 0; this.no = 0; this.tag = (Math.random().toString(36) + '0000').slice(2, 6); this.on = false; this.sweepT = 0; const G = this.G, H = L.hears, mine = (id) => { const m = this.by.get(id); return m && !m.far ? m : null; };
    H.w = (O, ...l) => { for (const id of l) { const m = mine(id); if (m) m.told = 0; } }; // they have never seen it: everything once more
    H.h = (O, id, n, kind, x, y, z, own, pid) => { // somebody has hit it
      const m = this.by.get(id); if (!O || !m || m.dead) return; if (m.far) { if (!pid) this.N.say('q', m.pid, 'h', id, n, kind, x, y, z, own, O.pid); return; } /* it has just gone over to somebody else */ const me = pid === this.N.pid, by = me ? null : pid ? this.L.l.get(pid) : O; m.hurt(clamp(num(n), 0, 2000), { kind, from: [num(x), num(y), num(z)], src: own && me ? 'player' : 'oteki', by: own ? by : null }); if (me) { if (m.dead) G.emit('hitmark', true); } else if (own && by && !m.dead) this.offer(m, by);
    };
    H.f = (O, id, t) => { mine(id)?.burn(clamp(num(t), 0, 9), O); };
    H.K = (O, kind) => { G.emit('killed', kind, null); G.emit('hitmark', true); };
    H.g = (O, r, x) => { if (O && Array.isArray(r) && r.length > 10 && x) this.got(O, r, x); };
    H.y = (O, id, f) => { const m = mine(id); if (O && m && m.dead && m.meat) this.N.say('q', O.pid, 'Y', ...m.harvest(clamp(num(f), 0, 3)).flat()); };
    H.Y = (O, ...l) => { for (let i = 0; i + 1 < l.length; i += 2) if (ITEMS[l[i]] && l[i + 1] > 0) G.inv.give(l[i], Math.min(60, Math.round(l[i + 1]))); };
    L.acts.L = (O, id) => { const S = this.squads.get(id); if (S) S.leave = true; };
    L.acts.A = (O, id, x, y, z) => { for (const m of G.mobs) if (!m.far && !m.dead && m.o.fort?.id === id) { m.last = [x, y, z]; m.lostT = 0; m.angry = 30; if (m.state !== 'fight') { m.set('fight'); m.wait = 0.5; } } };
    L.acts.R = (O, x, y, z, from, n) => { const E = G.events, W = G.wx; if (this.N.home(x, z)) { E.raidDay = W.hour > 12 ? W.day : W.day - 1; E.warn([x, z, y], from, n); } else G.audio.play('boru', [x + Math.sin(from) * 70, y + 6, z + Math.cos(from) * 70], 1); };
  }
  // ---- what we say about ours
  word(m) {
    const p = m.pos, s = m.state, fig = s === 'fight' || s === 'raid'; let b = 0; if (m.dead) b = DEAD + (m.how || 0) * HOW; else { if (fig) b |= FIGHT; if (fig && m.last && m.lostT < 3) b |= AIM; if (s === 'idle' && m.graze === 'eating') b |= EATS; else if (s !== 'idle' || m.graze === 'idle-alert') b |= ALERT; if (m.fire > 0) b |= FIRE; if (m.face !== undefined) b |= SIDE; }
    return [r2(p[0]), r2(p[1]), r2(p[2]), r2(m.yaw), r1(m.vel), b, Math.round(m.hp)];
  }
  gear(m) { const o = { s: r2(m.scale) }; if (m.k.man) { o.g = m.gun; if (m.skin) o.l = m.skin; } else if (m.dead) o.m = m.meat.map((q) => q.n); if (m.max !== m.k.hp) o.x = Math.round(m.max); if (m.post) o.p = this.G.ai.posts.indexOf(m.post); if (m.squad) o.q = [this.team(m.squad), r1(m.squad.x), r1(m.squad.z), m.squad.leave ? 1 : 0]; return o; }
  team(S) { if (!S.id) { S.id = `${this.tag}s${this.no++}`; S.own = true; this.squads.set(S.id, S); } return S.id; }
  side(m) { return m.face !== undefined && m.vel > 0.15 ? r1(wrapAngle(m.dir - m.yaw)) : 0; }
  aim(m) { return !m.dead && m.k.man && !m.g.melee && (m.state === 'fight' || m.state === 'raid') ? r2(m.elev || 0) : 0; }
  full(m) { if (m.rec) this.tie(m); if (!m.nid) { m.nid = this.tag + (this.no++).toString(36); this.by.set(m.nid, m); } return [m.nid, m.gen, m.kind, ...this.word(m), this.gear(m), this.side(m), this.aim(m)]; }
  tell(dt) { // in the same breath as our own player, that costs the server nothing more
    this.t -= dt; const G = this.G, N = this.N; if (this.L.hz < 3) { if (this.on) { this.on = false; this.lostL = []; for (const m of G.mobs) if (!m.far) { m.told = 0; m.deeds = []; } } return; } if (!this.L.due || this.t > 0) return; this.t = TICK; this.on = true; const now = N.link.now(), l = [];
    for (const m of G.mobs) {
      if (m.far || m.ridden) continue; if (!this.L.about(m.pos, NEAR)) { m.told = 0; m.deeds = []; continue; } const w = this.word(m), sd = this.side(m), am = this.aim(m), ev = m.deeds, k = `${w.join()},${sd},${am}`, same = k === m.said && !ev.length; if (m.told && same && now - m.saidT < 1000) { m.rest = true; continue; }
      const still = m.rest && m.told ? STILL : 0; m.deeds = []; m.rest = same; m.said = k; m.saidT = now; if (!m.told) { m.told = 1; const f = this.full(m); f[8] |= still; l.push([...f, ...ev]); } else { w[5] |= still; if (ev.length || am) l.push([m.nid, m.gen, ...w, sd, am, ...ev]); else if (sd) l.push([m.nid, m.gen, ...w, sd]); else l.push([m.nid, m.gen, ...w]); }
    }
    for (const e of this.lostL) l.push(e); this.lostL = []; for (let i = 0; i < l.length; i += 80) N.say('k', Math.round(now) % ROUND, ...l.slice(i, i + 80));
  }
  lost(m) { if (!m.nid) return; if (this.by.get(m.nid) === m) this.by.delete(m.nid); if (!m.far && m.told) this.lostL.push([m.nid, m.gen]); } // it is put away
  // ---- what we hear about theirs
  hear(O, l) {
    if (!O) return; const me = this.G.player.pos, now = this.N.link.now(), t = when(now, num(l[0])), who = []; for (let i = 1; i < l.length; i++) {
      const r = l[i]; if (!Array.isArray(r)) continue; let m = this.by.get(r[0]); if (m?.ridden) continue; if (r.length < 3) { if (m?.far && m.pid === O.pid) m.drop(); continue; }
      if (m && (!m.far || m.pid !== O.pid)) { const left = m.far && !this.L.l.has(m.pid); if (!left && (r[1] < m.gen || (r[1] === m.gen && (m.far ? m.pid : this.N.pid) < O.pid))) continue; const was = !m.far; this.let(m, O.pid, r[1]); if (was) { m.buf = []; m.fresh = true; } } // two look after it: the one who took it over last keeps it
      if (!m) { if (typeof r[2] !== 'string') { if (Math.hypot(r[2] - me[0], r[4] - me[2]) < SIGHT) who.push(r[0]); continue; } m = this.make(r, O.pid); if (!m) continue; } this.note(m, r, t, now);
    }
    if (who.length && now > (O.askT || 0)) { O.askT = now + 700; this.N.say('q', O.pid, 'w', ...who.slice(0, 80)); }
  }
  state(r, t) { const i = typeof r[2] === 'string' ? 3 : 2, j = i === 3 ? 11 : 9; return { t, p: [num(r[i]), num(r[i + 1]), num(r[i + 2])], yaw: num(r[i + 3]), v: clamp(num(r[i + 4]), -15, 15), b: r[i + 5] | 0, h: num(r[i + 6]), off: num(r[j]), el: num(r[j + 1]), e: r.slice(j + 2) }; }
  note(m, r, t, now) {
    const s = this.state(r, t), B = m.buf, l = B[B.length - 1]; m.heard = now; m.gen = r[1]; if (typeof r[2] === 'string') this.wear(m, r[10] || {}); if (l) { if (t <= l.t) return; if (s.b & STILL) B.push({ ...l, v: 0, e: [], t: Math.max(l.t + 1, t - m.gap) }); else if (t - l.t < 1500) m.gap = lerp(m.gap, t - l.t, 0.25); } B.push(s); if (B.length > 24) B.shift();
  }
  wear(m, d) { if (d.x > 0) m.max = d.x; if (Array.isArray(d.m) && m.meat) m.meat.forEach((q, i) => { q.n = num(d.m[i]); }); if (Array.isArray(d.q)) { m.squad = this.squad(d.q); if (d.q[3]) m.squad.leave = true; } }
  squad(q) { let S = this.squads.get(q[0]); if (!S) { S = { id: q[0], x: num(q[1]), z: num(q[2]), from: 0, n: 0, dead: 0, m: [], t: 0, way: null, leave: false, own: false }; this.squads.set(q[0], S); } return S; }
  make(r, pid) { // comes into sight
    const G = this.G, d = r[10] || {}, q = d.p >= 0 ? G.ai.posts[d.p] : null, p = [num(r[3]), num(r[4]), num(r[5])]; if (!KIND[r[2]] || away(p, G.player.pos) > SIGHT) return null; if (r[2] === 'at') return this.horse(r, p, pid); if (q?.m) { if (!q.m.far && !q.m.dead && this.N.pid < pid) return null; q.m.drop(); }
    const o = { y: p[1], look: 'abc'.includes(d.l) ? d.l : undefined, gun: GUN[d.g] ? d.g : undefined }; if (q) { o.r = q.r; o.post = q.post; o.fort = q.fort; o.boss = q.boss; } const m = G.ai.spawn(r[2], p[0], p[2], o); if (!m) return null; m.nid = r[0]; m.scale = m.a.scale = clamp(num(d.s) || 1, 0.5, 2); m.hp = num(r[9]); m.yaw = m.a.yaw = num(r[6]); if (q) { q.m = m; m.post = q; } this.by.set(m.nid, m); this.let(m, pid, r[1]); m.fresh = true; this.wear(m, d); return m;
  }
  horse(r, p, pid) { // there are only six of them, every game knows them by their number
    const l = this.G.horses.list[+r[0].slice(1)]; if (!l || l.by) return null; if (l.m) { this.N.quiet++; l.m.drop(); this.N.quiet--; } l.x = p[0]; l.z = p[2]; l.yaw = num(r[6]); l.hp = num(r[9]) || 1; const m = this.G.horses.wake(l); if (!m) return null; m.pos[1] = p[1]; this.let(m, pid, r[1]); m.fresh = true; this.wear(m, r[10] || {}); return m;
  }
  tie(m) { if (!this.N.ready || m.nid) return; m.nid = 'h' + m.rec.id; m.gen = Math.floor(this.N.link.now() / 1000) % 1e7; this.by.set(m.nid, m); } // the one woken last counts
  want(m) { if (m.far && this.N.ready) { this.take(m, null); m.come = m.eat = 0; } } // our player lays a hand on it
  let(m, pid, gen) { m.far = true; m.pid = pid; m.gen = gen; m.heard = this.N.link.now(); m.deeds = []; m.told = 0; m.lunge = 0; m.goal = null; m.fire = 0; } // looked after by somebody else from now on
  // ---- a far one, once per frame
  live(m, dt) { try { this.walk(m, dt); } catch (e) { console.warn('herd', m.nid, e); m.drop(); } }
  walk(m, dt) {
    const G = this.G, N = this.N, B = m.buf, now = N.link.now(), P = G.player, p = m.pos; if (m.dead) m.deadT += dt; m.d = away(P.pos, p); if (now - m.heard > QUIET && N.ready) { if (m.d < REACH && !P.dead && this.L.first(p[0], p[2])) { this.take(m, null); return; } if (now - m.heard > QUIET * 2) { m.drop(); return; } } if (m.d > LOST) { m.drop(); return; } if (!B.length) return;
    const O = this.L.l.get(m.pid), want = Math.min(2600, (O ? O.late : 150) + m.gap + 45); m.lag = m.fresh ? want : damp(m.lag, want, 1.5, dt); const T = now - m.lag; if (m.fresh) this.pass(m, B[0]); while (B.length > 1 && B[1].t <= T) { B.shift(); this.pass(m, B[0]); } m.fresh = false;
    const s = B[0], n = B[1], a = m.a; if (n) { const u = clamp((T - s.t) / (n.t - s.t)), leap = away(n.p, s.p) > 12; for (let i = 0; i < 3; i++) p[i] = leap ? s.p[i] : lerp(s.p[i], n.p[i], u); m.yaw = wrapAngle(s.yaw + wrapAngle(n.yaw - s.yaw) * u); m.vel = lerp(s.v, n.v, u); } else { const e = m.dead ? 0 : clamp((T - s.t) / 1000, 0, 0.25), d = s.yaw + s.off; p[0] = s.p[0] + Math.sin(d) * s.v * e; p[1] = s.p[1]; p[2] = s.p[2] + Math.cos(d) * s.v * e; m.yaw = s.yaw; m.vel = T - s.t > 700 ? 0 : s.v; }
    a.yaw = m.yaw; if (m.dead) return; m.face = s.b & SIDE ? m.yaw : undefined; m.dir = m.yaw + s.off; m.elev = s.el; m.pa = m.yaw; if (!m.k.man) m.tilt(G.isl.normal(p[0], p[2], m.nn || (m.nn = [0, 1, 0])), dt); if (m.d < 4) { if (m.k.man) this.bar(m); else m.bar(); } if (s.b & FIRE) m.flames(dt); m.anim(dt);
  }
  bar(m) { const P = this.G.player, p = m.pos, q = P.pos; if (P.car || P.dead || Math.abs(q[1] - p[1]) > 1.4) return; const x = q[0] - p[0], z = q[2] - p[2], d = Math.hypot(x, z); if (d < 0.6 && d > 1e-4) { const k = ((0.6 - d) / d) * 0.6; q[0] += x * k; q[2] += z * k; } }
  pass(m, s) { // the picture reaches this moment
    const b = s.b; m.hp = s.h; if (b & DEAD) { if (!m.dead) m.fallen(Math.floor(b / HOW) & 3, m.fresh); return; } m.state = b & FIGHT ? 'fight' : 'idle'; m.graze = b & EATS ? 'eating' : b & ALERT ? 'idle-alert' : 'idle'; m.last = b & AIM ? this.G.player.pos : null; m.lostT = 0; m.sees = false; if (!m.fresh) for (const d of s.e) if (Array.isArray(d)) m.perform(d);
  }
  shot(id) { const m = this.by.get(id); if (!m?.far || m.dead) return null; if (m.a.gun) m.a.gun.kick = 1; else m.a.act('pistol-shoot', { speed: 1.4, fade: 0.05 }); const g = m.a.gripAt('r'); return [g[0] + Math.sin(m.yaw) * 0.35, g[1] + 0.06, g[2] + Math.cos(m.yaw) * 0.35]; } // where the flash belongs in our picture
  // ---- what our player does to a far one
  hurt(m, n, o) { if (n <= 0) return; const f = o.from || this.G.player.pos; this.N.say('q', m.pid, 'h', m.nid, r1(n), o.kind || 'darbe', r1(f[0]), r1(f[1]), r1(f[2]), o.src === 'player' ? 1 : 0); m.a.hit(Math.atan2(m.pos[0] - f[0], m.pos[2] - f[2]) - m.yaw, clamp(n / 40, 0.3, 1.2)); }
  burn(m, t) { this.N.say('q', m.pid, 'f', m.nid, r1(t)); }
  skin(m, f) { this.N.say('q', m.pid, 'y', m.nid, r2(f)); }
  credit(O, m) { this.N.say('q', O.pid, 'K', m.kind); }
  down(m) { const q = m.post, i = this.G.ai.posts.indexOf(q); if (i >= 0) this.N.mark('p' + i, 'p', q.x, q.z, q.till - this.G.time); } // a guard has fallen: nobody stands there for a while, in no game
  alarm(F) { if (this.L.l.size) this.L.act(260, 'A', F.id, ...this.G.player.pos.map(r1)); } // the horn of a base: its other guards hear it as well
  warn(b, S) { this.L.act(600, 'R', r1(b[0]), r1(b[2]), r1(b[1]), r2(S.from), S.m.length); }
  // ---- changing hands
  give(m, O) {
    const N = this.N, now = N.link.now(), w = this.full(m), x = { s: m.state, t: r1(m.dead ? m.deadT : m.t), h: m.home.map(r1) }; w[1] = m.gen + 1; if (m.angry > 0) x.a = Math.round(m.angry); if (m.wi) x.w = m.wi; if (m.o.bomb) x.b = m.o.bomb; if (m.squad?.way) x.y = m.squad.way; if (m.fire > 0) x.f = r1(m.fire); if (m.bagged) x.k = 1; if (m.hungry) x.u = 1; N.say('q', O.pid, 'g', w, x); const s = this.state(w, now); this.let(m, O.pid, w[1]); m.heard = now + 700; m.buf = [s]; m.lag = 0; m.gap = 220; m.fresh = false;
  }
  got(O, r, x) {
    let m = this.by.get(r[0]); if (m && (!m.far || r[1] < m.gen)) return; if (!m) m = this.make(r, O.pid); if (!m) return; const p = m.pos, q = [num(r[3]), num(r[4]), num(r[5])]; if (away(p, q) > 5 || Math.abs(p[1] - q[1]) > 3) for (let i = 0; i < 3; i++) p[i] = q[i]; m.gen = r[1]; m.hp = num(r[9]); this.wear(m, r[10] || {}); if (r[8] & DEAD && !m.dead) m.fallen(Math.floor(r[8] / HOW) & 3, false); if (Array.isArray(x.y) && m.squad) m.squad.way = x.y; this.take(m, x);
  }
  take(m, x) { // from now on it is looked after here. x: what its keeper said, null when that one is gone
    const G = this.G, s = x && MOODS[x.s] ? x.s : m.state; if (!x) m.gen++; m.far = false; m.pid = 0; m.told = 0; m.said = ''; m.deeds = []; m.buf = []; m.heldT = G.time + 2.5; m.think = 0; m.face = undefined; m.goal = null; m.dir = m.yaw; m.want = m.vel; m.lunge = 0; m.back = 0; m.lostT = 0; if (m.dead) { m.bagged = x ? !!x.k : m.deadT > 1.6; m.deadT = x ? num(x.t) : Math.max(20, m.deadT); return; }
    m.wait = Math.max(m.wait, 0.35); m.home = Array.isArray(x?.h) ? x.h.map(num) : m.post ? [m.post.x, m.pos[1], m.post.z] : [...m.pos]; m.angry = num(x?.a); m.state = m.squad && !m.squad.over ? 'raid' : s === 'raid' ? 'idle' : s; m.seen = m.state === 'fight' ? 1.2 : 0; m.shout = m.state === 'fight'; m.last = m.state === 'fight' || m.state === 'raid' || m.state === 'flee' ? [...G.player.pos] : null; m.t = num(x?.t); m.wi = num(x?.w); m.o.bomb = num(x?.b); m.fire = num(x?.f); m.hungry = !!x?.u;
  }
  better(m) { // is somebody else nearer? Then it goes over to them
    const G = this.G, P = G.player; if (!this.N.ready || !this.L.l.size || m.ridden || m.rec?.ours || m.come > 0 || m.eat > 0 || m.lunge > 0 || G.time < m.heldT) return false; const d = P.dead || P.sleepT > 0 || G.camp.inside(P.pos) ? 1e9 : away(P.pos, m.pos), O = this.nearest(m.pos, Math.min(150, m.state === 'fight' && m.sees && d < 30 ? d * 0.5 - 2 : d * 0.8 - 3), true); if (!O) return false; this.give(m, O); return true;
  }
  nearest(p, r, fit) { let b = null; for (const O of this.L.l.values()) { if (!O.here || O.dead || !O.buf.length || (fit && (O.sleepT > 0 || this.G.camp.inside(O.pos)))) continue; const d = away(O.buf[O.buf.length - 1].p, p); if (d < r) { r = d; b = O; } } return b; }
  offer(m, O) { const P = this.G.player, d = P.dead ? 1e9 : away(P.pos, m.pos), q = away(O.pos, m.pos); if (O.here && !O.dead && q < REACH && !m.ridden && (q < d * 1.3 || !(m.state === 'fight' && m.sees))) this.give(m, O); } // it turns to whoever has hit it
  leave(m) { if (!this.N.ready || m.far || m.ridden) return false; const O = this.nearest(m.pos, REACH, false); if (!O) return false; this.give(m, O); return true; } // too far away from us, but not from everybody
  orphans(pid) { const t = this.N.link.now() - QUIET + 200; for (const m of this.by.values()) if (m.far && m.pid === pid) m.heard = Math.min(m.heard, t); } // whoever looked after these is gone
  again() { const t = this.N.link.now(); for (const m of this.by.values()) { m.told = 0; if (m.far) m.heard = t; } } // after a cut line everybody says everything once more
  // ---- once per frame
  update(dt) {
    this.tell(dt); if ((this.sweepT -= dt) > 0) return; this.sweepT = 1; for (const [id, S] of this.squads) { if (S.own) { if (S.leave && !S.said) { S.said = true; this.L.act(600, 'L', id); } } else { S.t += 1; if (S.t > 420) S.leave = true; } if (!this.G.mobs.some((m) => m.squad === S)) this.squads.delete(id); }
  }
}
