// Whoever comes to the shared island for the first time is left alone for a while: other people cannot hurt them, nor they others. It ends by itself, or when they raise a hand against somebody or
// what is theirs, or reach into a box of theirs: the first time they are warned, the second time they mean it. The others see a small shield beside the name, sent as one more word among the clothes.
// The second kindness is the server's: a house whose people are all away takes half the damage while its hearth burns (korada-sunucu/oda.js, weak).
import { clamp } from '../core/util.js';

export const NEW = 1800, SHIELD = '+'; // seconds, and the word
const READ = 2.5, MEANT = 20; // so long one has to read the warning, and so long after it the next blow counts
export class Guard {
  constructor(N) { this.N = N; this.G = N.G; this.left = 0; this.askT = this.toldT = -99; }
  get on() { return this.N.ready && this.left > 0; }
  land(d) { // just arrived; d: what was kept of somebody who comes back
    const G = this.G; this.left = d ? clamp(+d.gk || 0, 0, NEW) : NEW; this.askT = this.toldT = -99; if (!d) G.later(7, () => { if (this.on) G.ui.toast(`You are new here: for ${Math.ceil(this.left / 60)} minutes other players cannot harm you`, 'task'); });
  }
  save() { return Math.round(this.left); }
  raise(read = READ) { // our own player raises a hand against somebody else. true: go on
    if (!this.on) return true; const G = this.G, t = G.time - this.askT; if (t < read) return false; if (t < MEANT) { this.end(); return true; } this.askT = G.time; G.ui.toast('You are new here and protected. Do that again and your protection ends', 'no'); G.audio.play('olmaz', null, 0.5); return false;
  }
  spared(O) { const G = this.G; if (G.time - this.toldT < 5) return; this.toldT = G.time; G.ui.toast(`${O.name} is new here and cannot be harmed for a while`, 'no'); } // somebody else is still looked after
  end() { this.left = 0; this.G.ui.toast('Your protection is over, other players can harm you now', 'task'); this.N.others.clad(); /* before the blow that ended it */ this.N.soon(0.5); }
  update(dt) { if (!this.on) return; if (!this.G.player.dead) this.left -= dt; if (this.left <= 0) this.end(); }
  get minutes() { return this.on ? Math.ceil(this.left / 60) : 0; } // for the HUD
}
