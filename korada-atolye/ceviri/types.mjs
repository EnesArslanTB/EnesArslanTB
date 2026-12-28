// Type variables with unification. Kinds: '' unknown, num bool str any, arr ta fn rec map set cls (dict = rec with free keys)
let ids = 0; export const log = []; export const stats = { unify: 0 };
export class Slot { // a place that holds a value: variable, field, parameter, result, element
  constructor(name, t) { this.name = name || ''; this.t = t || new T(); this.up = null; this.nul = false; this.tested = false; this.why = null; }
}
export const slot = (s) => { while (s.up) { if (s.up.up) s.up = s.up.up; s = s.up; } return s; };
export class T {
  constructor(k = '', why = null) { this.id = ++ids; this.up = null; this.k = k; this.why = why; this.mem = null; this.wait = null; this.weak = null; this.names = null; this.lit = false; }
}
export const find = (t) => { while (t.up) { if (t.up.up) t.up = t.up.up; t = t.up; } return t; };
export const num = (w) => new T('num', w), str = (w) => new T('str', w), bool = (w) => new T('bool', w), any = (w) => new T('any', w);
export const arr = (el, w) => { const t = new T('arr', w); t.el = el ? els(new Slot('', el)) : null; t.pos = null; t.grow = null; return t; };
const els = (s) => { s.isEl = true; return s; }; export const lits = (list, w) => { const t = new T('arr', w); t.el = null; t.pos = list.map((e) => els(new Slot('', own(e)))); t.grow = null; t.min = list.length; return t; };
export const ta = (name, w) => { const t = new T('ta', w); t.ta = name; return t; };
export const rec = (w) => { const t = new T('rec', w); t.mem = new Map(); t.ix = null; t.made = []; return t; };
export const cls = (c, w) => { const t = new T('cls', w); t.c = c; return t; };
export const map = (k, v, w) => { const t = new T('map', w); t.key = new Slot('k', k); t.val = new Slot('v', v); return t; };
export const set = (k, w) => { const t = new T('set', w); t.key = new Slot('k', k); return t; };
export const fn = (ps, ret, w) => { const t = new T('fn', w); t.ps = ps.map((p) => (p instanceof Slot ? p : new Slot('', p))); t.ret = ret instanceof Slot ? ret : new Slot('ret', ret); t.used = false; t.onUse = []; t.rest = -1; return t; };

const queue = []; let running = false;
export const later = (f) => { queue.push(f); }; // runs once the present step is over
export function settle() { if (running) return; running = true; try { while (queue.length) queue.pop()(); } finally { running = false; } }
export const whenKnown = (t, f) => { t = find(t); if (t.k) later(() => f(find(t))); else (t.wait ||= []).push(f); };
const wake = (t, l) => { if (l) for (const f of l) later(() => f(find(t))); };

export const show = (t, d = 0) => {
  t = find(t); const s = (x) => (d > 3 ? '…' : show(slot(x).t, d + 1));
  switch (t.k) { case '': return '?' + t.id + (t.mem ? '{' + [...t.mem.keys()].slice(0, 9).join(',') + '}' : ''); case 'arr': return t.el ? s(t.el) + (t.grow ? '[+]' : '[]') : '[' + t.pos.map(s).join(',') + ']'; case 'ta': return t.ta; case 'fn': return '(' + t.ps.map(s).join(',') + ')=>' + (t.used ? s(t.ret) : 'void'); case 'rec': return (t.ix ? 'D' : '') + '{' + [...t.mem].slice(0, d > 1 ? 4 : 12).map(([k, v]) => k + (d > 1 ? '' : ':' + s(v))).join(',') + (t.mem.size > 12 ? ',…' + t.mem.size : '') + '}'; case 'cls': return t.c.name; case 'map': return 'Map<' + s(t.key) + ',' + s(t.val) + '>'; case 'set': return 'Set<' + s(t.key) + '>'; default: return t.k; }
};
let path = ''; export let clash = (a, b, why) => { log.push({ a, b, why, text: (path ? path + ': ' : '') + show(a) + '  ><  ' + show(b) }); };
export const hooks = { clsMember: null, clsJoin: null };

