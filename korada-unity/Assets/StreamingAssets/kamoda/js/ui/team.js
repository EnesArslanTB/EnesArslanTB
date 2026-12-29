// What one sees of the team: the window where people are looked for by name and asked to join, the invitation that comes up while playing, and the short list of who is how far away.
import { glyph } from './glyphs.js';
import { el, esc } from './hud.js';
import { FULL } from '../net/team.js';
import { LIES, LIFT } from '../net/rescue.js';
import { clamp } from '../core/util.js';

const metres = (d) => (d < 0 ? '' : d > 950 ? `${(d / 1000).toFixed(1)} km` : `${Math.round(d / 5) * 5} m`);

export class TeamSheet {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.sure = false; this.ban = 0; this.shown = {}; this.sayT = 0; this.secT = 0;
    const r = this.root = el(`<section class="team" aria-label="Takım"><button class="x" data-a="kapat" aria-label="Kapat">${glyph('kapat')}</button><h2></h2><p class="word" role="status"></p><div class="cols"><div class="mine"><h3></h3><ul class="us"></ul><form class="kur"><label><span>Takımına ad ver, istersen boş bırak</span><input name="takim" maxlength="16" autocomplete="off" spellcheck="false" enterkeyhint="done"></label><button type="submit">Takım kur</button></form><div class="acts"></div></div><div class="find"><h3>Adadaki oyuncular</h3><form class="ara"><label><span>Arkadaşının adını yaz</span><input name="oyuncu" maxlength="16" autocomplete="off" spellcheck="false" enterkeyhint="search"></label><button type="submit">Ara</button></form><ul class="hits"></ul></div></div><p class="note">Takımdakiler birbirine zarar veremez. Birbirinizin adını uzaktan, yerini ve işaretlerini haritada görür, aynı evi birlikte kurarsınız. Yaralanan arkadaşını yanına gidip yerden kaldırabilirsin.</p></section>`);
    this.$ = (s) => r.querySelector(s); this.q = this.$('[name=oyuncu]'); r.addEventListener('contextmenu', (e) => e.preventDefault()); r.addEventListener('click', (e) => { const b = e.target.closest('button'); if (b && b.dataset.a) this.click(b.dataset.a, b.dataset.v); });
    r.addEventListener('submit', (e) => { e.preventDefault(); if (e.target.className === 'kur') { this.G.net.team.found(e.target.takim.value); e.target.takim.value = ''; } else this.look(true); }); this.q.addEventListener('input', () => { this.word('', false); this.look(false); });
    r.addEventListener('keydown', (e) => { if (e.code !== 'Escape' || e.target.tagName !== 'INPUT') return; e.preventDefault(); this.G.input.k.Escape = true; /* the mouse comes back when the key comes up */ ui.escT = performance.now(); e.target.blur(); ui.close(); });
  }
  open() { const N = this.G.net; this.sure = false; this.ban = 0; this.shown = {}; this.q.value = ''; this.word(N.visit.may && N.team.mates().length ? 'Adada yenisin: bir kez takım arkadaşının yanına gidebilirsin.' : '', false); if (!this.ui.pad) setTimeout(() => { if (this.ui.panel === this && this.G.net.ready) this.q.focus(); }, 90); }
  word(t, bad) { const w = this.$('.word'); w.textContent = t; w.classList.toggle('no', !!bad); w.classList.toggle('on', !!t); }
  say(t, bad) { if (this.ui.panel === this) this.word(t, bad); else this.ui.toast(t, bad ? 'no' : 'task'); } // in the window while it is open, otherwise over the game
  put(k, s) { if (this.shown[k] === s) return; this.shown[k] = s; this.$(k).innerHTML = s; } // only what has changed is drawn anew, so that no click gets lost
  draw() {
    const G = this.G, N = G.net, T = N.team, t = T.t, on = N.ready, me = N.uid; this.root.classList.toggle('off', !on); this.put('h2', on && t?.ad ? esc(t.ad) : 'Takım'); if (!on) { this.$('.cols').hidden = true; this.word('Takım için online oynaman gerekir.', false); return; } this.$('.cols').hidden = false;
    this.put('.mine h3', t ? `Takımın<i>${t.l.length} / ${FULL}</i>` : 'Takımın'); this.$('.kur').hidden = !!t;
    this.put('.us', T.asks.map((a) => `<li class="ask"><b>${esc(a.by)}</b><span>${a.ad ? `seni ${esc(a.ad)} takımına çağırıyor` : 'seni takımına çağırıyor'}</span><button class="pri" data-a="evet" data-v="${a.id}">Kabul et</button><button data-a="hayir" data-v="${a.id}">Reddet</button></li>`).join('') + (t ? t.l.map(([u, n, pid], i) => `<li class="${pid ? 'on' : ''}"><b>${esc(n)}</b><span>${[u === me ? 'sen' : '', i ? '' : 'kurucu', pid || u === me ? '' : 'oyunda değil'].filter(Boolean).join(', ')}</span>${u !== me && pid ? `<i data-d="${pid}"></i>${N.visit.may ? `<button class="pri" data-a="git" data-v="${pid}">Yanına git</button>` : ''}` : ''}${T.leads && u !== me ? `<button data-a="at" data-v="${u}">Çıkar</button>` : ''}</li>`).join('') : T.asks.length ? '' : '<li class="none">Henüz takımın yok. Birini davet edince takım kendiliğinden kurulur.</li>'));
    this.put('.acts', t ? `<button data-a="cik" class="${this.sure ? 'warn' : ''}">${this.sure ? 'Emin misin? Evet, ayrıl' : 'Takımdan ayrıl'}</button>` : ''); this.look(false); this.dists();
  }
  look(asked) { // who is on the island by that name
    const T = this.G.net.team, s = this.q.value.trim(), l = T.find(s), none = !l.length; this.put('.hits', none ? `<li class="none ${s ? 'no' : ''}">${s ? 'Böyle bir oyuncu bulunamadı' : 'Şu an adada senden başka kimse yok.'}</li>` : l.slice(0, 40).map((O) => `<li class="on${this.G.net.owner.on ? ' own' : ''}"><b>${esc(O.name)}</b>${T.has(O.uid) ? '<span>takımında</span>' : T.sent.has(O.pid) ? '<span>davet edildi, cevabı bekleniyor</span>' : `<button class="pri" data-a="davet" data-v="${O.pid}">Davet et</button>`}<button class="mute" data-a="sus" data-v="${O.uid}">${this.ui.chat.deaf.has(O.uid) ? 'Sesini aç' : 'Sustur'}</button>${this.G.net.owner.on ? `<button class="mute" data-a="kov" data-v="${O.pid}">Oyundan at</button><button class="mute ${this.ban === O.pid ? 'warn' : ''}" data-a="yasak" data-v="${O.pid}">${this.ban === O.pid ? 'Emin misin?' : 'Yasakla'}</button>` : ''}</li>`).join('')); if (!asked) return; this.G.audio.play(none ? 'olmaz' : 'tik', null, 0.5); if (!none) this.$('.hits .pri')?.focus(); // the same key once more sends the invitation
  }
  dists() { const l = this.G.net.team.mates(); for (const e of this.root.querySelectorAll('[data-d]')) { const m = l.find((q) => q.pid === +e.dataset.d); e.textContent = m ? metres(m.d) : ''; } }
  click(a, v) {
    const T = this.G.net.team; if (a === 'kapat') { this.ui.close(); return; } this.G.audio.play('tik', null, 0.4); if (a !== 'cik') this.sure = false; if (a !== 'yasak') this.ban = 0; if (a === 'davet') T.ask(+v); else if (a === 'sus') this.ui.chat.mute(v); else if (a === 'git') { this.G.net.visit.go(+v); return; } else if (a === 'at') T.drop(v); else if (a === 'kov') this.G.net.owner.off(+v); else if (a === 'yasak') { if (this.ban === +v) { this.ban = 0; this.G.net.owner.ban(+v); } else this.ban = +v; } else if (a === 'evet' || a === 'hayir') { const q = T.asks.find((x) => x.id === v); if (q) T.answer(q, a === 'evet'); } else if (a === 'cik') { if (this.sure) { this.sure = false; T.leave(); } else this.sure = true; } this.draw();
  }
  update(dt) { const N = this.G.net, k = `${N.team.ver},${N.others.l.size},${N.ready},${N.owner.on},${N.visit.may}`; if (k !== this.key) { this.key = k; this.draw(); } if ((this.secT -= dt) < 0) { this.secT = 0.5; this.dists(); } }
}

