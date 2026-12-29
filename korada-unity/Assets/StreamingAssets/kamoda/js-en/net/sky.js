// What comes out of the sky, for everybody: the supply airship with its load, and the embers of the mountain. A load and an ember are rows of the island's table (kind y) from the moment they begin to fall, so everybody sees them come down in the
// same place at the same time, and whoever comes later finds them lying there. The airship itself is only told about: it has gone again a minute later.
//
// A load: { y: how high it was let go, a: yaw, t: when (ms), s: what is in it }. An ember: { k: which of the three sorts, y: the ground, t: when it lands, w: yaw, z: size }.
import { ROUND, when } from './link.js';
import { clamp } from '../core/util.js';

const FALL = 4.4, r1 = (v) => Math.round(v * 10) / 10, r2 = (v) => Math.round(v * 100) / 100, r3 = (v) => Math.round(v * 1000) / 1000, num = (v, d = 0) => (Number.isFinite(v) ? v : d);

export class Sky {
  constructor(N) {
    this.N = N; this.G = N.G; N.others.acts.Z = (O, x, z, a, y, c) => { const now = N.link.now(); if (O && [x, z, a, y, c].every(Number.isFinite)) this.G.events.launch([x, z], a, y, clamp((now - when(now, c)) / 1000, 0, 90), O.pid); };
  }
  called(S) { if (this.N.ready) this.N.say('a', 0, 'Z', r1(S.at[0]), r1(S.at[1]), r3(S.a), r1(S.y), Math.round(this.N.link.now()) % ROUND); } // our player has called the airship
  drops(S) { return !S.pid || (!this.N.others.l.has(S.pid) && this.N.others.first(S.at[0], S.at[1])); } // whoever has called it sees to the load, or somebody else when they have left
  share(p) { let n = 0; if (this.N.ready) for (const O of this.N.others.l.values()) if (O.here && Math.hypot(O.pos[0] - p[0], O.pos[2] - p[2]) < 160) n++; return clamp(Math.round(7 / (1 + 0.45 * n)), 2, 7); } // how many embers fall for each of us
  falls(S, sec) { S.t0 = this.N.link ? this.N.link.now() + sec * 1000 : 0; this.N.touch(S); }
  let(C) { C.t0 = this.N.link ? this.N.link.now() : 0; this.N.touch(C); }
  row(o, id, was, who, now) {
    if (o.sky === 1) return [id, 'y', r2(o.x), r2(o.z), 1, was ? was[5] : Math.round(now + 1140e3), who, now, { y: r1(o.y0), a: r2(o.a), t: Math.round(o.t0), s: this.short(o.box.s) }]; return [id, 'y', r2(o.x), r2(o.z), r1(o.hp), was ? was[5] : Math.round(now + 300e3), who, now, { k: o.k + 1, y: r2(o.y), t: Math.round(o.t0), w: r2(o.yaw), z: r2(o.s) }];
  }
  short(l) { const o = l.map((s) => (s ? { ...s } : null)); while (o.length && !o[o.length - 1]) o.pop(); return o; }
  change(r) {
    const N = this.N, G = this.G, E = G.events, [id, , x, z, hp, , who, , d] = r, o = N.made.get(id), rest = (num(d?.t) - N.link.now()) / 1000; if (!d || id[0] !== 'y') return; if (o) { if (o.sky === 1) { if (N.held !== id) o.box.s = N.fill(o.box, d.s); } else o.hp = hp; return; } N.quiet++; let q = null; try {
      if (d.k) { q = E.stone(x, num(d.y, G.isl.height(x, z)), z, hp); q.own = false; q.k = clamp(Math.round(d.k) - 1, 0, 2); q.yaw = num(d.w); q.s = clamp(num(d.z, 1), 0.5, 2); if (rest > 0.2) E.rain(q, 8, rest - 8); else { E.land(q, false); q.t = -rest; } }
      else { const b = E.freight([]), h = num(d.y, 90) + FALL * rest, g = G.isl.height(x, z), down = h <= g + 0.05; b.s = N.fill({ s: Array(12).fill(null) }, d.s); q = E.crateDown([x, down ? g : h, z], { land: down, box: b, t: -rest, a: num(d.a), far: true }); q.y0 = num(d.y, 90); q.t0 = d.t; }
    } finally { N.quiet--; } if (q) { q.nid = id; q.own = q.sky === 1 ? who : false; N.made.set(id, q); }
  }
  gone(id, mine, how) { const N = this.N, E = this.G.events, o = N.made.get(id); if (!o) return; N.made.delete(id); N.dirty.delete(o); o.nid = null; N.quiet++; try { if (o.sky === 1) E.clearCrate(o); else if (how === 1) E.split(o, mine); else { if (o.i !== undefined) E.fade(o); E.kill(o); } } finally { N.quiet--; } }
  look(b) { // true: the load is being asked for and opens by itself a moment later
    const N = this.N, G = this.G, C = b.load, id = C.nid; if (!N.ready || !id || N.held === id) return false; if (N.dirty.has(C)) { N.dirty.delete(C); N.write(C); } N.peek(id, b, 'Somebody else is looking in it', (r) => { if (!r || N.made.get(id) !== C) return false; N.store(r); C.box.s = N.fill(C.box, r[8].s); C.opened = true; G.audio.play('sandik', [C.x, C.y, C.z]); G.emit('supply'); return true; }); return true;
  }
}
