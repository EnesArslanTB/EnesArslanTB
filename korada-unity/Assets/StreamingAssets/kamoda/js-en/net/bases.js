// The bases of the ash people for everybody. Every game that comes near one raises it from the same plan; what has happened to it since is a row of the island's table (kind q, ids q0 to q5):
// { g: how often they have built it up again, t: until when (ms) it stays as it is, h: [piece, what is left of it, ...], o: [doors that stand open], e: [thing, what is left of it, ...], f: the key has turned, c: the rest of them have been called }
// or, once somebody has taken it, { g, m: who, n: when }. Then its walls and chests are rows like those of any other house.
//
// A blow is told at once and taken off in every game that has the base standing. Until they build it up again there is only ever less of it, so word that comes late or twice does no harm: the lower number counts.
// What lies in chest i is a row of its own, q<base>.<i>: { g, s }, with x when it has been broken open. The first one to look inside finds what is in it, for everybody; while one looks, the others wait.
// Their fires, barrels, plants and harpoons are looked after by every game for itself.
import { DOORS } from '../game/build.js';
import { ITEMS } from '../game/items.js';

const CALM = 200, NEAR = 250, SAID = 1.5, EMPTY = 2400e3, THINGS = 1000; // metres: nobody nearer than this when they build, near enough to see everybody who is; seconds between two rows; ms after which a taken base that has fallen to pieces is theirs again; first number of the things
const r2 = (v) => Math.round(v * 100) / 100, num = (v, d = 0) => (Number.isFinite(v) ? v : d), pairs = (l, f) => { if (Array.isArray(l)) for (let i = 0; i + 1 < l.length; i += 2) if (Number.isInteger(l[i]) && Number.isFinite(l[i + 1])) f(l[i], l[i + 1]); };

