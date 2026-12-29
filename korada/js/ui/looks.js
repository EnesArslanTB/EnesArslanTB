// The page where a castaway gets their colours: the figure on one side, to be turned with the mouse or a finger, the colours on the other.
import { DYES } from '../gfx/materials.js';
import { choose, dice, pickOf, withPick } from '../game/looks.js';
import { hesap } from '../net/giris.js';
import { glyph } from './glyphs.js';
import { el } from './hud.js';

export class LookSheet {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; const r = this.root = el(`<section class="looks" aria-label="Görünüm"><button class="x" data-a="kapat" aria-label="Kapat">${glyph('kapat')}</button><div class="glass"></div><div class="dyes"><h2>Görünüm</h2><p>Adadaki herkes seni böyle görür. Çevirmek için karakteri sürükle.</p><div class="rows"></div><div class="acts"><button class="pri" data-a="kapat">Tamam</button><button data-a="zar">Rastgele</button><button data-a="bas">Baştaki hali</button></div></div></section>`);
    this.glass = r.querySelector('.glass'); r.addEventListener('contextmenu', (e) => e.preventDefault());
    r.addEventListener('click', (e) => { const b = e.target.closest('button'), S = this.G.settings; if (!b) return; if (b.dataset.k) this.set(withPick(S.gor | 0, +b.dataset.k, +b.dataset.i)); else switch (b.dataset.a) { case 'kapat': ui.close(); break; case 'zar': this.set(dice(S.gor | 0)); break; case 'bas': this.set(0); break; default: } });
  }
  set(q) { this.G.audio.play('giy', null, 0.4); choose(this.G, q, (this.G.net.live ? this.G.net.name : hesap()?.ad) || ''); this.draw(); }
  draw() { const q = this.G.settings.gor | 0; this.root.querySelector('.rows').innerHTML = DYES.map(([, t, l], k) => `<div class="row" role="group" aria-label="${t}"><b>${t}</b>${l.map((c, i) => `<button data-k="${k}" data-i="${i}" class="${pickOf(q, k) === i ? 'on' : ''}" style="background:#${c}" aria-label="${t} ${i + 1}" aria-pressed="${pickOf(q, k) === i}"></button>`).join('')}</div>`).join(''); }
}
