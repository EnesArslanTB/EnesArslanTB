// Riding along with somebody of our own team: beside them in the cab of a truck, on its load bed or in the bow of a boat.
// Whoever rides has no say over the vehicle. The game of the driver moves it and tells everybody where it is, and that same picture is what we sit in. P.car is then a Place and not the vehicle itself; where a driver tells the others the whole state of the vehicle, we only tell [its id, the number of our place].
import { clamp, qaxis, qmul, wrapAngle } from '../core/util.js';
import { perch } from '../game/signs.js';

const FEET = 1.63;
const SEATS = { // in metres of the vehicle. at: the hips, eye: where one looks from, low: the floor under the feet (without it one sits on that floor), back: turned to the rear, off: where one gets out first
  t: [{ at: [-0.42, 0.93, 0.2], eye: [-0.42, 1.71, 0.12], low: 0.6, off: [-1.7, 0.3] }, { at: [0.46, 1.03, -0.9], eye: [0.46, 1.8, -0.88], back: true, off: [1.7, -1.7] }, { at: [-0.46, 1.03, -0.9], eye: [-0.46, 1.8, -0.88], back: true, off: [-1.7, -1.7] }],
  b: [{ at: [0, 0.38, 0.95], eye: [0, 1.2, 0.93], low: 0.12 }],
};

class Place {
  constructor(own, T, k) { this.own = own; this.T = this.V = T; this.nid = T.nid; this.k = k; this.s = SEATS[T.nid[1]][k]; this.yaw = T.yaw; this.since = 0; const e = this.s.eye; this.lamp = e; this.sit = [e[0], e[1] - 0.4, e[2]]; } // sit: where the guns of the enemy aim, lamp: where the light of our own lantern comes from
  get p() { return this.V.p; }
  to(p) { return this.V.to(p); }
}

