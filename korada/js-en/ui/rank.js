// Who has come furthest on the island (key L): the best twenty, and one's own line below them if one is not among them; above them the work that everybody does together (net/job.js).
import { glyph } from './glyphs.js';
import { JOBS } from '../net/job.js';
import { el, esc } from './hud.js';

const HEAD = ['Points', 'Ashmen', 'Hunt', 'Players', 'Bases', 'Airship', 'Places', 'Days', 'Jobs'];
export class RankSheet {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.key = ''; const r = (this.root = el(`<section class="team rank" aria-label="Ranking"><button class="x" data-a="kapat" aria-label="Close">${glyph('kapat')}</button><h2>Ranking</h2><div class="job" hidden><h3>The island's job</h3><b></b><i></i><span class="bar"><u></u></span><p></p></div><p class="word on" role="status"></p><ol></ol><p class="note">Points: Ashman 2, animal 1, player 5, base 15, airship 25, each place you find 3, each day without dying 5, each island job you help with 10. Beating a teammate does not count. The name of the leader is shown in gold.</p></section>`));
    r.addEventListener('contextmenu', (e) => e.preventDefault()); r.addEventListener('click', (e) => { if (e.target.closest('button')) ui.close(); });
  }
  open() { this.key = ''; this.G.net.rank.askT = 0; }
  work() { // how far it is, what one has done of it oneself, and how long there is still time
    const J = this.G.net.job, w = J.w, d = this.root.querySelector('.job'); d.hidden = !(this.G.net.ready && w); if (d.hidden) return; const m = Math.max(1, Math.ceil((J.till - this.G.net.link.now()) / 60000)); d.querySelector('b').textContent = JOBS[w.k][0]; d.querySelector('i').textContent = `${w.n} / ${w.g}`; d.querySelector('u').style.transform = `scaleX(${Math.min(1, w.n / w.g)})`;
    d.querySelector('p').textContent = (w.f ? `Done. The next job starts in ${m} min.` : `Everybody works on it together. Your share: ${w.m}. When it is done, everybody with a share of at least ${w.h} gets a reward and 10 points. ${m} min left.`) + (w.b ? ` Most done by: ${w.b[0]} (${w.b[1]})` : '');
  }
  row(l, i) { const N = this.G.net; return `<li class="${[l[1] === N.uid ? 'me' : N.team.has(l[1]) ? 'mate' : '', i === 1 ? 'first' : '', l[2] ? 'on' : ''].filter(Boolean).join(' ')}"><i>${i}</i><b>${esc(l[0])}</b>${HEAD.map((t, k) => l[3 + k] | 0).map((v, k) => `<span class="${k ? '' : 'sum'}">${v | 0}</span>`).join('')}</li>`; }
  draw() {
    this.work(); const N = this.G.net, R = N.rank, on = N.ready, w = this.root.querySelector('.word'), o = this.root.querySelector('ol'); this.root.classList.toggle('off', !on); if (!on) { w.textContent = 'The ranking needs online play.'; o.innerHTML = ''; return; }
    w.textContent = !R.ver ? 'The list is on its way' : R.place ? `Your place is ${R.place} of ${R.all}` : R.all ? 'No points yet. Beat Ashmen, hunt, find new places.' : 'Nobody is on the list yet. Take the first point.';
    o.innerHTML = R.l.length ? `<li class="head"><i></i><b></b>${HEAD.map((t, k) => `<span class="${k ? '' : 'sum'}">${t}</span>`).join('')}</li>` + R.l.map((l, i) => this.row(l, i + 1)).join('') + (R.place > R.l.length && R.me ? this.row(R.me, R.place) : '') : '';
  }
  update(dt) { const N = this.G.net; if (N.ready) N.rank.ask(dt); const k = `${N.ready},${N.rank.ver},${N.team.ver},${N.job.ver}`; if (k !== this.key) { this.key = k; this.draw(); } }
}
