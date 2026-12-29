// Accounts: a name and a password, nothing else, no address. The password itself never comes here: the game makes a long key out of name and password and sends that; what is kept is a salted print of the key.
// The first one who uses a name owns it. Nobody can look a password up, so a lost one is lost.
import { adKok, adOlur, adTemizle } from './ad.js';

const MIN = 60e3, WRONG = 6, NEW = 12, hex = (b) => [...new Uint8Array(b)].map((x) => x.toString(16).padStart(2, '0')).join(''), rand = (n) => hex(crypto.getRandomValues(new Uint8Array(n)));
const print = async (salt, key) => hex(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(`kamoda:${salt}:${key}`)));
export class Hesaplar {
  constructor(io) { this.io = io; this.tries = new Map(); } // io: now(), get(root) -> { uid, ad, tuz, iz, t } or null, put(root, that)
  count(k, max, ms) { const now = this.io.now(); if (this.tries.size > 5000) for (const [q, v] of this.tries) if (v.till < now) this.tries.delete(q); let t = this.tries.get(k); if (!t || t.till < now) this.tries.set(k, (t = { n: 0, till: now + ms })); return { over: t.n >= max, sn: Math.ceil((t.till - now) / 1000), add() { t.n++; } }; }
  yonet(ad, iz) { const k = adKok(ad), h = this.io.get(k); if (!h) return; if (iz) h.y = iz; else delete h.y; this.io.put(k, h); } // this account belongs to the owner of the game (yonetim.js); iz: the print of the code it was shown with, so that a new code ends all rights the old one gave
  yasak(ad, till) { const k = adKok(ad), h = this.io.get(k); if (!h) return null; if (till) h.ban = till; else delete h.ban; this.io.put(k, h); return { uid: h.uid, ad: h.ad }; } // kept out until then, 0: let in again
  async gir(ad, key, from = '') { // { ok: 1, uid, ad, yeni } or { ok: 0, neden, sn }
    ad = adTemizle(typeof ad === 'string' ? ad.slice(0, 40) : ''); if (!adOlur(ad)) return { ok: 0, neden: 'ad' }; if (typeof key !== 'string' || !/^[\w-]{32,64}$/.test(key)) return { ok: 0, neden: 'anahtar' }; const root = adKok(ad), a = this.count(`${root}|${from}`, WRONG, MIN), b = this.count(root, WRONG * 10, 10 * MIN); if (a.over || b.over) return { ok: 0, neden: 'bekle', sn: (a.over ? a : b).sn };
    const h = this.io.get(root); if (h) { if ((await print(h.tuz, key)) === h.iz) return h.ban > this.io.now() ? { ok: 0, neden: 'yasak', sn: Math.ceil((h.ban - this.io.now()) / 1000) } : { ok: 1, uid: h.uid, ad: h.ad, yeni: 0, yon: h.y || '' }; a.add(); b.add(); return { ok: 0, neden: 'sifre' }; }
    const c = this.count('yeni|' + from, NEW, 60 * MIN); if (c.over) return { ok: 0, neden: 'bekle', sn: c.sn }; const tuz = rand(12), n = { uid: rand(6), ad, tuz, iz: await print(tuz, key), t: this.io.now() }; if (this.io.get(root)) return { ok: 0, neden: 'sifre' }; c.add(); this.io.put(root, n); return { ok: 1, uid: n.uid, ad, yeni: 1 };
  }
}
