// One island shared by everybody who is on it. This file knows nothing about sockets, disks or Cloudflare: isci.js (Cloudflare) and yerel.mjs (any computer) feed it.
//
// How the work is split: every game looks after its own player, bag and the animals it woke. The island itself (buildings, things set up, items on the ground, felled trees,
// opened crates, parked cars) is a table of rows kept here. A game that changes something sends the new row, everybody else is told. Whatever only one may have (picking up,
// opening a box, sitting at a wheel) is asked for here first.
//
// Row: { id, k: kind, x, z, h: hit points, u: until (ms, 0 = for good), o: owner, t: time of the last change, d: whatever the game keeps in it }
import { adOlur, adTemizle } from './ad.js';

export const PROTO = 1, MAX = 40;
const CELL = 128, EDGE = 1300, SEE = 450, HERD = 330, HEARTH = 26, MIN = 60e3, HOUR = 60 * MIN;
// clear: comes back or goes only when nobody is this near, free: and nothing is built this near, stay: never runs out
const KINDS = { b: { stay: 1 }, d: { stay: 1 }, v: { stay: 1 }, q: { stay: 1 }, i: {}, s: {}, y: {}, n: { clear: 75, free: 6 }, f: { clear: 70 }, c: { clear: 60 }, w: { clear: 60 }, p: { clear: 45 } };
const LIFE = [8 * HOUR, 24 * HOUR, 48 * HOUR, 72 * HOUR]; // how long a wall lasts without a burning hearth, by what it is made of
const PIECES = 3000, THINGS = 400, ROWS = 60000, LONG = 9000;
const num = (v, a, b, d = 0) => (typeof v === 'number' && Number.isFinite(v) ? Math.min(b, Math.max(a, v)) : d), str = (v, n) => (typeof v === 'string' ? v.slice(0, n) : '');
const small = 'abcdefghijkmnpqrstuvwxyz23456789', token = (n) => { let s = ''; for (const b of crypto.getRandomValues(new Uint8Array(n))) s += small[b % small.length]; return s; };
export const kimlik = async (key) => { const h = new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode('korada:' + key))); let s = ''; for (let i = 0; i < 9; i++) s += small[h[i] % small.length]; return s; }; // what the others may know of a player's secret key

