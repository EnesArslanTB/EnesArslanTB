// The team: people who have found each other by name. They cannot hurt each other, know where the others are and build at each other's houses. Who belongs together is kept by the server
// (korada-sunucu/takim.js); here is what this game knows of it and what it says about it. What one sees of it is in ui/team.js.
import { kok } from './giris.js';
import { host } from '../core/host.js';
import { clamp } from '../core/util.js';
import { word, thing } from '../game/quests.js';

export const FULL = 8; // so many may belong together, the same number as in the server
const SHARED = ['built', 'placed', 'lit', 'upgraded', 'searched', 'fixed', 'claimed', 'made'], TOGETHER = 120; // what one of the team does that counts in the journals of the others as well, when they are not further away than this
const now = () => performance.now();
const why = (w, n) => { // what stands in the way, in words; n: the name of the one it is about
  switch (w) { case 'eski': return `${n} has an old version of the game and must get the new one first`; case 'bizde': return `${n} is in your team already`; case 'baska': return `${n} is in another team`; case 'dolu': return 'The team is full, 8 people at most'; case 'bekle': return `${n} has not answered yet`; case 'istemedi': return `${n} said no a moment ago, wait a little`; case 'gecti': return 'This invitation has run out'; case 'var': return 'You are in a team already'; case 'ad': return 'This name will not do, try another one'; default: return 'No such player was found'; }
};

