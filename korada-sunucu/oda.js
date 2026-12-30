// One island shared by everybody who is on it. This file knows nothing about sockets, disks or Cloudflare: isci.js (Cloudflare) and yerel.mjs (any computer) feed it.
//
// How the work is split: every game looks after its own player, bag and the animals it woke. The island itself (buildings, things set up, items on the ground, felled trees,
// opened crates, parked cars) is a table of rows kept here. A game that changes something sends the new row, everybody else is told. Whatever only one may have (picking up,
// opening a box, sitting at a wheel) is asked for here first.
//
// Row: { id, k: kind, x, z, h: hit points, u: until (ms, 0 = for good), o: owner, t: time of the last change, d: whatever the game keeps in it, s: the code of a lock, which never leaves this place }
// A piece of a building (kind b) has d = [type, tier, y, yaw, open, bars, max, locked, [who may open it], ...]; only the last two are kept here and not by the games.
// A player: the account (hesap.js) says who it is, the character (bag, health, place, tasks) is a text the game sends now and then. It is written together with the island, so that nothing exists twice after a breakdown.
import { adOlur, adTemizle } from './ad.js'; import { soz, yazabilir } from './soz.js'; import { Takimlar } from './takim.js'; import { Yonetim } from './yonetim.js'; import { Sirala } from './sira.js'; import { Is } from './is.js';

export const PROTO = 2, OLDEST = 1, MAX = 40, BODY = 40000; // BODY: letters a character may take
const CELL = 128, EDGE = 1300, SEE = 450, HERD = 330, HEARTH = 26, MIN = 60e3, HOUR = 60 * MIN;
// clear: comes back or goes only when nobody is this near, free: and nothing is built this near, stay: never runs out
const KINDS = { b: { stay: 1 }, d: { stay: 1 }, v: { stay: 1 }, q: { stay: 1 }, i: {}, s: {}, y: {}, g: {}, n: { clear: 75, free: 6 }, f: { clear: 70 }, c: { clear: 60 }, w: { clear: 60 }, p: { clear: 45 } };
const THEIRS = ['f', 'x', 'p'], WORDS = 48; // f prices, x words, p name; letters on a sign
const AWAY = 10 * MIN; // so long after the last of them has left does a house count as empty
const LIFE = [8 * HOUR, 24 * HOUR, 48 * HOUR, 72 * HOUR]; // how long a wall lasts without a burning hearth, by what it is made of
const PIECES = 3000, THINGS = 400, ROWS = 60000, LOOSE = 4000, LONG = 16000, BATCH = 60, RATE = 80, BURST = 400, OPEN = 4, LOCKED = 7, LIST = 8;
const num = (v, a, b, d = 0) => (typeof v === 'number' && Number.isFinite(v) ? Math.min(b, Math.max(a, v)) : d), str = (v, n) => (typeof v === 'string' ? v.slice(0, n) : '');
const small = 'abcdefghijkmnpqrstuvwxyz23456789'; export const token = (n) => { let s = ''; for (const b of crypto.getRandomValues(new Uint8Array(n))) s += small[b % small.length]; return s; };

