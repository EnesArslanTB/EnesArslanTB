// Going over to a friend: whoever is new on the island may stand beside one of their team once, so that friends do not have to look for each other for half an hour.
const NEW = 2, NEAR = 60; // days: how long one counts as new; m: nearer than this one can walk

export class Visit {
  constructor(N) { this.N = N; this.used = 0; this.going = false; } // used: kept with the character
  land(d) { this.used = d?.jm ? 1 : 0; this.going = false; }
  get may() { const N = this.N, G = N.G; return N.ready && !this.used && G.wx.day - N.born < NEW; }
  why(pid) { // '' when one can go, otherwise what stands in the way
    const N = this.N, G = N.G, P = G.player, p = N.team.place(pid); if (!this.may) return 'You can do this only once, while you are new on the island'; if (P.dead || P.down) return 'You have to be on your feet first'; if (P.car) return 'Get out of the vehicle or off the horse first'; if (!p) return 'Nobody knows where your friend is right now'; if (Math.hypot(p[0] - P.pos[0], p[1] - P.pos[2]) < NEAR) return 'Your friend is already near you'; return '';
  }
  spot(x, z) { // dry, level, free ground close to them, outside of walls; null: they are out at sea or up in the air over it
    const G = this.N.G, I = G.isl; for (let i = 0; i < 110; i++) { const r = 2.5 + i * 0.25, a = i * 2.4, X = x + Math.sin(a) * r, Z = z + Math.cos(a) * r, h = I.height(X, Z); if (h < 0.6 || I.slope(X, Z) > 0.5 || I.water(X, Z) > h || this.N.built(X, Z, 3.2) || G.phys.near(X - 0.8, Z - 0.8, X + 0.8, Z + 0.8, []).some((c) => !c.pass) || G.phys.reach([X, h + 1.7, Z], [0, 1, 0], 14)) continue; return [X, Z]; } return null;
  }
  go(pid) {
    const N = this.N, G = N.G, w = this.why(pid); if (this.going) return; if (w) { N.team.tell(w, true); return; } const p = N.team.place(pid), s = this.spot(p[0], p[1]); if (!s) { N.team.tell('Your friend is at sea or in the air, try again in a while', true); return; } this.going = true; G.ui.shut(); G.ui.fade(1, 0.5);
    setTimeout(() => { this.going = false; const P = G.player; if (!N.ready || P.dead || P.down) { G.ui.fade(0, 0.6); return; } this.used = 1; for (const m of [...G.mobs]) if (!m.far && m.state === 'fight') { if (m.squad) m.squad.leave = true; else if (!N.herd.leave(m)) m.drop(); } P.spawn(s[0], s[1], Math.atan2(s[0] - p[0], s[1] - p[1])); G.jump = true; N.others.safe = Math.max(N.others.safe, G.time + 15); N.say('q', pid, 'N'); N.keep(); G.ui.fade(0, 1.4); G.ui.capture(); G.ui.title(G.isl.region(s[0], s[1]), `${N.team.name(pid)} is right beside you`); }, 560);
  }
  came(O) { if (O?.mate) this.N.team.tell(`${O.name} has come to you`); }
}
