// The shared island, as one game sees it. What stands and lies on the island is a table of rows the server keeps (korada-sunucu/oda.js); here rows become things and things become rows.
//
// Every game looks after its own player and bag. Whatever it changes on the island is marked with touch() or gone() and goes out once per frame. What only one may have, a thing on the ground
// or the inside of a box, is asked for first: fetch(), open(), search(). What others change comes in as rows and is put on without a word to anybody (quiet).
//
// A row: [id, kind, x, z, hit points, until (ms), whose it is, time of the last change, the rest]. The first letter of an id tells what it is: b piece of a building, d thing set up,
// x machine in the ruins (kind d), s bag, i thing on the ground, v truck, boat, flying machine or horse, n felled tree or broken rock, f burst barrel, c opened crate, p guard who has fallen, w wreck by the road,
// q base of the ash people and its chests (bases.js), y load of the airship and ember of the mountain (sky.js), g wreck of the raiders' airship and its chests (ash.js), and the lighthouse (lamp.js). From v on they are there in every game and only change, but for y and g.
import { Link } from './link.js';
import { adres, hesap, later, neden } from './giris.js';
import { SURUM } from './adres.js';
import { host } from '../core/host.js';
import { Others } from './others.js';
import { Herd } from './herd.js';
import { Fleet } from './fleet.js';
import { Bases } from './bases.js';
import { Sky } from './sky.js';
import { Ash } from './ash.js';
import { Lamp, LAMP } from './lamp.js';
import { Rescue } from './rescue.js';
import { Alarm } from './alarm.js';
import { Visit } from './visit.js';
import { Pings } from './ping.js';
import { Owner } from './owner.js';
import { Shops } from './shop.js';
import { Ranks } from './rank.js';
import { Jobs } from './job.js';
import { Guard } from './guard.js';
import { Sleep, dark } from './sleep.js';
import { Team } from './team.js';
import { settings, store } from '../core/settings.js';
import { found } from '../game/looks.js';
import { ITEMS } from '../game/items.js';
import { el } from '../ui/hud.js';
import { hash2, stumble, wrapAngle } from '../core/util.js';

const ISLANDS = 5, GROUND = 26, CELL = 64, SEC = 1000, IN = { b: 320, d: 320, s: 130, i: 90 }, OUT = { b: 420, d: 420, s: 170, i: 120 }, FIRST = { b: 0, d: 1, s: 2, i: 3 }, FIXED = { n: 1, f: 1, c: 1, p: 1, v: 1, q: 1, w: 1, y: 1, g: 1 }; // in metres: from where on a thing is made, and from where on it is put away again
const LIE = 900, REST = { mush: 620, berry: 620, fibre: 620, pine: 1500, birch: 1500 }, DAY = 2280, LIGHT = 1620; // seconds: how long things lie about and plants need to come back; the length of a day and of its light
const r1 = (v) => Math.round(v * 10) / 10, r2 = (v) => Math.round(v * 100) / 100, r3 = (v) => Math.round(v * 1000) / 1000, r4 = (v) => Math.round(v * 1e4) / 1e4, key = (x, z) => (Math.floor(x / CELL) + 64) * 256 + Math.floor(z / CELL) + 64;
const copy = (l) => (l || []).map((s) => (s && ITEMS[s.id] ? { ...s } : null)), short = (l) => { const o = copy(l); while (o.length && !o[o.length - 1]) o.pop(); return o; };
const OLD = 30, whole = (d) => (d.more ? [...Array.from({ length: OLD }, (_, i) => d.s?.[i] || null), ...d.more] : d.s); // a chest had thirty boxes up to 0.23.1. What lies in the others is written apart: such a game leaves it as it is, and the island keeps it (oda.js)
const kindOf = (o) => (o.fleet ? 'v' : o.hulk ? 'g' : o.sky ? 'y' : o.table !== undefined ? 'c' : o.st ? 'i' : o.type ? 'b' : o.id === 'kese' ? 's' : 'd');
const WHY = { bekle: 'Too many wrong tries, wait a moment', yanlis: 'Wrong code', izin: 'This house is not yours', yok: 'The door is gone', kod: 'Four digits are needed' };

