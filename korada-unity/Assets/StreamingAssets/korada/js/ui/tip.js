// What a thing is for: the card beside the pointer, and the same words for the inventory, the workshop and the guide.
import { ITEMS, RECIPES, recipeOf } from '../game/items.js';
import { VITALS, words } from '../game/notes.js';
import { glyph } from './glyphs.js';
import { el } from './hud.js';

const BENCH = ['Elde üretilir', 'Tezgâhın yanında üretilir', 'Demirci tezgâhının yanında üretilir'], USES = {}, MORE = { odun: ['bütün yapı parçaları'], tas: ['taş duvarlar'], demir: ['demir duvarlar', 'kamyon tamiri'], disli: ['kamyon tamiri'], boru: ['kamyon tamiri'], yag: ['kamyon tamiri'] };
const low = (id) => ITEMS[id].name.toLocaleLowerCase('tr'); for (const r of RECIPES) for (const c in r.cost) (USES[c] ||= []).push(r.id);
export const price = (r) => Object.entries(r.cost).map(([c, n]) => `${n} ${low(c)}`).join(', ');
export function uses(id, max = 7) { // everything it goes into, the longest lists cut short
  const l = [...(MORE[id] || []), ...(USES[id] || []).map(low)]; if (!l.length) return ''; const n = l.length - max; return n > 1 ? `${l.slice(0, max).join(', ')} ve ${n} eşya daha` : l.join(', ');
}
export function numbers(id, s) { // [word, figure]
  const d = ITEMS[id], st = []; if (d.dmg && d.held !== 'throw') st.push(['Hasar', `${d.dmg}${d.pellets ? ' × ' + d.pellets : ''}`]); if (d.dmg && d.held === 'throw') st.push(['Patlama', `${d.dmg}`]); if (d.wood) st.push(['Ağaçta', '×' + d.wood]); if (d.stone) st.push(['Kayada', '×' + d.stone]); if (d.mag > 1) st.push(['Şarjör', `${d.mag}`]); if (d.armor) st.push(['Zırh', '%' + Math.round(d.armor * 100)]); if (d.warm) st.push(['Sıcaklık', `+${d.warm}°`]); if (d.filter) st.push(['Gaz', 'geçirmez']); if (d.heat) st.push(['Lav ısısı', 'dayanır']); if (d.eat) { const [f, w, h] = d.eat; if (f) st.push(['Tokluk', '+' + f]); if (w) st.push(['Su', (w > 0 ? '+' : '') + w]); if (h) st.push(['Can', (h > 0 ? '+' : '') + h]); } if (d.heal) st.push(['Can', '+' + (d.heal + (d.regen || 0))]); if (d.fuel) st.push(['Yanar', d.fuel + ' sn']); if (s && s.hp !== undefined) st.push(['Sağlamlık', '%' + Math.ceil((s.hp / d.dur) * 100)]); if (s && s.w !== undefined) st.push(['Su', `${s.w} / 100`]); return st;
}
export const table = (st) => (st.length ? `<dl class="st">${st.map(([k, v]) => `<div><dt>${k}</dt><dd>${v}</dd></div>`).join('')}</dl>` : '');
export function card(ui, id, s, o = {}) { // o.more: further figures, o.max: how many uses are named, o.brief: without what it goes into and where it comes from
  const d = ITEMS[id], r = recipeOf[id], u = uses(id, o.max), st = numbers(id, s).concat(o.more || []); return `<div class="ih">${ui.icon(id)}<div><h3>${d.name}${s && s.n > 1 ? ` <i>×${s.n}</i>` : ''}</h3><p>${words(d.d, ui.pad)}</p></div></div>${d.u ? `<p class="nt"><b>Kullanımı</b> ${words(d.u, ui.pad)}</p>` : ''}${table(st)}${u && !o.brief ? `<p class="nt"><b>Gerektiği yerler</b> ${u}</p>` : ''}${r && !o.made ? `<p class="nt"><b>${BENCH[r.bench]}</b> ${price(r)}${r.n > 1 ? `, ${r.n} tane çıkar` : ''}</p>` : ''}${d.w && !o.brief ? `<p class="nt"><b>Nereden</b> ${words(d.w, ui.pad)}</p>` : ''}`;
}
export class Tip {
  constructor(ui) { this.ui = ui; this.id = ''; this.e = el('<div id="tip" hidden></div>'); ui.root.append(this.e); ui.veil.addEventListener('pointermove', (e) => this.move(e)); ui.veil.addEventListener('pointerdown', () => this.hide()); }
  hide() { if (this.id) { this.id = ''; this.e.hidden = true; } }
  move(e) { // data-tip names an item, or with @ one of the figures beside the player
    const ui = this.ui, q = ui.pad || ui.roll.dragging ? null : e.target.closest?.('[data-tip]'), id = q ? q.dataset.tip : ''; if (!id) { this.hide(); return; } if (id !== this.id || q !== this.q) { this.id = id; this.q = q; const a = ui.roll.at(q), s = a?.B?.s[a.i], v = id[0] === '@' ? id.slice(1) : ''; this.e.innerHTML = v ? `<div class="ih">${glyph(v)}<div><h3>${VITALS[v][0]}</h3><p>${VITALS[v][1]}</p></div></div>` : card(ui, id, s && s.id === id ? s : null); this.e.hidden = false; this.w = this.e.offsetWidth; this.h = this.e.offsetHeight; }
    let x = e.clientX + 22, y = e.clientY + 14; if (x + this.w > innerWidth - 8) x = Math.max(8, e.clientX - this.w - 16); if (y + this.h > innerHeight - 8) y = Math.max(8, innerHeight - 8 - this.h); this.e.style.transform = `translate(${Math.round(x)}px,${Math.round(y)}px)`;
  }
}
