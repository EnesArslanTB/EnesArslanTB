// Somebody of a team who would die does not do so at once when another one of the team is near enough to come: they lie on the ground for a while, and whoever kneels down beside them gets them up again.
// The game of the one who lies there counts the time. The others only say that they are at it (0), that they are done (1) or that they have let go (2); 3 tells the team that somebody lies there, 4 whoever has hit them.
export const LIES = 45, LIFT = 4.5; // seconds somebody lies there, and how long it takes to get them up
const COMES = 140, NEAR = 2.8, LET = 1.2; // metres from which somebody may still come; how close one has to be; seconds the key is held to give up
const flat = (p, q) => Math.hypot(p[0] - q[0], p[2] - q[2]);

export class Rescue {
  constructor(N) { this.N = N; this.G = N.G; this.at = null; N.others.hears.R = (O, w) => { if (O) this.hear(O, w); }; N.others.ticks.push((dt) => this.update(dt)); } // at: whom our player is getting up: { O, t, say, move, p }
  helper(r) { let b = null, bd = r; const p = this.G.player.pos; for (const O of this.N.others.l.values()) { if (!O.mate || !O.here || O.dead || O.down) continue; const d = flat(O.buf.length ? O.buf[O.buf.length - 1].p : O.pos, p); if (d < bd) { b = O; bd = d; } } return b && { n: b.name, d: bd }; } // the nearest one of the team who is on their feet
  // ---- our own player
  falls(o) { // true: they go down, but they are not dead yet
    const G = this.G, N = this.N, P = G.player; if (!N.ready || P.car || P.swim || P.hp < -70 || o.kind === 'lav' || o.kind === 'bogul') return false; const h = this.helper(COMES); if (!h) return false;
    P.hp = 1; P.bleed = P.regen = 0; P.ads = false; P.lad = null; P.sleepT = 1; P.down = { t: LIES, o, by: null, at: -9, let: 0, h }; if (G.ui.busy) G.ui.shut(); G.audio.play('olum', null, 0.7); for (const O of N.others.l.values()) if (O.mate) N.say('q', O.pid, 'R', 3); if (o.pid) N.say('q', o.pid, 'R', 4); G.emit('fallen'); return true;
  }
  blow(n, o) { const G = this.G, P = G.player, d = P.down; if (!o.quiet) { P.hurtT = 1; G.audio.play('acı', null, 0.8); } if (o.pid) d.o = o; d.t -= n * 0.45; if (d.t <= 0) this.end(); } // hit while lying there: there is less time
  end() { const P = this.G.player, d = P.down; P.down = null; P.sleepT = 0; P.die(d.o); }
  rise(O) { const G = this.G, P = G.player; P.down = null; P.sleepT = P.hurtT = 0; P.hp = 30; P.heal(0, 10); G.audio.play('giy'); G.ui.toast(`${O.name} got you back on your feet`, 'task'); }
  // ---- what the others say
  hear(O, w) {
    const G = this.G, P = G.player, d = P.down; if (w === 3) { if (O.mate) { G.ui.toast(`${O.name} is down, go and get them up`, 'task'); G.audio.play('gorev', null, 0.8); } return; } if (w === 4) { G.ui.toast(`${O.name} is down`, 'task'); return; }
    if (!d || !O.mate) return; if (w === 0) { d.by = O.name; d.at = G.time; } else if (w === 2) { d.by = null; d.at = -9; } else if (w === 1 && flat(O.pos, P.pos) < NEAR + 3) this.rise(O);
  }
  // ---- getting somebody up
  lift(O) { if (this.at || !O.down || this.G.player.down) return; this.at = { O, t: 0, say: 0, move: 0, p: [...this.G.player.pos] }; }
  update(dt) {
    const G = this.G, N = this.N, P = G.player, d = P.down, I = G.input; for (const O of N.others.l.values()) { if (O.here && O.down && !O.dead && O.mate) { const p = O.pos; if (!O.u) O.u = G.use.add({ x: p[0], y: p[1] + 0.35, z: p[2], r: 0.8, name: () => O.name, hint: 'Get them up', act: () => this.lift(O) }); const u = O.u; u.x = p[0]; u.y = p[1] + 0.35; u.z = p[2]; u.off = !!this.at; G.use.moved(u); } else if (O.u) { G.use.remove(O.u); O.u = null; } }
    if (d) { if (P.dead) { P.down = null; P.sleepT = 0; } else { P.sleepT = 1; if (G.time - d.at > 1.6) { d.by = null; d.t -= dt; d.h = this.helper(COMES * 2); if (!d.h) d.t = Math.min(d.t, 6); } /* nobody left who could come */ d.let = !G.busyUI && !G.ui.chat.on && (I.k.Space || I.touch.jump) ? d.let + dt : 0; if (d.t <= 0 || d.let > LET) this.end(); } }
    const a = this.at; if (!a) return; const O = a.O, gone = !O.here || O.dead || !O.down || !O.mate; if (gone || P.dead || P.down || P.car || flat(O.pos, P.pos) > NEAR + 0.4 || flat(P.pos, a.p) > 0.9) { this.at = null; if (!gone) N.say('q', O.pid, 'R', 2); return; }
    a.t += dt; P.busyT = 0.2; if ((a.say -= dt) < 0) { a.say = 0.6; N.say('q', O.pid, 'R', 0); } if ((a.move -= dt) < 0) { a.move = 1.3; P.swing('interact'); G.hands?.('tap'); } if (a.t > LIFT) { this.at = null; N.say('q', O.pid, 'R', 1); G.audio.play('giy', O.pos); G.ui.toast(`${O.name} is back on their feet`, 'task'); }
  }
}
