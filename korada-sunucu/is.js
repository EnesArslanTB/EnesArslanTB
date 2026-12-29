// One piece of work a day for the whole island: everybody does a part of it, and once it is done everybody who has really helped is rewarded (letter n, words 'is' and 'odul'). It is kept with the island (meta.is).
//
// A game says:  ['n', 'is']                 it knows of this and wants to hear how far the work is
//               ['n', 'is', kind, amount]   its player has just done so much of it
// It hears:     ['n', 'is', { no: which work it is, k: kind, g: goal, n: done so far, s: seconds left, m: own part, h: from which part on one is rewarded, f: 1 once it is done, b: [who has done most, how much] or null }]
//               ['n', 'odul', kind, place]  the reward for one's part, and as how manyth one has helped; whoever was away when the work was done hears it on coming back
//
// The amounts come from the games, so nobody is believed to have done more than anybody can.
const WORK = { odun: [2500, 1800, 2600], kul: [5, 4, 12], tas: [2000, 1500, 2600], hay: [5, 3, 12], ara: [8, 5, 20], lif: [15, 10, 40], demir: [60, 40, 300] }, KEYS = Object.keys(WORK); // the goal for one player, how much every further one adds, how much of it one can do in a minute at most
const DAY = 2280, DAWN = 328.7, LEFT = 0.55, SHARE = 0.05, EVERY = 2500, MOST = 200; // the day of the island as in oda.js; with less than so much of a day left the work goes on through the next one; the part that is rewarded; how often the numbers go round; how many are remembered
export class Is {
  constructor(oda) { this.O = oda; this.nextT = this.outT = 0; this.more = false; }
  day(now) { return ((now - this.O.meta.t0) / 1000 + DAWN) / DAY; }
  least(e) { return Math.max(1, Math.ceil(e.g * SHARE)); }
  begin(now) { // the kinds follow each other, and the goal follows from how many are here
    const M = this.O.meta, was = M.is, d = this.day(now), i = (was ? was.i + 1 : Math.floor(Math.random() * KEYS.length)) % KEYS.length, W = WORK[KEYS[i]]; M.is = { i, no: (was?.no || 0) + 1, g: W[0] + W[1] * Math.max(0, this.O.P.size - 1), n: 0, e: Math.floor(d) + (Math.ceil(d) - d < LEFT ? 2 : 1), f: 0, p: {}, o: was?.o || {} }; this.O.dirty.add('ada'); this.tell(now);
  }
  say(c, now) { const e = this.O.meta.is, l = Object.values(e.p).sort((a, b) => b[1] - a[1] || a[2] - b[2])[0]; c.send(JSON.stringify(['n', 'is', { no: e.no, k: KEYS[e.i], g: e.g, n: Math.min(e.n, e.g), s: Math.max(0, Math.round((e.e - this.day(now)) * DAY)), m: e.p[c.uid]?.[1] || 0, h: this.least(e), f: e.f, b: l ? [l[0], l[1]] : null }])); }
  tell(now) { this.outT = now; this.more = false; for (const c of this.O.P.values()) if (c.work) this.say(c, now); }
  hear(c, m, now) {
    if (m[2] === undefined) { // it has just come here
      if (now - (c.workT || 0) < 900) return; c.workT = now; c.work ||= { no: 0, may: 0, t: now }; if (!this.O.meta.is) this.begin(now); else this.say(c, now); const o = this.O.meta.is.o, r = o[c.uid]; if (r) { delete o[c.uid]; this.O.dirty.add('ada'); this.prize(c, r[0], r[1]); } return;
    }
    const e = this.O.meta.is, W = WORK[m[2]]?.[2], B = c.work; if (!e || !B || !W || e.f || KEYS[e.i] !== m[2]) return; B.may = B.no === e.no ? Math.min(W, B.may + (W * (now - B.t)) / 60e3) : W; B.no = e.no; B.t = now; const v = Math.floor(Math.min(Number.isFinite(m[3]) ? m[3] : 0, B.may)); if (v < 1 || (!e.p[c.uid] && Object.keys(e.p).length >= MOST)) return;
    B.may -= v; const p = (e.p[c.uid] ||= [c.name, 0, now]); p[0] = c.name; p[1] += v; p[2] = now; e.n += v; this.O.dirty.add('ada'); this.more = true; if (e.n >= e.g) this.done(now);
  }
  prize(c, k, place) { c.send(JSON.stringify(['n', 'odul', k, place])); }
  done(now) {
    const e = this.O.meta.is, h = this.least(e); e.f = 1; Object.entries(e.p).sort((a, b) => b[1][1] - a[1][1] || a[1][2] - b[1][2]).forEach(([uid, p], i) => {
      if (p[1] < h) return; const c = [...this.O.P.values()].find((q) => q.uid === uid && q.work); this.O.sira.worked(c || { uid, name: p[0] }, now); if (c) { this.prize(c, KEYS[e.i], i + 1); return; } const l = Object.keys(e.o); if (l.length >= MOST) delete e.o[l[0]]; e.o[uid] = [KEYS[e.i], i + 1];
    }); this.O.dirty.add('ada'); this.tell(now);
  }
  tick(now) { if (now < this.nextT || !this.O.P.size) return; this.nextT = now + 500; const e = this.O.meta.is; if (!e || this.day(now) >= e.e) this.begin(now); else if (this.more && now - this.outT > EVERY) this.tell(now); }
}
