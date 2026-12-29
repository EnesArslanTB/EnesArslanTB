// Shops: a stall that goes on selling while whoever keeps it is away. What is for sale lies in its box, and what people have paid lies beside it until it is fetched.
// D.deal: what is for sale [[what, how many, for what, how many], ...], D.by: whose it is, D.sold: how many sales there have been, D.log: the last ones [[who, what, how many, for what, how many, when in s], ...].
// In a row of the island they are f, p, e and h; signs have p as well, and x: the words on them (D.tx).
import { ITEMS } from '../game/items.js';
import { Box, mk } from '../game/inventory.js';

export const WORDS = 48, MANY = 4, STEPS = [1, 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 25, 30, 40, 50, 60, 80, 100, 150, 200, 250, 300, 400, 500, 1000]; // letters on a sign, offers of one shop, and the amounts one can ask for
const LAST = 6, SEC = 1000, BUSY = 'The shop is busy right now, try again';
export const heap = (id) => ITEMS[id].stack > 1; // one can count it: tools and weapons change hands one by one, with their wear
const some = (n) => Number.isInteger(n) && n > 0 && n <= 1000;
const story = (l) => (Array.isArray(l) ? l : []).filter((q) => Array.isArray(q) && typeof q[0] === 'string' && ITEMS[q[1]] && ITEMS[q[3]] && q[2] > 0 && q[4] > 0).slice(0, LAST);
export const deals = (l) => (Array.isArray(l) ? l : []).filter((d) => Array.isArray(d) && ITEMS[d[0]] && ITEMS[d[2]] && heap(d[2]) && some(d[1]) && some(d[3])).slice(0, MANY).map((d) => [d[0], heap(d[0]) ? d[1] : 1, d[2], d[3]]);