export class Riding {
  constructor(F) { this.F = F; this.N = F.N; const G = (this.G = F.G); G.on('dead', () => { if (G.player.car?.own === this) this.leave(G.player, true); }); }
  // ---- who sits where
  who(T) { return this.F.L.l.get(T.by); }
  taken(T, k) { for (const O of this.F.L.l.values()) if (O.here && O.car?.T === T && O.car.k === k) return true; return false; }
  free(T) { // the number of a free place in what one of us is driving, -1: none for us
    const l = SEATS[T.nid?.[1]]; if (!l || !T.man || !this.who(T)?.mate) return -1; return l.findIndex((s, k) => !this.taken(T, k));
  }
  // ---- getting in and out
  join(T, k) {
    const G = this.G, P = G.player, s = SEATS[T.nid[1]][k], car = T.nid[1] === 't'; if (P.car || P.dead || P.down) return; if (Math.hypot(...T.v) > 4) { G.ui.toast(car ? 'Get in when the truck has stopped' : 'Get in when the boat has slowed down', 'no'); return; }
    P.car = new Place(this, T, k); P.crouch = 0; P.lad = null; P.ads = false; P.yaw = wrapAngle(T.yaw + (s.back ? 0 : Math.PI)); P.pitch = -0.06; T.own.solid(T); G.audio.play(car && s.low ? 'kapikapa' : 'dus', T.p, 0.8, 0.8);
  }
  leave(P, quiet) { // the vehicle knows where there is room beside it; what its driver does with it is none of our business
    const S = P.car, V = S.V, on = V.on, thr = V.thr, awake = V.awake; P.car = V; V.own.leave(P, quiet, S.s.off); V.on = on; V.thr = thr; V.awake = awake;
  }
  take(P) { const V = P.car.V, go = () => { P.car = null; V.own.enter(V); }; if (!this.F.board(V, go)) go(); } // nobody drives any more: over to the wheel
  look(P) { // what F and T do for us
    const G = this.G, S = P.car, V = S.V, car = S.nid[1] === 't', f = Math.hypot(...V.v), free = !V.by && !V.ours && V.ok !== false, O = this.who(V); return { name: car ? 'Truck' : 'Rowboat', info: V.man && O ? `Driver: ${O.name}` : '', hint: 'Get out', act: () => { if (f > (car ? 7 : 2.2)) { G.ui.toast('You can get out once it slows down', 'no'); return; } this.leave(P); }, alt: free ? () => this.take(P) : null, altHint: free ? (car ? 'Take the wheel' : 'Take the oars') : '', u: S, quiet: S.since > 5 && f > 0.6 };
  }
  // ---- along the way
  drive(dt, P) { // first the vehicle, then we in it: the other way round the cab would tremble before our eyes
    const G = this.G, S = P.car, V = S.V, O = this.who(V); S.since += dt; if (O?.here && O.T === V) { G.part('others', () => O.live(dt)); O.early = true; } else if (!V.ours) { this.F.move(V, this.N.link.now(), dt); V.early = true; } P.yaw = wrapAngle(P.yaw + wrapAngle(V.yaw - S.yaw)); S.yaw = V.yaw; this.put(P);
    const p = P.pos, v = V.v; P.camY = p[1]; P.eye = FEET; P.vel = v.length > 2 ? [...v] : [v[0], V.vy || 0, v[1]]; P.speed = 0; P.ground = true; P.floor = null; P.swim = false; P.run = false; P.wet = 0; P.under = p[1] + FEET < G.isl.water(p[0], p[2]) - 0.04; P.stam = Math.min(100, P.stam + dt * 16); P.stat.dist += Math.hypot(...v) * dt; if (V.on) P.noise = Math.max(P.noise, 34);
  }
  put(P) { const S = P.car, o = S.V.to(S.s.eye); P.pos[0] = o[0]; P.pos[1] = o[1] - FEET; P.pos[2] = o[2]; }
  view(P, dt) { const S = P.car; P.car = S.V; P.seat = S.s.eye; try { S.V.own.view(P, dt); } finally { P.car = S; P.seat = null; } } // the camera of the driver, from our own place
  hands() { return null; } // nothing to hold on to
  shield(S, n, o) { return S.s.back && o.kind === 'mermi' ? 1 : S.V.own.shield(S.V, n, o); } // no cab around the load bed
  sit(P, a) { // the body, our own or that of somebody else
    const S = P.car, V = S.V, s = S.s, turn = s.back ? Math.PI : 0, k = s.back ? -1 : 1, q = qmul([], V.q, qaxis([], 0, 1, 0, turn)), p = V.to(s.at), c = Math.cos(turn), at = (v) => V.to([s.at[0] + v[0] * c, s.at[1] + v[1], s.at[2] + v[2] * c]); for (let i = 0; i < 3; i++) a.pos[i] = p[i];
    a.yaw = wrapAngle(V.yaw + turn); a.pitch = -k * (V.nose + (V.dive || 0)); a.roll = k * (V.side + (V.lean || 0)); a.shown = P.third; a.shadow = P.third && !(s.low && S.nid[1] === 't'); a.lookYaw = clamp(wrapAngle(P.yaw + Math.PI - a.yaw), -1.2, 1.2); a.lookPitch = 0; a.aim = 0; a.play('sit-ground-idle', { loop: true, fade: 0.1 }); if (P.stance !== 'wheel') { P.stance = 'wheel'; a.stopAct(); } a.reach = s.low ? perch(at, q, s.low - s.at[1]) : {};
  }
  // ---- somebody else rides along
  hear(O, r) {
    const G = this.G, P = G.player, T = this.F.l.get(r[0]), k = r[1]; if (O.T) this.F.off(O); if (!T || !SEATS[T.nid[1]]?.[k]) { this.off(O); return; } O.ride = r; if (O.car?.T === T && O.car.k === k) return; const near = !O.fresh && O.d < 60; O.car = new Place(this, T, k); O.stance = null; if (near) G.audio.play(T.nid[1] === 't' && k === 0 ? 'kapikapa' : 'dus', O.pos, 0.8, 0.8); if (P.car === T && near) G.ui.toast(`${O.name} is riding with you`, 'task');
    const S = P.car; if (S?.T === T && S.k === k && O.pid < this.N.pid) { const n = SEATS[T.nid[1]].findIndex((s, i) => i !== k && !this.taken(T, i)); if (n < 0) this.leave(P); else P.car = new Place(this, T, n); } // both of us at the same moment: whoever came to the island first keeps it
  }
  off(O) { O.car = O.ride = O.stance = null; const a = O.actor; if (a) { a.reach = null; a.pitch = a.roll = 0; } }
}
