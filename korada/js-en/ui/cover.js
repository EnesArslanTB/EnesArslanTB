// The first page: the living island behind the name of the game, seen by a camera that drifts from one view to the next, and the ways into the game.
import { el } from './hud.js';
import { clamp, lerp } from '../core/util.js';
import { host, lang } from '../core/host.js';
import { TOUCH } from '../core/settings.js';
import { SURUM } from '../net/adres.js';
import { NEWS } from './news.js';
import { durum, giris, hesap, neden, unut, varMi } from '../net/giris.js';

// where the camera stands at first and in the end, what it looks at (s: on a screen that stands upright), the hour, the width of the picture, and whether the lighthouse burns
const VIEWS = [
  { a: [-452, 19, 672], b: [-474, 24, 694], t: [-574, 31, 627], s: [-566, 33, 604], h: 18.93, fov: 46, lamp: 1 },
  { a: [8, 5.5, 598], b: [-12, 8, 604], t: [-87, 9, 567], s: [-62, 9, 552], h: 18.15, fov: 50, lamp: 0 },
  { a: [436, 84, 436], b: [404, 97, 410], t: [40, 128, 80], s: [40, 128, 80], h: 18.25, fov: 50, lamp: 0 },
  { a: [600, 11, 420], b: [576, 16, 432], t: [508, 9, 356], s: [520, 9, 350], h: 18.35, fov: 50, lamp: 0 },
  { a: [-624, 13, 662], b: [-604, 19, 678], t: [-560, 40, 556], s: [-560, 42, 600], h: 21.8, fov: 52, lamp: 1 },
];
const STAY = 17, DARK = 1.2, ASK = 45; // seconds in one place, for going dark before the next, and until one asks again who is playing

