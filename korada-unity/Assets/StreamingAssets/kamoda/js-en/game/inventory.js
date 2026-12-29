// Slots, stacks and the crafting queue.
import { ITEMS, RECIPES, recipeOf } from './items.js';

export const WEAR = ['bas', 'yuz', 'govde', 'ayak'];
export function mk(id, n = 1) { const d = ITEMS[id], s = { id, n }; if (d.dur) s.hp = d.dur; if (d.mag) { s.mag = 0; s.at = d.ammo[0]; } if (d.water) s.w = 0; return s; }
export const same = (a, b) => a && b && a.id === b.id && ITEMS[a.id].stack > 1;
export class Box { // any row of slots: pockets, chest, furnace, corpse
  constructor(n, o = {}) { this.s = Array(n).fill(null); this.name = ''; Object.assign(this, o); }
  accepts(st, i) { return this.rule ? this.rule(st, i) : true; }
  put(st, from = 0, to = this.s.length) { // merges what fits, returns what is left over
    const M = ITEMS[st.id].stack; if (M > 1) for (let i = from; i < to && st.n > 0; i++) { const a = this.s[i]; if (same(a, st) && a.n < M && this.accepts(st, i)) { const k = Math.min(M - a.n, st.n); a.n += k; st.n -= k; } } for (let i = from; i < to && st.n > 0; i++) if (!this.s[i] && this.accepts(st, i)) { const k = Math.min(M, st.n); this.s[i] = { ...st, n: k }; st.n -= k; } return st.n;
  }
  count(id) { let n = 0; for (const s of this.s) if (s && s.id === id) n += s.n; return n; }
  take(id, n) { for (let i = this.s.length - 1; i >= 0 && n > 0; i--) { const s = this.s[i]; if (s?.id === id) { const k = Math.min(n, s.n); s.n -= k; n -= k; if (s.n <= 0) this.s[i] = null; } } return n; }
  get empty() { return this.s.every((x) => !x); }
}
export class Inventory {
  constructor(G) { this.G = G; this.belt = new Box(6, { name: 'Belt' }); this.bag = new Box(24, { name: 'Bag' }); this.wear = new Box(4, { name: 'Clothing', rule: (st, i) => ITEMS[st.id].wear === WEAR[i] }); this.sel = 0; this.queue = []; this.known = new Set(); this.ver = 0; this.seen = new Set(); }
  get hand() { return this.belt.s[this.sel]; }
  changed() { this.ver++; this.G.emit?.('inv'); }
  add(id, n = 1, o = {}, made = false) { // returns how many did not fit; what one has just made to set it down somewhere comes to the belt
    const st = typeof id === 'object' ? { ...id } : { ...mk(id, n), ...o }, N = st.n, d = ITEMS[st.id]; if (!d) return 0; const has = (b) => b.s.some((x) => same(x, st) && x.n < d.stack); let left = st.n; if (has(this.belt)) { const e = this.belt.s.map((x) => x); left = this.fill(this.belt, st); void e; } if (left > 0 && has(this.bag)) left = this.fill(this.bag, st); if (left > 0 && (made || ((d.held || d.eat) && d.cat !== 'yerlestir'))) left = this.belt.put(st); if (left > 0) left = this.bag.put(st); if (left > 0) left = this.belt.put(st); const got = N - left; if (got > 0) { if (!o.quiet) this.G.emit?.('got', { id: st.id, n: got }); this.seen.add(st.id); this.changed(); } return left;
  }
  fill(b, st) { const M = ITEMS[st.id].stack; for (const a of b.s) if (st.n > 0 && same(a, st) && a.n < M) { const k = Math.min(M - a.n, st.n); a.n += k; st.n -= k; } return st.n; }
  give(id, n = 1, o = {}, made = false) { const left = this.add(id, n, o, made); if (left > 0) this.G.drops?.drop({ ...(typeof id === 'object' ? id : mk(id, left)), n: left }); return left; } // what does not fit lands on the ground
  count(id) { return this.belt.count(id) + this.bag.count(id); }
  has(cost, k = 1) { for (const c in cost) if (this.count(c) < cost[c] * k) return false; return true; }
  take(id, n) { const l = this.belt.take(id, this.bag.take(id, n)); this.changed(); return l; }
  pay(cost, k = 1) { if (!this.has(cost, k)) return false; for (const c in cost) this.take(c, cost[c] * k); return true; }
  use(slot = this.sel, n = 1) { const s = this.belt.s[slot]; if (!s) return; s.n -= n; if (s.n <= 0) this.belt.s[slot] = null; this.changed(); }
  wearOut(k = 1) { const s = this.hand; if (!s || s.hp === undefined) return; s.hp -= k; if (s.hp <= 0) { this.belt.s[this.sel] = null; this.G.audio?.play('kirik'); this.G.ui?.toast(ITEMS[s.id].name + ' broke'); } this.changed(); }
  move(A, i, B, j, n) { // drag from one slot to another; n: part of a stack
    const a = A.s[i], b = B.s[j]; if (!a || (A === B && i === j)) return false; if (!B.accepts(a, j)) return false; const k = Math.min(n ?? a.n, a.n), M = ITEMS[a.id].stack; if (!b) { if (k < a.n) { B.s[j] = { ...a, n: k }; a.n -= k; } else { B.s[j] = a; A.s[i] = null; } } else if (same(a, b)) { const m = Math.min(k, M - b.n); b.n += m; a.n -= m; if (a.n <= 0) A.s[i] = null; if (!m) return false; } else { if (k < a.n || !A.accepts(b, i)) return false; A.s[i] = b; B.s[j] = a; } A.touched?.(); B.touched?.(); this.changed(); return true;
  }
  quick(A, i, other) { // double click: to the open box, onto the body, or between belt and bag
    const st = A.s[i]; if (!st) return; const d = ITEMS[st.id], mine = A === this.belt || A === this.bag || A === this.wear; let left = st.n; if (mine && other) left = other.put(st); else if (!mine) left = this.add(st, 0, { quiet: true }); else if (d.wear && A !== this.wear) { const j = WEAR.indexOf(d.wear), o = this.wear.s[j]; this.wear.s[j] = st; A.s[i] = o; this.changed(); this.G.audio?.play('giy'); return; } else if (A === this.belt) left = this.bag.put(st); else left = this.belt.put(st); if (left <= 0) A.s[i] = null; else A.s[i] = { ...st, n: left }; A.touched?.(); other?.touched?.(); this.changed();
  }
  get armor() { let a = 0; for (const s of this.wear.s) if (s) a += ITEMS[s.id].armor || 0; return Math.min(0.75, a); }
  get warm() { let a = 0; for (const s of this.wear.s) if (s) a += ITEMS[s.id].warm || 0; return a; }
  flag(k) { return this.wear.s.reduce((n, s) => n + (s && ITEMS[s.id][k] ? 1 : 0), 0); }
  worn(flag) { return this.wear.s.some((s) => s && ITEMS[s.id][flag]); }
  // crafting
  locked(r) { return !!r.page && !this.known.has(r.id); }
  why(r) { const lv = this.G.deploy?.bench ?? 0; if (r.net && !this.G.net.live) return 'Only made on the shared island'; if (r.bench > lv) return r.bench === 1 ? 'Needs a workbench nearby' : 'Needs a smith\'s bench nearby'; if (this.locked(r)) return `Recipe locked: ${r.page} explorer's pages`; if (!this.has(r.cost)) return 'Not enough materials'; return ''; }
  learn(r) { if (!this.locked(r) || this.count('sayfa') < r.page || (this.G.deploy?.bench ?? 0) < r.bench) return false; this.take('sayfa', r.page); this.known.add(r.id); this.changed(); this.G.audio?.play('ogren'); return true; }
  craft(id, n = 1) { const r = recipeOf[id]; if (!r || this.why(r) || this.queue.length >= 8) return false; n = Math.min(n, ...Object.keys(r.cost).map((c) => Math.floor(this.count(c) / r.cost[c]))); if (n < 1) return false; this.pay(r.cost, n); const q = this.queue[this.queue.length - 1]; if (q && q.id === id && this.queue.length > 1) q.left += n; else this.queue.push({ id, left: n, t: 0 }); this.G.audio?.play('uret'); this.changed(); return true; }
  cancel(i) { const q = this.queue[i]; if (!q) return; const r = recipeOf[q.id]; this.queue.splice(i, 1); for (const c in r.cost) this.give(c, r.cost[c] * q.left, { quiet: true }); this.changed(); }
  tick(dt) { const q = this.queue[0]; if (!q) return; const r = recipeOf[q.id]; q.t += dt; if (q.t >= r.t) { q.t = 0; q.left--; this.give(r.id, r.n, {}, ITEMS[r.id].cat === 'yerlestir'); this.G.emit?.('made', r.id); this.G.audio?.play('bitti'); if (q.left <= 0) this.queue.shift(); this.changed(); } }
  save() { return { b: this.belt.s, g: this.bag.s, w: this.wear.s, sel: this.sel, q: this.queue, k: [...this.known], s: [...this.seen] }; }
  load(d) { const now = { kaban: 'kepenek', cizme: 'dolak' }, ok = (l, n) => Array.from({ length: n }, (_, i) => { const s = l?.[i]; if (s && now[s.id]) s.id = now[s.id]; return s && ITEMS[s.id] ? s : null; }); this.belt.s = ok(d.b, 6); this.bag.s = ok(d.g, 24); this.wear.s = ok(d.w, 4); this.sel = d.sel | 0; this.queue = (d.q || []).filter((q) => recipeOf[q.id]); this.known = new Set(d.k); this.seen = new Set(d.s); this.changed(); }
}
export { RECIPES };
