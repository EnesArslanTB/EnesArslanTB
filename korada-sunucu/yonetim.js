// What only the owner of the game may do: send somebody off the island, keep an account out, tell everybody something. The owner is known by a long code that stands nowhere in these files:
// on Cloudflare it is a secret of the worker (YONETICI, see yukle.mjs), on a computer of one's own the variable of the same name. Typed in once it is remembered with the account (hesap.js).
//
// A game says:  ['z', 'gir', code]  I am the owner      ['z', 'at', pid]  off the island, for ten minutes      ['z', 'yasak', pid, days]  the account stays out, 0 days: for good
//               ['z', 'af', name]  let somebody in again      ['z', 'duyuru', text]  a word to everybody      ['z', 'birak']  no longer the owner
// It hears:     ['z', 'tamam', what, name]  done      ['z', 'hayir', why]  'kod' not the code, 'izin' only for the owner, 'yok' nobody by that name, 'kendin' not oneself      ['z', 'duyuru', text]
// Who is sent off hears ['x', 'atildi', seconds] or ['x', 'yasak', seconds], and hears it again when coming back too early.
import { soz } from './soz.js';

const OUT = 10 * 60e3, WRONG = 5, DAY = 24 * 3600e3, EVER = 3650; // ms, tries for each line, days
const plain = (s) => (typeof s === 'string' ? s.slice(0, 100).toLowerCase().replace(/[^a-z0-9]/g, '') : ''), same = (a, b) => { let d = a.length ^ b.length; for (let i = 0; i < b.length; i++) d |= (a.charCodeAt(i) || 0) ^ b.charCodeAt(i); return d === 0; };
export class Yonetim {
  constructor(oda) { this.O = oda; this.out = new Map(); } // out: uid -> until when somebody who was sent off has to stay off
  async print() { const kod = plain(this.O.io.kod); if (this.of !== kod) { this.of = kod; this.mark = kod.length < 16 ? '' : [...new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode('kamoda-yonetici:' + kod)))].slice(0, 10).map((x) => x.toString(16).padStart(2, '0')).join(''); } return this.mark; } // what an account keeps of the code
  async known(y) { const p = await this.print(); return p && y === p ? 1 : 0; }
  say(c, ...m) { c.send(JSON.stringify(['z', ...m])); }
  left(uid, now) { const t = this.out.get(uid); if (!t) return 0; if (t <= now) { this.out.delete(uid); return 0; } return Math.ceil((t - now) / 1000); } // seconds
  off(p, why, sec) { p.send(JSON.stringify(['x', why, sec])); this.O.close(p); p.kick(4005, why); }
  async hear(c, m, now) {
    const O = this.O, w = m[1], no = (why) => this.say(c, 'hayir', why), yes = (what, name) => this.say(c, 'tamam', what, name);
    if (w === 'gir') { const kod = plain(O.io.kod); if (!c.yon) { c.kodN = (c.kodN || 0) + 1; if (kod.length < 16 || c.kodN > WRONG || !same(plain(m[2]), kod)) { no('kod'); return; } c.yon = 1; await O.io.yonet(c.name, await this.print()); } yes('gir', c.name); return; }
    if (!c.yon) { no('izin'); return; } if (w === 'birak') { c.yon = 0; await O.io.yonet(c.name, ''); yes('birak', c.name); return; } if (w === 'duyuru') { const s = typeof m[2] === 'string' ? soz(m[2].slice(0, 600)) : ''; if (s) O.all(['z', 'duyuru', s]); return; }
    if (w === 'af') { const h = typeof m[2] === 'string' ? await O.io.yasak(m[2].slice(0, 40), 0) : null; if (!h) { no('yok'); return; } this.out.delete(h.uid); yes('af', h.ad); return; }
    if (w !== 'at' && w !== 'yasak') return; const p = O.P.get(m[2]); if (!p) { no('yok'); return; } if (p === c) { no('kendin'); return; } if (p.yon) { no('izin'); return; }
    if (w === 'at') { this.out.set(p.uid, now + OUT); this.off(p, 'atildi', OUT / 1000); } else { const ms = (m[3] > 0 ? Math.min(EVER, m[3]) : EVER) * DAY; await O.io.yasak(p.name, now + ms); this.off(p, 'yasak', ms / 1000); } yes(w, p.name);
  }
}