export class Shops {
  constructor(N) { this.N = N; this.G = N.G; N.others.hears.B = (O, ...m) => this.news(O, ...m); }
  ours(D) { const N = this.N; return !N.ready || !D.nid || D.own === N.uid || N.team.has(D.own); } // who may set the prices, or write on a sign: whoever put it there, and their team
  left(D, d) { return Math.floor(D.box.count(d[0]) / d[1]); } // how many times it can still be sold
  first(D, id) { return D.box.s.filter((s) => s?.id === id).at(-1) || null; } // the piece one would get
  fits(D, d) { const B = new Box(D.box.s.length); B.s = D.box.s.map((s) => (s ? { ...s } : null)); B.take(d[0], d[1]); return B.put(mk(d[2], d[3])) <= 0; }
  why(D, d) { if (this.left(D, d) < 1) return 'Sold out'; if (this.G.inv.count(d[2]) < d[3]) return 'Not enough'; return this.fits(D, d) ? '' : 'The shop is full'; }
  info(D) { const l = [...new Set(D.deal.filter((d) => this.left(D, d) > 0).map((d) => ITEMS[d[0]].name))]; return l.length ? `For sale: ${l.join(', ')}` : this.ours(D) ? 'Nothing for sale yet' : 'Empty right now'; }
  // ---- how the island keeps it
  read(d) { return { deal: deals(d.f), by: typeof d.p === 'string' ? d.p : '', sold: d.e > 0 ? Math.floor(d.e) : 0, log: story(d.h), tx: typeof d.x === 'string' ? d.x : '' }; }
  write(D, d) { d.p = D.by; if (D.deal.length) d.f = D.deal; if (D.sold) d.e = D.sold; if (D.log.length) d.h = D.log; if (D.tx) d.x = D.tx; }
  // ---- buying
  buy(D, d, k, done) { // money and goods change hands in one moment, in which nobody else can reach into the box
    const G = this.G; this.N.hold(D, () => {
      if (!D.deal.some((q) => q.join() === d.join())) { G.ui.toast('The price has just changed', 'no'); done(0); return; } let n = 0; while (n < k && !this.why(D, d)) { G.inv.take(d[2], d[3]); const l = this.out(D, d[0], d[1]); D.box.put(mk(d[2], d[3])); for (const s of l) G.inv.give(s); n++; }
      if (n) { D.sold = (D.sold || 0) + n; D.log = [[this.N.name || '', d[0], d[1] * n, d[2], d[3] * n, this.now()], ...(D.log || [])].slice(0, LAST); D.box.touched(); for (const O of this.N.others.l.values()) if (O.uid === D.own) this.N.say('q', O.pid, 'B', d[0], d[1] * n, d[2], d[3] * n); } done(n);
    }, () => { G.ui.toast(BUSY, 'no'); done(-1); });
  }
  out(D, id, n) { const B = D.box, l = []; if (heap(id)) { B.take(id, n); l.push(mk(id, n)); } else for (let i = B.s.length - 1; i >= 0 && n > 0; i--) if (B.s[i]?.id === id) { l.push(B.s[i]); B.s[i] = null; n--; } return l; }
  now() { return this.N.ready ? Math.round(this.N.link.now() / SEC) : 0; }
  news(O, id, n, pay, m) { if (!O || !ITEMS[id] || !ITEMS[pay] || !(n > 0 && m > 0)) return; const G = this.G; G.ui.toast(`${O.name} bought ${n > 1 ? n + ' ' : ''}${ITEMS[id].name} from your shop`, 'task'); G.audio.play('bitti', null, 0.7); }
  // ---- keeping one
  set(D, l) { D.want = deals(l); this.put(D, 0); }
  put(D, n) { this.N.hold(D, () => { if (!D.want) return; D.deal = D.want; D.want = null; this.G.deploy.dress(D); this.N.touch(D); }, () => { if (n < 20 && D.want && this.G.deploy.list.has(D)) this.G.later(0.5, () => this.put(D, n + 1)); }); } // somebody is looking into the box: later, then
  fill(D, id) { const G = this.G, I = G.inv; this.N.hold(D, () => { let n = 0; for (const M of [I.bag, I.belt]) M.s.forEach((s, i) => { if (s?.id !== id) return; const a = s.n, left = D.box.put({ ...s }); n += a - left; M.s[i] = left > 0 ? { ...s, n: left } : null; }); if (n) { I.changed(); D.box.touched(); G.audio.play('sandik', [D.x, D.y, D.z], 0.7); } else G.ui.toast('The shop is full', 'no'); }, () => G.ui.toast(BUSY, 'no')); } // all of it, out of the pockets
  takings(D, l) { const s = new Set(l.map((d) => d[0])); return D.box.s.filter((x) => x && !s.has(x.id)); } // what lies in it and is not for sale
  fetch(D, l) { const G = this.G, I = G.inv, s = new Set(l.map((d) => d[0])); this.N.hold(D, () => { let n = 0; D.box.s.forEach((x, i) => { if (!x || s.has(x.id)) return; const left = I.add(x); n += x.n - left; D.box.s[i] = left > 0 ? { ...x, n: left } : null; }); if (n) { D.box.touched(); G.audio.play('al'); } else G.ui.toast('No room in your bag', 'no'); }, () => G.ui.toast(BUSY, 'no')); }
  // ---- seen from afar
  marks() { const N = this.N, o = []; if (N.ready) for (const id of N.stalls) { const r = N.rows.get(id), l = deals(r?.[8]?.f); if (l.length) o.push({ x: r[2], z: r[3], k: 'dukkan', t: `${r[8].p || 'Shop'}: ${[...new Set(l.map((d) => ITEMS[d[0]].name))].join(', ')}` }); } return o; }
  count() { const N = this.N, o = {}; for (const id of N.stalls) { const r = N.rows.get(id); if (r && r[6] === N.uid) o[id] = r[8].e || 0; } return o; } // what our own shops have sold so far, kept with the character
  land(was) { let n = 0; const now = this.count(); for (const id in now) if (was && was[id] !== undefined) n += Math.max(0, now[id] - was[id]); if (n > 0) this.G.later(6, () => this.G.ui.title('While you were away', `Your shop made ${n} sales. What you earned is waiting inside it.`)); }
}