export class Crew { // while playing: an invitation that has come, with its two keys, and where the others of the team are
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.a = null; this.t = 0; this.last = ''; this.list = el('<div id="crew" aria-hidden="true"></div>'); ui.hud.root.append(this.list);
    this.box = el('<div id="ask" role="alertdialog" aria-label="Takım daveti" hidden><b></b><p></p><div><button class="pri" data-a="evet"><kbd>Y</kbd>Kabul et</button><button data-a="hayir"><kbd>N</kbd>Reddet</button></div><i><u></u></i></div>'); ui.root.append(this.box); this.box.addEventListener('click', (e) => { const b = e.target.closest('button'); if (b) this.done(b.dataset.a === 'evet'); });
  }
  done(yes) { const a = this.a; if (!a) return; this.G.audio.play('tik', null, 0.5); this.G.net.team.answer(a, yes); this.show(); }
  key(h) { if (!this.a) return; const y = h.has('KeyY'), n = h.has('KeyN'); if (!y && !n) return; h.delete('KeyY'); h.delete('KeyN'); this.done(y); }
  show() { // the oldest one first
    const T = this.G.net.team, a = (this.G.net.ready && T.asks[0]) || null; if (a === this.a) return; this.a = a; this.box.hidden = !a; if (!a) return; this.box.querySelector('b').textContent = a.by; this.box.querySelector('p').textContent = a.ad ? `seni ${a.ad} takımına çağırıyor` : 'seni takımına çağırıyor';
  }
  update(dt) {
    const T = this.G.net.team; T.update(); this.show(); if (this.a) this.box.querySelector('u').style.transform = `scaleX(${clamp((this.a.end - performance.now()) / this.a.all).toFixed(3)})`; if ((this.t -= dt) > 0) return; this.t = 0.5; const s = this.G.net.ready ? T.mates().map((m) => `<p class="${m.down ? 'down' : ''}">${esc(m.n)}<i>${m.down ? 'yaralı ' : ''}${metres(m.d)}</i></p>`).join('') : ''; if (s !== this.last) { this.last = s; this.list.innerHTML = s ? '<h3>Takımın</h3>' + s : ''; }
  }
}

