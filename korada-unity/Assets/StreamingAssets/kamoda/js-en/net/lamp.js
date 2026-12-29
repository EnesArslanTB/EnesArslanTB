// The lighthouse for everybody. Whoever has the three parts in place lights it; from then on the generator by its door, the gangs that come for the light and the time that is left are the same in every game, and all who stand by it see it through together.
// There is one row for it, gfener (kind g). While the lamp warms up: { m: 1, t: when it began (ms), w: how many gangs have been sent for, l: when the last one was, p: pid of its keeper, n: who has lit it, u: their uid }; its strength is that of the generator, and it ends by itself HOLD seconds after the last word of its keeper.
// While it burns: { m: 2, t: since when, n: the names of those who have held it, u }. The keeper is one of those who stand by it: they send for the gangs and say when it is done. When they fall or go away, the next one takes over.
import { clamp } from '../core/util.js';

export const LAMP = 'gfener';
const NEAR = 160, HOLD = 45, BEAT = 9, QUIET = 14e3, BURNS = 4700, REST = 75e3, SEC = 1000, r2 = (v) => Math.round(v * 100) / 100; // metres round the lighthouse that count as being there; seconds; two days of the island and a bit; ms between the last gang and the end

export class Lamp {
  constructor(N) { this.N = N; this.G = N.G; this.beatT = 0; this.on = false; N.others.ticks.push((dt) => this.update(dt)); }
  get d() { return (this.N.live && this.N.rows.get(LAMP)?.[8]) || null; }
  get lit() { return this.d?.m === 2 && this.N.rows.get(LAMP)[5] > this.N.link.now(); }
  off(p) { const L = this.G.sites.lamp; return Math.hypot(p[0] - L.x, p[2] - L.z); }
  get here() { const P = this.G.player; return !P.dead && !(P.sleepT > 0) && this.off(P.pos) < NEAR; } // does our player stand by it?
  friends() { const l = []; for (const O of this.N.others.l.values()) if (O.here && !O.dead && this.off(O.pos) < NEAR) l.push(O.name); return l; } // who else does
  put(d, sec, hp) { // sec, hp: undefined leaves them as they are
    const N = this.N, L = this.G.sites.lamp, was = N.rows.get(LAMP), now = Math.round(N.link.now()), r = [LAMP, 'g', r2(L.x), r2(L.z), hp ?? was?.[4] ?? 1, sec ? now + sec * SEC : was?.[5] ?? 0, was?.[6] || N.uid, now, d], l = N.sent.get(LAMP); if (l) l.push(r); else N.sent.set(LAMP, [r]); N.store(r); N.say('e', LAMP, 'g', r[2], r[3], hp ?? null, sec ? r[5] : null, d, was && d.w !== 0 ? 1 : 0); this.beatT = BEAT; this.change(r);
  }
  light() { const N = this.N, now = Math.round(N.link.now()); this.put({ m: 1, t: now, w: 0, l: now, p: N.pid, n: N.name, u: N.uid }, HOLD, 900); } // our player has turned it on
  mend(n) { const r = this.N.rows.get(LAMP); if (r?.[8]?.m === 1) this.put(r[8], 0, Math.min(900, r[4] + n)); }
  change(r) { const d = r[8], S = this.G.events.siege; if (!d || !S) return; if (d.m === 1) S.D.hp = r[4]; else if (d.m === 2) this.won(d); } // the rest follows once per frame
  won(d) { // it burns
    const G = this.G, E = G.events, P = G.player, me = this.here, who = Array.isArray(d.n) ? d.n.map(String).join(', ') : ''; E.endSiege(); for (const m of G.mobs) if (m.squad && this.off(m.pos) < 300) { m.last = null; m.squad.leave = true; }
    if (d.u === this.N.uid) { E.lampS.cekirdek = false; G.sites.setQuest('cekirdek', 0, true); } E.dress(); if (me) { G.emit('lamplit'); if (!E.lampS.end && !P.car) { E.lampS.end = true; E.finale(); } else { G.audio.play('dudu', null, 0.8); G.ui.title('The lighthouse is lit', 'A passing ship has sent you supplies, follow the parachutes.'); } } else G.ui.title('The lighthouse is lit', `Lit by: ${who}`); this.N.soon(0.5);
  }
  gone(r, how) { // the row is no more. how 1: the generator is broken, 3: nobody was there, or the core has burnt down
    const G = this.G, E = G.events, S = E.siege; if (S) { if (how === 1) { G.fx.explode([S.D.x, S.D.y + 0.5, S.D.z], 2.4); G.audio.play('patla', [S.D.x, S.D.y, S.D.z], 0.9); } E.endSiege(); E.beamK = 0; if (how) { G.ui.title('The lamp went out', how === 1 ? 'The generator was smashed. You can try again after dark.' : 'Nobody was left to guard the generator.'); if (this.off(G.player.pos) < 300) G.audio.play('olmaz'); } } else if (r?.[8]?.m === 2 && how) G.ui.toast('The lamp\'s ember core has burnt out, the light is gone'); E.dress();
  }
  gifts(n) { // a ship has seen the light: a load for each of those who held it, up to three
    const G = this.G, E = G.events, L = G.sites.lamp; for (let i = 0; i < Math.min(3, n); i++) { let p = null; for (let k = 0; k < 60 && !p; k++) { const a = Math.random() * 6.283, d = 12 + Math.random() * (20 + k), x = L.x + Math.sin(a) * d, z = L.z + Math.cos(a) * d; if (E.fit(x, z)) p = [x, z]; } if (p) E.crateDown([p[0], G.isl.height(p[0], p[1]) + 58 + i * 9, p[1]]); }
  }
  update(dt) {
    const N = this.N, G = this.G, E = G.events; if (!N.ready) return; const r = N.rows.get(LAMP), d = r?.[8], now = N.link.now(), on = this.lit; if (on !== this.on) { this.on = on; E.dress(); } /* the lens and the core can be seen up there */ if (d?.m !== 1) { if (E.siege) E.endSiege(); return; }
    let S = E.siege; if (!S) { S = E.warmUp(r[4]); S.D.nid = LAMP; S.D.beacon = true; S.seen = d.w; N.made.set(LAMP, S.D); E.dress(); if (now - d.t < 12e3) G.ui.title('The lamp is warming up', d.u === N.uid ? 'Everyone who saw the light is coming. Protect the generator by the door.' : `${d.n} is lighting the lighthouse. Go to Lighthouse Islet and guard the generator together.`); }
    S.t = (now - d.t) / SEC; S.wave = d.w; S.far = this.off(G.player.pos) > 300; if (d.w > S.seen) { S.seen = d.w; E.horn(); }
    const here = this.here; if (d.p !== N.pid) { if (here && now - r[7] > (d.p ? QUIET : SEC) && N.others.first(S.D.x, S.D.z)) this.put({ ...d, p: N.pid }, HOLD); return; } // its keeper is silent, or has let it go: we see to it
    if (!here) { this.put({ ...d, p: 0 }, HOLD); return; } if (d.w < S.at.length) { if (S.t > S.at[d.w]) { const n = this.friends().length; E.gang(d.w, clamp(S.n[d.w] + 2 * n, 0, 10)); this.put({ ...d, w: d.w + 1, l: Math.round(now) }, HOLD); return; } }
    else if (S.t > S.T && now - d.l > REST) { const l = [N.name, ...this.friends()]; this.put({ m: 2, t: Math.round(now), n: l.slice(0, 8), u: d.u }, BURNS, 1); this.gifts(l.length); return; } if ((this.beatT -= dt) < 0) this.put(d, HOLD);
  }
}