const DAY = 2280, DAWN = 328.7, DUSK = 1480; // seconds: a day of the island; how old it was, at half past five plus so much, when it was made; from when on in a day one can sleep. The same numbers as in js/net/online.js
const pace = (d) => (d < 60 ? 9 : d < 160 ? 5 : d < HERD ? 3 : d < SEE + 60 ? 1.5 : 0.5); // how often a second one should say where one is, by how near the next player is
export class Oda {
  constructor(io) { // io: now(), load() -> [[cell, text]], save([[cell, text or null]], [[who, text]]), body(who) -> text or null, hesap(name, key, from) -> { ok, uid, ad, yon, neden, sn }, yonet(name, print), yasak(name, till), kod: the code of the owner
    this.io = io; this.E = new Map(); this.P = new Map(); this.locks = new Map(); this.dirty = new Set(); this.cells = new Map(); this.mine = new Map(); this.hearths = new Set(); this.loose = new Set(); this.meta = null; this.B = new Map(); this.bd = new Set(); // B: characters of those who are here, bd: which of them are not written yet
    for (const [c, s] of io.load()) { if (c === 'ada') { this.meta = JSON.parse(s); continue; } for (const r of JSON.parse(s)) this.keep({ id: r[0], k: r[1], x: r[2], z: r[3], h: r[4], u: r[5], o: r[6], t: r[7], d: r[8], s: r[9] || '' }); }
    const now = io.now(); this.dirty.clear(); if (!this.meta) { this.meta = { id: token(8), t0: now, n: 0, rot: now }; this.dirty.add('ada'); } this.flushT = this.lookT = now; this.left = new Map(); /* who has gone, and when */ this.nightT = this.lie = 0; this.nightS = ''; /* when to count those who lie in bed; how many there were */ this.takim = new Takimlar(this); this.yonetim = new Yonetim(this); this.sira = new Sirala(this); this.is = new Is(this);
  }
  // ---- the table
  cell(x, z) { return `${Math.floor(x / CELL)}_${Math.floor(z / CELL)}`; }
  keep(e) { const o = this.E.get(e.id); if (o) this.drop(o); const c = (e.c = this.cell(e.x, e.z)); let s = this.cells.get(c); if (!s) this.cells.set(c, (s = new Set())); s.add(e); this.E.set(e.id, e); this.dirty.add(c); if (e.k === 'b' || e.k === 'd') this.count(e, 1); if (e.k === 'd' && e.d?.i === 'ocak') this.hearths.add(e); if (e.k === 'i') this.loose.add(e); }
  drop(e) { this.E.delete(e.id); this.cells.get(e.c)?.delete(e); this.dirty.add(e.c); if (e.k === 'b' || e.k === 'd') this.count(e, -1); this.hearths.delete(e); this.loose.delete(e); }
  count(e, n) { const m = this.mine.get(e.o) || { b: 0, d: 0 }; m[e.k] += n; this.mine.set(e.o, m); }
  row(e) { return [e.id, e.k, e.x, e.z, e.h, e.u, e.o, e.t, e.d]; }
  flush() { if (!this.dirty.size && !this.bd.size) return; const l = []; for (const c of this.dirty) { if (c === 'ada') continue; const s = this.cells.get(c); l.push([c, s?.size ? JSON.stringify([...s].map((e) => (e.s ? [...this.row(e), e.s] : this.row(e)))) : null]); } l.push(['ada', JSON.stringify(this.meta)]); const b = [...this.bd].map((u) => [u, this.B.get(u)]); this.dirty.clear(); this.bd.clear(); this.io.save(l, b); const here = new Set([...this.P.values()].map((p) => p.uid)); for (const u of this.B.keys()) if (!here.has(u)) this.B.delete(u); }
  // ---- telling
  all(m, but) { const s = JSON.stringify(m); for (const p of this.P.values()) if (p !== but) p.send(s); }
  near(p, r, m) { const s = JSON.stringify(m), q = r * r; for (const o of this.P.values()) if (o !== p && (o.x - p.x) ** 2 + (o.z - p.z) ** 2 < q) o.send(s); }
  // ---- coming and going
  open(send, kick, from = '') { return { send, kick, from, pid: 0, tok: BURST, tokT: this.io.now(), over: 0, x: 0, y: 0, z: 0, sees: new Set(), hz: 0, at: this.io.now() }; }
  async hello(c, m) {
    if (c.busy || c.pid) return; c.busy = true; const bye = (why, x) => { c.send(JSON.stringify(['x', why, x ?? 0])); c.kick(4000, why); }; if (!(m[1] >= OLDEST && m[1] <= PROTO)) return bye('surum'); const name = adTemizle(str(m[2], 40)); if (!adOlur(name)) return bye('ad'); const h = await this.io.hesap(name, str(m[3], 64), c.from), yon = h.yon ? await this.yonetim.known(h.yon) : 0; if (c.off) return; if (!h.ok) return bye(h.neden, h.sn); const uid = h.uid, sn = this.yonetim.left(uid, this.io.now()); if (sn) return bye('atildi', sn);
    for (const p of [...this.P.values()]) if (p.uid === uid) { p.send(JSON.stringify(['x', 'cift'])); this.close(p); p.kick(4001, 'cift'); } if (this.P.size >= MAX) this.sweep(true); if (this.P.size >= MAX) return bye('dolu');
    c.pid = ++this.meta.n; this.dirty.add('ada'); if (!this.P.size) this.flush(); c.uid = uid; c.name = h.ad; c.yon = yon; c.v = m[1]; c.look = m[4] ?? null; const now = c.inT = this.io.now(), body = this.B.get(uid) ?? this.io.body(uid) ?? null; if (body) this.B.set(uid, body); c.send(JSON.stringify(['w', { pid: c.pid, uid, ad: h.ad, ada: this.meta.id, t0: this.meta.t0, now, max: MAX, yon: c.yon, son: this.io.son || '' }, [...this.P.values()].map((p) => [p.pid, p.uid, p.name, p.look, p.x, p.y, p.z]), body]));
    let l = [], n = 0; for (const e of this.E.values()) { l.push(this.row(e)); if (++n % 400 === 0) { c.send(JSON.stringify(['E', l])); l = []; } } if (l.length) c.send(JSON.stringify(['E', l])); c.send('["W"]'); this.P.set(c.pid, c); this.left.delete(uid); this.all(['+', c.pid, uid, c.name, c.look], c); this.takim.in(c);
  }
  close(c) { if (c.off) return; c.off = true; if (!this.P.delete(c.pid)) return; for (const [k, p] of this.locks) if (p === c.pid) this.locks.delete(k); this.left.set(c.uid, this.io.now()); for (const p of this.P.values()) p.sees.delete(c.pid); this.all(['-', c.pid]); this.takim.out(c); if (this.lie) this.nightT = this.io.now() + 250; this.flush(); }
  night(now) { // once more than half of those on the island lie in bed, the island grows older by what is left of the night (js/net/sleep.js)
    const l = [...this.P.values()], n = l.filter((p) => p.lies).length, mute = l.filter((p) => p.lies === undefined), of = mute.some((p) => now - p.inT > 20e3) ? 0 : (l.length >> 1) + 1, u = (((now - this.meta.t0) / 1000 + DAWN) % DAY + DAY) % DAY, was = this.lie; let t = 0; this.nightT = n && mute.length && of ? now + 1000 : 0; /* somebody is just coming in: wait whether their game knows of this */ this.lie = n;
    if (of && n >= of && u > DUSK && !mute.length) { t = this.meta.t0 -= Math.round((DAY - u + 100) * 1000); this.dirty.add('ada'); this.lie = 0; for (const p of l) p.lies = 0; } const s = [n, of, t].join(); if ((n || was) && s !== this.nightS) { this.nightS = s; this.all(t ? ['v', 0, of, t] : ['v', n, of]); }
  }
  sweep(hard) { const now = this.io.now(); for (const p of [...this.P.values()]) if (now - p.at > (hard ? 12e3 : 30e3)) { this.close(p); p.kick(4002, 'sessiz'); } }
  // ---- what the games say
  msg(c, text) {
    if (c.off || typeof text !== 'string') return; const now = this.io.now(); c.tok = Math.min(BURST, c.tok + ((now - c.tokT) / 1000) * RATE); c.tokT = now; c.at = now; if (c.tok < 1 || text.length > (text.startsWith('["b"') ? BODY * 1.5 : LONG)) return this.much(c);
    let m; try { m = JSON.parse(text); } catch { return; } if (!Array.isArray(m)) return; if (!c.pid) { if (m[0] === 'm') return this.hello(c, m); return; }
    for (const q of Array.isArray(m[0]) ? m.slice(0, BATCH) : [m]) { if (!Array.isArray(q)) continue; if (--c.tok < 0) { this.much(c); break; } const f = typeof q[0] === 'string' && this['on_' + q[0]]; if (f) f.call(this, c, q, now); if (c.off) return; } this.tick(now); // a game sends what it has to say in one go, a few times a second
  }
  much(c) { if (++c.over > 400) { this.close(c); c.kick(4003, 'hiz'); } }
  on_p(c, m, now) { c.send(JSON.stringify(['p', m[1], now])); }
  on_s(c, m) { // where one is and what one does: only for those who can see it
    c.x = num(m[1], -EDGE, EDGE, c.x); c.y = num(m[2], -200, 900, c.y); c.z = num(m[3], -EDGE, EDGE, c.z); m[1] = c.x; m[2] = c.y; m[3] = c.z; c.last = m.slice(1, 24); let s = '', best = 1e9; for (const p of this.P.values()) if (p !== c) { const d = Math.hypot(p.x - c.x, p.z - c.z); if (d < best) best = d; if (d < SEE || (d < SEE + 40 && p.sees.has(c.pid))) /* whoever is on the way out of sight is told until they are gone */ { if (d < SEE && p.last && !c.sees.has(p.pid)) { c.sees.add(p.pid); c.send(JSON.stringify(['s', p.pid, ...p.last])); } /* whoever stands still says little: at first sight one is told how they stand */ p.sees.add(c.pid); p.send((s ||= JSON.stringify(['s', c.pid, ...c.last]))); const h = pace(d); if (h > p.hz) { p.hz = h; p.send(JSON.stringify(['r', h])); } } else if (p.sees.delete(c.pid)) p.send(JSON.stringify(['~', c.pid])); }
    const hz = pace(best); if (hz !== c.hz) { c.hz = hz; c.send(JSON.stringify(['r', hz])); }
  }
  on_k(c, m) { this.near(c, HERD, ['k', c.pid, ...m.slice(1)]); }
  on_b(c, m) { if (typeof m[1] !== 'string' || m[1].length > BODY || this.B.get(c.uid) === m[1]) return; this.B.set(c.uid, m[1]); this.bd.add(c.uid); }
  on_o(c, m) { c.look = m[1] ?? null; this.all(['o', c.pid, c.look], c); }
  on_a(c, m) { const r = num(m[1], 0, 3000, 0); if (r) this.near(c, r, ['a', c.pid, ...m.slice(2)]); else this.all(['a', c.pid, ...m.slice(2)], c); }
  on_g(c, m, now) { this.takim.hear(c, m, now); }
  on_z(c, m, now) { this.yonetim.hear(c, m, now).catch(() => {}); }
  on_n(c, m, now) { if (m[1] === 'is') this.is.hear(c, m, now); else this.sira.hear(c, m, now); }
  on_y(c, m, now) { c.lies = m[1] ? 1 : 0; this.nightT = now + 250; if (c.lies) this.nightS = ''; } // in bed, or up again. Whoever never says either has a game too old to know of a night slept through
  on_i(c, m, now) { // something written, to everybody or to the team (soz.js)
    const k = m[1] === 1 ? 1 : 0, s = typeof m[2] === 'string' ? soz(m[2].slice(0, 600)) : '', no = (why) => c.send(JSON.stringify(['i', 0, why])); if (!s) return; if (k && !this.takim.of.has(c.uid)) return no('takim'); if (!yazabilir(c, now)) return no('hizli');
    const t = JSON.stringify(['i', c.pid, k, s]); for (const p of this.P.values()) if (!k || this.takim.bir(c.uid, p.uid)) p.send(t);
  }
  on_q(c, m, now) { const p = this.P.get(m[1]); if (p && p !== c && m[2] === 'k') this.sira.won(p, c, now); if (p && p !== c && !(m[2] === 'v' && this.takim.bir(c.uid, p.uid))) /* a blow against somebody of the same team goes nowhere */ p.send(JSON.stringify(['q', c.pid, ...m.slice(2)])); }
  truth(c, id) { const e = this.E.get(id); c.send(JSON.stringify(e ? ['e', 0, this.row(e)] : ['d', 0, id, 0])); } // refused: this is how it really is
  on_e(c, m, now) {
    const id = str(m[1], 24), k = m[2], K = KINDS[k]; if (!id || !Object.hasOwn(KINDS, k)) return; const x = num(m[3], -EDGE, EDGE), z = num(m[4], -EDGE, EDGE), o = this.E.get(id), lk = this.locks.get(id); if ((lk && lk !== c.pid) || (!o && m[8])) return this.truth(c, id); // m[8]: a change to something that stood there, not a new thing: if it is gone by now it stays gone
    const own = o ? o.o === c.uid || this.may(c.uid, o.x, o.z) : k !== 'b' && k !== 'd' ? true : this.may(c.uid, x, z); if (o ? o.k !== k : this.E.size >= ROWS || ((k === 'b' || k === 'd') && (!own || (this.mine.get(c.uid)?.[k] || 0) >= (k === 'b' ? PIECES : THINGS)))) return this.truth(c, id);
    let d = m[7] ?? null, h = typeof m[5] === 'number' ? num(m[5], 0, 1e5) : o ? o.h : 1, bent = false; if (k === 'b') { if (!Array.isArray(d) || JSON.stringify(d).length > 400) return this.truth(c, id); const was = o?.d || [], shut = !!o?.s && !this.opens(c.uid, o), open = shut ? was[OPEN] : d[OPEN]; bent = shut && d[OPEN] !== was[OPEN]; if (o && !own) { d = [...was]; h = o.h; } d[OPEN] = open; d[LOCKED] = o?.s ? 1 : 0; d[LIST] = o?.s ? was[LIST] : []; } // strangers may only open and close what is not locked
    if (k === 'd' && d && typeof d === 'object' && !Array.isArray(d)) { // the prices of a shop, the words on a sign and the name of whoever put it there belong to them and their team; the words are read over like everything people write
      if (o && o.o !== c.uid && !this.takim.bir(o.o, c.uid)) { for (const q of THEIRS) if (JSON.stringify(d[q]) !== JSON.stringify(o.d?.[q])) { if (o.d?.[q] === undefined) delete d[q]; else d[q] = o.d[q]; bent = true; } } else if (!o && d.p !== undefined) d.p = c.name;
      if (d.i === 'sandik' && d.skin === undefined && o?.d?.skin !== undefined) { d.skin = o.d.skin; if (d.more === undefined && o.d.more) d.more = o.d.more; bent = true; } /* a game from before 0.24.0 knows neither the picture on a chest nor its boxes after the thirtieth: both stay as they are when it writes */
      if (d.x !== undefined) { const t = typeof d.x === 'string' ? [...soz(d.x)].slice(0, WORDS).join('').trim() : ''; if (t !== d.x) { bent = true; if (t) d.x = t; else delete d.x; } }
    }
    if (k === 'i' && !o && this.loose.size >= LOOSE) { const e = this.loose.values().next().value; this.drop(e); this.all(['d', 0, e.id, 3]); }
    const e = { id, k, x: Math.round(x * 100) / 100, z: Math.round(z * 100) / 100, h, u: K.stay && k !== 'd' ? 0 : typeof m[6] === 'number' ? num(m[6], 0, now + 30 * 24 * HOUR) : o ? o.u : 0, o: o ? o.o : c.uid, t: now, d, s: o?.s || '' }; this.keep(e); const l = this.row(e); this.all(['e', c.pid, l], c); c.send(JSON.stringify(bent || (o && !own) ? ['e', c.pid, l] : ['y', id, now])); // whoever sent it always hears back, once: so both sides know whose change came last
  }
  may(uid, x, z) { for (const e of this.hearths) if (Math.hypot(e.x - x, e.z - z) < HEARTH && !this.takim.bir(e.o, uid) && !(Array.isArray(e.d.k) && e.d.k.includes(uid))) return false; return true; } // nobody builds round the hearth of somebody else, but for their team
  opens(uid, e) { const l = e.d[LIST] || []; return l.includes(uid) || (!!l[0] && this.takim.bir(l[0], uid)); } // whoever knows the code of a door, and the team of the one who set it (the first of the list)
  weak(e, now) { // a house whose hearth burns and whose people are all away takes half the damage: nobody should lose everything while asleep. (weak: the blows are)
    if (e.k !== 'b' && e.k !== 'd') return false; let his = false; const H = (q, uid) => this.takim.bir(q.o, uid) || (Array.isArray(q.d.k) && q.d.k.includes(uid));
    for (const q of this.hearths) { if (!(q.u > now) || (q.x - e.x) ** 2 + (q.z - e.z) ** 2 >= HEARTH * HEARTH) continue; his = true; for (const p of this.P.values()) if (H(q, p.uid)) return false; for (const [uid, t] of this.left) if (now - t < AWAY && H(q, uid)) return false; } return his;
  }
  on_d(c, m) { const id = str(m[1], 24), e = this.E.get(id), lk = this.locks.get(id); if (!e) return; if (lk && lk !== c.pid) return this.truth(c, id); this.locks.delete(id); this.drop(e); this.all(['d', c.pid, id, m[2] ?? 0], c); }
  on_h(c, m, now) { const id = str(m[1], 24), e = this.E.get(id); if (!e) { c.send(JSON.stringify(['d', 0, id, 1])); return; } let n = num(m[2], 0, 3000); if (this.weak(e, now)) { n /= 2; if (!(c.toldT > now)) { c.toldT = now + 90e3; c.send('["j"]'); } } /* games before 0.20.0 do not know the letter and pass over it */ e.h = Math.round((e.h - n) * 10) / 10; if (e.h > 0) { this.dirty.add(e.c); this.all(['h', c.pid, id, e.h, m[3] ?? 0]); return; } this.locks.delete(id); this.drop(e); this.all(['d', c.pid, id, 1]); }
  on_t(c, m) { const id = str(m[1], 24), e = this.E.get(id), lk = this.locks.get(id), ok = !!e && (!lk || lk === c.pid); c.send(JSON.stringify(['t', id, ok ? 1 : 0])); if (!ok) return; this.locks.delete(id); this.drop(e); this.all(['d', c.pid, id, 2], c); }
  on_l(c, m) { const id = str(m[1], 24), lk = this.locks.get(id), e = this.E.get(id); if (!id) return; if (lk && lk !== c.pid) { c.send(JSON.stringify(['l', id, 0])); return; } this.locks.set(id, c.pid); c.send(JSON.stringify(['l', id, 1, e ? this.row(e) : null])); }
  on_c(c, m, now) { // the lock of a door: 'kur' puts one on or gives it a new code, 'dene' tries a code, 'sok' takes it off
    const id = str(m[1], 24), e = this.E.get(id), code = str(m[3], 8), say = (ok, why) => c.send(JSON.stringify(['c', id, ok, why || ''])); if (!e || e.k !== 'b') return say(0, 'yok'); const mine = !!e.s && e.d[LIST].includes(c.uid);
    if (m[2] === 'dene') { if (!e.s) return say(0, 'yok'); if (!mine) { if (c.wait > now) return say(0, 'bekle'); if (code !== e.s) { if ((c.bad = (c.bad || 0) + 1) % 5 === 0) c.wait = now + 30e3; return say(0, 'yanlis'); } const l = [...e.d[LIST], c.uid]; if (l.length > 24) l.splice(1, 1); /* the first one set the code */ e.d[LIST] = l; } }
    else if (m[2] === 'kur') { if (e.s ? !mine : e.o !== c.uid && !this.may(c.uid, e.x, e.z)) return say(0, 'izin'); if (!/^\d{4}$/.test(code)) return say(0, 'kod'); e.s = code; e.d[LOCKED] = 1; e.d[LIST] = [c.uid]; } else if (m[2] === 'sok') { if (!mine) return say(0, 'izin'); e.s = ''; e.d[LOCKED] = 0; e.d[LIST] = []; } else return; e.t = now; this.dirty.add(e.c); this.all(['e', c.pid, this.row(e)]); say(1, m[2]);
  }
  on_u(c, m) { if (this.locks.get(m[1]) === c.pid) this.locks.delete(m[1]); }
  // ---- time passing. There is no clock running here: somebody is always sending something, and with nobody on the island nothing has to happen
  tick(now) {
    if (now - this.lookT > 5000) { this.lookT = now; this.sweep(false); const out = []; for (const e of this.E.values()) { if (!e.u || e.u > now) continue; const K = KINDS[e.k]; if (K.stay || this.locks.has(e.id)) continue; if (K.clear && this.busy(e, K)) { e.u = now + 30e3; continue; } out.push(e); if (out.length > 300) break; } for (const e of out) { this.drop(e); this.all(['d', 0, e.id, 3]); } }
    if (this.nightT && now > this.nightT) this.night(now); this.takim.tick(now); this.is.tick(now); if (now - this.meta.rot > 5 * MIN) { this.rot(now); this.takim.old(now); for (const [uid, t] of this.left) if (now - t > AWAY) this.left.delete(uid); } if (now - this.flushT > (this.P.size > 12 ? 90e3 : 40e3)) { this.flushT = now; this.flush(); }
  }
  busy(e, K) { for (const p of this.P.values()) if ((p.x - e.x) ** 2 + (p.z - e.z) ** 2 < K.clear * K.clear) return true; if (K.free) for (const c of new Set([[-1, -1], [1, -1], [-1, 1], [1, 1]].map(([a, b]) => this.cell(e.x + a * K.free, e.z + b * K.free)))) for (const o of this.cells.get(c) || []) if ((o.k === 'b' || o.k === 'd') && (o.x - e.x) ** 2 + (o.z - e.z) ** 2 < K.free * K.free) return true; return false; }
  rot(now) { // walls and things far from a burning hearth wear away, also while nobody was on the island
    const from = this.meta.rot, H = [...this.hearths], gone = [], low = []; this.meta.rot = now; this.dirty.add('ada'); for (const e of this.E.values()) { if (e.k !== 'b' && e.k !== 'd') continue; let warm = from; for (const q of H) if (q.u > warm && (q.x - e.x) ** 2 + (q.z - e.z) ** 2 < HEARTH * HEARTH) warm = q.u; const s = now - Math.max(from, warm); if (s <= 0) continue; const max = e.k === 'b' ? num(e.d?.[6], 20, 1e4, 200) : num(e.d?.m, 20, 1e4, 200), life = e.k === 'b' ? LIFE[num(e.d?.[1], 0, 3)] : LIFE[2]; e.h = Math.round((e.h - (max * s) / life) * 10) / 10; this.dirty.add(e.c); (e.h <= 0 ? gone : low).push(e); }
    for (const p of this.P.values()) { let l = ['H']; const out = () => { if (l.length > 1) p.send(JSON.stringify(l)); l = ['H']; }; for (const e of low) if ((e.x - p.x) ** 2 + (e.z - p.z) ** 2 < SEE * SEE) { l.push(e.id, e.h); if (l.length > 800) out(); } out(); }
    for (const e of gone) { this.locks.delete(e.id); this.drop(e); this.all(['d', 0, e.id, 3]); }
  }
  state() { return { ada: this.meta.id, kisi: this.P.size, max: MAX, nesne: this.E.size }; }
}
