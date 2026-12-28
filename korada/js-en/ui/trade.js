// The barter sheet: the trader stays in sight on the left, what is on offer hangs on the right. Things for things, no coins.
import { glyph } from './glyphs.js';
import { ITEMS } from '../game/items.js';
import { TRADERS } from '../game/camp.js';
import { el } from './hud.js';

const GROUPS = [['Most wanted today', (q) => q.wish], ['Today only', (q) => q.rare], ['On offer', (q) => !q.wish && !q.rare && q.get !== 'kor'], ['Bought for ember stones', (q) => !q.wish && !q.rare && q.get === 'kor']];
export class Trade {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.p = null; const r = this.root = el(`<section class="trade" aria-label="Trade"><header><h2></h2><p class="job"></p><p class="purse"></p><button class="x" data-a="kapat" aria-label="Close">${glyph('kapat')}</button></header><p class="says" aria-live="polite"></p><div class="deals"></div></section>`); this.$ = (s) => r.querySelector(s);
    r.addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; if (b.dataset.a) { ui.close(); return; } const q = this.list.find((x) => x.id === b.dataset.d); if (!q) return; const C = this.G.camp; let n = 0; do { const w = C.offers(this.p.k).find((x) => x.id === q.id); if (!w || !C.trade(w)) break; n++; } while (e.shiftKey && n < 5); if (n) { this.say(q.get === 'haber' && C.heard ? 'I marked it on your map. Don\'t go alone.' : C.bye(this.p.k)); this.draw(); } else this.G.audio.play('olmaz', null, 0.4); });
  }
  open(p) { this.p = p; this.v = -1; const T = TRADERS[p.k]; this.$('h2').textContent = T.name; this.$('.job').textContent = T.job; this.say(this.G.camp.greet(p.k)); this.$('.deals').scrollTop = 0; }
  say(t) { const e = this.$('.says'); e.textContent = t; e.classList.remove('new'); void e.offsetWidth; e.classList.add('new'); }
  side(id, n, have) { if (id === 'haber') return `<div>${glyph('harita', 'big')}<span><b>News of a place</b><i>Marked on your map</i></span></div>`; return `<div data-tip="${id}">${this.ui.icon(id)}<span><b>${n > 1 || have !== undefined ? n + ' ' : ''}${ITEMS[id].name}</b>${have !== undefined ? `<i>You have ${have}</i>` : ''}</span></div>`; }
  draw() {
    if (!this.p) return; const G = this.G, C = G.camp, I = G.inv, L = this.list = C.offers(this.p.k); this.v = I.ver; this.$('.purse').innerHTML = `${this.ui.icon('kor')}<span>You have ${I.count('kor')} ember stones</span>`;
    const row = (q) => { const w = C.why(q); return `<div class="deal ${w ? 'no' : ''} ${q.left <= 0 ? 'out' : ''}">${this.side(q.give, q.a, I.count(q.give))}${glyph('takasok')}${this.side(q.get, q.b)}<button data-d="${q.id}" ${w ? 'disabled' : ''}>${w || 'Trade'}${!w && q.left > 1 ? `<i>${q.left} left</i>` : ''}</button></div>`; }, top = this.$('.deals').scrollTop; this.$('.deals').innerHTML = GROUPS.map(([t, f]) => { const l = L.filter(f); return l.length ? `<h4>${t}</h4>${l.map(row).join('')}` : ''; }).join('') + `<p class="note">New goods every morning.${this.ui.pad ? '' : ' Shift and click makes five trades at once.'}</p>`; this.$('.deals').scrollTop = top;
  }
  update() { const p = this.p, P = this.G.player.pos; if (this.v !== this.G.inv.ver) this.draw(); if (p && Math.hypot(p.pos[0] - P[0], p.pos[2] - P[2]) > 6.5) this.ui.close(); }
}
