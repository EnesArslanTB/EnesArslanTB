// Who has come furthest on the island (key L): the best twenty, and one's own line below them if one is not among them; above them the work that everybody does together (net/job.js).
import { glyph } from './glyphs.js';
import { JOBS } from '../net/job.js';
import { el, esc } from './hud.js';

const HEAD = ['Puan', 'Külcü', 'Av', 'Oyuncu', 'Üs', 'Zeplin', 'Keşif', 'Gün', 'Ada işi'];
export class RankSheet {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.key = ''; const r = (this.root = el(`<section class="team rank" aria-label="Sıralama"><button class="x" data-a="kapat" aria-label="Kapat">${glyph('kapat')}</button><h2>Sıralama</h2><div class="job" hidden><h3>Adanın işi</h3><b></b><i></i><span class="bar"><u></u></span><p></p></div><p class="word on" role="status"></p><ol></ol><p class="note">Puan: Külcü 2, av 1, oyuncu 5, üs 15, zeplin 25, bulduğun her yer 3, ölmeden geçen her gün 5, yardım ettiğin her ada işi 10. Takım arkadaşını yenmek sayılmaz. Birincinin adı altın renkte görünür.</p></section>`));
    r.addEventListener('contextmenu', (e) => e.preventDefault()); r.addEventListener('click', (e) => { if (e.target.closest('button')) ui.close(); });
  }
  open() { this.key = ''; this.G.net.rank.askT = 0; }
  work() { // how far it is, what one has done of it oneself, and how long there is still time
    const J = this.G.net.job, w = J.w, d = this.root.querySelector('.job'); d.hidden = !(this.G.net.ready && w); if (d.hidden) return; const m = Math.max(1, Math.ceil((J.till - this.G.net.link.now()) / 60000)); d.querySelector('b').textContent = JOBS[w.k][0]; d.querySelector('i').textContent = `${w.n} / ${w.g}`; d.querySelector('u').style.transform = `scaleX(${Math.min(1, w.n / w.g)})`;
    d.querySelector('p').textContent = (w.f ? `Bitti. Yeni iş ${m} dakika sonra başlar.` : `Herkes birlikte yapar. Senin payın: ${w.m}. Bitince payı en az ${w.h} olan herkes ödül ve 10 puan alır. ${m} dakika kaldı.`) + (w.b ? ` En çok yapan: ${w.b[0]} (${w.b[1]})` : '');
  }
  row(l, i) { const N = this.G.net; return `<li class="${[l[1] === N.uid ? 'me' : N.team.has(l[1]) ? 'mate' : '', i === 1 ? 'first' : '', l[2] ? 'on' : ''].filter(Boolean).join(' ')}"><i>${i}</i><b>${esc(l[0])}</b>${HEAD.map((t, k) => l[3 + k] | 0).map((v, k) => `<span class="${k ? '' : 'sum'}">${v | 0}</span>`).join('')}</li>`; }
  draw() {
    this.work(); const N = this.G.net, R = N.rank, on = N.ready, w = this.root.querySelector('.word'), o = this.root.querySelector('ol'); this.root.classList.toggle('off', !on); if (!on) { w.textContent = 'Sıralama için online oynaman gerekir.'; o.innerHTML = ''; return; }
    w.textContent = !R.ver ? 'Liste geliyor' : R.place ? `${R.all} kişi içinde ${R.place}. sıradasın` : R.all ? 'Henüz puanın yok. Külcü yen, avlan, yeni yerler bul.' : 'Listede henüz kimse yok. İlk puanı sen al.';
    o.innerHTML = R.l.length ? `<li class="head"><i></i><b></b>${HEAD.map((t, k) => `<span class="${k ? '' : 'sum'}">${t}</span>`).join('')}</li>` + R.l.map((l, i) => this.row(l, i + 1)).join('') + (R.place > R.l.length && R.me ? this.row(R.me, R.place) : '') : '';
  }
  update(dt) { const N = this.G.net; if (N.ready) N.rank.ask(dt); const k = `${N.ready},${N.rank.ver},${N.team.ver},${N.job.ver}`; if (k !== this.key) { this.key = k; this.draw(); } }
}
