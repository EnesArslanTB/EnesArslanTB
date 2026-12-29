import { wrapAngle } from '../core/util.js';

// A night slept through together. Whoever lies down in a bed after dusk says so, and once more than half of those on the island lie, the server (korada-sunucu/oda.js, letter y)
// lets the night be over for everybody: the island becomes older by as much as was left of it.
const TOP = { uyku: 0.02, yatak: 0.48 }, WAIT = 20; // how high one lies; seconds between two messages about others who lie down
export const dark = (h) => h > 18.2 || h < 5.4; // when one can sleep at all

export class Sleep {
  constructor(N) { this.N = N; this.G = N.G; this.at = null; this.D = null; this.n = 0; this.of = 0; this.sayT = 0; this.turn = false; N.others.ticks.push(() => this.update()); } // at: where one stood before lying down; n, of: how many lie, and how many it takes (0: somebody has an older game that knows nothing of it, -1: not told yet); turn: the night is just ending
  land() { this.at = null; this.n = this.of = 0; this.sayT = 0; this.turn = false; this.G.player.bed = null; this.N.say('y', 0); } // tells the server too that this game knows of it
  again() { this.N.say('y', this.at ? 1 : 0); } // the line was cut and is back
  lie(D) {
    const G = this.G, P = G.player; if (this.at || this.turn || P.car || P.swim || P.down || P.dead) return; if (G.ai.danger(P.pos, 34)) { G.ui.toast('You can\'t sleep with enemies nearby', 'no'); return; }
    const b = D.lie || [D.x, D.y + (TOP[D.id] ?? 0.1), D.z, D.yaw ?? P.yaw]; for (const O of this.N.others.l.values()) if (O.here && O.sleepT > 0 && !O.down && Math.hypot(O.pos[0] - b[0], O.pos[2] - b[2]) < 0.9 && Math.abs(O.pos[1] - b[1]) < 1.2) { G.ui.toast(`${O.name} is lying here`, 'no'); return; }
    this.at = { p: [...P.pos], yaw: P.yaw }; this.D = D; P.bed = [b[0] - Math.sin(b[3]) * 0.15, b[1], b[2] - Math.cos(b[3]) * 0.15, wrapAngle(b[3] + Math.PI)]; /* the head on the pillow */ P.ads = false; P.sign = null; P.sleepT = 1; P.sleepH = 0; P.pitch = 0.8; if (!this.of) this.of = -1; this.N.say('y', 1); G.audio.play('giy', null, 0.6); G.ui.fade(0.8, 1.6); if (this.N.others.l.size) G.ui.toast('When more than half of those on the island lie down, morning comes');
  }
  up() { // back to where one stood
    const G = this.G, P = G.player, a = this.at; if (!a) return; this.at = null; P.bed = null; if (!P.down) P.sleepT = 0; if (!P.dead && !P.down && !P.car) { for (let i = 0; i < 3; i++) P.pos[i] = a.p[i]; P.yaw = a.yaw; } P.pitch = 0; this.N.say('y', 0); if (!this.turn) G.ui.fade(0, 0.6);
  }
  // ---- what the server says
  hear(n, of, t0) {
    const G = this.G, was = this.n; this.n = n; this.of = of; if (t0) { this.over(t0); return; } if (!this.at && of && n > was && G.time > this.sayT && dark(G.wx.hour)) { this.sayT = G.time + WAIT; G.ui.toast(`${n} on the island are asleep. When ${of} are, morning comes`); }
  }
  over(t0) { // the morning after: dark for a moment, longer for those who have slept
    const G = this.G, W = G.wx, was = W.time, s = !!this.at; this.turn = true; G.ui.fade(1, s ? 1.2 : 0.5); G.later(s ? 1.4 : 0.6, () => {
      this.N.t0 = t0; this.N.clock(W); G.jump = true; if (G.pipe) G.pipe.first = true; const P = G.player, h = Math.max(0, W.time - was); if (this.at && !P.dead && !P.down) { P.food = Math.max(12, P.food - h * 2.4); P.water = Math.max(10, P.water - h * 3); P.hp = Math.min(100, P.hp + h * 7); P.heat = 100; } this.up(); this.turn = false; G.ui.fade(0, s ? 1.8 : 1); G.ui.toast(s ? 'It is morning' : 'The others on the island have slept, it is morning', 'task');
    });
  }
  update() {
    const a = this.at; if (!a) return; const G = this.G, P = G.player, I = G.input; if (P.sleepT <= 0 || P.dead || P.down || P.car || (this.D.nid && !G.deploy.list.has(this.D))) { this.up(); return; } P.sleepT = 1; if (this.turn) return; const B = P.bed; for (const O of this.N.others.l.values()) if (O.here && O.sleepT > 0 && !O.down && O.pid < this.N.pid && B && Math.hypot(O.pos[0] - B[0], O.pos[2] - B[2]) < 0.5 && Math.abs(O.pos[1] - B[1]) < 1) { G.ui.toast(`${O.name} is lying here`, 'no'); this.up(); return; } /* two at the same moment: whoever came to the island first keeps the bed */
    if (!dark(G.wx.hour)) { G.ui.toast('It is morning', 'task'); this.up(); } else if (!G.busyUI && !G.ui.chat.on && (I.k.Space || I.touch.jump)) this.up();
  }
}
