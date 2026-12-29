// The other people on the island. Every game tells the rest where its own player is, what they do and what they hold; out of that each game plays a figure, a little behind the time, so that
// there is always a next place to go to. A hit is told to the game of the one who was hit: only that one knows what they wear and how they are.
import { ITEMS } from '../game/items.js';
import { Player } from '../game/player.js';
import { manParts, rayParts } from '../game/ai.js';
import { OUTFIT } from '../gfx/chars.js';
import { T } from '../gfx/fx.js';
import { el } from '../ui/hud.js';
import { glyph } from '../ui/glyphs.js';
import { told, word } from '../game/looks.js';
import { signClip } from '../game/signs.js';
import { SHIELD } from './guard.js';
import { settings } from '../core/settings.js';
import { ROUND, when } from './link.js';
import { add, clamp, damp, lerp, qrot, smooth, wrapAngle } from '../core/util.js';

const ACTS = ['interact', 'spear-thrust', 'one-hand-slash-combo', 'mining', 'hammering', 'chop-tree', 'pistol-shoot', 'rifle-fire', 'pistol-reload', 'rifle-reload', 'grenade-throw'], BLOWS = [['wood', 'balta'], ['stone', 'kazma'], ['wood', 'odun'], ['stone', 'tas'], ['metal', 'demir'], ['dirt', 'toprak'], ['flesh', 'et']];
const GROUND = 1, LOW = 2, SWIM = 4, RUN = 8, DEAD = 16, ADS = 32, TORCH = 64, SLEEP = 128, CLIMB = 256, LOADS = 512, DRAWN = 1024, LAMP = 2048, STILL = 4096, DOWN = 8192; // what is told about a player besides the place, one bit each; STILL: nothing had changed for a while before this
const NAMES = 80, MATE = 440, R = Math.random, SEEN = (c) => !c.pass && !c.water && !(c.node && c.t === 1 && c.r < 0.22);
const r1 = (v) => Math.round(v * 10) / 10, r2 = (v) => Math.round(v * 100) / 100, r3 = (v) => Math.round(v * 1000) / 1000, esc = (s) => String(s).replace(/[&<>"']/g, (c) => `&#${c.charCodeAt(0)};`);
const near = (a, b, r) => (a[0] - b[0]) ** 2 + (a[2] - b[2]) ** 2 < r * r;

export class Other extends Player { // walks and acts like one's own player, but by what is heard about them; for blows, shots and animals they are one more body in the list
  constructor(L, pid, uid, name, look) {
    super(L.G); this.L = L; this.pid = pid; this.uid = uid; this.name = name; this.look = Array.isArray(look) ? look : []; this.far = true; this.third = true; this.kind = 'oyuncu'; this.k = { man: true, name, r: 0.3 }; this.o = {}; this.foe = false; this.state = 'oyuncu'; this.mid = 1.15; this.acc = 0; this.max = 100; this.scale = 1; this.here = false; this.buf = []; this.late = 120; this.gap = 160; this.lag = 400; this.held = null; this.did = -1; this.bits = GROUND; this.pull = 0; this.fresh = true; this.light = null; this.lamp = null; this.tag = null; this.over = ''; this.said = ''; this.saidT = 0; this.seeT = 0; this.clear = false; this.vis = 0; this.stepK = 0; this.ride = this.T = null;
  }
  get a() { return this.actor; }
  get mate() { return this.L.N.team.has(this.uid); } // of our own team: nothing of ours can hurt them
  get guarded() { return this.look.includes(SHIELD); } // has only just come to the island (guard.js)
  inHand() { return this.held ? { id: this.held } : null; }
  get drawn() { return this.pull; }
  get loads() { return !!(this.bits & LOADS); }
  // ---- what is heard
  hear(m) { // x, y, z, clock, yaw, pitch, bits, speed x and z, what is held, blows so far, and what they ride
    const now = this.L.N.link.now(), t = when(now, m[3]), B = this.buf, l = B[B.length - 1], s = { p: [m[0], m[1], m[2]], t, yaw: m[4] || 0, pitch: m[5] || 0, bits: m[6] | 0, vx: m[7] || 0, vz: m[8] || 0, held: m[9] && ITEMS[m[9]] ? m[9] : null, did: m[10] | 0, ride: m[11] || null, more: m.slice(12) }, late = clamp(now - t - Math.max(0, performance.now() - this.L.drawn - 60), 0, 3000); /* while our own picture hangs, words wait at our door: that says nothing about the line */
    if (this.here) this.late = lerp(this.late, late, late > this.late ? 0.5 : l ? 1 - Math.exp(-Math.max(0, t - l.t) / 1500) : 0.04); /* the first word may be an old one; what was slow once is forgotten within seconds */ if (l) { if (t <= l.t) return; if (s.bits & STILL) B.push({ ...l, vx: 0, vz: 0, t: Math.max(l.t + 1, t - this.gap) }); else if (t - l.t < 2600) this.gap = lerp(this.gap, t - l.t, 0.25); } B.push(s); if (B.length > 30) B.shift(); if (!this.here) this.come();
  }
  come() { this.here = true; this.fresh = true; this.G.mobs.push(this); }
  go() { // out of sight
    const G = this.G, a = this.actor; this.here = false; this.buf = []; this.did = -1; const i = G.mobs.indexOf(this); if (i >= 0) G.mobs.splice(i, 1); if (this.T) this.L.ride(this, null); if (a) { G.hold(a, null); if (a.itemInst !== undefined) { G.inst.remove(a.itemInst); a.itemInst = undefined; } G.chars.dress(a, []); G.chars.remove(a); this.actor = null; } if (this.light) { G.fx.unlight(this.light); this.light = null; } if (this.lamp) { G.fx.unlight(this.lamp); this.lamp = null; } this.tag?.remove(); this.tag = null; if (this.u) { G.use.remove(this.u); this.u = null; }
  }
  pass(s) { // the picture reaches this moment
    const G = this.G, was = this.bits, b = (this.bits = s.bits); this.held = s.held; this.swim = !!(b & SWIM); this.ground = !!(b & GROUND); this.run = !!(b & RUN); this.ads = !!(b & ADS); this.sleepT = b & SLEEP ? 1 : 0; this.down = !!(b & DOWN); if (this.did !== s.did) { const first = this.did < 0; this.did = s.did; if (!first && this.actor && !this.dead) this.swing(ACTS[s.did % 16] || ACTS[0]); } if ((s.ride?.[0] || null) !== (this.ride?.[0] || null) || s.ride) this.L.ride(this, s.ride, s);
    const dead = !!(b & DEAD); if (dead !== this.dead) { this.dead = dead; this.deadT = 0; const a = this.actor; if (a) { a.stopAct(); if (dead) a.play(R() < 0.5 ? 'death-a' : 'death-b', { loop: false, fade: this.fresh ? 0 : 0.15, speed: 1.7 }); else a.play('idle', { fade: 0 }); } if (dead && !this.fresh) G.audio.play('olumses', this.pos, 0.9); if (!dead) this.fresh = true; } void was;
  }
  // ---- once per frame
  live(dt) {
    const G = this.G, B = this.buf; if (!this.here || !B.length) return; const want = Math.min(2600, this.late + this.gap + 45); this.lag = this.fresh ? want : damp(this.lag, want, 1.5, dt); const now = this.L.N.link.now() - this.lag; if (this.did < 0) this.pass(B[0]); while (B.length > 1 && B[1].t <= now) { B.shift(); this.pass(B[0]); } const s = B[0], n = B[1], p = this.pos, y0 = p[1]; let vx = s.vx, vz = s.vz, u = 0, leap = false;
    if (n) { u = clamp((now - s.t) / (n.t - s.t)); leap = Math.hypot(n.p[0] - s.p[0], n.p[2] - s.p[2]) > (s.ride && n.ride ? 60 : 12) || !!((s.bits ^ n.bits) & DEAD); for (let i = 0; i < 3; i++) p[i] = leap ? s.p[i] : lerp(s.p[i], n.p[i], u); this.yaw = wrapAngle(s.yaw + wrapAngle(n.yaw - s.yaw) * u); this.pitch = lerp(s.pitch, n.pitch, u); vx = lerp(s.vx, n.vx, u); vz = lerp(s.vz, n.vz, u); if (leap) this.fresh = true; } else { const e = this.dead || this.ride ? 0 : clamp((now - s.t) / 1000, 0, 0.25); p[0] = s.p[0] + s.vx * e; p[1] = s.p[1]; p[2] = s.p[2] + s.vz * e; this.yaw = s.yaw; this.pitch = s.pitch; if (now - s.t > 600) vx = vz = 0; }
    if (this.T) this.L.N.fleet.put(this.T, s.ride, n && !leap ? n.ride : null, u, dt, s.t, n ? 0 : clamp((now - s.t) / 1000, 0, 0.25)); if (this.car?.V) this.car.own.put(this); this.vel = [vx, dt > 0 ? (p[1] - y0) / dt : 0, vz]; this.speed = Math.hypot(vx, vz); this.crouch = damp(this.crouch, this.bits & LOW ? 1 : 0, 11, dt); this.eye = lerp(1.63, 1.02, this.crouch); this.camY = p[1]; this.pull = damp(this.pull, this.bits & DRAWN ? 1 : 0, 7, dt); this.lad = this.bits & CLIMB ? { n: [Math.sin(this.yaw), Math.cos(this.yaw)] } : null; this.climbV = clamp(this.vel[1] / 2, -1, 1);
    const me = G.player.pos, d = Math.hypot(p[0] - me[0], p[1] - me[1], p[2] - me[2]); this.d = d; if (!this.actor && (d > 420 || !this.figure())) { if (this.T) this.L.N.fleet.alone(this.T, dt); return; } const a = this.actor; if (this.fresh) { this.fresh = false; a.yaw = this.yaw + Math.PI; a.force = true; } this.animate(dt); if (this.worn !== this.look) { this.worn = this.look; G.chars.dress(a, this.look.filter((id) => OUTFIT[id])); G.chars.dye(a, told(this.look)); } this.lights(dt, a); if (!this.dead && !this.car && !this.swim) { this.steps(dt, d); this.bar(); }
  }
  figure() { const a = this.G.chars.spawn('hero'); if (!a) return false; this.actor = a; a.play('idle', { loop: true }); if (this.dead) a.play('death-a', { loop: false, fade: 0, speed: 9 }); a.yaw = this.yaw + Math.PI; a.force = true; this.worn = null; this.stance = null; return true; }
  lights(dt, a) { // a torch or a lantern in the hand
    const G = this.G, b = this.dead || this.swim || this.sign ? 0 : this.bits, tor = !!(b & TORCH) && this.d < 260, fen = !!(b & LAMP) && this.d < 260; if (tor) { const q = [0, 0, 0, 1], g = a.gripAt('r', q), p = add(g, qrot([], q, [0, 1, 0]), 0.36); if (!this.light) this.light = G.fx.light(...p, 15, [12, 5.2, 1.7]); const l = this.light; l.x = p[0]; l.y = p[1] + 0.15; l.z = p[2]; G.fx.still(T.flame, [p[0], p[1] + 0.07, p[2]], 0.1, [1, 0.45, 0.12], 0.95, [0, 1, 0], 0.2, 0.02); if (R() < dt * 5) G.fx.embers(p, 1, 0.3); } else if (this.light) { G.fx.unlight(this.light); this.light = null; }
    if (fen) { const g = a.gripAt('r'), s = Math.sin(this.yaw), c = Math.cos(this.yaw), k = Math.cos(this.pitch) * 2.6; if (!this.lamp) this.lamp = G.fx.light(g[0], g[1], g[2], 11, [6.4, 5.6, 4.2]); const l = this.lamp; l.flick = 0; l.x = g[0] - s * k; l.y = g[1] + 0.35 + Math.sin(this.pitch) * 2.6; l.z = g[2] - c * k; G.fx.still(T.glow, [g[0] - s * 0.12, g[1], g[2] - c * 0.12], 0.13, [1, 0.86, 0.6], 0.8); } else if (this.lamp) { G.fx.unlight(this.lamp); this.lamp = null; }
  }
  steps(dt, d) { // heard close by, less so when they sneak
    if (d > 26 || !this.ground || this.speed < 0.6 || this.lad) return; this.stepK += this.speed * dt; const low = this.crouch > 0.5, L = this.speed > 4.6 ? 2.35 : low ? 1.1 : 1.65; if (this.stepK < L) return; this.stepK = 0; const G = this.G, p = this.pos, c = G.phys.support(p[0], p[2], p[1] + 0.1, 0.18, 0.2, G.phys.near(p[0] - 0.5, p[2] - 0.5, p[0] + 0.5, p[2] + 0.5, [])).c; G.audio.tread(c ? (c.mat === 'wood' ? 'tahta' : c.mat === 'metal' ? 'metal' : 'tas') : G.isl.groundKind(p[0], p[2]), p, this.speed > 4.6 ? 1 : low ? 0.25 : 0.6);
  }
  bar() { // nobody walks through somebody else
    const P = this.G.player, p = this.pos, q = P.pos; if (P.car || P.dead || Math.abs(q[1] - p[1]) > 1.4) return; const dx = q[0] - p[0], dz = q[2] - p[2], d = Math.hypot(dx, dz); if (d < 0.56 && d > 1e-4) { const k = ((0.56 - d) / d) * 0.6; q[0] += dx * k; q[2] += dz * k; }
  }
  // ---- being hit
  parts() { const s = this.sign?.at; return manParts(this.actor, s ? [s[0], s[4], s[2]] : this.pos, 1, this.dead); }
  ray(o, d, max, pad = 0) { return this.actor && !this.mate ? rayParts(this.parts(), o, d, max, pad) : null; }
  hurt(n, o = {}) { if (this.dead || n <= 0 || this.mate || this.G.camp.inside(this.pos)) return; const f = o.from || this.G.player.pos, N = this.L.N, foe = o.src !== 'player'; if (!foe) { /* by our own hand */ if (this.guarded) { N.guard.spared(this); return; } if (!N.guard.raise()) return; this.L.safe = 0; } N.say('q', this.pid, 'v', r1(n), o.kind || 'darbe', o.bleed ?? (o.kind === 'mermi' ? 0.35 : 0.3), r1(f[0]), r1(f[1]), r1(f[2]), foe ? 1 : 0); if (this.actor) this.actor.hit(Math.atan2(this.pos[0] - f[0], this.pos[2] - f[2]) - this.actor.yaw, clamp(n / 40, 0.3, 1.2)); }
  update() { /* live() does it */ } drop() { /* goes when the server says so */ } set() { /* minds of their own */ } burn() { /* the arrow has done enough */ } harvest() { return []; }
}

export class Others {
  constructor(N) {
    this.N = N; const G = (this.G = N.G); this.l = new Map(); this.hz = 2; this.sayT = 0; this.restT = 9; this.said = ''; this.still = false; this.did = 0; this.what = 0; this.lookT = 0; this.worn = ''; this.safe = 0; this.wasDead = false; this.foe = null; this.root = null; this.due = false; this.drawn = performance.now(); this.ticks = []; // safe: until when nobody can hurt us; foe: who hit us last
    this.acts = { // what others do that is over in a moment: who, and what they said about it
      s: (O, ...m) => this.shoots(O, ...m),
      t: (O, id, x, y, z, vx, vy, vz) => { if (ITEMS[id]?.fuse) G.combat.throwAt(id, [x, y, z], [vx, vy, vz], 'oteki', true); },
      x: (O, x, y, z, r, dmg, own) => G.combat.explode([x, y, z], clamp(r, 0, 20), clamp(dmg, 0, 400), 0, 'oteki', own && O ? O : true),
      f: (O, id, dx, dz) => { const n = G.nat.byId.get(id); if (n && !n.gone && n.inst !== undefined) G.combat.tip(n, dx, dz, O?.mate ? 'dost' : true); },
      w: (O, k, x, y, z) => { const b = BLOWS[k]; if (!b) return; G.fx.impact(b[0], [x, y, z], [0, 0.6, 0], 0.7); G.audio.play(b[1], [x, y, z], 0.8); },
    };
    this.hears = { // what somebody says to us alone
      v: (O, n, kind, bleed, x, y, z, foe) => { const P = G.player; if (!O || P.dead || O.mate || this.calm || (!foe && (N.guard.on || O.guarded))) return; this.foe = { by: O.name, pid: O.pid, t: G.time }; P.hurt(clamp(n, 0, 250), { kind, bleed, from: [x, y, z], by: O.name, pid: O.pid }); },
      M: (O, ...l) => N.team.pinned(O, l),
      N: (O) => N.visit.came(O),
      T: (O, e, w) => N.team.helped(O, e, w),
      k: (O) => { if (!O) return; G.emit('hitmark', true); G.ui.toast(`${O.name} has died`, 'task'); },
    };
    G.on('dead', (o) => { const f = this.foe; if (!N.ready || !o) return; if (!o.pid && f && G.time - f.t < 20) { o.by = f.by; o.pid = f.pid; } if (o.pid) N.say('q', o.pid, 'k'); });
  }
  get many() { return this.l.size + 1; }
  // ---- who is there
  list(l) { for (const O of this.l.values()) O.go(); this.l.clear(); for (const m of l) this.add(m[0], m[1], m[2], m[3]); }
  add(pid, uid, name, look) { const O = new Other(this, pid, uid, name, Array.isArray(look) ? look : []); this.l.get(pid)?.go(); this.l.set(pid, O); return O; }
  land() { const G = this.G; this.sayT = 0; this.restT = 9; this.said = ''; this.worn = null; this.lookT = 0; this.safe = G.time + 45; if (!this.root) { this.root = el('<div id="names" aria-hidden="true"></div>'); G.ui.hud.root.prepend(this.root); } }
  hear(m) {
    const G = this.G, O = this.l.get(m[1]); switch (m[0]) {
      case '+': this.add(m[1], m[2], m[3], m[4]); if (this.N.ready && this.many < 16) G.ui.toast(`${m[3]} came to the island`); break;
      case '-': if (O) { const F = this.N.fleet, l = F.left(m[1]); O.go(); this.l.delete(m[1]); F.orphans(l); this.N.herd.orphans(m[1]); this.N.ash.lost(m[1]); if (this.N.ready && this.many < 16) G.ui.toast(`${O.name} left the island`); } break;
      case 's': O?.hear(m.slice(2)); break; case '~': O?.go(); break; case 'r': this.hz = m[1]; this.sayT = Math.min(this.sayT, 1 / this.hz); break; case 'o': if (O) O.look = Array.isArray(m[2]) ? m[2] : []; break;
      case 'a': if (this.N.ready) this.acts[m[2]]?.(O, ...m.slice(3)); break; case 'q': if (this.N.ready) this.hears[m[2]]?.(O, ...m.slice(3)); break; case 'k': if (this.N.ready) this.N.herd.hear(O, m.slice(2)); break; default:
    }
  }
  first(x, z) { const p = this.G.player.pos, d = Math.hypot(p[0] - x, p[2] - z); for (const O of this.l.values()) { const s = O.here && O.buf[O.buf.length - 1]; if (s && !(s.bits & DEAD) && Math.hypot(s.p[0] - x, s.p[2] - z) < d) return false; } return true; } // is our own player the one nearest to this place? Whoever is sees to what happens there
  get calm() { const G = this.G; return this.N.live && (G.time < this.safe || G.camp.inside(G.player.pos)); } // nobody can do us harm right now
  about(p, r) { for (const O of this.l.values()) if (O.here && near(O.buf.length ? O.buf[O.buf.length - 1].p : O.pos, p, r)) return true; return false; }
  ride() { /* filled in by what they can ride */ }
  roll() { const l = [...this.l.values()].map((O) => esc(O.name)).sort(), N = this.N; return `<p class="note"><b>${esc(N.name)}</b>, you are on island ${N.no}. ${l.length ? `With you there are ${l.length + 1} people: ${l.slice(0, 24).join(', ')}${l.length > 24 ? ' and others' : ''}.` : 'Right now there is nobody else on the island.'} Your house, your things and your place are kept on the server and stay when you leave.</p>`; }
  // ---- what we say
  look() { if (!this.N.ready && !this.N.broken) return []; const l = this.G.inv.wear.s.filter(Boolean).map((s) => s.id).filter((id) => OUTFIT[id]); if (settings.gor) l.push(word(settings.gor)); if (this.N.guard.on) l.push(SHIELD); return l; } // the clothes, the colours as one more word that starts with %, and whether we have only just come
  act(r, ...m) { if (this.N.ready && this.hz >= 1) this.N.say('a', r, ...m); } // over in a moment, for those within r metres. Slower than once a second we only speak when nobody is near
  swung(name) { const i = ACTS.indexOf(name); if (i < 0) return; this.did = (this.did + 1) % 4096; this.what = i; this.sayT = Math.min(this.sayT, 0.03); }
  shot(s, o) { // an arrow or a bullet leaves
    if (this.hz < 1 || !this.N.ready) return; const G = this.G, m = o.foe ? o.src : null, it = m ? ITEMS[m.item] : ITEMS[G.inv.hand?.id], snd = o.keep ? 'savur' : it?.held === 'gun' ? it.snd : 'yay'; if (m === 'gemi') return; this.act(450, 's', o.id, ...o.p.map(r2), ...o.d.map(r3), o.speed, o.grav || 0, snd || '', (o.fire ? 1 : 0) | (o.foe ? 2 : 0), m?.nid || 0);
  }
  knock(h) { // a blow lands on something that is not alive
    if (this.hz < 5 || !this.about(h.p, 60)) return; const c = h.c, k = h.ground ? 5 : c?.node ? (c.mat === 'wood' ? 0 : 1) : c?.mat === 'wood' ? 2 : c?.mat === 'metal' ? 4 : 3; this.act(60, 'w', k, r2(h.p[0]), r2(h.p[1]), r2(h.p[2]));
  }
  shoots(O, id, x, y, z, dx, dy, dz, v, grav, snd, f, nid) {
    const G = this.G, it = ITEMS[id]; if (!it || !(v > 0) || Math.abs(dx * dx + dy * dy + dz * dz - 1) > 0.1) return; const p = [x, y, z], gun = v > 200; let tr = p; if (!(f & 2) && O?.actor) { const g = O.actor.gripAt('r'), s = Math.sin(O.yaw), c = Math.cos(O.yaw); if (Math.hypot(g[0] - x, g[2] - z) < 3) tr = [g[0] - s * 0.45, g[1] + 0.07, g[2] - c * 0.45]; O.recoil(0); } if (nid) { const g = this.N.herd.shot(nid); if (g && Math.hypot(g[0] - x, g[2] - z) < 4) tr = g; } G.combat.shoot({ id, p, d: [dx, dy, dz], speed: v, grav, dmg: 0, stick: !gun, fire: !!(f & 1), far: true, tr });
    if (gun) { G.fx.flash(tr, 1, [60, 34, 14], 0.05, 12); G.fx.add(tr, [0, 0, 0], { t: T.flash, s: 0.12, l: 0.045, c: [1, 0.8, 0.5], inn: 0 }); } if (snd) G.audio.play(snd, p, gun ? 1 : 0.8); if (gun && !(f & 2)) G.ai.hear(p, 110, O);
  }
  tell(dt) { // our own player, as often as the server says that somebody is near enough to care
    this.restT += dt; this.due = (this.sayT -= dt) <= 0; if (!this.due) return; this.sayT = Math.max(0, this.sayT + 1 / this.hz); const G = this.G, P = G.player, h = P.inHand(), V = P.car ? this.riding?.(P) : null;
    const b = (P.ground ? GROUND : 0) | (P.crouch > 0.5 ? LOW : 0) | (P.swim ? SWIM : 0) | (P.run ? RUN : 0) | (P.dead ? DEAD : 0) | (P.ads ? ADS : 0) | (G.torchOn ? TORCH : 0) | (P.sleepT > 0 ? SLEEP : 0) | (P.down ? DOWN : 0) | (P.lad ? CLIMB : 0) | (P.loads ? LOADS : 0) | (P.drawn > 0.02 ? DRAWN : 0) | (G.combat.spot > 0.4 ? LAMP : 0);
    const w = [r2(P.yaw), r2(P.pitch), b, P.car ? 0 : r1(P.vel[0]), P.car ? 0 : r1(P.vel[2]), h && !P.car ? h.id : 0, this.did * 16 + this.what], at = P.pos.map(r2), k = at.join() + w.join() + (V ? V.join() : ''), same = k === this.said; if (same && this.restT < 2.5) { this.still = true; return; } this.said = k; this.restT = 0; if (this.still) w[2] |= STILL; this.still = same; this.N.say('s', ...at, Math.round(this.N.link.now()) % ROUND, ...w, ...(V || []));
  }
  // ---- once per frame
  update(dt) {
    const G = this.G, P = G.player; this.drawn = performance.now(); if (this.wasDead && !P.dead) this.safe = G.time + 15; this.wasDead = P.dead; this.tell(dt); if ((this.lookT -= dt) < 0) this.clad(); for (const last of [false, true]) /* whoever rides along comes after the one who drives */ for (const O of this.l.values()) if (O.here && !!O.car?.V === last) { if (O.early) O.early = false; else G.part('others', () => O.live(dt)); } for (const f of this.ticks) G.part('tick', f, dt); G.part('names', () => this.names(dt));
  }
  clad() { this.lookT = 0.5; const l = this.look(), k = l.join(); if (k !== this.worn) { this.worn = k; this.N.say('o', l); } } // tells what we wear, when it has changed
  names(dt) { // over their heads, for as long as one can see them
    const G = this.G, cam = G.cam, w = innerWidth, h = innerHeight; if (!this.l.size) return; cam.updateMatrixWorld(); const V = cam.matrixWorldInverse.elements, M = cam.projectionMatrix.elements, e = cam.position; for (const O of this.l.values()) {
      if (!O.here || !O.actor) { if (O.tag) { O.tag.remove(); O.tag = null; } continue; } const p = O.sign?.at || O.pos, mate = O.mate, far = mate ? MATE : O.crouch > 0.5 ? 24 : NAMES, up = O.car || O.sleepT > 0 || (O.sign && signClip(O.sign)) ? O.actor.headAt()[1] - p[1] + 0.4 : O.down ? 0.9 : lerp(2.06, 1.4, O.crouch), y = p[1] + (O.tagY = O.tag ? damp(O.tagY, up, 10, dt) : up), X = V[0] * p[0] + V[4] * y + V[8] * p[2] + V[12], Y = V[1] * p[0] + V[5] * y + V[9] * p[2] + V[13], Z = V[2] * p[0] + V[6] * y + V[10] * p[2] + V[14], front = Z < -0.3; if ((O.seeT -= dt) < 0) { O.seeT = 0.25 + R() * 0.1; O.clear = front && O.d < far && !O.dead && (mate /* seen through everything */ || G.phys.clear([e.x, e.y, e.z], [p[0], y - 0.35, p[2]], SEEN)); }
      O.vis = damp(O.vis, O.clear && front ? 1 - smooth(far * 0.7, far, O.d) : 0, 9, dt); if (O.vis < 0.02) { if (O.tag) O.tag.style.opacity = 0; continue; } if (!O.tag) { O.tag = el('<span></span>'); O.tag.textContent = O.name; O.over = ''; this.root.append(O.tag); } const say = O.saidT > G.time && O.d < 70 ? O.said : '', key = (O.guarded ? SHIELD : '') + say; if (key !== O.over) { O.over = key; O.tag.textContent = O.name; if (O.guarded) O.tag.insertAdjacentHTML('beforeend', glyph('zirh')); if (say) { const t = el('<em></em>'); t.textContent = say; O.tag.prepend(t); } } /* what they have just written */ const cl = (mate ? 'mate' : O.uid === this.N.rank.first ? 'gold' : '') + (O.down ? ' down' : ''); if (O.tag.className !== cl) O.tag.className = cl; const sx = ((M[0] * X) / -Z) * 0.5 + 0.5, sy = 0.5 - ((M[5] * Y) / -Z) * 0.5, k = clamp(1.12 - O.d / 110, 0.62, 1); O.tag.style.opacity = O.vis.toFixed(2); O.tag.style.transform = `translate(${(sx * w).toFixed(1)}px,${(sy * h).toFixed(1)}px) translate(-50%,-100%) scale(${k.toFixed(2)})`;
    }
  }
}