export class Team {
  constructor(N) { this.N = N; this.G = N.G; this.t = null; this.u = new Set(); this.at = new Map(); this.asks = []; this.sent = new Map(); this.since = 0; this.ver = 0; this.going = false; this.pins = new Map(); this.told = ''; this.pinT = 0; for (const e of SHARED) N.G.on(e, (x) => this.did(e, x)); } // t: { id, ad, l: [[uid, name, pid or 0], ...] }, the first one leads; at: pid -> [x, z]; asks: who wants us; sent: pid -> until when an invitation of ours holds; pins: pid -> the marks they have set on their chart; told: which of ours we have passed on, and to whom
  has(uid) { return this.u.has(uid); }
  get leads() { return !!this.t && this.t.l[0][0] === this.N.uid; }
  set(t) { this.t = t; this.u = new Set(t ? t.l.map((m) => m[0]) : []); if (!t) this.at.clear(); this.ver++; }
  fresh() { this.since = now(); this.going = false; this.asks.length = 0; this.sent.clear(); this.set(null); } // the line is new: the server says once more who belongs together
  name(pid) { return this.N.others.l.get(pid)?.name || ''; }
  tell(t, bad) { if (this.N.ready) this.G.ui.team.say(t, bad); }
  // ---- what the server says
  hear(k, ...m) {
    switch (k) {
      case 'takim': { const was = this.t, t = m[0] || null, me = this.N.uid; this.set(t); if (now() - this.since < 2500) break; if (!t) { if (this.going) this.tell('You have left the team'); this.going = false; break; } if (!was) { this.tell(t.l.length < 2 ? 'The team is founded' : !this.N.visit.may ? 'You have joined the team' : this.N.G.ui?.pad ? 'You have joined the team. On the Team page of the menu you may once go over to your friend' : 'You have joined the team. Press B: once you may go over to your friend'); this.sent.clear(); break; } for (const [u, n] of t.l) if (u !== me && !was.l.some((q) => q[0] === u)) this.tell(`${n} has joined the team`); for (const [u, n] of was.l) if (u !== me && !this.u.has(u)) this.tell(`${n} has left the team`); break; }
      case 'davet': { const [id, by, ad, sec] = m, all = sec * 1000; this.asks = this.asks.filter((a) => a.id !== id); this.asks.push({ id, by, ad: ad || '', all, end: now() + all }); this.ver++; if (this.N.ready) this.G.audio.play('gorev', null, 0.8); host?.call?.(); break; }
      case 'gitti': this.sent.set(m[0], now() + 60000); this.ver++; this.tell(`${this.name(m[0])} has been invited, waiting for an answer`); break;
      case 'cevap': for (const pid of this.sent.keys()) if (this.name(pid) === m[0]) this.sent.delete(pid); this.ver++; if (m[1]) { this.tell(`${m[0]} has joined the team`); this.G.audio.play('gorev', null, 0.6); } else this.tell(`${m[0]} said no`, true); break;
      case 'hayir': this.tell(why(m[0], this.name(m[1])), true); this.ver++; break;
      case 'atildin': this.tell('You have been removed from the team', true); break;
      case 'yer': for (let i = 0; i + 2 < m.length; i += 3) this.at.set(m[i], [m[i + 1], m[i + 2]]); break;
      default:
    }
  }
  // ---- what we say
  found(ad) { this.N.say('g', 'kur', ad); }
  ask(pid) { if (this.N.others.l.has(pid)) this.N.say('g', 'davet', pid); else this.tell(why('yok'), true); }
  answer(a, yes) { this.asks = this.asks.filter((q) => q !== a); this.ver++; this.N.say('g', yes ? 'evet' : 'hayir', a.id); }
  leave() { this.going = true; this.N.say('g', 'cik'); }
  drop(uid) { this.N.say('g', 'at', uid); }
  find(s) { const q = kok(s), l = []; for (const O of this.N.others.l.values()) { const n = kok(O.name), i = q ? n.indexOf(q) : 0; if (i >= 0) l.push([i ? 1 : 0, n, O]); } return l.sort((a, b) => a[0] - b[0] || (a[1] < b[1] ? -1 : 1)).map((a) => a[2]); } // by name, a part of it is enough; whoever is not on the island is not found
  // ---- working together
  did(e, x) { if (!this.t || !this.N.ready) return; const w = word(e, x), p = this.G.player.pos; if (e === 'made' && w !== 'plan') return; for (const O of this.N.others.l.values()) if (O.mate && O.here && Math.hypot(O.pos[0] - p[0], O.pos[2] - p[2]) < TOGETHER) this.N.say('q', O.pid, 'T', e, w); } // one house needs only one plan, but everybody their own axe
  helped(O, e, w) { if (O?.mate && SHARED.includes(e)) this.G.events.q.feed(e, [thing(e, String(w || ''))]); }
  // ---- where they are
  place(pid) { const O = this.N.others.l.get(pid); return O && O.here && O.buf.length ? [O.pos[0], O.pos[2]] : this.at.get(pid) || null; }
  mates() { const o = []; if (this.t) for (const [u, n, pid] of this.t.l) if (pid && u !== this.N.uid) { const p = this.place(pid), q = this.G.player.pos; o.push({ pid, n, p, d: p ? Math.hypot(p[0] - q[0], p[1] - q[2]) : -1, down: !!this.N.others.l.get(pid)?.down }); } return o; }
  marks() { const o = this.mates().filter((m) => m.p).map((m) => ({ x: m.p[0], z: m.p[1], k: m.down ? 'yarali' : 'dost', t: m.down ? `${m.n} (down)` : m.n })); for (const [pid, l] of this.pins) { const O = this.N.others.l.get(pid); if (!O || !O.mate) { this.pins.delete(pid); continue; } for (const p of l) o.push({ x: p[0], z: p[1], k: 'takimisaret', t: `${O.name} ${p[2]}` }); } return o; }
  pinned(O, l) { if (!O?.mate) return; const o = []; for (let i = 0; i + 2 < l.length && o.length < 5; i += 3) if (Math.abs(l[i]) <= 1000 && Math.abs(l[i + 1]) <= 1000) o.push([l[i], l[i + 1], clamp(l[i + 2] | 0, 1, 9)]); if (o.length) this.pins.set(O.pid, o); else this.pins.delete(O.pid); } // somebody has set or taken away a mark on their chart
  share(t) { // ours go to the others of the team, again whenever something about them or about who is there changes
    if (t < this.pinT) return; this.pinT = t + 600; if (!this.t || !this.N.ready) { this.told = ''; return; } const l = this.t.l.filter((m) => m[2] && m[0] !== this.N.uid).map((m) => m[2]), p = this.G.events.pins.slice(0, 5), k = l.join() + '|' + p.map((q) => q.join()).join(';'); if (k === this.told) return; const had = this.told && !this.told.endsWith('|'); this.told = k; if (p.length || had) for (const pid of l) this.N.say('q', pid, 'M', ...p.flatMap((q) => [q[0], q[1], q[2]]));
  }
  update() { const t = now(); this.share(t); for (let i = this.asks.length - 1; i >= 0; i--) if (this.asks[i].end < t) { this.asks.splice(i, 1); this.ver++; } for (const [pid, e] of this.sent) if (e < t || !this.N.others.l.has(pid)) { this.sent.delete(pid); this.ver++; } }
}