export class Online {
  constructor(G) {
    this.G = G; this.live = this.ready = this.broken = this.left = false; this.quiet = 0; this.made = new Map(); this.codes = {}; this.no = 1; this.pid = 0; this.uid = ''; this.name = ''; this.body = null; this.born = 0; this.bodyT = 1e9; this.bad = new Set(); this.clear(); this.team = new Team(this); this.others = new Others(this); this.herd = new Herd(this.others); this.others.ticks.push((dt) => this.herd.update(dt)); this.fleet = new Fleet(this); this.bases = new Bases(this); this.sky = new Sky(this); this.ash = new Ash(this); this.lamp = new Lamp(this); this.rescue = new Rescue(this); this.alarm = new Alarm(this); this.ping = new Pings(this); this.visit = new Visit(this); this.others.ticks.push(() => this.ping.update()); this.owner = new Owner(this); this.shop = new Shops(this); this.rank = new Ranks(this); this.others.ticks.push((dt) => this.rank.update(dt)); this.job = new Jobs(this); this.others.ticks.push((dt) => this.job.update(dt)); this.guard = new Guard(this); this.others.ticks.push((dt) => this.guard.update(dt)); this.sleep = new Sleep(this);
    G.on('inv', () => this.soon(3)); G.on('picked', () => this.soon(0.2)); addEventListener('pagehide', () => { if (this.ready && !this.left) { this.fleet.park(); this.keep(); this.link.flush(); } });
  }
  clear() { this.rows = new Map(); this.cells = new Map(); this.hearths = new Set(); this.stalls = new Set(); this.mine = new Set(); this.dirty = new Set(); this.hits = new Map(); this.shown = new Set(); this.waits = new Map(); this.sent = new Map(); this.strong = new Set(); this.want = []; this.at = 0; this.held = this.asked = null; this.full = false; this.scanT = 0; this.settleT = 0; }
  // ---- onto the island
  async knock(n) { const h = hesap(); this.clear(); const L = new Link(`${adres}/ada/${n}`, ['m', 2, h.ad, h.key, this.others.look()], (m) => { if (this.link === L) this.hear(m); }, (w) => { if (this.link === L) this.down(w); }); L.off = this.link?.off || 0; this.link = L; const r = await L.open(); if (r.ok) { this.no = n; this.live = true; } return r; }
  async join() { if (!hesap()) return { ok: 0, neden: 'sifre' }; let r = null; for (let n = 1; n <= ISLANDS; n++) { r = await this.knock(n); if (r.ok || r.neden !== 'dolu') break; } return r; } // everybody onto the first island that has room, so that friends meet
  land() { // the island has arrived: what stands near is built up, and the player goes to where they were
    const G = this.G; let d = null; try { d = JSON.parse(this.body || 'null'); } catch { /* as if there was none */ } G.wx.given = (w) => this.clock(w); this.clock(G.wx); G.inv.load({}); this.fleet.list(); this.ash.land(); for (const r of this.rows.values()) if (FIXED[r[1]]) this.change(r, true); for (const D of G.deploy.list) if (D.fixed) { D.nid = 'x' + D.fixed; this.made.set(D.nid, D); const r = this.rows.get(D.nid); if (r) this.apply(D, r); }
    if (d && d.v === 1) { this.codes = d.codes || {}; this.born = d.born || 0; found(G, d.gr, d.gt, this.name); G.inv.load(d.inv || {}); G.events.load(d.ev); G.camp.load(d.kv); G.boats.load({ b: [], t: d.bt?.[0] === G.wx.day ? d.bt[1] : [] }); for (const k in d.sq || {}) G.sites.setQuest(k, d.sq[k], true); G.player.load(d.p); } else { this.born = G.wx.day; found(G, 0, 0, this.name); G.save.fresh(); this.clock(G.wx); }
    G.events.next = this.quake(); G.events.breathT = 0; this.ready = true; this.stream(0, true); G.nat.spare(G.build); if (!(G.player.hp > 0)) G.save.wake(null); this.bases.land(d?.ft); this.others.land(); this.alarm.land(d?.bn); this.visit.land(d); this.shop.land(d?.sn); this.rank.land(); this.job.land(); this.sleep.land(); this.guard.land(d && d.v === 1 ? d : null); this.news(); this.keep();
  }
  clock(w) { // everybody has the same hour: it follows from the age of the island
    const s = (this.link.now() - this.t0) / SEC + 328.7, n = Math.floor(s / DAY), u = s - n * DAY; w.day = n; if (u < LIGHT) w.hour = 5.4 + (u * 13.8) / LIGHT; else { w.hour = 19.2 + ((u - LIGHT) * 10.2) / (DAY - LIGHT); if (w.hour >= 24) { w.hour -= 24; w.day++; } }
  }
  quake() { const t = this.G.wx.time; for (let d = Math.floor(t / 24); ; d++) if (hash2(d, 77) < 0.75) { const a = d * 24 + 8 + 8 * hash2(d, 78); if (a > t) return a; } } // the mountain breathes at the same hour for everybody: on three days out of four, between eight and sixteen o'clock
  // ---- what comes in
  hear(m) { const f = this['on_' + m[0]]; try { if (f) f.apply(this, m.slice(1)); else this.others.hear(m); } catch (e) { stumble('online ' + m[0], e); } }
  on_w(w, l, body) { Object.assign(this, { pid: w.pid, uid: w.uid, name: w.ad, ada: w.ada, t0: w.t0 }); this.owner.on = !!w.yon; this.newest = w.son || ''; if (this.ready || this.broken) this.theirs = body; else this.body = body; this.tag = w.uid.slice(0, 6) + Math.floor(Date.now() / SEC).toString(36); this.n = 0; this.others.list(l); this.team.fresh(); }
  on_E(l) { for (const r of l) this.store(r); }
  on_W() { /* the link knows */ }
  on_e(pid, r) { // a thing is new or has changed
    const id = r[0], l = this.sent.get(id); if (l && (!pid || pid === this.pid)) { l.shift(); if (!l.length) { this.sent.delete(id); this.strong.delete(id); } } this.store(r); if (!this.ready) return; if (FIXED[r[1]]) { this.change(r); return; }
    const o = this.made.get(id); if (o) { if (!this.sent.has(id) && !this.dirty.has(o)) this.apply(o, r); } else if (this.far(r) < IN[r[1]] * 0.8) this.make(r, true);
  }
  on_y(id, t) { const l = this.sent.get(id), r = l && l.shift(); if (!r) return; if (!l.length) { this.sent.delete(id); this.strong.delete(id); } r[7] = t; this.store(r); const o = this.made.get(id); if (o) { o.young = false; if (!l.length) this.seed(o, t); } } // taken over as it was sent
  on_d(pid, id, how) { // a thing is gone: 0 it never was, 1 broken, 2 taken, 3 worn away
    const r = this.drop(id), o = this.made.get(id), G = this.G; this.sent.delete(id); this.hits.delete(id); if (!this.ready) return; if (how === 1) this.alarm.struck(pid, r); if (id === LAMP) { this.lamp.gone(r, how); return; } if (id[0] === 'y') { this.sky.gone(id, pid === this.pid, how); return; } if (FIXED[id[0]]) { this.back(id); return; } if (!o || o.fixed) return; this.dirty.delete(o); this.made.delete(id); o.nid = null; if (this.held === id) this.held = null;
    if (!pid && !how && o.young) { this.unmake(o); this.refund(o); return; } const own = pid === this.pid || (!pid && !!r && this.others.first(r[2], r[3])); if ((how === 1 || how === 3) && own) { if (o.type) G.build.remove(o, true); else if (o.st) G.drops.kill(o); else G.deploy.remove(o, true); this.settleT = 1; } else this.unmake(o, how === 1 || how === 3); // one game looks after what hung on it
  }
  on_h(pid, id, hp) { const r = this.rows.get(id), o = this.made.get(id); if (r) r[4] = hp; this.alarm.struck(pid, r); if (!o) return; o.hp = hp; if (o.type) this.G.build.mark(o); if (pid === this.pid && this.shown.delete(id) && o.type) this.G.emit('piecehit', o); }
  on_H(...l) { for (let i = 0; i < l.length; i += 2) this.on_h(0, l[i], l[i + 1]); }
  on_t(id, ok) { this.answer('t' + id, ok); }
  on_l(id, ok, r) { this.answer('l' + id, ok, r); }
  on_c(id, ok, why) { this.answer('c' + id, ok, why); }
  on_g(...m) { this.team.hear(...m); }
  on_z(...m) { this.owner.hear(...m); }
  on_j() { this.G.ui.toast('The owners of this house are away and their hearth is burning. Its walls are twice as strong', 'no'); }
  on_n(...m) { if (m[0] === 'is') this.job.hear(m[1]); else if (m[0] === 'odul') this.job.prize(m[1], m[2]); else this.rank.hear(...m); }
  on_v(...m) { if (this.ready) this.sleep.hear(...m); else if (m[2]) this.t0 = m[2]; }
  on_i(pid, k, s) { if (this.ready) this.G.ui.chat.hear(pid, k, s); } // somebody has written
  ask(k, id, f, ...x) { this.waits.set(k + id, f); this.say(k, id, ...x); }
  answer(k, ...a) { const f = this.waits.get(k); if (!f) return; this.waits.delete(k); f(...a); }
  say(...m) { this.link.say(...m); }
  // ---- the table
  store(r) { const id = r[0], d = r[8]; this.drop(id); this.rows.set(id, r); if (IN[r[1]]) { const k = key(r[2], r[3]); let s = this.cells.get(k); if (!s) this.cells.set(k, (s = new Set())); s.add(id); } if (r[1] === 'd' && d) { if (d.i === 'ocak') { this.hearths.add(id); if (r[6] === this.uid || d.k?.includes(this.uid)) this.mine.add(id); } else if (d.i === 'dukkan') this.stalls.add(id); else if ((d.i === 'uyku' || d.i === 'yatak') && r[6] === this.uid) this.mine.add(id); } else if (r[1] === 's' && d?.p && r[6] === this.uid) this.mine.add(id); }
  drop(id) { const r = this.rows.get(id); if (!r) return null; this.rows.delete(id); this.cells.get(key(r[2], r[3]))?.delete(id); this.hearths.delete(id); this.stalls.delete(id); this.mine.delete(id); return r; }
  far(r) { const p = this.G.player.pos; return Math.hypot(r[2] - p[0], r[3] - p[2]); }
  row(o) { // a thing written down
    const k = kindOf(o), id = o.nid, was = this.rows.get(id), now = Math.round(this.link.now()), who = was ? was[6] : this.uid; switch (k) {
      case 'b': return [id, k, r2(o.x), r2(o.z), r1(o.hp), 0, who, now, [o.type, o.tier, r3(o.y), r4(o.yaw), o.open ? 1 : 0, o.bars ? 1 : 0, o.max, was ? was[8][7] : 0, was ? was[8][8] : []]];
      case 'i': { const d = { s: { ...o.st }, y: r3(o.p[1]), w: r2(o.yaw) }; if (o.fix) d.q = o.q.map(r3); else if (!o.rest) { d.v = o.v.map(r2); d.o = r2(o.spin); } return [id, k, r2(o.p[0]), r2(o.p[2]), 1, now + LIE * SEC, who, now, d]; }
      case 's': { const d = { y: r3(o.y), a: r2(o.yaw), n: o.box.s.length, s: short(o.box.s) }; if (o.box.mine) d.p = this.name; else if (was?.[8].p) d.p = was[8].p; else d.m = o.box.name; return [id, k, r2(o.x), r2(o.z), 1, was ? was[5] : now + (o.t0 ?? 1500) * SEC, who, now, d]; }
      case 'c': return [id, k, r2(o.x), r2(o.z), 1, was ? was[5] : now + 1500 * SEC, who, now, { s: short(o.box.s) }];
      case 'y': return this.sky.row(o, id, was, who, now);
      case 'g': return this.ash.row(o, id, was, who, now);
      case 'v': { const [x, z] = this.fleet.at(o), d = this.fleet.data(o); d.s = short(o.box.s); return [id, k, r2(x), r2(z), 1, 0, who, now, d]; }
      default: { const d = { i: o.id, y: r3(o.y), a: r4(o.yaw), m: o.max }; if (o.e !== undefined) d.e = o.e; /* how long a chest is, see game/seat.js */ if (o.auth?.length) d.k = o.auth; if (o.skin !== undefined) { d.skin = o.skin; d.s = short(o.box.s.slice(0, OLD)); d.more = short(o.box.s.slice(OLD)); } else if (o.box) d.s = short(o.box.s); if (o.lit) d.l = 1; if (o.burn > 0) d.b = r1(o.burn); if (o.cook[0] > 0 || o.cook[1] > 0) d.c = o.cook.map(r1); if (o.water > 0) d.w = r1(o.water); if (o.grow >= 0) d.g = r4(o.grow); if (o.day >= 0) d.d = o.day; if (o.run) d.r = 1; if (o.deal) this.shop.write(o, d); return [id, k, r2(o.x), r2(o.z), r1(o.hp), o.id === 'ocak' && o.lit ? Math.round(now + this.G.deploy.left(o) * SEC) : 0, who, now, d]; } }
  }
  write(o) { const id = o.nid; if (!id) return; const r = this.row(o), was = this.rows.get(id), l = this.sent.get(id); if (l) l.push(r); else this.sent.set(id, [r]); if (was && o.whole) this.strong.add(id); this.store(r); this.say('e', id, r[1], r[2], r[3], was && !o.whole ? null : r[4], r[5], r[8], was ? 1 : 0); o.whole = false; } // strong: new strength that is on its way
  // ---- rows become things
  make(r, now) {
    const G = this.G, [id, k, x, z, hp, , who, t, d] = r; let o = null; if (this.bad.has(id)) return null; this.quiet++; try {
      if (k === 'b') { const B = G.build, w = B.loading; B.loading = true; try { o = B.add(d[0], d[1], x, d[2], z, d[3], { hp, open: !!d[4], bars: !!d[5], code: d[7] ? this.codes[id] || '#' : '', know: !d[7] || d[8].includes(this.uid) }); o.by = d[7] ? d[8][0] : null; } finally { B.loading = w; } if (now && o.pad !== undefined) { G.nat.refresh(x, z, 2); G.nat.spare(B, x, z); } if (now) G.audio.play('yerlestir', [x, d[2], z]); }
      else if (k === 'i') { o = G.drops.drop({ ...d.s }, [x, d.y, z], d.v || [0, 0, 0]); o.yaw = d.w || 0; o.spin = d.o || 0; if (d.q) G.drops.pin(o, d.q); }
      else if (k === 's') { o = G.deploy.add('kese', x, d.y, z, d.a, { slots: d.n, name: d.p ? (who === this.uid ? 'Your bag' : `${d.p}: bag`) : d.m, s: copy(d.s) }); o.box.mine = !!d.p && who === this.uid; const w = G.isl.water(x, z); o.sea = w - d.y > 0 && w - d.y < 0.4; }
      else if (ITEMS[d.i]) { o = G.deploy.add(d.i, x, d.y, z, d.a, { hp, lit: !!d.l, burn: d.b, cook: d.c ? [...d.c] : undefined, water: d.w, grow: d.g, day: d.d, run: !!d.r, e: d.e, skin: d.skin, s: copy(whole(d)), ...this.shop.read(d) }); o.auth = d.k || []; this.seed(o, t); G.deploy.pass(o, this.since(t)); if (now) G.audio.play('yerlestir', [x, d.y, z]); }
    } catch (e) { stumble('online ' + r[1], e); this.bad.add(id); } finally { this.quiet--; } if (o) { o.nid = id; o.own = who; this.made.set(id, o); } return o;
  }
  since(t) { return Math.max(0, (this.link.now() - t) / SEC); }
  seed(o, t) { o.seed = t % 1e9; o.cnt = 0; } // chance is the same in every game that works out what a fire or a machine has made since
  apply(o, r) { // somebody else has changed something that stands here
    const G = this.G, [id, k, x, z, hp, , who, t, d] = r; o.own = who; this.quiet++; try {
      if (k === 'b') {
        const B = G.build, w = B.loading, a = [o.x, o.y + 1, o.z]; B.loading = true; try {
          if (d[1] !== o.tier) { B.setTier(o, d[1]); G.audio.play(d[1] === 2 ? 'gelistas' : d[1] === 3 ? 'gelisdemir' : 'gelisodun', a); } else if (hp > o.hp + 1) G.audio.play('onar', a); o.hp = hp; const turn = Math.abs(wrapAngle(d[3] - o.yaw)) > 0.001, shut = !!d[7], bars = !!d[5]; if (turn) o.yaw = d[3]; o.know = !shut || d[8].includes(this.uid); o.by = shut ? d[8][0] : null; if (!shut) delete this.codes[id]; const lock = shut !== !!o.code; if (shut) o.code = this.codes[id] || '#'; else o.code = ''; if (turn || lock || bars !== o.bars) { o.bars = bars; B.dress(o); if (o.type === 'cati') B.roofs(o); if (lock) G.audio.play('mekanizma', a, 0.7, 1.3); } else B.mark(o); if (!!d[4] !== o.open) B.toggle(o);
        } finally { B.loading = w; }
      } else if (k === 'i') { o.st = { ...d.s }; } else if (k === 's') { o.box.s = this.fill(o.box, d.s); }
      else {
        const D = o, P = G.deploy; D.hp = hp; D.auth = d.k || []; if (D.id === 'sandik') { P.follow(D, x, z, d); if (d.skin !== undefined) P.repaint(D, d.skin); } else if (Math.abs(x - D.x) > 0.02 || Math.abs(z - D.z) > 0.02) P.shift(D, x - D.x, z - D.z); if (D.box) D.box.s = this.fill(D.box, whole(d)); if (D.deal) P.told(D, this.shop.read(d)); else if (D.wares) P.dress(D); D.burn = d.b || 0; D.cook = d.c ? [...d.c] : [0, 0]; D.water = d.w || 0; D.day = d.d ?? -1; const g = d.g ?? -1; if (D.id === 'ekim' && Math.abs(g - D.grow) > 0.02) { D.grow = g; P.sprout(D); } if (!!d.l !== D.lit) P.flame(D, !!d.l); if (!!d.r !== !!D.run) { D.run = !!d.r; G.audio.play(D.run ? 'mekanizma' : 'fisektak', [D.x, D.y + 0.9, D.z], 0.8, 0.85); } this.seed(D, t); P.pass(D, this.since(t));
      }
    } finally { this.quiet--; } if (o.box && G.deploy.open === o.box) G.ui.dirty();
  }
  fill(b, s) { const o = copy(s); while (o.length < b.s.length) o.push(null); return o.slice(0, b.s.length); }
  unmake(o, fx = false) { // away with it, without a word to anybody
    const G = this.G; this.quiet++; try { if (o.st) G.drops.kill(o); else if (o.type) { const B = G.build, w = B.loading; B.loading = true; try { B.remove(o, fx); } finally { B.loading = w; } } else G.deploy.remove(o, fx); } finally { this.quiet--; }
  }
  refund(o) { // the island did not want it: what it cost comes back
    const G = this.G; if (!G.free) { if (o.st) G.inv.give(o.st); else if (o.type) { const c = G.build.cost(o.type, o.tier); for (const i in c) G.inv.give(i, c[i]); } else if (ITEMS[o.id]) { for (const s of o.box?.s || []) if (s) G.inv.give(s); G.inv.give(o.id, 1); } } G.ui.toast(this.denied(o.x, o.z) || 'The island is full, you cannot build here', 'no'); G.audio.play('olmaz');
  }
  change(r, still) { // trees, barrels, crates and guards: they stand in every game, only what happened to them is told
    if (r[0] === LAMP) { this.lamp.change(r); return; } if (r[1] === 'q') { this.bases.change(r, still); return; } if (r[1] === 'y') { this.sky.change(r); return; } if (r[1] === 'g') { this.ash.change(r); return; } if (r[1] === 'v') { const T = this.fleet.l.get(r[0]); if (T && !T.ours && this.held !== r[0]) T.box.s = this.fill(T.box, r[8].s); this.fleet.change(r, still); return; } const G = this.G, n = +r[0].slice(1); if (r[1] === 'n') { const q = G.nat.byId.get(n); if (q && !G.combat.falls.some((f) => f.n === q)) { if (!still && !q.gone && this.far(r) < 60) G.combat.broke(q); G.nat.hide(q); } } else if (r[1] === 'f') { const B = G.sites.barrels[n]; if (B && !B.off) G.sites.pop(B, !still && this.far(r) < 60); } else if (r[1] === 'p') { const q = G.ai.posts[n]; if (q) q.till = G.time + (r[5] - this.link.now()) / SEC; } else if (r[1] === 'w') { const V = G.sites.cars[n]; if (V) { V.scrap = Math.max(0, +r[8]?.r || 0); V.till = G.time + (r[5] - this.link.now()) / SEC; } } else { const C = G.sites.crates[n]; if (C && this.held !== r[0]) { this.crate(C); C.box.s = this.fill(C.box, r[8].s); } }
  }
  back(id) { if (id === LAMP) { this.lamp.gone(null, 0); return; } if (id[0] === 'v' || id[0] === 'q') return; if (id[0] === 'y') { this.sky.gone(id, false, 3); return; } if (id[0] === 'g') { this.ash.gone(id); return; } const G = this.G, n = +id.slice(1); if (id[0] === 'n') { const q = G.nat.byId.get(n); if (q) { q.hp = 0; G.nat.show(q); } } else if (id[0] === 'f') { const B = G.sites.barrels[n]; if (B?.off) B.put(); } else if (id[0] === 'p') { const q = G.ai.posts[n]; if (q) q.till = 0; } else if (id[0] === 'w') { const V = G.sites.cars[n]; if (V) { V.scrap = V.k.scrap; V.till = 0; } } else { const C = G.sites.crates[n]; if (C && this.held !== id) C.box = null; } }
  // ---- only what is near is built; the rest stays a row
  stream(dt, all) {
    if (all || (this.scanT -= dt) < 0) { this.scanT = 0.25; this.scan(); } const t = performance.now(), L = this.want; while (this.at < L.length) { const r = this.rows.get(L[this.at++]); if (r && !this.made.has(r[0])) this.make(r); if (!all && performance.now() - t > 3) break; } this.full = this.at >= L.length;
  }
  scan() {
    const p = this.G.player.pos, L = [], R = IN.b, a = Math.floor((p[0] - R) / CELL), b = Math.floor((p[0] + R) / CELL), c = Math.floor((p[2] - R) / CELL), d = Math.floor((p[2] + R) / CELL); for (let i = a; i <= b; i++) for (let j = c; j <= d; j++) { const s = this.cells.get((i + 64) * 256 + j + 64); if (s) for (const id of s) { if (this.made.has(id) || this.bad.has(id)) continue; const r = this.rows.get(id), q = this.far(r); if (q < IN[r[1]]) L.push([FIRST[r[1]] * 1000 + q, id]); } } L.sort((u, v) => u[0] - v[0]); this.want = L.map((u) => u[1]); this.at = 0;
    for (const [id, o] of this.made) { const r = this.rows.get(id); if (!r || o.fixed || o.sky || o.beacon || id === this.held || this.dirty.has(o) || this.far(r) < OUT[r[1]]) continue; this.made.delete(id); o.nid = null; this.unmake(o); }
  }
  // ---- what this game changes
  touch(o, whole) { // new, or different from before; whole: its strength is new as well
    if (!this.ready || this.quiet || o.foe || o.beacon) return; if (!o.nid) { o.nid = `${kindOf(o)}${this.tag}.${(this.n++).toString(36)}`; o.own = this.uid; o.young = true; o.whole = true; if (o.box) o.auth ||= o.id === 'ocak' ? [this.uid] : []; this.made.set(o.nid, o); } if (whole) o.whole = true; this.dirty.add(o); if (o.box) this.soon(0);
  }
  gone(o, how) { // it is not there any more: 1 broken, 2 taken
    const id = o.nid; if (!id) return; o.nid = null; this.made.delete(id); this.dirty.delete(o); this.hits.delete(id); if (this.quiet || !this.ready) return; const sent = this.rows.has(id); this.drop(id); this.sent.delete(id); if (this.held === id) this.held = null; if (sent) this.say('d', id, how);
  }
  strike(o, n, how, mine) { // damage is added up by the server, so that two who hit the same wall both count. false: nobody else knows this thing
    if (!this.ready || this.quiet || !o.nid || o.foe) return false; if (mine && this.theirs(o) && !this.guard.raise()) return true; const h = this.hits.get(o.nid) || { n: 0 }; h.n += n; h.how = how; if (mine) h.mine = true; this.hits.set(o.nid, h); return true;
  }
  fetch(o, f) { // only one gets it: f runs when it is ours
    if (!this.ready || !o.nid) { f(); return; } if (o.busy) return; const id = o.nid; if (!this.rows.has(id)) { this.gone(o, 2); f(); return; } o.busy = true; this.ask('t', id, (ok) => { o.busy = false; if (!ok) { this.G.ui.toast('Somebody else took it', 'no'); return; } this.drop(id); this.sent.delete(id); this.made.delete(id); this.dirty.delete(o); o.nid = null; f(); });
  }
  mark(id, k, x, z, sec, d = null) { // a row for something that stands in every game: what has happened to it, and for how long
    if (!this.ready) return; const now = Math.round(this.link.now()), r = [id, k, r2(x), r2(z), 1, now + sec * SEC, this.uid, now, d], l = this.sent.get(id); if (l) l.push(r); else this.sent.set(id, [r]); this.store(r); this.say('e', id, k, r[2], r[3], 1, r[5], d, 0);
  }
  node(n) { this.mark('n' + n.id, 'n', n.x, n.z, REST[n.kind] || 1300); } // a felled tree, a broken rock, a gathered bush
  barrel(B) { this.mark('f' + this.G.sites.barrels.indexOf(B), 'f', B.x, B.z, 1300); }
  // ---- boxes: one looks inside, the others wait
  open(b) { // true: it is being asked for and opens by itself a moment later
    if (b?.car) return this.fleet.look(b); if (b?.load) return this.sky.look(b); if (b?.dep?.foe) return this.bases.open(b); const o = b?.dep, G = this.G; if (!this.ready || !o || !o.nid || o.foe || this.held === o.nid) return false; const id = o.nid; if (this.asked || (this.theirs(o) && !this.guard.raise(0.6))) return true; if (this.dirty.has(o)) { this.dirty.delete(o); this.write(o); } this.asked = id;
    this.ask('l', id, (ok, r) => { this.asked = null; if (!ok) { G.ui.toast('Somebody else is looking in it', 'no'); G.audio.play('olmaz', null, 0.5); return; } if (!r || this.made.get(id) !== o) { this.say('u', id); return; } this.held = id; if (r[7] !== this.rows.get(id)?.[7] && !this.sent.has(id)) { this.store(r); this.apply(o, r); } G.ui.openBox(o.box); if (G.ui.panel !== G.ui.roll || G.ui.roll.box !== o.box) this.closed(o.box); }); return true;
  }
  peek(id, b, word, f) { // only one at a time looks inside: f puts in what the island knows of it, and it opens if f says so
    const G = this.G; if (this.asked) return; this.asked = id; this.ask('l', id, (ok, r) => { this.asked = null; if (!ok) { G.ui.toast(word, 'no'); G.audio.play('olmaz', null, 0.5); return; } this.held = id; if (!f(r)) { this.held = null; this.say('u', id); return; } G.ui.openBox(b); if (G.ui.panel !== G.ui.roll || G.ui.roll.box !== b) this.closed(b); });
  }
  hold(o, f, busy, n = 0) { // one moment in which nobody else can reach into a box: f runs in it. busy: somebody is looking into it for longer than that
    const wait = () => { if (n < 7) this.G.later(0.2, () => this.hold(o, f, busy, n + 1)); else busy(); }; if (!this.ready || !o.nid || this.held === o.nid) { f(); return; } if (this.asked || this.held) { wait(); return; } const id = o.nid; if (this.dirty.has(o)) { this.dirty.delete(o); this.write(o); } this.asked = id;
    this.ask('l', id, (ok, r) => { this.asked = null; if (!ok) { wait(); return; } if (!r || this.made.get(id) !== o) { this.say('u', id); return; } this.held = id; try { if (r[7] !== this.rows.get(id)?.[7] && !this.sent.has(id)) { this.store(r); this.apply(o, r); } f(); } finally { this.closed(o.box); } });
  }
  closed(b) { const id = this.held; if (!id || !b) return; this.held = null; const o = b.dep || b.crate || b.car || b.load; if (o?.foe) this.bases.closed(o); if (o && this.dirty.has(o)) { this.dirty.delete(o); this.write(o); } if (!o?.ours) this.say('u', id); this.soon(0); }
  crate(C) { if (!C.box) this.G.sites.bin(C); C.nid = 'c' + C.id; C.box.crate = C; C.box.touched = () => this.touch(C); }
  search(C) { // a crate in the ruins: the first one to look inside finds what is in it, for everybody
    const G = this.G, id = 'c' + C.id; if (this.asked || this.held) return; this.asked = id; this.ask('l', id, (ok, r) => {
      this.asked = null; if (!ok) { G.ui.toast('Somebody else is looking in it', 'no'); return; } if (!r) { C.box = null; if (!G.sites.unlock(C)) { this.say('u', id); return; } G.sites.roll(C); this.crate(C); this.dirty.add(C); } else { this.crate(C); this.store(r); C.box.s = this.fill(C.box, r[8].s); } this.held = id; G.audio.play('sandik', [C.x, C.y, C.z]); G.ui.openBox(C.box); if (G.ui.panel !== G.ui.roll || G.ui.roll.box !== C.box) this.closed(C.box);
    });
  }
  // ---- whose is what
  ours(r) { return r[6] === this.uid || !!r[8].k?.includes(this.uid) || this.team.has(r[6]); } // a hearth where we have a say: our own, one we were let in to, or one of our team
  foreign(x, z) { for (const id of this.hearths) { const r = this.rows.get(id); if ((r[2] - x) ** 2 + (r[3] - z) ** 2 < GROUND * GROUND && !this.ours(r)) return r; } return null; } // somebody else's hearth, and we have no say there
  home(x, z) { for (const id of this.hearths) { const r = this.rows.get(id); if ((r[2] - x) ** 2 + (r[3] - z) ** 2 < GROUND * GROUND && this.ours(r)) return true; } return false; }
  denied(x, z) { return this.ready && this.foreign(x, z) ? 'This is somebody else\'s house. Get access at its hearth' : ''; }
  may(o) { if (!this.ready || !o.nid) return true; return !this.foreign(o.x, o.z) && (o.own === this.uid || this.home(o.x, o.z)); } // to take down, turn, lock, repair
  theirs(o) { return !!o.own && o.own !== this.uid && !o.fixed && o.id !== 'ates' && !this.team.has(o.own) && !this.home(o.x, o.z); } // set up by somebody else, and we have nothing to do with it (a campfire warms whoever comes by)
  vague(p) { return this.live && !p.foe && (!this.full || Math.hypot(p.x - this.G.player.pos[0], p.z - this.G.player.pos[2]) > 150); } // whether it stands on something cannot be said from here
  rotting() { const G = this.G, p = G.player.pos; for (const b of G.build.near(p[0], p[2], 40)) if (!b.foe && b.own === this.uid && !G.deploy.hearthAt(b.x, b.z)) return true; return false; }
  enemy(D) { return this.ready && !!D.nid && D.own !== this.uid && !this.team.has(D.own) && !this.home(D.x, D.z); } // somebody else's gun, and we do not belong to the house it guards
  bed(D) { const G = this.G, own = !D.nid || D.own === this.uid; if (!own && !this.team.has(D.own)) { G.ui.toast('This is somebody else\'s bed', 'no'); return; } if (own) G.home = [D.x, D.y, D.z]; if (dark(G.wx.hour)) { this.sleep.lie(D); return; } if (!own) { G.ui.toast('You can sleep here at night'); return; } G.audio.play('giy', null, 0.6); G.ui.toast(D.nid ? 'Your bed is ready. If you die you can wake up here' : 'This mattress is for everybody. Set up your own bed to wake up at after death'); } // the hour is the same for all: how a night can be slept through is in sleep.js
  lord(D) { return !this.ready || D.own === this.uid || !!D.auth?.includes(this.uid); }
  claim(D) { D.auth = this.lord(D) ? [this.uid] : [...(D.auth || []), this.uid].slice(-20); this.touch(D); this.G.audio.play('mekanizma', [D.x, D.y + 0.5, D.z], 0.7); } // whoever stands at the hearth of a house may join in, or throw the others out
  // ---- locks
  lock(p, code, done) { const G = this.G, had = !!p.code; if (this.dirty.has(p)) { this.dirty.delete(p); this.write(p); } this.ask('c', p.nid, (ok, why) => { if (!ok) { G.ui.toast(WHY[why] || WHY.izin, 'no'); return; } if (code && !had && !G.free) G.inv.take('kilit', 1); if (!code && had) G.inv.give('kilit', 1); this.known(p, code); if (code) G.build.last = code; G.emit('locked', p); done?.(); }, code ? 'kur' : 'sok', code); }
  mate(p) { return this.ready && !!p.by && this.team.has(p.by); } // somebody of the team has locked this door: it opens for all of them
  guess(p, code, f) { this.ask('c', p.nid, (ok, why) => { if (ok) this.known(p, code); f(ok, WHY[why] || ''); }, 'dene', code); }
  known(p, code) { if (code) this.codes[p.nid] = code; else delete this.codes[p.nid]; p.code = code; p.know = true; this.soon(0.5); }
  // ---- what is far away and still matters: own beds, hearths and bags
  sights() { const o = []; for (const id of this.mine) { const r = this.rows.get(id), d = r[8]; o.push({ id: r[1] === 's' ? 'kese' : d.i, x: r[2], y: d.y, z: r[3], yaw: d.a, nid: id }); } return o; }
  beds() { // where one can wake up again: the own beds, and those of the team, by whose name
    const l = this.sights().filter((D) => D.id === 'uyku' || D.id === 'yatak'), t = this.team.t; if (t) for (const r of this.rows.values()) if (r[1] === 'd' && (r[8]?.i === 'uyku' || r[8]?.i === 'yatak') && r[6] !== this.uid && this.team.has(r[6])) l.push({ id: r[8].i, x: r[2], y: r[8].y, z: r[3], yaw: r[8].a, nid: r[0], by: t.l.find((q) => q[0] === r[6])?.[1] || '' }); return l;
  }
  built(x, z, r) { const a = Math.floor((x - r) / CELL), b = Math.floor((x + r) / CELL), c = Math.floor((z - r) / CELL), d = Math.floor((z + r) / CELL); for (let i = a; i <= b; i++) for (let j = c; j <= d; j++) for (const id of this.cells.get((i + 64) * 256 + j + 64) || []) { const q = this.rows.get(id); if (q[1] === 'b' && Math.hypot(q[2] - x, q[3] - z) < r) return true; } return false; }
  dice(D) { return D.seed === undefined ? Math.random() : hash2(D.seed, ++D.cnt); }
  // ---- the character
  news() { if (this.toldNew || !later(this.newest || '0', SURUM)) return; this.toldNew = true; this.G.later(6, () => this.G.ui.title(`New version ${this.newest} is ready`, host?.renews ? 'It comes by itself when you close the game and open it again.' : 'Use the same version as your friends.')); } // a new version cuts every line for a moment: whoever comes back is told of it
  soon(s) { this.bodyT = Math.min(this.bodyT, s); }
  keep() { // what the player has and is, as a text the server keeps with the island
    if (!this.ready) return false; const G = this.G, E = G.events, P = G.player.save(); this.bodyT = 15; const s = JSON.stringify({ v: 1, p: { ...P, pos: this.fleet.foot(P.pos).map(r3), car: -1, boat: -1, fly: -1 }, inv: G.inv.save(), codes: this.codes, ev: { q: E.q.save(), rd: E.raidDay, lamp: E.lampS, f: [...E.found], pn: E.pins }, kv: G.camp.save(), sq: G.sites.quest, bt: [G.boats.day, [...G.boats.taken]], ft: G.forts.list.filter((F) => F.st.met).map((F) => F.id), born: this.born, gr: settings.gor, gt: settings.gorT, jm: this.visit.used, bn: this.alarm.count(), sn: this.shop.count(), gk: this.guard.save() }); if (s !== this.body) { this.body = s; this.say('b', s); } return true;
  }
  // ---- once per frame, also behind the menus
  update(dt) {
    if (!this.ready || this.broken) return; for (const o of this.dirty) this.write(o); this.dirty.clear(); for (const [id, h] of this.hits) { if (h.mine) this.shown.add(id); this.say('h', id, r1(h.n), h.how); } this.hits.clear(); this.stream(dt, false); if (this.settleT > 0 && (this.settleT -= dt) <= 0 && this.full) this.G.build.settle(); if ((this.bodyT -= dt) <= 0) this.keep(); this.others.update(dt);
  }
  // ---- going, and being cut off
  leave() { if (this.left) return; if (this.ready) this.fleet.park(); this.left = true; this.keep(); this.link.close(); this.live = this.ready = false; setTimeout(() => location.reload(), 250); }
  menu(word) { this.left = true; store.set('korada.soz', word); location.reload(); }
  async down(why) { // the line is cut: the island stands still until it is back
    if (this.left || !this.live) return; const G = this.G; if (!this.ready) { this.menu('Connection lost.'); return; } if (why === 'cift' || why === 'atildi' || why === 'yasak') { this.menu(neden({ neden: why, sn: 600 })); return; } this.broken = true; this.ready = false; G.ui.shut(); G.input.release(); const d = el('<div id="cut" role="alert"><b>Connection lost</b><span>Connecting again, please wait.</span></div>'); G.ui.root.append(d); G.paused = true; const old = { pid: this.pid, rows: this.rows, sent: this.sent, dirty: this.dirty, strong: this.strong };
    for (const s of [0.5, 2, 4, 7, 10, 12, 15]) { await new Promise((f) => setTimeout(f, s * SEC)); const r = await this.knock(this.no); if (r.ok) { d.remove(); this.resume(old); return; } if (r.neden !== 'ulasma' && r.neden !== 'dolu') { this.menu(neden(r)); return; } } this.menu('Connection lost. Check your internet and come in again.');
  }
  resume(old) { // back again: what others have done meanwhile is put on, what of ours did not get through is said again
    const G = this.G, now = this.link.now(), again = new Set([...old.sent.keys(), ...[...old.dirty].map((o) => o.nid)]); this.broken = false; this.ready = true; G.paused = false; for (const [id, r] of old.rows) { const n = this.rows.get(id), late = now - r[7] < 120e3 && r[6] === this.uid; if (FIXED[r[1]]) { if (!n) { if (again.has(id) || late) { this.store(r); this.say('e', id, r[1], r[2], r[3], r[4], r[5], r[8], 0); } else this.back(id); } else if (r[1] === 'q' && again.has(id)) { if (id.includes('.')) { this.store(r); this.say('e', id, r[1], r[2], r[3], 1, 0, r[8], 0); } else { this.change(n, true); this.bases.touch(G.forts.list[+id.slice(1)], true); } } else if (r[1] === 'v') { const T = this.fleet.l.get(id); if (T && again.has(id)) this.dirty.add(T); else if (n[7] !== r[7]) this.change(n, true); } else if (n[7] !== r[7] || n[4] !== r[4]) this.change(n, true); continue; } const o = this.made.get(id); if (!n && (again.has(id) || late)) { if (o) { o.whole = true; this.dirty.add(o); } else this.say('e', id, r[1], r[2], r[3], r[4], r[5], r[8], 0); } else if (n && again.has(id) && o) { if (old.strong.has(id)) o.whole = true; this.dirty.add(o); } }
    for (const r of this.rows.values()) if (FIXED[r[1]] && !old.rows.has(r[0])) this.change(r, true); for (const [id, o] of [...this.made]) { o.busy = false; if (o.sky || o.beacon) continue; const n = this.rows.get(id), w = old.rows.get(id); if (this.dirty.has(o)) continue; if (!n) { if (o.fixed) continue; this.made.delete(id); o.nid = null; this.unmake(o); } else if (!w || n[7] !== w[7] || n[4] !== w[4]) this.apply(o, n); } this.stream(0, true); this.body = null; this.keep(); this.others.land(); this.herd.again(); this.fleet.again(); this.ash.again(old.pid); this.sleep.again(); this.job.again(); G.ui.toast('Connected again', 'task'); this.news();
  }
}