export class Bases {
  constructor(N) { this.N = N; this.G = N.G; this.hits = new Map(); this.boxes = new Set(); this.asking = false; N.others.acts.W = (O, id, g, ...l) => this.struck(id, g, l); N.others.ticks.push(() => this.update()); }
  get list() { return this.G.forts.list; }
  id(D) { return `q${D.foe.id}.${D.no}`; }
  full(F, i) { const q = F.D.p[i]; return this.G.build.strength(q.type, q.t); }
  whole(F, i) { return ITEMS[F.D.dep[i].id].hp ?? 200; }
  // ---- written down and read again
  data(F) {
    const S = F.st, L = this.G.deploy.list, h = [], e = [], o = []; if (S.mine) return { g: F.g, m: S.mine, n: S.since || 0 }; if (!S.hit) return { g: F.g };
    F.D.p.forEach((q, i) => { const p = F.up ? F.pc[i] : null, max = this.full(F, i), v = F.up ? (p && !p.gone ? p.hp : 0) : S.hp?.[i] ?? max; if (v < max) h.push(i, r2(v)); if (F.up ? p && !p.gone && p.open : S.open?.includes(i)) o.push(i); });
    F.D.dep.forEach((q, i) => { const D = F.up ? F.dc[i] : null, max = this.whole(F, i), v = F.up ? (D && L.has(D) ? D.hp : 0) : S.dep?.[i] === null ? 0 : S.dep?.[i]?.hp ?? max; if (v < max) e.push(i, r2(v)); });
    const d = { g: F.g, t: Math.round(this.N.link.now() + (S.till - this.G.time) * 1000) }; if (h.length) d.h = h; if (o.length) d.o = o; if (e.length) d.e = e; if (S.free) d.f = 1; if (S.called) d.c = 1; return d;
  }
  read(F, d) {
    const S = {}; if (F.st.met) S.met = true; if (d.m) { S.mine = d.m; S.since = num(d.n); return S; } if (!(d.t > 0)) return S; S.hit = true; S.till = this.G.time + (d.t - this.N.link.now()) / 1000; S.hp = []; S.dep = []; S.open = Array.isArray(d.o) ? d.o : []; pairs(d.h, (i, v) => { S.hp[i] = Math.max(0, v); }); pairs(d.e, (i, v) => { S.dep[i] = v > 0 ? { hp: v } : null; }); if (d.f) S.free = true; if (d.c) S.called = true; return S;
  }
  write(F) { F.dirt = false; F.saidT = this.G.time; this.N.mark('q' + F.id, 'q', F.x, F.z, 0, this.data(F)); }
  touch(F, now) { if (!this.N.ready) return; F.dirt = true; if (now) F.saidT = -99; }
  change(r, still) { // word about a base, or about one of its chests
    const [n, i] = r[0].slice(1).split('.').map(Number), F = this.list[n], d = r[8]; if (!F || !d) return; if (i >= 0) { if (this.N.held !== r[0]) this.fill(F, i); return; }
    const g = num(d.g), S = F.st; if (g < F.g || (S.mine && !d.m && g === F.g)) return; /* ours is newer */ if (g > F.g || (d.m && !S.mine)) { this.anew(F, d, g); return; } if (d.m) { S.mine = d.m; S.since = num(d.n); return; } this.merge(F, d, still);
  }
  anew(F, d, g) { // they have built it up again, or somebody has taken it
    const G = this.G; if (F.up || F.busy) G.forts.fold(F, false, !!d.m); G.forts.lower(F); F.g = g; F.dirt = false; F.st = this.read(F, d); for (const i of F.men) { const q = G.ai.posts[i]; if (q && !this.N.rows.has('p' + i)) q.till = 0; }
  }
  merge(F, d, still) { // what others have done to it
    const S = F.st, G = this.G, h = new Map(), e = new Map(), o = Array.isArray(d.o) ? d.o : []; let more = false; pairs(d.h, (i, v) => h.set(i, Math.max(0, v))); pairs(d.e, (i, v) => e.set(i, Math.max(0, v)));
    if (d.t > 0) { S.till = Math.max(S.hit ? S.till : 0, G.time + (d.t - this.N.link.now()) / 1000); S.hit = true; } if (d.f) S.free = true; if (d.c) S.called = true; S.hp ||= []; S.dep ||= [];
    F.D.p.forEach((q, i) => { const max = this.full(F, i), v = h.get(i) ?? max, p = F.pc[i], was = F.up ? (p && !p.gone ? p.hp : 0) : S.hp[i] ?? max; if (was < v - 0.05) more = true; if (!F.up && v < was) S.hp[i] = v; if (p) this.worn(F, i, v, !still); });
    F.D.dep.forEach((q, i) => { const max = this.whole(F, i), v = e.get(i) ?? max, D = F.dc[i], s = S.dep[i], was = F.up ? (D && G.deploy.list.has(D) ? D.hp : 0) : s === null ? 0 : s?.hp ?? max; if (was < v - 0.05) more = true; if (!F.up && v < was) S.dep[i] = v > 0 ? { ...s, hp: v } : null; if (D) this.thing(F, i, v, !still); });
    if (!F.dirt) { S.open = o; F.pc.forEach((p, i) => { if (p && !p.gone && DOORS[p.type] && p.open !== o.includes(i)) { this.N.quiet++; try { G.build.toggle(p); } finally { this.N.quiet--; } } }); } if (more) F.dirt = true; // we know of something they do not
  }
  worn(F, i, v, fx) { // no more than v is left of a piece
    const p = F.pc[i], G = this.G, B = G.build; if (!p || p.gone || v >= p.hp) return; p.hp = v; if (v > 0) { B.mark(p); return; } this.N.quiet++; try { B.remove(p, fx); } finally { this.N.quiet--; } for (const m of G.mobs) if (m.o.fort === F && !m.dead && !m.far && m.pos[1] > F.y - 1) m.fall = Math.max(m.fall || 0, 0.01);
  }
  thing(F, i, v, fx) { const D = F.dc[i], G = this.G, N = this.N; if (!D || !G.deploy.list.has(D) || v >= D.hp) return; D.hp = v; if (v > 0) return; const l = D.box && this.loot(D) && N.held === this.id(D) ? D.box.s.filter(Boolean) : null; N.quiet++; try { G.deploy.remove(D, fx); } finally { N.quiet--; } if (l) { this.empty(D); this.bag(D, l); } } // broken while we looked inside: then the rest of it is ours to see to
  // ---- blows
  hit(o, n) { const F = o.foe; if (!F || !this.N.ready || !(n > 0) || !(o.no >= 0)) return; let l = this.hits.get(F); if (!l) this.hits.set(F, (l = [])); l.push(o.type ? o.no : THINGS + o.no, r2(n)); this.touch(F); } // our player, or one of the ash people here, has hit it
  struck(id, g, l) { // somebody else has
    const F = this.list[id], G = this.G; if (!F?.up || F.st.mine || g !== F.g) return; pairs(l, (i, n) => { if (!(n > 0)) return; if (i < THINGS) { const p = F.pc[i]; if (p && !p.gone) this.worn(F, i, Math.max(0, p.hp - n), true); } else { const D = F.dc[i - THINGS]; if (D) this.thing(F, i - THINGS, Math.max(0, D.hp - n), true); } }); F.st.hit = true; F.st.till = Math.max(F.st.till || 0, G.time + 2300); if (G.time - F.saidT < 3) F.dirt = true; // our last row went out without this
  }
  // ---- chests
  loot(D) { return D.foe?.D.dep[D.no]?.loot || ''; }
  fill(F, i) { const D = F.dc[i], r = this.N.rows.get(`q${F.id}.${i}`); if (!D?.box || !r || num(r[8]?.g, -1) !== F.g) return; D.box.s = this.N.fill(D.box, r[8].s); D.known = true; if (this.G.deploy.open === D.box) this.G.ui.dirty(); }
  open(b) { // true: it is being asked for and opens by itself a moment later
    const N = this.N, G = this.G, D = b.dep, F = D.foe, id = this.id(D); if (!N.ready || !this.loot(D) || N.held === id) return false; N.peek(id, b, 'Somebody else is looking in it', (r) => { if (D.foe !== F || !G.deploy.list.has(D)) return false; if (r && num(r[8]?.g, -1) === F.g) { N.store(r); this.fill(F, D.no); } this.know(D); G.forts.looted(D); return true; }); return true;
  }
  own(D) { if (D.known || !this.N.live) return false; D.known = true; const t = this.loot(D); if (!t || !D.box) return false; this.G.forts.loot(t).forEach((s, k) => { if (k < D.box.s.length) D.box.s[k] = s; }); return true; } // nobody has looked yet: now it turns out what is in it
  know(D) { if (this.own(D)) this.put(D); }
  put(D) { if (!D.foe || !D.box) return; const s = D.box.s.map((q) => (q && ITEMS[q.id] ? { ...q } : null)); while (s.length && !s[s.length - 1]) s.pop(); this.N.mark(this.id(D), 'q', D.x, D.z, 0, { g: D.foe.g, s }); }
  changed(D) { if (D.box && this.N.held === this.id(D)) this.boxes.add(D); }
  empty(D) { this.boxes.delete(D); this.N.mark(this.id(D), 'q', D.x, D.z, 0, { g: D.foe.g, s: [], x: 1 }); }
  bag(D, l) { if (l.length) this.G.deploy.bag(l, [D.x, D.y, D.z], ITEMS[D.id]?.name || 'Pouch'); }
  spill(D) { // our player has broken it: what is in it falls out, once, however many have struck the last blow
    const N = this.N, F = D.foe, g = F.g, id = this.id(D); if (!D.box) return; if (!N.ready || !this.loot(D)) { this.bag(D, D.box.s.filter(Boolean)); return; }
    N.ask('l', id, (ok, r) => { if (!ok) return; const d = r && num(r[8]?.g, -1) === g ? r[8] : null; if (!d?.x) { if (d) D.box.s = N.fill(D.box, d.s); else { D.known = false; this.own(D); } this.empty(D); this.bag(D, D.box.s.filter(Boolean)); } N.say('u', id); });
  }
  closed(D) { if (this.boxes.delete(D)) this.put(D); }
  // ---- changing hands
  claim(F) { // two must not take it at once. true: it follows by itself when it is ours to take
    const N = this.N, G = this.G, id = 'q' + F.id; if (!N.ready) return false; if (this.asking) return true; this.asking = true; N.ask('l', id, (ok, r) => { this.asking = false; if (!ok) { G.ui.toast('Somebody else is using it', 'no'); return; } if (r) { N.store(r); this.change(r, false); } if (!F.st.mine && F.up && G.forts.claim(F, true)) { for (const o of N.dirty) N.write(o); N.dirty.clear(); this.write(F); } N.say('u', id); }); return true;
  }
  taken(F) { if (this.N.live) F.st.since = Math.round(this.N.link.now()); }
  free(F, d) { const N = this.N, L = N.others; return !N.live || (N.ready && d < NEAR && !L.about([F.x, 0, F.z], CALM) && L.first(F.x, F.z)); } // whether they may build here: nobody is about, and we are the ones to say so
  ruin(F, d) { const N = this.N; return N.ready && d > CALM && N.link.now() - (F.st.since || 0) > EMPTY && this.free(F, d) && !N.built(F.x, F.z, F.r + 1); } // taken once, and nothing is left of it
  renewed(F) { const N = this.N; F.g++; F.dirt = false; if (!N.ready) return; for (const i of F.men) { const id = 'p' + i; if (N.rows.has(id)) { N.drop(id); N.say('d', id, 0); } } this.write(F); }
  // ---- arriving, and once per frame
  land(met) { const G = this.G, p = G.player.pos; for (const i of Array.isArray(met) ? met : []) if (this.list[i]) this.list[i].st.met = true; for (const F of this.list) if (Math.hypot(F.x - p[0], F.z - p[2]) < 130) G.forts.raise(F, true); }
  update() {
    const L = this.N.others, t = this.G.time; for (const [F, l] of this.hits) for (let i = 0; i < l.length; i += 80) L.act(450, 'W', F.id, F.g, ...l.slice(i, i + 80)); this.hits.clear(); for (const D of this.boxes) this.put(D); this.boxes.clear(); for (const F of this.list) if (F.dirt && !F.busy && t - F.saidT > SAID) this.write(F);
  }
}
