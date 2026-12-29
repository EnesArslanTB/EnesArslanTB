// Who has come how far on this island. A game says now and then what its own player has done here so far (letter n); the island keeps the numbers with the name (meta.sr) and puts everybody in order.
//
// A game says:  ['n', [ash people, animals, bases, airships, places, days]]  so much until now      ['n']  the list, please
// It hears:     ['n', 'liste', [[name, uid, here, points, ash people, animals, players, bases, airships, places, days, works of the island], ...], own place or 0, how many there are, own line or null]
//               ['n', 'yer', place, how many]  one has risen      ['n', 'bas', uid, name]  who is the first one of the island now
//
// The numbers come from the games, so they are believed only as far as they can be true: none of them falls, and none grows faster than anybody can play.
// Who has beaten how many players is counted here, from the word of the one who was beaten (letter q, 'k'); it does not count within a team, and not twice within a minute. So is with how many works of the island one has helped (is.js).
const WORTH = [2, 1, 5, 15, 25, 3, 5, 10], START = [40, 40, 0, 2, 2, 40, 40, 0], GROWS = [6, 8, 0, 0.2, 0.1, 2, 0.06, 0]; // points for one of each; how many one may have when first heard of, and how many more with every minute since then
const FROM = [0, 1, 3, 4, 5, 6], LIST = 20, MOST = 300, AGAIN = 60e3; // where the six numbers of a game belong among the eight; how many the list shows; how many are kept
const points = (e) => e.n.reduce((s, v, i) => s + v * WORTH[i], 0);
export class Sirala {
  constructor(oda) { this.O = oda; this.l = oda.meta.sr ||= {}; this.top = this.order()[0]?.[0] || ''; this.told = new Map(); this.last = new Map(); } // uid -> { a: name, n: [eight numbers, seven before there was work for the island], f: heard of since, t: when the points were reached }
  order() { return Object.entries(this.l).filter(([, e]) => points(e) > 0).sort((a, b) => points(b[1]) - points(a[1]) || a[1].t - b[1].t); }
  entry(c, now) { // the line of a player, a new one if there is none; when it gets too long whoever has least and is not here goes
    let e = this.l[c.uid]; if (!e) { const k = Object.keys(this.l); if (k.length >= MOST) { const here = new Set([...this.O.P.values()].map((p) => p.uid)), out = k.filter((u) => !here.has(u)).sort((a, b) => points(this.l[a]) - points(this.l[b]) || this.l[a].t - this.l[b].t)[0]; if (out) delete this.l[out]; } e = this.l[c.uid] = { a: c.name, n: WORTH.map(() => 0), f: now, t: now }; this.O.dirty.add('ada'); } if (e.a !== c.name) { e.a = c.name; this.O.dirty.add('ada'); } return e;
  }
  line(uid, e) { return [e.a, uid, [...this.O.P.values()].some((p) => p.uid === uid) ? 1 : 0, points(e), ...WORTH.map((x, i) => e.n[i] || 0)]; }
  say(c, ...m) { c.send(JSON.stringify(['n', ...m])); }
  hear(c, m, now) {
    if (!Array.isArray(m[1])) { if (now - (c.listT || 0) < 900) return; c.listT = now; const l = this.order(), i = l.findIndex(([u]) => u === c.uid); this.say(c, 'liste', l.slice(0, LIST).map(([u, e]) => this.line(u, e)), i + 1, l.length, i < 0 ? null : this.line(c.uid, l[i][1])); return; }
    const e = this.entry(c, now), min = (now - e.f) / 60e3; let more = false; FROM.forEach((i, k) => { const v = Math.floor(Math.min(Number.isFinite(m[1][k]) ? m[1][k] : 0, START[i] + GROWS[i] * min)); if (v > e.n[i]) { e.n[i] = v; more = true; } }); if (!c.ranks) { c.ranks = true; if (this.top) this.say(c, 'bas', this.top, this.l[this.top]?.a || ''); } if (more) this.risen(c, e, now);
  }
  won(p, c, now) { const k = `${p.uid}>${c.uid}`; if (this.O.takim.bir(p.uid, c.uid) || now - (this.last.get(k) || -AGAIN) < AGAIN) return; if (this.last.size > 500) this.last.clear(); this.last.set(k, now); const e = this.entry(p, now); e.n[2]++; this.risen(p, e, now); } // p has beaten c
  worked(c, now) { const e = this.entry(c, now); e.n[7] = (e.n[7] || 0) + 1; this.risen(c, e, now); } // c, or somebody who is not here at the moment, has helped with the work of the day
  risen(c, e, now) { // somebody has more than before: their place, and whether there is a new first one
    e.t = now; this.O.dirty.add('ada'); const l = this.order(), i = l.findIndex(([u]) => u === c.uid) + 1, was = this.told.get(c.uid); this.told.set(c.uid, i); if (c.ranks && was && i < was && l.length > 2) this.say(c, 'yer', i, l.length);
    if (l.length && l[0][0] !== this.top) { this.top = l[0][0]; for (const p of this.O.P.values()) if (p.ranks) this.say(p, 'bas', this.top, l[0][1].a); }
  }
}
