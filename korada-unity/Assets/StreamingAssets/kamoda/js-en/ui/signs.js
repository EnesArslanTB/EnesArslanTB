// The strip with the signs one can make: key O and then 1 to 6; on a phone the button with the raised arm.
import { SIGNS } from '../game/signs.js';
import { el } from './hud.js';

export class SignBar {
  constructor(ui) { this.ui = ui; this.G = ui.G; this.left = 0; this.box = el(`<div id="signs" hidden>${SIGNS.map((s, i) => `<button data-i="${i}"><kbd>${i + 1}</kbd>${s[1]}</button>`).join('')}<button class="tk" data-i="-1">Mark for the team</button></div>`); ui.hud.root.append(this.box); this.box.addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; if (+b.dataset.i < 0) { this.show(false); this.G.net.ping.point(); } else this.pick(+b.dataset.i); }); } /* the last one stands only on a phone: there is no key K */
  get on() { return !this.box.hidden; }
  show(v) { this.box.hidden = !v; this.left = 7; }
  pick(i) { this.show(false); if (!this.G.signs.start(SIGNS[i][0])) this.ui.toast('You cannot do that right now', 'no'); }
  key(h) { if (h.has('KeyO')) this.show(!this.on); if (!this.on) return; for (let i = 0; i < SIGNS.length; i++) if (h.has('Digit' + (i + 1))) { h.delete('Digit' + (i + 1)); this.pick(i); return; } if (h.has('Escape')) { h.delete('Escape'); this.ui.escT = performance.now(); this.show(false); } }
  update(dt) { const P = this.G.player; this.G.signs.update(dt); if (this.on && ((this.left -= dt) < 0 || this.ui.busy || P.dead || P.down || P.car)) this.show(false); }
}
