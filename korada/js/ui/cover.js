// The first page: the living island behind the name of the game, seen by a camera that drifts from one view to the next, and the ways into the game.
import { el } from './hud.js';
import { clamp, lerp } from '../core/util.js';
import { host, lang } from '../core/host.js';

// where the camera stands at first and in the end, what it looks at (s: on a screen that stands upright), the hour, the width of the picture, and whether the lighthouse burns
const VIEWS = [
  { a: [-452, 19, 672], b: [-474, 24, 694], t: [-574, 31, 627], s: [-566, 33, 604], h: 18.93, fov: 46, lamp: 1 },
  { a: [8, 5.5, 598], b: [-12, 8, 604], t: [-87, 9, 567], s: [-62, 9, 552], h: 18.15, fov: 50, lamp: 0 },
  { a: [436, 84, 436], b: [404, 97, 410], t: [40, 128, 80], s: [40, 128, 80], h: 18.25, fov: 50, lamp: 0 },
  { a: [600, 11, 420], b: [576, 16, 432], t: [508, 9, 356], s: [520, 9, 350], h: 18.35, fov: 50, lamp: 0 },
  { a: [-624, 13, 662], b: [-604, 19, 678], t: [-560, 40, 556], s: [-560, 42, 600], h: 21.8, fov: 52, lamp: 1 },
];
const STAY = 17, DARK = 1.2; // seconds in one place, and for going dark before the next

export class Cover {
  constructor(ui) { this.ui = ui; this.G = ui.G; this.n = 0; this.t = 0; this.sure = false; this.gone = false; const r = this.root = el('<section class="cover" aria-label="Ana menü"><h1>Kamoda</h1><p></p><div class="go"></div></section>'); r.addEventListener('click', (e) => { const b = e.target.closest('button'); if (b) this.click(b.dataset.a); }); }
  open() { this.sure = false; this.gone = false; this.draw(); }
  draw() {
    const G = this.G, k = G.landed ? { day: G.wx.day + 1, x: G.player.pos[0], z: G.player.pos[2] } : G.save.peek(), d = G.landed ? this.ui.was[0] + 1 : k ? k.day : 0; const l = k ? [['devam', `Devam et<span>${d}. gün, ${G.isl.region(k.x, k.z)}</span>`, 'pri'], ['yeni', this.sure ? 'Emin misin? Eski oyunun silinir' : 'Yeni oyun', this.sure ? 'warn' : '']] : [['yeni', 'Oyna', 'pri']]; l.push(['ayar', 'Ayarlar', ''], ['tus', 'Tuşlar ve ipuçları', ''], ['kim', 'Emeği geçenler', ''], ['dil', 'English', '']); if (host) l.push(['cik', 'Çık', '']);
    this.root.querySelector('p').textContent = 'Volkanik bir adada hayatta kal, üssünü kur, sönmüş feneri yeniden yak.'; this.root.querySelector('.go').innerHTML = l.map(([a, t, c]) => `<button data-a="${a}" class="${c}">${t}</button>`).join('');
  }
  click(a) {
    const G = this.G, ui = this.ui; if (this.gone) return; G.audio.play('tik', null, 0.4); if (a === 'ayar' || a === 'tus' || a === 'kim') { ui.show(ui.menus, a); return; } if (a === 'dil') { G.store.set('korada.dil', lang === 'tr' ? 'en' : 'tr'); if (G.landed) G.save.now(); location.reload(); return; } if (a === 'cik') { if (G.landed && !G.player.dead) G.save.now(); host?.quit(); return; }
    if (a === 'yeni' && !this.sure && (G.landed || G.save.has())) { this.sure = true; this.draw(); return; } this.gone = true; ui.capture(); ui.fade(1, 0.5);
    if (a === 'yeni') { G.save.wipe(); if (G.landed) { G.save.off = true; G.store.set('korada.basla', 1); this.root.querySelector('p').textContent = 'Ada yeniden kuruluyor.'; setTimeout(() => location.reload(), 520); return; } } setTimeout(() => ui.ashore(), 540);
  }
  start() { this.n = 0; this.view(); } // the camera begins with the first view
  view() { const G = this.G, v = VIEWS[this.n]; this.t = 0; this.dark = false; G.wx.day = 0; G.wx.hour = v.h; G.jump = true; G.pipe.first = true; G.events.beam.k = v.lamp; this.ui.fade(0, DARK * 1.5); }
  fly(cam, dt) {
    this.t += dt; if (!this.gone && !this.dark && this.t > STAY - DARK) { this.dark = true; this.ui.fade(1, DARK); } if (!this.gone && this.t > STAY) { this.n = (this.n + 1) % VIEWS.length; this.view(); }
    const G = this.G, v = VIEWS[this.n], k = clamp(this.t / STAY), up = cam.aspect < 1, w = up ? 1.25 : 1, e = up ? v.s : v.t; cam.position.set(lerp(v.a[0], v.b[0], k), lerp(v.a[1], v.b[1], k), lerp(v.a[2], v.b[2], k)); cam.lookAt(e[0], e[1], e[2]); if (cam.fov !== v.fov * w) { cam.fov = v.fov * w; cam.updateProjectionMatrix(); } G.events.beam.update(dt, v.lamp, G.sites.lamp);
  }
}
