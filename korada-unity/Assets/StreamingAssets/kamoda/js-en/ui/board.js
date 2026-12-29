// Writing on a sign.
import { glyph } from './glyphs.js';
import { WORDS } from '../net/shop.js';
import { el } from './hud.js';

export class BoardSheet {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.D = null; const r = this.root = el(`<section class="team board" aria-label="Sign"><button class="x" data-a="kapat" aria-label="Close">${glyph('kapat')}</button><h2>Sign</h2><form><label><span>What should it say?</span><input name="yazi" maxlength="${WORDS}" autocomplete="off" spellcheck="false" enterkeyhint="done"></label><button type="submit" class="pri">Write</button></form><p class="note">Everybody who passes by can read it. Bad words are shown as stars.</p></section>`); this.q = r.querySelector('input');
    r.addEventListener('contextmenu', (e) => e.preventDefault()); r.addEventListener('click', (e) => { if (e.target.closest('[data-a]')) ui.close(); });
    r.addEventListener('submit', (e) => { e.preventDefault(); const D = this.D, t = this.q.value.replace(/\s+/g, ' ').trim(); if (D && this.G.deploy.list.has(D) && t !== D.tx) { D.tx = t; this.G.deploy.dress(D); this.G.net.touch(D); this.G.audio.play('tahta', [D.x, D.y + 1.2, D.z], 0.6); } this.q.blur(); ui.close(); });
    r.addEventListener('keydown', (e) => { if (e.code !== 'Escape') return; e.preventDefault(); this.G.input.k.Escape = true; /* the mouse comes back when the key comes up */ ui.escT = performance.now(); this.q.blur(); ui.close(); });
  }
  open(D) { this.D = D; this.q.value = D.tx; if (!this.ui.pad) setTimeout(() => { if (this.ui.panel === this) { this.q.focus(); this.q.select(); } }, 90); }
  update() { const D = this.D, P = this.G.player.pos; if (D && (!this.G.deploy.list.has(D) || Math.hypot(D.x - P[0], D.z - P[2]) > 5)) this.ui.close(); }
}
