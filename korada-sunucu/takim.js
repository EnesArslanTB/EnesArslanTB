// The teams of an island: who belongs together and who has been asked to join. oda.js passes on what the games say about it (letter g) and keeps the list with the island (meta.tk).
//
// A game says:  ['g', 'kur', name]  begin a team, the name may be empty      ['g', 'davet', pid]  ask a player who is here      ['g', 'evet' | 'hayir', team]  the answer
//               ['g', 'cik']  leave      ['g', 'at', uid]  send somebody away (only the first one of the team may)
// It hears:     ['g', 'takim', null | { id, ad, l: [[uid, name, pid or 0], ...] }]  the team as it is now      ['g', 'davet', team, name of who asks, name of the team, seconds]  an invitation
//               ['g', 'gitti', pid]  the invitation is on its way      ['g', 'cevap', name, 1 | 0]  what they said to it      ['g', 'hayir', why, pid]  not possible
//               ['g', 'atildin']  one has been sent away      ['g', 'yer', pid, x, z, ...]  where the others of the team are, every other second
// The names are looked for by the games themselves: they know who is on the island.
import { adOlur, adTemizle } from './ad.js';

export const TAKIM = 8; // so many may belong together
const ASK = 60e3, AGAIN = 45e3, FORGET = 30 * 24 * 3600e3, TEAMS = 400, EVERY = 2000; // ms: how long an invitation holds, how long after a no the same team cannot ask again, a team nobody of has been here is forgotten; how often the places are told
export class Takimlar {
  constructor(oda) { this.O = oda; this.l = oda.meta.tk ||= {}; this.of = new Map(); this.asked = new Map(); this.at = 0; for (const id in this.l) for (const [u] of this.l[id].u) this.of.set(u, id); } // of: uid -> team; asked: 'team>uid' -> { until, no }
  bir(a, b) { const t = this.of.get(a); return a === b || (!!t && t === this.of.get(b)); } // whether two belong together
  say(c, ...m) { c.send(JSON.stringify(['g', ...m])); }
  here(uid) { for (const p of this.O.P.values()) if (p.uid === uid) return p; return null; }
  card(id) { const t = this.l[id]; return t ? { id, ad: t.ad, l: t.u.map(([u, n]) => [u, n, this.here(u)?.pid || 0]) } : null; }
  tell(id) { const t = this.l[id]; if (!t) return; t.t = this.O.io.now(); this.O.dirty.add('ada'); const s = JSON.stringify(['g', 'takim', this.card(id)]); for (const [u] of t.u) this.here(u)?.send(s); }
  // ---- coming and going
  in(c) { const id = this.of.get(c.uid); if (!id) return; const m = this.l[id].u.find((q) => q[0] === c.uid); m[1] = c.name; this.tell(id); }
  out(c) { const id = this.of.get(c.uid); if (id) this.tell(id); }
  make(c, ad) { const ids = Object.keys(this.l); if (ids.length >= TEAMS) this.end(ids.reduce((a, b) => (this.l[b].t < this.l[a].t ? b : a))); let n = this.O.meta.tn || 0; const id = 't' + ++n; this.O.meta.tn = n; this.l[id] = { ad, u: [[c.uid, c.name]], t: this.O.io.now() }; this.of.set(c.uid, id); this.O.dirty.add('ada'); return id; }
  end(id) { const t = this.l[id]; delete this.l[id]; this.O.dirty.add('ada'); for (const k of this.asked.keys()) if (k.startsWith(id + '>')) this.asked.delete(k); for (const [u] of t.u) { this.of.delete(u); const p = this.here(u); if (p) this.say(p, 'takim', null); } }
  leave(uid) { const id = this.of.get(uid), t = this.l[id]; if (!t) return; t.u = t.u.filter(([u]) => u !== uid); this.of.delete(uid); const p = this.here(uid); if (p) this.say(p, 'takim', null); if (t.u.length) this.tell(id); else this.end(id); }
  // ---- what the games say
  hear(c, m, now) { const f = { kur: this.kur, davet: this.davet, evet: this.evet, hayir: this.hayir, cik: this.cik, at: this.kov }; if (typeof m[1] === 'string' && Object.hasOwn(f, m[1])) f[m[1]].call(this, c, m[2], now); }
  kur(c, name) { if (this.of.has(c.uid)) { this.say(c, 'hayir', 'var'); return; } const ad = typeof name === 'string' ? adTemizle(name.slice(0, 40)) : ''; if (ad && !adOlur(ad)) { this.say(c, 'hayir', 'ad'); return; } this.tell(this.make(c, ad)); }
  davet(c, pid, now) { // whoever asks somebody without having a team has one from now on
    const p = this.O.P.get(pid), no = (why) => this.say(c, 'hayir', why, pid); if (!p || p === c) { no('yok'); return; } if ((p.v || 0) < 2) { no('eski'); return; } let id = this.of.get(c.uid); const his = this.of.get(p.uid); if (his && (his === id || this.l[his].u.length > 1)) /* a team of one binds nobody */ { no(his === id ? 'bizde' : 'baska'); return; } if (id && this.l[id].u.length >= TAKIM) { no('dolu'); return; }
    const a = id && this.asked.get(id + '>' + p.uid); if (a && a.until > now) { no(a.no ? 'istemedi' : 'bekle'); return; } if (!id) this.tell((id = this.make(c, ''))); this.asked.set(id + '>' + p.uid, { until: now + ASK, by: c.uid }); this.say(p, 'davet', id, c.name, this.l[id].ad, ASK / 1000); this.say(c, 'gitti', pid);
  }
  evet(c, id, now) {
    const k = id + '>' + c.uid, a = this.asked.get(k), t = this.l[id]; if (!a || a.no || a.until < now || !t) { this.say(c, 'hayir', 'gecti'); return; } this.asked.delete(k); const own = this.of.get(c.uid); if (own && (own === id || this.l[own].u.length > 1)) { this.say(c, 'hayir', 'var'); return; } if (t.u.length >= TAKIM) { this.say(c, 'hayir', 'dolu'); return; } if (own) this.end(own);
    t.u.push([c.uid, c.name]); this.of.set(c.uid, id); const p = this.here(a.by); if (p) this.say(p, 'cevap', c.name, 1); this.tell(id);
  }
  hayir(c, id, now) { const a = this.asked.get(id + '>' + c.uid); if (!a || a.no) return; a.no = true; a.until = now + AGAIN; const p = this.here(a.by); if (p) this.say(p, 'cevap', c.name, 0); }
  cik(c) { this.leave(c.uid); }
  kov(c, uid) { const t = this.l[this.of.get(c.uid)]; if (!t || t.u[0][0] !== c.uid || uid === c.uid || !t.u.some(([u]) => u === uid)) return; const p = this.here(uid); this.leave(uid); if (p) this.say(p, 'atildin'); }
  // ---- time passing
  tick(now) {
    if (now - this.at < EVERY) return; this.at = now; const L = new Map(); for (const p of this.O.P.values()) { const id = this.of.get(p.uid); if (!id || !p.last) continue; const l = L.get(id); if (l) l.push(p); else L.set(id, [p]); } for (const l of L.values()) if (l.length > 1) for (const p of l) { const m = ['g', 'yer']; for (const q of l) if (q !== p) m.push(q.pid, Math.round(q.x), Math.round(q.z)); p.send(JSON.stringify(m)); }
    if (this.asked.size > 50) for (const [k, a] of this.asked) if (a.until < now) this.asked.delete(k);
  }
  old(now) { for (const id in this.l) if (this.l[id].u.some(([u]) => this.here(u))) this.l[id].t = now; else if (now - this.l[id].t > FORGET) this.end(id); }
}
