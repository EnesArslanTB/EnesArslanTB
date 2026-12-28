// C# names of the types, and changes from one type into another
import { S, target } from './infer.mjs'; import * as Y from './types.mjs'; import { LIB, ty, split } from './lib.mjs'; import * as F from './flow.mjs';
const { slot, find } = Y; export const bad = []; export const tups = new Set(); export const where = { n: null, m: null };
export const at = () => `${where.m?.rel}:${where.n?.loc?.start.line}:${where.n?.loc?.start.column}`; export const note = (s) => { bad.push(at() + ' ' + s); };
const KW = new Set('abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while await var dynamic'.split(' '));
export const id = (s) => { s = s.replace(/\$/g, 'S_').replace(/[^\w\u00c0-\uffff]/g, '_'); if (/^\d/.test(s)) s = '_' + s; return KW.has(s) ? '@' + s : s; };
export const R = (c, t, p = 20, j = null, x) => { const r = { c, t, p, j }; return x ? Object.assign(r, x) : r; };
export const TA = { Float32Array: 'float', Float64Array: 'double', Uint8Array: 'byte', Uint8ClampedArray: 'byte', Int8Array: 'sbyte', Uint16Array: 'ushort', Int16Array: 'short', Uint32Array: 'uint', Int32Array: 'int' };
export const isNum = (t) => /^(double|int|float|uint|byte|sbyte|short|ushort|long)$/.test(t), small = (t) => /^(int|byte|sbyte|short|ushort)$/.test(t), isNul = (t) => t.endsWith('?'), bare = (t) => (t.endsWith('?') ? t.slice(0, -1) : t), isVal = (t) => isNum(t) || t === 'bool' || t.startsWith('Pair<');
export const elT = (t) => (t.endsWith('[]') ? t.slice(0, -2) : t.startsWith('Arr<') && t.endsWith('>') ? t.slice(4, -1) : null); export const isArr = (t) => t.startsWith('Arr<') && t.endsWith('>'), isTup = (t) => t.startsWith('Tup<') && t.endsWith('>');
export const wrap = (e, p) => (e.p < p ? '(' + e.c + ')' : e.c);
export const isDict = (t) => t.k === 'rec' && t.ix && !t.hetero && (t.dict || !t.mem.size || t.hash);
export function ct(t0) {
  const t = find(t0); if (t.ct) return t.ct; const keep = (s) => (t.ct = s); switch (t.k) {
    case '': return 'object'; case 'num': return 'double'; case 'str': return 'string'; case 'bool': return 'bool'; case 'any': return 'object'; case 'ta': return TA[t.ta] + '[]';
    case 'arr': { if (t.busy) return 'object'; t.busy = true; let r; if (t.el) { const e = ctS(t.el); r = t.grow ? `Arr<${e}>` : e + '[]'; } else { const l = t.pos.map(ctS), b = new Set(l.map(bare)); if (!l.length) r = t.grow ? 'Arr<object>' : 'object[]'; else if (b.size === 1) { const e = l.find(isNul) || l[0]; r = t.grow ? `Arr<${e}>` : e + '[]'; } else { r = `Tup<${l.join(',')}>`; tups.add(l.length); } } t.busy = false; return keep(r); }
    case 'map': return `JMap<${ct(slot(t.key).t)},${ctS(t.val)}>`; case 'set': return `JSet<${ct(slot(t.key).t)}>`; case 'fn': return dele(sig(t)); case 'rec': return isDict(t) ? `Dict<${ctS(t.ix)}>` : recName(t);
    case 'cls': { const c = t.c; if (c.name === 'Uniform') return t.arg ? `Uniform<${ctS(t.arg)}>` : 'Uniform'; return clsName(c); }
  } throw new Error('ct ' + t.k);
}
export const clsName = (c) => { while (c.gone) c = c.gone; if (c.cs) return c.cs; if (c.lib || !c.node) { return (c.cs = { Error: 'Exception', Regex: 'Re', Document: 'Document' }[c.name] || c.name); } return c.name; };
export function ctS(s0) { const s = slot(s0); if (s.cs) return s.cs; if (s.lib?.t) return libT(s.lib.t); const b = ct(s.t); return (b === 'double' || b === 'bool') && F.nullable(s) ? b + '?' : b; }
export const libT = (t) => t.replace(/'(\w+)/g, '$1');
export function sig(t) { t = find(t); if (t.sig) return t.sig; const s = (t.sig = { ps: [], ret: 'void', rest: t.rest ?? -1, t }); s.ps = Array.from(t.ps, (p) => (p ? ctS(p) : 'object')); if (t.used && find(slot(t.ret).t).k) s.ret = ctS(t.ret); if (t.decl?.async) { s.async = true; s.inner = s.ret; s.ret = s.ret === 'void' ? 'Task' : `Task<${s.ret}>`; } return s; }
export const dele = (s) => (s.ret === 'void' ? (s.ps.length ? `Action<${s.ps.join(',')}>` : 'Action') : `Func<${[...s.ps, s.ret].join(',')}>`);
export const undele = (t) => { if (t === 'Action') return { ps: [], ret: 'void', rest: -1 }; const m = t.match(/^(Action|Func)<(.*)>$/); if (!m) return null; const l = split(m[2]); return m[1] === 'Action' ? { ps: l, ret: 'void', rest: -1 } : { ps: l.slice(0, -1), ret: l[l.length - 1], rest: -1 }; };

// ---- names for the records
const used = new Set(); export const recs = []; const cap = (s) => s[0].toUpperCase() + s.slice(1);
export function nameRecs(taken) { // the name of a place that holds the record becomes its class name
  for (const c of taken) used.add(c); const votes = new Map(); const vote = (s, w) => { let t = find(slot(s).t); let nm = slot(s).name || s.name; for (let i = 0; i < 4 && t.k === 'arr' && t.el; i++) { t = find(slot(t.el).t); } if (t.k !== 'rec') { if (t.k === 'map') t = find(slot(t.val).t); if (t.k !== 'rec') return; } if (!nm || /^(arg|ret|k|v|value|cb)$/.test(nm)) return; let v = votes.get(t); if (!v) votes.set(t, v = new Map()); v.set(nm, (v.get(nm) || 0) + w); };
  for (const m of S.prog.order) if (!m.extern) for (const b of m.binds) if (b.kind !== 'import' && b.kind !== 'class') vote(Object.assign(b.slot, {}), b.name.length > 2 ? 3 : 1); for (const c of S.classes) for (const [k, e] of c.mem) { slot(e.slot).name ||= k; vote(e.slot, k.length > 2 ? 6 : 2); }
  for (const r of I_allRecs()) { const t = find(r); if (t.k !== 'rec') continue; for (const [k, s] of t.mem) { slot(s).name ||= k; vote(s, k.length > 2 ? 4 : 1); } } recs.votes = votes;
}
let I_allRecs; export const setAll = (f) => { I_allRecs = f; };
export function recName(t) { t = find(t); if (t.cname) return t.cname; const v = recs.votes?.get(t); let nm = v ? [...v].sort((a, b) => b[1] - a[1] || b[0].length - a[0].length)[0][0] : 'Item'; nm = 'R' + cap(id(nm.replace(/^@/, '')).replace(/^@/, '')); let n = nm, i = 2; while (used.has(n)) n = nm + i++; used.add(n); t.cname = n; recs.push(t); return n; }

// ---- the type of a value whose C# type is known
const memo = new Map(); const tupT = (s) => { const t = Y.lits([]); t.pos = split(s.slice(4, -1)).map((x) => { const q = new Y.Slot('', jt({ t: x })); q.cs = x; return q; }); t.min = t.pos.length; t.ct = s; return t; };
export function jt(e) { if (e.j) { const t = find(e.j); if (t.k && !(isTup(e.t) && !t.pos)) return t; } const s = bare(e.t); if (s === 'object' || s === 'null' || s === 'void') return Y.any(); let t = memo.get(s); if (!t) { if (isTup(s)) t = tupT(s); else try { t = ty(s.replace(/\bTask<(.*)>$/, '$1')); } catch { t = Y.any(); } memo.set(s, t); } return find(t); }
const zero = (t) => (t === 'bool' ? 'false' : t === 'double' ? '0.0' : '0');
export const dflt = (t) => (isNul(t) ? 'null' : t === 'bool' ? 'false' : isNum(t) ? (t === 'double' ? '0.0' : '0') : t.startsWith('Pair<') ? `default(${t})` : 'null');
const litAs = (v, t) => { if (t === 'double') return Number.isInteger(v) ? (Math.abs(v) < 1e15 ? v + '.0' : String(v)) : fmt(v); if (t === 'float') return Number.isInteger(v) && Math.abs(v) < 1e9 ? v + 'f' : fmt(v) + 'f'; return String(v); };
export const fmt = (v) => { const s = String(v); return s; };
function toNum(e, w) { // between kinds of numbers
  if (e.t === w) return e; if (e.lit !== undefined) { if (w === 'double' || w === 'float') return R(litAs(e.lit, w), w, e.lit < 0 ? 18 : 20, null, { lit: e.lit }); if (Number.isInteger(e.lit)) { const lo = { byte: 0, sbyte: -128, short: -32768, ushort: 0, int: -2147483648, uint: 0 }[w], hi = { byte: 255, sbyte: 127, short: 32767, ushort: 65535, int: 2147483647, uint: 4294967295 }[w]; if (e.lit >= lo && e.lit <= hi) return R(w === 'int' ? String(e.lit) : `(${w})${e.lit < 0 ? '(' + e.lit + ')' : e.lit}`, w, w === 'int' ? (e.lit < 0 ? 18 : 20) : 18, null, w === 'int' ? { lit: e.lit } : null); } }
  if (w === 'int' && small(e.t)) return R(e.c, 'int', e.p); if (/^(byte|sbyte|short|ushort)$/.test(w) && !small(e.t)) return R(`(${w})(int)${wrap(e, 18)}`, w, 18); if (w === 'uint' && !small(e.t)) return R(`(uint)(long)${wrap(e, 18)}`, w, 18); return R(`(${w})${wrap(e, 18)}`, w, 18);
}
export function truth(e) { // as a condition
  const t = e.t; if (t === 'bool') return e; if (t === 'bool?') return R(`${wrap(e, 12)} == true`, 'bool', 12); if (t === 'null') return R('false', 'bool'); if (t === 'double' || t === 'float' || t === 'double?' || t === 'string' || t === 'object') return R(`JS.T(${e.c})`, 'bool'); if (isNum(t)) return R(`${wrap(e, 13)} != 0`, 'bool', 12); if (isNum(bare(t))) return R(`JS.T((double?)${wrap(e, 18)})`, 'bool'); if (e.mg) return R('true', 'bool'); if (t === 'void') { note('nothing used as a condition: ' + e.c.slice(0, 60)); return R(`JS.No(${e.c})`, 'bool'); } return R(`${wrap(e, 12)} != null`, 'bool', 12);
}
const clsBy = (t) => { const m = t.match(/^(\w+)/)?.[1]; return S.classes.find((c) => clsName(c) === m) || LIB.get(m) || null; };
export let lamN = 0; export const tmp = () => '_' + ++lamN;
export function wrapFn(e, from, to) { const ps = to.ps.map(() => tmp()), a = from.ps.map((p, i) => (i < ps.length ? conv(R(ps[i], to.ps[i]), p).c : dflt(p))); const f = e.p >= 20 && !e.lam ? e.c : '(' + e.c + ')'; let call = R(`${f}(${a.join(', ')})`, from.ret); const body = to.ret === 'void' ? call.c : from.ret === 'void' ? `{ ${call.c}; return ${dflt(to.ret)}; }` : conv(call, to.ret).c; return R(`(${ps.map((p, i) => to.ps[i] + ' ' + p).join(', ')}) => ${body}`, dele(to), 4, null, { lam: true }); }
export function conv(e, w) {
  if (!w || w === e.t || w === 'void' || w === '?') { if (e.mg && w && w !== 'void' && w !== '?') return R(e.c, w, e.p, e.j); return e; }
  if (e.t === 'null') { if (isVal(w)) return R(dflt(w), w, 20); return R('null', w, 20, null, { nul: true }); }
  if (e.mg) { const to = undele(w), from = undele(e.t); if (w === 'object') return R(`(object)new ${e.t}(${e.c})`, w, 18); if (w === 'Say') { const l = from.ps.length || from.ret !== 'string' ? wrapFn(e, from, { ps: [], ret: 'string' }) : e; return R(`new Say(${l.c})`, 'Say'); } if (to && from) return wrapFn(e, from, to); }
  if (e.c === 'false' && e.t === 'bool' && !isNum(bare(w)) && !/^(bool\??|string|object|Say)$/.test(w)) return R('null', w, 20, null, { nul: true });
  const eb = bare(e.t), wb = bare(w), en = isNul(e.t), wn = isNul(w);
  if (w === 'bool') return truth(e); if (isNum(wb) && isNum(eb)) { if (en) { if (wn) return eb === wb ? e : R(`(${w})${wrap(e, 18)}`, w, 18); return conv(R(`${wrap(e, 7)} ?? ${zero(eb)}`, eb, 6), w); } if (wn) { const x = toNum(e, wb); return R(`(${w})${x.lit < 0 ? '(' + x.c + ')' : wrap(x, 18)}`, w, 18); } return toNum(e, w); }
  if (w === 'bool?') { const x = truth(e); return R(`(bool?)${wrap(x, 18)}`, w, 18); }
  if (isNum(wb)) { if (eb === 'bool') { const x = R(`${wrap(truth(e), 6)} ? ${litAs(1, wb)} : ${litAs(0, wb)}`, wb, 5); return conv(x, w); } if (e.t === 'string') return conv(R(`JS.Num(${e.c})`, 'double'), w); if (e.t === 'object') return conv(R(wn ? `JS.To<double?>(${e.c})` : `JS.To<double>(${e.c})`, wn ? 'double?' : 'double'), w); }
  if (w === 'string') { if (isNum(eb) || eb === 'bool') return R(`JS.Str(${small(eb) ? e.c : en ? e.c : toNumD(e).c})`, w); if (e.t === 'object') return R(`JS.Text(${e.c})`, w); if (e.t === 'Say') return R(`${wrap(e, 20)}.Get()`, w); return R(`JS.Str((object)${wrap(e, 18)})`, w); }
  if (w === 'Say') { if (e.t === 'string') return R(`(Say)${wrap(e, 18)}`, w, 18); const f = undele(e.t); if (f) return R(`new Say(${f.ps.length || f.ret !== 'string' ? wrapFn(e, f, { ps: [], ret: 'string' }).c : e.c})`, w); }
  if (/^IEnumerable</.test(w) && elT(e.t) === w.slice(12, -1)) return R(e.c, w, e.p, e.j);
  if (w === 'object' || w === 'IArr' || w === 'IDictObj') { const x = isNum(eb) && !en ? toNum(e, 'double') : e; return R(`(object)${wrap(x, 18)}`, 'object', 18, null); }
  if (e.t === 'object') return R(`JS.To<${w}>(${e.c})`, w);
  const wl = elT(w), el = elT(e.t); if (w === 'Array') return el ? R(isArr(e.t) ? `JS.A(${e.c})` : e.c, w, 20) : R(`JS.To<Array>(${e.c})`, w);
  if (wl && el) { if (wl === el) return R(isArr(w) ? `JS.L(${e.c})` : `JS.A(${e.c})`, w); if (isNum(wl) && isNum(el)) { const f = { float: 'F32', double: 'F64', byte: 'U8', ushort: 'U16', uint: 'U32', sbyte: 'I8', short: 'I16', int: 'I4' }[wl]; const x = R(`JS.${f}(${isArr(e.t) ? `JS.A(${e.c})` : e.c})`, wl + '[]'); return isArr(w) ? R(`JS.L(${x.c})`, w) : x; } if (bare(wl) === bare(el)) return R(`JS.${isNul(wl) ? 'Maybe' : 'Sure'}(${isArr(e.t) ? `JS.A(${e.c})` : e.c})`, w); if (isArr(w) !== isArr(e.t) || true) { note(`list ${e.t} -> ${w}: ${e.c.slice(0, 60)}`); return R(`JS.To<${w}>(${e.c})`, w); } }
  if (wl && /^(JSet|JMap)</.test(e.t)) return conv(R(`JS.A(${e.c})`, wl + '[]'), w);
  const to = undele(w), from = undele(e.t); if (to && from) return wrapFn(e, from, to);
  if (/^Uniform</.test(w) && /^Uniform/.test(e.t)) return R(`(${w})(Uniform)${wrap(e, 18)}`, w, 18);
  const a = clsBy(eb), b = clsBy(wb); if (a && b) { if (a.is(b)) return R(e.c, w, e.p, e.j, { mg: undefined }); if (b.is(a)) return R(`(${w})${wrap(e, 18)}`, w, 18); }
  note(`${e.t} -> ${w}: ${e.c.slice(0, 70)}`); return R(`JS.To<${w}>(${e.c})`, w);
}
export const toNumD = (e) => (isNum(e.t) ? toNum(e, 'double') : conv(e, 'double'));