export class Cover {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.n = 0; this.t = 0; this.sure = false; this.gone = false; this.cut = false; this.busy = false; this.word = this.G.store.get('korada.soz') || ''; this.bad = !!this.word; this.G.store.del('korada.soz'); /* why the shared island was left */ const r = this.root = el('<section class="cover" aria-label="Main menu"><h1>Kamoda</h1><p></p><strong role="status" hidden></strong><div class="go"></div><small><b></b><button data-a="yenile" hidden>Renew now</button><button data-a="haber"></button></small></section>'); this.askT = 0; this.now = null; this.told(); const was = this.G.store.get('korada.surum'); if (was !== SURUM) { this.G.store.set('korada.surum', SURUM); if (!this.word && (was || hesap()) && NEWS[0][0] === SURUM) this.word = `The game has been renewed to version ${SURUM}. See what changed below, under what's new.`; }
    r.addEventListener('click', (e) => { const b = e.target.closest('button'); if (b && b.dataset.a) this.click(b.dataset.a); }); r.addEventListener('submit', (e) => { e.preventDefault(); this.sign(e.target); });
  }
  open() { this.sure = false; this.gone = false; } // ui.show() draws it afterwards, once: the word is told only once
  tell(t, bad) { const s = this.root.querySelector('strong'); s.hidden = !t; s.textContent = t || ''; s.className = bad ? 'no' : ''; }
  told() { // the version, how many are on the island, and whether there is a newer one
    const d = this.now, s = this.root.querySelector('small'); s.querySelector('b').textContent = d?.yeni ? (d.kendi ? `New version ${d.yeni} is ready.` : `Version ${d.yeni} is out. Play the same version as your friends.`) : d?.kisi ? `${d.kisi} on the island right now` : ''; s.querySelector('[data-a=yenile]').hidden = !(d?.yeni && d.kendi); s.querySelector('[data-a=haber]').textContent = `Version ${SURUM}, what's new`; s.classList.toggle('yeni', !!d?.yeni);
  }
  async ask() { this.askT = ASK; const d = await durum(); if (d) { this.now = d; this.miss = 0; this.told(); } else { this.miss = Math.min(ASK, (this.miss || 2) * 2); this.askT = Math.min(this.askT, this.miss); } } // no answer (the first question falls into the loading): again after 4, 8, 16 … seconds
  draw() {
    const G = this.G, R = this.root, me = varMi ? hesap() : null, go = R.querySelector('.go'), sign = varMi && !me; R.classList.toggle('sign', sign); this.tell(this.word || '', this.bad); this.word = ''; const rest = [['dil', 'Türkçe', '']]; if (host) rest.push(['cik', 'Quit', '']); const row = (l) => l.map((q) => (q ? `<button data-a="${q[0]}" class="${q[2]}">${q[1]}</button>` : '<i></i>')).join('');
    const k = G.landed ? { day: G.wx.day + 1, x: G.player.pos[0], z: G.player.pos[2] } : G.save.peek(), d = G.landed ? this.ui.was[0] + 1 : k ? k.day : 0, c = varMi ? '' : 'pri', solo = []; if (k) solo.push(['devam', `${varMi ? 'Continue offline' : 'Continue'}<span>Day ${d}, ${G.isl.region(k.x, k.z)}</span>`, c], ['yeni', this.sure ? 'Sure? Your old game is deleted' : varMi ? 'New game offline' : 'New game', this.sure ? 'warn' : '']); else solo.push(['yeni', varMi ? 'Play offline' : 'Play', c]); if (varMi && !this.cut && !G.landed) solo.length = 0; /* alone only when the shared island cannot be reached */
    if (sign) { R.querySelector('p').textContent = 'Type your name and password. If the name is new, your account is opened right away.'; go.innerHTML = '<form><label><span>Name</span><input name="ad" maxlength="16" autocomplete="username" spellcheck="false" enterkeyhint="next"></label><label><span>Password</span><input name="sifre" type="password" maxlength="64" autocomplete="current-password" enterkeyhint="go"></label><button type="submit" class="pri">Sign in</button></form>' + row([null, ['goz', 'Show password', ''], ...solo, ...rest]); return; }
    const l = me ? [['online', 'Play', 'pri'], ...solo, null] : solo; l.push(['gor', 'Looks', ''], ['ayar', 'Settings', ''], ['tus', TOUCH ? 'Buttons and tips' : 'Controls and tips', ''], ['kim', 'Credits', '']); if (me) l.push(['hesap', 'Change account<span></span>', '']); l.push(...rest);
    R.querySelector('p').textContent = 'Survive a volcanic island, build your base, relight the dead lighthouse.'; go.innerHTML = row(l); if (me) go.querySelector('[data-a=hesap] span').textContent = me.ad;
  }
  async sign(f) { // name and password; the island is asked at once, so that a mistake shows here and not later
    if (this.busy) return; this.busy = true; this.tell('Checking'); const r = await giris(f.ad.value, f.sifre.value); this.busy = false; if (!r.ok) { if (r.neden === 'ulasma' && !this.cut) { const v = [f.ad.value, f.sifre.value]; this.cut = true; this.draw(); const n = this.root.querySelector('form'); n.ad.value = v[0]; n.sifre.value = v[1]; } this.tell(neden(r), true); this.G.audio.play('olmaz', null, 0.5); return; } this.word = r.yeni ? `Welcome ${r.ad}. Your account is open, do not forget your password.` : `Welcome ${r.ad}.`; this.bad = false; this.G.audio.play('gorev', null, 0.5); this.draw();
  }
  again(p) { this.gone = true; this.G.store.set('korada.basla', p); this.root.querySelector('p').textContent = 'Rebuilding the island.'; setTimeout(() => location.reload(), 520); } // the island is built anew: for another game than the one that is running
  async join() { // onto the shared island
    const G = this.G, ui = this.ui; if (this.gone) return; this.gone = true; if (G.landed) { G.save.now(); G.save.off = true; ui.fade(1, 0.5); this.again('online'); return; } this.tell('Connecting to the island'); const r = await G.net.join(); if (!r.ok) { this.gone = false; if (r.neden === 'sifre' || r.neden === 'anahtar') unut(); if (r.neden === 'ulasma') this.cut = true; this.word = neden(r); this.bad = true; this.draw(); return; } this.tell(''); ui.capture(); ui.fade(1, 0.5); setTimeout(() => ui.ashore(), 540);
  }
  click(a) {
    const G = this.G, ui = this.ui; if (this.gone || this.busy) return; G.audio.play('tik', null, 0.4); if (a === 'goz') { const i = this.root.querySelector('[name=sifre]'), on = i.type === 'password'; i.type = on ? 'text' : 'password'; this.root.querySelector('[data-a=goz]').textContent = on ? 'Hide password' : 'Show password'; return; } if (a === 'hesap') { unut(); this.draw(); return; } if (a === 'online') { this.join(); return; }
    if (a === 'gor') { ui.show(ui.looks); return; } if (a === 'ayar' || a === 'tus' || a === 'kim' || a === 'haber') { ui.show(ui.menus, a); return; } if (a === 'yenile') { this.gone = true; if (G.landed && !G.player.dead) G.save.now(); this.tell('The game closes and opens again with the new version'); setTimeout(() => host?.again(), 700); return; } if (a === 'dil') { G.store.set('korada.dil', lang === 'tr' ? 'en' : 'tr'); if (G.landed) G.save.now(); location.reload(); return; } if (a === 'cik') { if (G.landed && !G.player.dead) G.save.now(); host?.quit(); return; }
    if (a === 'yeni' && !this.sure && (G.landed || G.save.has())) { this.sure = true; this.draw(); return; } this.gone = true; ui.capture(); ui.fade(1, 0.5);
    if (a === 'yeni') { G.save.wipe(); if (G.landed) { G.save.off = true; this.again(1); return; } } setTimeout(() => ui.ashore(), 540);
  }
  start() { this.n = 0; this.view(); } // the camera begins with the first view
  view() { const G = this.G, v = VIEWS[this.n]; this.t = 0; this.dark = false; G.wx.day = 0; G.wx.hour = v.h; G.jump = true; G.pipe.first = true; G.events.beam.k = v.lamp; this.ui.fade(0, DARK * 1.5); }
  fly(cam, dt) {
    if ((this.askT -= dt) < 0) this.ask(); this.t += dt; if (!this.gone && !this.dark && this.t > STAY - DARK) { this.dark = true; this.ui.fade(1, DARK); } if (!this.gone && this.t > STAY) { this.n = (this.n + 1) % VIEWS.length; this.view(); }
    const G = this.G, v = VIEWS[this.n], k = clamp(this.t / STAY), up = cam.aspect < 1, w = up ? 1.25 : 1, e = up ? v.s : v.t; cam.position.set(lerp(v.a[0], v.b[0], k), lerp(v.a[1], v.b[1], k), lerp(v.a[2], v.b[2], k)); cam.lookAt(e[0], e[1], e[2]); if (cam.fov !== v.fov * w) { cam.fov = v.fov * w; cam.updateProjectionMatrix(); } G.events.beam.update(dt, v.lamp, G.sites.lamp);
  }
}
