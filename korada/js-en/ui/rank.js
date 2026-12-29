// Who has come furthest on the island (key L): the best twenty, and one's own line below them if one is not among them.
import { glyph } from './glyphs.js';
import { el, esc } from './hud.js';

const HEAD = ['Points', 'Ashmen', 'Hunt', 'Players', 'Bases', 'Airship', 'Places', 'Days'];
export class RankSheet {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.key = ''; const r = (this.root = el(`<section class="team rank" aria-label="Ranking"><button class="x" data-a="kapat" aria-label="Close">${glyph('kapat')}</button><h2>Ranking</h2><p class="word on" role="status"></p><ol></ol><p class="note">Points: Ashmen 2, hunt 1, player 5, base 15, airship 25, every place you find 3, every day without dying 5. Beating a teammate does not count. The name of the first one shines golden.</p></section>`));
    r.addEventListener('contextmenu', (e) => e.preventDefault()); r.addEventListener('click', (e) => { if (e.target.closest('button')) ui.close(); });
  }
  open() { this.key = ''; this.G.net.rank.askT = 0; }
  row(l, i) { const N = this.G.net; return `<li class="${[l[1] === N.uid ? 'me' : N.team.has(l[1]) ? 'mate' : '', i === 1 ? 'first' : '', l[2] ? 'on' : ''].filter(Boolean).join(' ')}"><i>${i}</i><b>${esc(l[0])}</b>${l.slice(3, 11).map((v, k) => `<span class="${k ? '' : 'sum'}">${v | 0}</span>`).join('')}</li>`; }
  draw() {
    const N = this.G.net, R = N.rank, on = N.ready, w = this.root.querySelector('.word'), o = this.root.querySelector('ol'); this.root.classList.toggle('off', !on); if (!on) { w.textContent = 'The ranking needs online play.'; o.innerHTML = ''; return; }
    w.textContent = !R.ver ? 'The list is on its way' : R.place ? `Your place is ${R.place} of ${R.all}` : R.all ? 'No points yet. Beat Ashmen, hunt, find new places.' : 'Nobody is on the list yet. Take the first point.';
    o.innerHTML = R.l.length ? `<li class="head"><i></i><b></b>${HEAD.map((t, k) => `<span class="${k ? '' : 'sum'}">${t}</span>`).join('')}</li>` + R.l.map((l, i) => this.row(l, i + 1)).join('') + (R.place > R.l.length && R.me ? this.row(R.me, R.place) : '') : '';
  }
  update(dt) { const N = this.G.net; if (N.ready) N.rank.ask(dt); const k = `${N.ready},${N.rank.ver},${N.team.ver}`; if (k !== this.key) { this.key = k; this.draw(); } }
}