export class Fallen { // our player lies on the ground and waits for somebody of the team, or gets one of them up
  constructor(ui) { this.ui = ui; this.G = ui.G; this.last = ''; this.box = el('<div id="down" role="status" hidden><b></b><i><u></u></i><p></p><span></span></div>'); ui.hud.root.append(this.box); this.$ = (s) => this.box.querySelector(s); }
  update() {
    const G = this.G, P = G.player, d = P.dead ? null : P.down, z = P.dead || d || !P.bed ? null : G.net.sleep, a = d || z ? null : G.net.rescue.at, on = !!(d || z || a); if (this.box.hidden === on) { this.box.hidden = !on; this.last = ''; } if (!on) return; this.$('u').style.transform = `scaleX(${clamp(d ? d.t / LIES : z ? z.n / Math.max(1, z.of) : a.t / LIFT).toFixed(3)})`;
    const t = d ? ['Yaralandın', d.by ? `${d.by} seni kaldırıyor` : d.h ? `En yakın arkadaşın ${d.h.n}, ${metres(d.h.d)}` : 'Yakında seni kaldıracak kimse yok', d.let > 0 ? 'Vazgeçiyorsun' : this.ui.pad ? 'Vazgeçmek için Zıpla düğmesini basılı tut' : 'Vazgeçmek için Boşluk tuşunu basılı tut'] : z ? ['Uyuyorsun', z.of < 0 ? 'Gözlerin kapanıyor' : z.of ? `Yatan ${z.n}, sabah için gereken ${z.of}` : 'Adada oyunu yenilenmemiş biri var, sabahı beklemek gerek', this.ui.pad ? 'Kalkmak için Zıpla düğmesine bas' : 'Kalkmak için Boşluk tuşuna bas'] : [a.O.name, 'Kaldırıyorsun, yanından ayrılma', '']; const k = t.join('|'); if (k === this.last) return; this.last = k; this.box.className = d ? '' : 'lift'; this.$('b').textContent = t[0]; this.$('p').textContent = t[1]; this.$('span').textContent = t[2];
  }
}