export class Oda {
  constructor(io) { // io: now(), load() -> [[cell, text]], save([[cell, text or null]])
    this.io = io; this.E = new Map(); this.P = new Map(); this.locks = new Map(); this.dirty = new Set(); this.cells = new Map(); this.mine = new Map(); this.hearths = new Set(); this.meta = null;
    for (const [c, s] of io.load()) { if (c === 'ada') { this.meta = JSON.parse(s); continue; } for (const r of JSON.parse(s)) this.keep({ id: r[0], k: r[1], x: r[2], z: r[3], h: r[4], u: r[5], o: r[6], t: r[7], d: r[8] }); }
    const now = io.now(); this.dirty.clear(); if (!this.meta) { this.meta = { id: token(8), t0: now, n: 0, rot: now }; this.dirty.add('ada'); } this.flushT = this.lookT = now;
  }
  // ---- the table
  cell(x, z) { return `${Math.floor(x / CELL)}_${Math.floor(z / CELL)}`; }
  keep(e) { const o = this.E.get(e.id); if (o) this.drop(o); const c = (e.c = this.cell(e.x, e.z)); let s = this.cells.get(c); if (!s) this.cells.set(c, (s = new Set())); s.add(e); this.E.set(e.id, e); this.dirty.add(c); if (e.k === 'b' || e.k === 'd') this.count(e, 1); if (e.k === 'd' && e.d?.i === 'ocak') this.hearths.add(e); }
  drop(e) { this.E.delete(e.id); this.cells.get(e.c)?.delete(e); this.dirty.add(e.c); if (e.k === 'b' || e.k === 'd') this.count(e, -1); this.hearths.delete(e); }
  count(e, n) { const m = this.mine.get(e.o) || { b: 0, d: 0 }; m[e.k] += n; this.mine.set(e.o, m); }
  row(e) { return [e.id, e.k, e.x, e.z, e.h, e.u, e.o, e.t, e.d]; }
  flush() { if (!this.dirty.size) return; const l = []; for (const c of this.dirty) { if (c === 'ada') continue; const s = this.cells.get(c); l.push([c, s?.size ? JSON.stringify([...s].map((e) => this.row(e))) : null]); } l.push(['ada', JSON.stringify(this.meta)]); this.dirty.clear(); this.io.save(l); }
  // ---- telling
  all(m, but) { const s = JSON.stringify(m); for (const p of this.P.values()) if (p !== but) p.send(s); }
  near(p, r, m) { const s = JSON.stringify(m), q = r * r; for (const o of this.P.values()) if (o !== p && (o.x - p.x) ** 2 + (o.z - p.z) ** 2 < q) o.send(s); }
  // ---- coming and going
  open(send, kick) { return { send, kick, pid: 0, tok: 90, tokT: this.io.now(), over: 0, x: 0, y: 0, z: 0, sees: new Set(), hz: 0, at: this.io.now() }; }
  async hello(c, m) {
    if (c.busy || c.pid) return; c.busy = true; const bye = (why) => { c.send(JSON.stringify(['x', why])); c.kick(4000, why); }; if (m[1] !== PROTO) return bye('surum'); const key = str(m[3], 64); if (key.length < 16) return bye('anahtar'); let name = adTemizle(str(m[2], 40)); if (!adOlur(name)) return bye('ad'); const uid = await kimlik(key); if (c.off) return;
    for (const p of [...this.P.values()]) if (p.uid === uid) { p.send(JSON.stringify(['x', 'cift'])); this.close(p); p.kick(4001, 'cift'); } if (this.P.size >= MAX) this.sweep(true); if (this.P.size >= MAX) return bye('dolu');
    const names = new Set([...this.P.values()].map((p) => p.name.toLocaleLowerCase('tr'))); if (names.has(name.toLocaleLowerCase('tr'))) { let n = 2; while (names.has(`${name} ${n}`.toLocaleLowerCase('tr'))) n++; name = `${name} ${n}`; }
    c.pid = ++this.meta.n; this.dirty.add('ada'); c.uid = uid; c.name = name; c.look = m[4] ?? null; const now = this.io.now(); c.send(JSON.stringify(['w', { pid: c.pid, uid, ad: name, ada: this.meta.id, t0: this.meta.t0, now, max: MAX }, [...this.P.values()].map((p) => [p.pid, p.uid, p.name, p.look, p.x, p.y, p.z])]));
    let l = [], n = 0; for (const e of this.E.values()) { l.push(this.row(e)); if (++n % 400 === 0) { c.send(JSON.stringify(['E', l])); l = []; } } if (l.length) c.send(JSON.stringify(['E', l])); c.send('["W"]'); this.P.set(c.pid, c); this.all(['+', c.pid, uid, name, c.look], c);
  }
  close(c) { if (c.off) return; c.off = true; if (!this.P.delete(c.pid)) return; for (const [k, p] of this.locks) if (p === c.pid) this.locks.delete(k); for (const p of this.P.values()) p.sees.delete(c.pid); this.all(['-', c.pid]); if (!this.P.size) this.flush(); }
  sweep(hard) { const now = this.io.now(); for (const p of [...this.P.values()]) if (now - p.at > (hard ? 12e3 : 30e3)) { this.close(p); p.kick(4002, 'sessiz'); } }
  // ---- what the games say
  msg(c, text) {
    if (c.off || typeof text !== 'string') return; const now = this.io.now(); c.tok = Math.min(90, c.tok + ((now - c.tokT) / 1000) * 45); c.tokT = now; c.at = now; if (c.tok < 1 || text.length > LONG) { if (++c.over > 400) { this.close(c); c.kick(4003, 'hiz'); } return; } c.tok--;
    let m; try { m = JSON.parse(text); } catch { return; } if (!Array.isArray(m)) return; if (!c.pid) { if (m[0] === 'm') return this.hello(c, m); return; } const f = this['on_' + m[0]]; if (f) f.call(this, c, m, now); this.tick(now);
  }
  on_p(c, m, now) { c.send(JSON.stringify(['p', m[1], now])); }
  on_s(c, m) { // where one is and what one does: only for those who can see it
    c.x = num(m[1], -EDGE, EDGE, c.x); c.y = num(m[2], -200, 900, c.y); c.z = num(m[3], -EDGE, EDGE, c.z); m[1] = c.x; m[2] = c.y; m[3] = c.z; let s = '', best = 1e9; for (const p of this.P.values()) if (p !== c) { const d = Math.hypot(p.x - c.x, p.z - c.z); if (d < best) best = d; if (d < SEE) { p.sees.add(c.pid); p.send((s ||= JSON.stringify(['s', c.pid, ...m.slice(1, 24)]))); } else if (d > SEE + 40 && p.sees.delete(c.pid)) p.send(JSON.stringify(['~', c.pid])); }
    const hz = best < 60 ? 10 : best < 160 ? 6 : best < HERD ? 4 : best < SEE + 60 ? 2 : 0.5; if (hz !== c.hz) { c.hz = hz; c.send(JSON.stringify(['r', hz])); }
  }
  on_k(c, m) { this.near(c, HERD, ['k', c.pid, ...m.slice(1)]); }
  on_o(c, m) { c.look = m[1] ?? null; this.all(['o', c.pid, c.look], c); }
  on_a(c, m) { const r = num(m[1], 0, 3000, 0); if (r) this.near(c, r, ['a', c.pid, ...m.slice(2)]); else this.all(['a', c.pid, ...m.slice(2)], c); }
  on_q(c, m) { const p = this.P.get(m[1]); if (p && p !== c) p.send(JSON.stringify(['q', c.pid, ...m.slice(2)])); }
  truth(c, id) { const e = this.E.get(id); c.send(JSON.stringify(e ? ['e', 0, this.row(e)] : ['d', 0, id, 0])); } // refused: this is how it really is
  on_e(c, m, now) {
    const id = str(m[1], 24), k = m[2], K = KINDS[k]; if (!id || !Object.hasOwn(KINDS, k)) return; const x = num(m[3], -EDGE, EDGE), z = num(m[4], -EDGE, EDGE), o = this.E.get(id), lk = this.locks.get(id); if (lk && lk !== c.pid) return this.truth(c, id);
    if (o ? o.k !== k : this.E.size >= ROWS || ((k === 'b' || k === 'd') && (!this.may(c.uid, x, z) || (this.mine.get(c.uid)?.[k] || 0) >= (k === 'b' ? PIECES : THINGS)))) return this.truth(c, id);
    const e = { id, k, x: Math.round(x * 100) / 100, z: Math.round(z * 100) / 100, h: typeof m[5] === 'number' ? num(m[5], 0, 1e5) : o ? o.h : 1, u: K.stay && k !== 'd' ? 0 : typeof m[6] === 'number' ? num(m[6], 0, now + 30 * 24 * HOUR) : o ? o.u : 0, o: o ? o.o : c.uid, t: now, d: m[7] ?? null }; this.keep(e); this.all(['e', c.pid, this.row(e)], c);
  }
  may(uid, x, z) { for (const e of this.hearths) if (Math.hypot(e.x - x, e.z - z) < HEARTH && e.o !== uid && !(Array.isArray(e.d.k) && e.d.k.includes(uid))) return false; return true; } // nobody builds round somebody else's hearth
  on_d(c, m) { const id = str(m[1], 24), e = this.E.get(id), lk = this.locks.get(id); if (!e) return; if (lk && lk !== c.pid) return this.truth(c, id); this.locks.delete(id); this.drop(e); this.all(['d', c.pid, id, m[2] ?? 0], c); }
  on_h(c, m) { const id = str(m[1], 24), e = this.E.get(id); if (!e) { c.send(JSON.stringify(['d', 0, id, 1])); return; } e.h = Math.round((e.h - num(m[2], 0, 3000)) * 10) / 10; if (e.h > 0) { this.dirty.add(e.c); this.all(['h', c.pid, id, e.h, m[3] ?? 0]); return; } this.locks.delete(id); this.drop(e); this.all(['d', c.pid, id, 1]); }
  on_t(c, m) { const id = str(m[1], 24), e = this.E.get(id), lk = this.locks.get(id), ok = !!e && (!lk || lk === c.pid); c.send(JSON.stringify(['t', id, ok ? 1 : 0])); if (!ok) return; this.locks.delete(id); this.drop(e); this.all(['d', c.pid, id, 2], c); }
  on_l(c, m) { const id = str(m[1], 24), lk = this.locks.get(id), e = this.E.get(id); if (!id) return; if (lk && lk !== c.pid) { c.send(JSON.stringify(['l', id, 0])); return; } this.locks.set(id, c.pid); c.send(JSON.stringify(['l', id, 1, e ? this.row(e) : null])); }
  on_u(c, m) { if (this.locks.get(m[1]) === c.pid) this.locks.delete(m[1]); }
  // ---- time passing. There is no clock running here: somebody is always sending something, and with nobody on the island nothing has to happen
  tick(now) {
    if (now - this.lookT > 5000) { this.lookT = now; this.sweep(false); const out = []; for (const e of this.E.values()) { if (!e.u || e.u > now) continue; const K = KINDS[e.k]; if (K.stay || this.locks.has(e.id)) continue; if (K.clear && this.busy(e, K)) { e.u = now + 30e3; continue; } out.push(e); if (out.length > 300) break; } for (const e of out) { this.drop(e); this.all(['d', 0, e.id, 3]); } }
    if (now - this.meta.rot > 5 * MIN) this.rot(now); if (now - this.flushT > (this.P.size > 12 ? 90e3 : 40e3)) { this.flushT = now; this.flush(); }
  }
  busy(e, K) { for (const p of this.P.values()) if ((p.x - e.x) ** 2 + (p.z - e.z) ** 2 < K.clear * K.clear) return true; if (K.free) for (const c of new Set([[-1, -1], [1, -1], [-1, 1], [1, 1]].map(([a, b]) => this.cell(e.x + a * K.free, e.z + b * K.free)))) for (const o of this.cells.get(c) || []) if ((o.k === 'b' || o.k === 'd') && (o.x - e.x) ** 2 + (o.z - e.z) ** 2 < K.free * K.free) return true; return false; }
  rot(now) { // walls and things far from a burning hearth wear away, also while nobody was on the island
    const from = this.meta.rot, H = [...this.hearths], gone = []; this.meta.rot = now; this.dirty.add('ada'); for (const e of this.E.values()) { if (e.k !== 'b' && e.k !== 'd') continue; let warm = from; for (const q of H) if (q.u > warm && (q.x - e.x) ** 2 + (q.z - e.z) ** 2 < HEARTH * HEARTH) warm = q.u; const s = now - Math.max(from, warm); if (s <= 0) continue; const max = e.k === 'b' ? num(e.d?.[6], 20, 1e4, 200) : num(e.d?.m, 20, 1e4, 200), life = e.k === 'b' ? LIFE[num(e.d?.[1], 0, 3)] : LIFE[2]; e.h = Math.round((e.h - (max * s) / life) * 10) / 10; this.dirty.add(e.c); if (e.h <= 0) gone.push(e); }
    for (const e of gone) { this.locks.delete(e.id); this.drop(e); this.all(['d', 0, e.id, 3]); }
  }
  state() { return { ada: this.meta.id, kisi: this.P.size, max: MAX, nesne: this.E.size }; }
}