const isSay = (t) => t.k === 'cls' && t.c.name === 'Say', saying = (t) => t.k === 'str' || t.k === 'fn';
export function mergeSlots(a, b, why) { a = slot(a); b = slot(b); if (a === b) return a; if (a.lib?.t === 'string' || b.lib?.t === 'string') { const l = a.lib?.t === 'string' ? a : b, o = l === a ? b : a; if (o.lib) return a; whenKnown(o.t, (k) => { if (k.k !== 'num' && k.k !== 'bool') unify(k, l.t, why); }); hooks.last(() => { if (find(slot(o).t).k) return false; unify(slot(o).t, str(), why); return true; }); return a; } { const x = find(a.t), y = find(b.t); if (isSay(x) && saying(y)) b.t = a.t; else if (isSay(y) && saying(x)) a.t = b.t; else if (x.k === 'any' && y.k) b.t = a.t; else if (y.k === 'any' && x.k) a.t = b.t; else if (x.k === 'str' && y.k === 'num' && a.lib) return a; else if (y.k === 'str' && x.k === 'num' && b.lib) return b; else if (a.name === 'value' && x.k && y.k && x.k !== y.k && (x.k !== 'cls' || y.k !== 'cls')) a.t = b.t = any('uniform'); else if (a.name === 'value' && x.k === 'cls' && y.k === 'cls' && x.c !== y.c && !x.c.is(y.c) && !y.c.is(x.c) && !/Texture/.test(x.c.name + y.c.name)) a.t = b.t = any('uniform'); } b.up = a; a.nul ||= b.nul; a.isEl ||= b.isEl; a.tested ||= b.tested; a.why ||= b.why; if (!a.name) a.name = b.name; const keep = path; if (a.name || b.name) path = a.name || b.name; unify(a.t, b.t, why); path = keep; return a; }
export function collapse(t, why) { // every element of the list has the same type
  t = find(t); if (t.k !== 'arr' || t.el) return t.el; const p = t.pos; t.el = els(new Slot('', new T())); t.pos = null;
  const ks = new Set(p.map((s) => { const x = find(slot(s).t); return x.k === 'bool' && x.lit === false ? 'bool' : x.k; }).filter((k) => k)); ks.delete('null');
  if (ks.size > 1 && !(ks.size === 2 && ks.has('num') && ks.has('bool')) && !(ks.size === 2 && ks.has('ta') && ks.has('arr'))) { t.el = els(new Slot('', any())); t.mixed = p; log.push({ mixed: true, why: why || t.why, text: 'mixed list ' + p.map((s) => show(slot(s).t, 2)).join(',') }); return t.el; }
  for (const s of p) mergeSlots(t.el, s, why); return t.el;
}
function bind(a, b) { // a disappears into b
  a.up = b; if (a.names) (b.names ||= []).push(...a.names); b.why ||= a.why; const w = a.wait; a.wait = null; if (b.k) wake(b, w); else if (w) (b.wait ||= []).push(...w);
}
export function setKind(t, u, why) { unify(t, u, why); }
export const own = (t) => { const k = find(t); if (k.k !== 'cls' || k.classRef) return t; const o = new T('cls', k.why); o.c = k.c; if (k.c.name === 'Uniform') k.arg ||= new Slot('value'); o.arg = k.arg; return o; }; // classes are not shared between places, so that one place can hold a more general one
export function unify(a, b, why, dir) { // dir: a is a value on its way to the place b
  a = find(a); b = find(b); if (a === b) return; stats.unify++; if (a.k === 'cls' && b.k === 'cls') { if (a.c === b.c) { if (a.arg && b.arg) { if (slot(a.arg) !== slot(b.arg)) mergeSlots(b.arg, a.arg, why); } else if (a.arg) b.arg = a.arg; else if (b.arg) a.arg = b.arg; return; } hooks.clsJoin(a, b, why, dir); return; } if (a.k === 'any' || b.k === 'any') { if (!a.k) { /* stays open: reads of anything */ } return; }
  if (dir && !a.k && b.k === 'cls' && b.c.kids.length) { const v = a, p = b; whenKnown(v, () => unify(v, p, why, true)); hooks.last(() => { if (find(v).k) return false; unify(v, p, why); return true; }); return; } // it may turn out to be something more special
  if (!a.k || !b.k) { if (a.k) [a, b] = [b, a]; // a is unknown
    const m = a.mem; a.mem = null; if (!b.k) { bind(a, b); if (m) { if (!b.mem) b.mem = m; else for (const [k, s] of m) { const o = b.mem.get(k); if (o) later(() => mergeSlots(o, s, why)); else b.mem.set(k, s); } } if (b.weak || a.weak) b.weak = [...(a.weak || []), ...(b.weak || [])]; return; }
    if (b.k === 'num' || b.k === 'bool' || b.k === 'str') { // plain values are copied: no lasting link
      a.k = b.k; a.why ||= why; const w = a.wait; a.wait = null; wake(a, w); if (m) for (const [k, s] of m) later(() => hooks.settleMember(a, k, s, why)); return; }
    if (b.k === 'cls' && !b.classRef) { if (b.c.name === 'Uniform') b.arg ||= new Slot('value'); a.k = 'cls'; a.c = b.c; a.arg = b.arg; a.why ||= why; const w = a.wait; a.wait = null; wake(a, w); if (m) for (const [k, s] of m) later(() => hooks.settleMember(a, k, s, why)); return; }
    bind(a, b); if (m) for (const [k, s] of m) later(() => hooks.settleMember(b, k, s, why)); return; }
  if ((isSay(a) && saying(b)) || (isSay(b) && saying(a))) { const f = a.k === 'fn' ? a : b.k === 'fn' ? b : null; if (f) { unify(slot(f.ret).t, str(), why); useFn(f); } return; }
  if (a.k === b.k) {
    switch (a.k) {
      case 'num': case 'bool': case 'str': return;
      case 'arr': { if (a.el && !b.el) collapse(b, why); if (b.el && !a.el) collapse(a, why); a.up = b; b.grow ||= a.grow; b.wait = null; if (a.grown || b.grown) b.grown = [...(a.grown || []), ...(b.grown || [])]; b.srcs = (a.srcs || b.srcs) ? [...(a.srcs || []), ...(b.srcs || [])] : null; if (b.el) { const x = a.el, y = b.el; later(() => mergeSlots(y, x, why)); } else { b.min = Math.min(a.min ?? 0, b.min ?? 0); for (let i = 0; i < a.pos.length; i++) { const s = a.pos[i]; if (b.pos[i]) { const o = b.pos[i]; later(() => mergeSlots(o, s, why)); } else b.pos[i] = s; } } return; }
      case 'ta': if (a.ta !== b.ta) { if (/Float/.test(a.ta) && /Float/.test(b.ta)) { a.up = b; return; } clash(a, b, why); } else a.up = b; return;
      case 'fn': { a.up = b; const n = Math.max(a.ps.length, b.ps.length); for (let i = 0; i < n; i++) { if (a.ps[i] && b.ps[i]) { const x = a.ps[i], y = b.ps[i]; later(() => mergeSlots(y, x, why)); } else if (a.ps[i]) b.ps[i] = a.ps[i]; } if (a.rest >= 0) b.rest = a.rest; const u = a.used || b.used; b.onUse.push(...a.onUse); { const x = a.ret, y = b.ret; later(() => mergeSlots(y, x, why)); } if (u) useFn(b, true); return; }
      case 'rec': { a.up = b; b.made.push(...a.made); if (a.names) (b.names ||= []).push(...a.names); for (const [k, s] of a.mem) { const o = b.mem.get(k); if (o) later(() => mergeSlots(o, s, why)); else b.mem.set(k, s); } if (a.ix) { if (b.ix) { const x = a.ix, y = b.ix; later(() => mergeSlots(y, x, why)); } else b.ix = a.ix; } b.ixNum ||= a.ixNum; b.hash ||= a.hash; b.opts ||= a.opts; return; }
      case 'map': a.up = b; mergeSlots(b.key, a.key, why); mergeSlots(b.val, a.val, why); return;
      case 'set': a.up = b; mergeSlots(b.key, a.key, why); return;
    }
  }
  const ks = a.k + ' ' + b.k; if (ks === 'num bool') { b.k = 'num'; return; } if (ks === 'bool num') { a.k = 'num'; return; }
  if (b.k === 'bool') [a, b] = [b, a]; if (a.k === 'bool' && a.lit === 'false') { return; } // "false" where a thing is expected: nothing
  if (b.k === 'arr') [a, b] = [b, a]; if (a.k === 'arr' && b.k === 'ta') { const e = collapse(a, why); unify(slot(e).t, num(), why); b.up = a; a.wasTa = b.ta; return; }
  if (b.k === 'rec') [a, b] = [b, a]; if (a.k === 'rec' && b.k === 'cls') { a.up = b; (b.recs ||= []).push(...a.made); if (!b.c.opts && a.made.length && b.c.name !== 'Uniforms' && b.c.name !== 'Uniform') log.push({ why, text: 'record into class ' + b.c.name + ': ' + [...a.mem.keys()].join(',') }); for (const [k, s] of a.mem) later(() => hooks.settleMember(b, k, s, why)); return; }
  if (a.k === 'rec' && !a.made.length && !a.ix && (b.k === 'arr' || b.k === 'ta' || b.k === 'fn' || b.k === 'map' || b.k === 'set' || b.k === 'str')) { a.up = b; for (const [k, s] of a.mem) later(() => hooks.settleMember(b, k, s, why)); return; }
  clash(a, b, why);
}
export function useFn(t, force) { t = find(t); if (t.k !== 'fn') return; if (t.used && !force) return; t.used = true; const l = t.onUse; t.onUse = []; for (const f of l) later(f); }
