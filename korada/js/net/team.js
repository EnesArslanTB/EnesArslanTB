// The team: people who have found each other by name. They cannot hurt each other, know where the others are and build at each other's houses. Who belongs together is kept by the server
// (korada-sunucu/takim.js); here is what this game knows of it and what it says about it. What one sees of it is in ui/team.js.
import { kok } from './giris.js';

export const FULL = 8; // so many may belong together, the same number as in the server
const now = () => performance.now();
const why = (w, n) => { // what stands in the way, in words; n: the name of the one it is about
  switch (w) { case 'eski': return `${n} oyunun eski sürümünü kullanıyor, önce yenisini indirmeli`; case 'bizde': return `${n} zaten takımında`; case 'baska': return `${n} başka bir takımda`; case 'dolu': return 'Takım dolu, en fazla 8 kişi olabilir'; case 'bekle': return `${n} daha cevap vermedi`; case 'istemedi': return `${n} az önce istemedi, biraz bekle`; case 'gecti': return 'Bu davetin süresi geçti'; case 'var': return 'Zaten bir takımdasın'; case 'ad': return 'Bu takım adı olmaz, başka bir ad dene'; default: return 'Böyle bir oyuncu bulunamadı'; }
};

export class Team {
  constructor(N) { this.N = N; this.G = N.G; this.t = null; this.u = new Set(); this.at = new Map(); this.asks = []; this.sent = new Map(); this.since = 0; this.ver = 0; this.going = false; } // t: { id, ad, l: [[uid, name, pid or 0], ...] }, the first one leads; at: pid -> [x, z]; asks: who wants us; sent: pid -> until when an invitation of ours holds
  has(uid) { return this.u.has(uid); }
  get leads() { return !!this.t && this.t.l[0][0] === this.N.uid; }
  set(t) { this.t = t; this.u = new Set(t ? t.l.map((m) => m[0]) : []); if (!t) this.at.clear(); this.ver++; }
  fresh() { this.since = now(); this.going = false; this.asks.length = 0; this.sent.clear(); this.set(null); } // the line is new: the server says once more who belongs together
  name(pid) { return this.N.others.l.get(pid)?.name || ''; }
  tell(t, bad) { if (this.N.ready) this.G.ui.team.say(t, bad); }
  // ---- what the server says
  hear(k, ...m) {
    switch (k) {
      case 'takim': { const was = this.t, t = m[0] || null, me = this.N.uid; this.set(t); if (now() - this.since < 2500) break; if (!t) { if (this.going) this.tell('Takımdan ayrıldın'); this.going = false; break; } if (!was) { this.tell(t.l.length > 1 ? 'Takıma katıldın' : 'Takım kuruldu'); this.sent.clear(); break; } for (const [u, n] of t.l) if (u !== me && !was.l.some((q) => q[0] === u)) this.tell(`${n} takıma katıldı`); for (const [u, n] of was.l) if (u !== me && !this.u.has(u)) this.tell(`${n} takımdan ayrıldı`); break; }
      case 'davet': { const [id, by, ad, sec] = m, all = sec * 1000; this.asks = this.asks.filter((a) => a.id !== id); this.asks.push({ id, by, ad: ad || '', all, end: now() + all }); this.ver++; if (this.N.ready) this.G.audio.play('gorev', null, 0.8); break; }
      case 'gitti': this.sent.set(m[0], now() + 60000); this.ver++; this.tell(`${this.name(m[0])} davet edildi, cevabı bekleniyor`); break;
      case 'cevap': for (const pid of this.sent.keys()) if (this.name(pid) === m[0]) this.sent.delete(pid); this.ver++; if (m[1]) { this.tell(`${m[0]} takıma katıldı`); this.G.audio.play('gorev', null, 0.6); } else this.tell(`${m[0]} daveti reddetti`, true); break;
      case 'hayir': this.tell(why(m[0], this.name(m[1])), true); this.ver++; break;
      case 'atildin': this.tell('Takımdan çıkarıldın', true); break;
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
  // ---- where they are
  place(pid) { const O = this.N.others.l.get(pid); return O && O.here && O.buf.length ? [O.pos[0], O.pos[2]] : this.at.get(pid) || null; }
  mates() { const o = []; if (this.t) for (const [u, n, pid] of this.t.l) if (pid && u !== this.N.uid) { const p = this.place(pid), q = this.G.player.pos; o.push({ pid, n, p, d: p ? Math.hypot(p[0] - q[0], p[1] - q[2]) : -1 }); } return o; }
  marks() { return this.mates().filter((m) => m.p).map((m) => ({ x: m.p[0], z: m.p[1], k: 'dost', t: m.n })); }
  update() { const t = now(); for (let i = this.asks.length - 1; i >= 0; i--) if (this.asks[i].end < t) { this.asks.splice(i, 1); this.ver++; } for (const [pid, e] of this.sent) if (e < t || !this.N.others.l.has(pid)) { this.sent.delete(pid); this.ver++; } }
}
