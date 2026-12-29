// The window of a shop. A customer sees what there is and what it costs. Whoever keeps it sets the prices, fills it up and fetches what it has earned.
import { glyph } from './glyphs.js';
import { ITEMS } from '../game/items.js';
import { MANY, STEPS, heap } from '../net/shop.js';
import { clamp } from '../core/util.js';
import { el, esc } from './hud.js';

const PAY = ['kor', ...Object.keys(ITEMS).filter((id) => id !== 'kor' && heap(id) && ITEMS[id].cat !== 'yerlestir')]; // what one can ask for: whatever can be counted
const copy = (l) => l.map((d) => [...d]), num = (n, id) => (n > 1 || heap(id) ? n + ' ' : '') + ITEMS[id].name;
const ago = (s) => (s < 90 ? 'just now' : s < 5400 ? `${Math.round(s / 60)} minutes ago` : s < 129600 ? `${Math.round(s / 3600)} hours ago` : `${Math.round(s / 86400)} days ago`);

export class ShopSheet {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.D = null; this.l = []; this.pick = null; this.t = 0; this.wait = this.go = false; this.v = ''; const r = this.root = el(`<section class="trade shop" aria-label="Shop"><header><h2></h2><p class="job"></p><button class="x" data-a="kapat" aria-label="Close">${glyph('kapat')}</button></header><p class="says" aria-live="polite"></p><div class="deals"></div></section>`); this.$ = (s) => r.querySelector(s);
    r.addEventListener('click', (e) => { const b = e.target.closest('button'); if (b && !b.disabled) this.click(b.dataset, e.shiftKey); });
  }
  get mine() { return this.G.net.shop.ours(this.D); }
  open(D) { this.D = D; this.l = copy(D.want || D.deal); this.pick = null; this.t = 0; this.wait = this.go = false; this.$('.deals').scrollTop = 0; this.say(!this.mine ? 'Welcome. You can buy even when the owner is not here.' : this.l.length ? 'It also sells while you are not on the island. What you earn collects here.' : 'First choose what to sell, then what you want for it.'); }
  say(t) { const e = this.$('.says'); e.textContent = t; e.classList.remove('new'); void e.offsetWidth; e.classList.add('new'); }
  closing() { if (this.t > 0) this.save(); } // the window closes
  save() { this.t = 0; this.G.net.shop.set(this.D, this.l); }
  // ---- what the buttons do
  click(b, five) {
    const S = this.G.net.shop, D = this.D, A = this.G.audio; if (b.a === 'kapat') { this.ui.close(); return; }
    if (b.b) { const d = D.deal[+b.b]; if (!d || this.wait) return; this.wait = true; this.draw(); S.buy(D, [...d], five ? 5 : 1, (n) => { this.wait = false; if (n > 0) { A.play('al'); this.say(`You bought ${num(d[1] * n, d[0])}. Enjoy it.`); } else A.play('olmaz', null, 0.4); if (this.ui.panel === this) this.draw(); }); return; }
    if (!this.mine) return; A.play('tik', null, 0.4); if (b.a === 'ac') { this.closing(); this.go = true; /* once the prices are written down */ return; } if (b.a === 'yeni') this.pick = {}; else if (b.a === 'vazgec') this.pick = null; else if (b.a === 'kazanc') S.fetch(D, this.l); else if (b.a === 'koy') S.fill(D, b.v);
    else if (b.a === 'sil') { this.l.splice(+b.v, 1); this.save(); } else if (b.n) { const [i, k, up] = b.n.split(','), d = this.l[+i]; let j = STEPS.findIndex((s) => s >= d[+k]); if (STEPS[j] > d[+k] && +up > 0) j--; d[+k] = STEPS[clamp(j + +up, 0, STEPS.length - 1)]; this.t = 0.8; } else if (b.mal) this.pick = { id: b.mal };
    else if (b.para && this.pick?.id) { const id = this.pick.id, have = this.G.inv.count(id) + D.box.count(id); this.l.push([id, heap(id) ? STEPS.filter((s) => s <= clamp(have, 1, 10)).at(-1) : 1, b.para, b.para === 'kor' || ITEMS[b.para].stack < 40 ? 1 : 10]); this.pick = null; this.save(); this.say('Set the amounts with plus and minus, then put your goods in.'); } this.draw();
  }
  // ---- what one sees
  side(id, n, t) { return `<div data-tip="${id}">${this.ui.icon(id)}<span><b>${num(n, id)}</b><i>${t}</i></span></div>`; }
  step(i, k, id, n) { const b = (s, g, t) => `<button data-n="${i},${k},${s}" aria-label="${t}">${glyph(g)}</button>`; return `<div data-tip="${id}">${this.ui.icon(id)}<span><b>${ITEMS[id].name}</b>${k === 1 && !heap(id) ? '<i>sold one by one</i>' : `<u>${b(-1, 'eksi', 'Less')}<em>${n}</em>${b(1, 'arti', 'More')}</u>`}</span></div>`; }
  tiles(l, k) { return `<div class="tiles">${l.map((id) => `<button data-${k}="${id}" data-tip="${id}">${this.ui.icon(id)}<span>${ITEMS[id].name}</span></button>`).join('')}</div>`; }
  draw() { if (!this.D) return; const D = this.D, e = this.$('.deals'), top = e.scrollTop, me = this.mine; this.$('h2').textContent = me && (!D.nid || D.own === this.G.net.uid) ? 'Your shop' : D.by ? `${D.by}'s shop` : 'Shop'; this.$('.job').textContent = D.sold ? `${D.sold} sales so far` : 'No sales yet'; e.innerHTML = !me ? this.stock() : this.pick ? this.choose() : this.desk(); e.scrollTop = this.pick ? 0 : top; }
  stock() { // for customers
    const D = this.D, S = this.G.net.shop, I = this.G.inv; if (!D.deal.length) return '<p class="note">Nothing is for sale in this shop yet.</p>';
    return D.deal.map((d, i) => { const w = S.why(D, d), s = S.first(D, d[0]), m = ITEMS[d[0]].dur; return `<div class="deal ${w ? 'no' : ''} ${S.left(D, d) < 1 ? 'out' : ''}">${this.side(d[2], d[3], `You have ${I.count(d[2])}`)}${glyph('takasok')}${this.side(d[0], d[1], m && s ? `Condition ${Math.ceil((s.hp / m) * 100)}%` : `${D.box.count(d[0])} in the shop`)}<button data-b="${i}" ${w || this.wait ? 'disabled' : ''}>${w || 'Buy'}</button></div>`; }).join('') + `<p class="note">You give what is on the left and get what is on the right.${this.ui.pad ? '' : ' Click with Shift to buy five times at once.'}</p>`;
  }
  desk() { // for whoever keeps it
    const D = this.D, I = this.G.inv, S = this.G.net.shop, T = S.takings(D, this.l), now = S.now(), got = {}; for (const s of T) got[s.id] = (got[s.id] || 0) + s.n;
    return (this.l.length ? '<h4>What you sell, and what you want for it</h4>' : '') + this.l.map((d, i) => { const a = I.count(d[0]), n = D.box.count(d[0]); return `<div class="deal keep ${n < d[1] ? 'out' : ''}">${this.step(i, 1, d[0], d[1])}${glyph('takasok')}${this.step(i, 3, d[2], d[3])}<p><span class="${n < d[1] ? 'low' : ''}">${n < d[1] ? 'None left in the shop' : `${n} in the shop`}</span><button data-a="koy" data-v="${d[0]}" class="${a && n < d[1] ? 'pri' : ''}" ${a ? '' : 'disabled'}>${a ? `Put in what you carry (${a})` : 'None in your bag'}</button><button data-a="sil" data-v="${i}">Remove</button></p></div>`; }).join('')
      + `<div class="acts">${this.l.length < MANY ? `<button data-a="yeni" class="${this.l.length ? '' : 'pri'}">${this.l.length ? 'Sell something else' : 'Choose goods'}</button>` : ''}<button data-a="ac">Open its box</button></div>`
      + `<h4>What you earned</h4>${T.length ? `<div class="got">${Object.keys(got).map((id) => `<span data-tip="${id}">${this.ui.icon(id)}<b>${got[id]}</b></span>`).join('')}<button data-a="kazanc" class="pri">Take all</button></div>` : '<p class="note">Nothing to collect right now.</p>'}`
      + (D.log.length ? `<h4>Latest sales</h4>${D.log.map((q) => `<p class="sale"><b>${esc(q[0] || 'Somebody')}</b> bought ${num(q[2], q[1])} for ${num(q[4], q[3])}<i>${ago(Math.max(0, now - (q[5] || now)))}</i></p>`).join('')}` : '');
  }
  choose() { // first the goods, then the price
    const D = this.D, I = this.G.inv, own = [...new Set([...I.belt.s, ...I.bag.s, ...D.box.s].filter(Boolean).map((s) => s.id))], id = this.pick.id;
    return `<h4>${id ? `What do you want for ${ITEMS[id].name}?` : 'What do you want to sell?'}</h4>${id ? this.tiles(PAY.filter((x) => x !== id), 'para') : own.length ? this.tiles(own, 'mal') : '<p class="note">Your bag is empty. Find something to sell first.</p>'}<div class="acts"><button data-a="vazgec">Cancel</button></div>`;
  }
  update(dt) {
    const D = this.D, P = this.G.player.pos; if (!D) return; if (this.go && !this.G.net.asked) { this.go = false; this.ui.openBox(D.box); return; } if (!this.G.deploy.list.has(D) || Math.hypot(D.x - P[0], D.z - P[2]) > 5) { this.ui.close(); return; } if (this.t > 0 && (this.t -= dt) <= 0) this.save(); const v = `${this.G.inv.ver},${D.ver},${this.mine}`; if (v === this.v) return; this.v = v; if (!(this.t > 0)) this.l = copy(D.want || D.deal); this.draw();
  }
}
