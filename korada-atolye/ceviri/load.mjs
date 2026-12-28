// Reads the game's modules, applies the small text patches, parses them and finds out which name means what.
import * as acorn from 'acorn'; import fs from 'fs'; import path from 'path'; import { Slot } from './types.mjs';
export const ROOT = '/home/user/EnesArslanTB/korada/js';
export class Binding { constructor(name, kind, mod, node, scope) { this.name = name; this.kind = kind; this.mod = mod; this.node = node; this.scope = scope; this.slot = new Slot(name); this.refs = 0; this.sets = 0; this.captured = false; this.exported = false; } }
class Scope { constructor(up, type, fn) { this.up = up; this.type = type; this.fn = fn; this.m = new Map(); this.kids = []; if (up) up.kids.push(this); } get(n) { for (let s = this; s; s = s.up) { const b = s.m.get(n); if (b) return b; } return null; } }
export function pats(p, f) { if (!p) return; switch (p.type) { case 'Identifier': f(p); break; case 'ObjectPattern': for (const q of p.properties) pats(q.type === 'RestElement' ? q.argument : q.value, f); break; case 'ArrayPattern': for (const e of p.elements) pats(e, f); break; case 'AssignmentPattern': pats(p.left, f); break; case 'RestElement': pats(p.argument, f); break; case 'MemberExpression': break; default: throw new Error('pattern ' + p.type); } }
const eachNode = (n, f, up) => { if (!n || typeof n !== 'object') return; if (Array.isArray(n)) { for (const x of n) eachNode(x, f, up); return; } if (!n.type) return; f(n, up); for (const k in n) if (k !== 'loc') eachNode(n[k], f, n); };
const copy = (n, from, to) => { if (!n || typeof n !== 'object') return n; if (Array.isArray(n)) return n.map((x) => copy(x, from, to)); if (n.type === 'Identifier' && n.name === from) return to; const o = {}; for (const k in n) o[k] = k === 'loc' ? n[k] : copy(n[k], from, to); return o; };
function expand(ast, name) { // const V = (v) => ({ value: v }): used with values of many types, so every call is replaced by its result
  let def = null; eachNode(ast, (n) => { if (n.type === 'VariableDeclaration') { const i = n.declarations.findIndex((d) => d.id.name === name && d.init?.type === 'ArrowFunctionExpression' && d.init.params.length === 1); if (i >= 0) { def = n.declarations[i].init; n.declarations.splice(i, 1); } } }); if (!def) throw new Error('macro ' + name);
  eachNode(ast, (n) => { if (n.type === 'CallExpression' && n.callee.type === 'Identifier' && n.callee.name === name) { const r = copy(def.body, def.params[0].name, n.arguments[0] || { type: 'Literal', value: null, start: n.start, end: n.end, loc: n.loc }), at = { start: n.start, end: n.end, loc: n.loc }; for (const k in n) delete n[k]; Object.assign(n, r, at); } });
}
export const EXTRA = new Map(); // modules that exist only in the C# version
export function load(entry, patches, extern, macros = []) {
  const mods = new Map(), order = [], used = new Set();
  const read = (rel) => {
    let m = mods.get(rel); if (m) return m; m = { rel, name: rel.replace(/\.js$/, '').replace(/.*\//, ''), exports: new Map(), extern: extern.has(rel), deps: [] }; mods.set(rel, m); if (m.extern) { order.push(m); return m; }
    let src = EXTRA.get(rel) ?? fs.readFileSync(path.join(ROOT, rel), 'utf8'); for (const p of patches) if (p.file === rel) { used.add(p); if (p.from instanceof RegExp) { const c = (src.match(p.from) || []).length; if (p.n === -1 ? false : p.n === 0 ? !c : c !== (p.n || 1)) throw new Error(`patch for ${rel} fits ${c} times: ${p.from}`); src = src.replace(p.from, p.to); continue; } const n = src.split(p.from).length - 1; if (p.n === -1 ? !n : n !== (p.n || 1)) throw new Error(`patch for ${rel} fits ${n} times: ${p.from.slice(0, 90)}`); src = src.split(p.from).join(p.to); }
    m.src = src; m.comments = []; try { m.ast = acorn.parse(src, { ecmaVersion: 2024, sourceType: 'module', locations: true, onComment: m.comments }); } catch (e) { throw new Error(rel + ': ' + e.message + '\n' + src.split('\n')[e.loc?.line - 1]?.slice(Math.max(0, e.loc.column - 80), e.loc.column + 60)); }
    for (const [f, name] of macros) if (f === rel) expand(m.ast, name); eachNode(m.ast, (n) => { if (n.type === 'CallExpression' && rel === 'gfx/pipeline.js' && n.callee.name === 'u' && n.arguments.length === 3 && n.arguments[1].type === 'Literal') { const at = { start: n.start, end: n.end, loc: n.loc }, I = (name) => ({ type: 'Identifier', name, ...at }), M = (object, k) => ({ type: 'MemberExpression', object, property: I(k), computed: false, optional: false, ...at }), a = n.arguments; delete n.callee; delete n.arguments; delete n.optional; Object.assign(n, { type: 'AssignmentExpression', operator: '=', left: M(M(M(a[0], 'uniforms'), a[1].value), 'value'), right: a[2] }); } else if (n.type === 'CallExpression' && n.callee.name === 'uni' && n.arguments[0]?.type === 'ObjectExpression') { const at = { start: n.start, end: n.end, loc: n.loc }, I = (name) => ({ type: 'Identifier', name, ...at }); n.callee = { type: 'MemberExpression', object: I('Object'), property: I('assign'), computed: false, optional: false, ...at }; for (const p of n.arguments[0].properties) p.value = { type: 'ObjectExpression', properties: [{ type: 'Property', key: I('value'), value: p.value, kind: 'init', computed: false, method: false, shorthand: false, ...at }], start: p.value.start, end: p.value.end, loc: p.value.loc }; for (const p of n.arguments[0].properties) p.shorthand = false; n.arguments.unshift(I('U')); } });
    for (const n of m.ast.body) if (/^(Import|Export(Named|All))Declaration$/.test(n.type) && n.source && n.source.value !== 'three') { const r = path.join(path.dirname(rel), n.source.value); n.from = r; m.deps.push(r); }
    for (const d of m.deps) read(d); order.push(m); return m;
  }; read(entry); for (const p of patches) if (!used.has(p)) console.log('patch not used:', p.file, String(p.from).slice(0, 60));
  for (const m of order) if (!m.extern) scopes(m, mods);
  return { mods, order };
}
function scopes(m, mods) {
  const top = m.scope = new Scope(null, 'module', null); m.binds = []; m.fns = [];
  const decl = (id, kind, sc) => { const o = sc.m.get(id.name); if (o) { id.b = o; return o; } const b = new Binding(id.name, kind, m, id, sc); sc.m.set(id.name, b); id.b = b; m.binds.push(b); return b; };
  const hoist = (body, sc) => { for (const s of body) { const d = /^Export/.test(s.type) ? s.declaration : s; if (!d) continue; if (d.type === 'FunctionDeclaration') { const b = decl(d.id, 'function', sc); b.decl = d; if (d !== s) b.exported = true; } else if (d.type === 'ClassDeclaration') { const b = decl(d.id, 'class', sc); b.decl = d; if (d !== s) b.exported = true; } else if (d.type === 'VariableDeclaration') for (const v of d.declarations) pats(v.id, (id) => { const b = decl(id, d.kind, sc); b.decl = v; if (d !== s) b.exported = true; }); } };
  const ref = (id, sc, set) => { const b = sc.get(id.name); id.b = b || null; if (b) { b.refs++; if (id.start < (b.first ?? 1e9)) b.first = id.start; if (set) b.sets++; if (b.scope.type !== 'module') { let f = sc; while (f && f.type !== 'function' && f !== b.scope) f = f.up; if (f !== b.scope && f && f.type === 'function' && f !== fnOf(b.scope)) { b.captured = true; if (set) b.setInside = true; } } } id.sc = sc; };
  const fnOf = (s) => { while (s && s.type !== 'function' && s.type !== 'module') s = s.up; return s; };
  const pat = (p, sc, kind) => { switch (p?.type) { case undefined: return; case 'Identifier': if (kind) { if (!p.b) decl(p, kind, sc); } else ref(p, sc, true); return; case 'ObjectPattern': for (const q of p.properties) { if (q.type === 'RestElement') pat(q.argument, sc, kind); else { if (q.computed) go(q.key, sc); pat(q.value, sc, kind); } } return; case 'ArrayPattern': for (const e of p.elements) if (e) pat(e, sc, kind); return; case 'AssignmentPattern': pat(p.left, sc, kind); go(p.right, sc); return; case 'RestElement': pat(p.argument, sc, kind); return; case 'MemberExpression': go(p, sc); return; } };
  const func = (n, sc) => { const s = new Scope(sc, 'function', n); n.scope = s; n.mod = m; m.fns.push(n); for (const p of n.params) pats(p, (id) => decl(id, 'param', s)); for (const p of n.params) pat(p, s, 'param'); if (n.body.type === 'BlockStatement') { hoist(n.body.body, s); for (const x of n.body.body) go(x, s); } else go(n.body, s); };
  const go = (n, sc) => {
    if (!n) return; if (Array.isArray(n)) { for (const x of n) go(x, sc); return; }
    switch (n.type) {
      case 'Program': hoist(n.body, sc); for (const x of n.body) go(x, sc); return;
      case 'ImportDeclaration': for (const s of n.specifiers) { const b = decl(s.local, 'import', sc); b.from = n.source.value === 'three' ? 'three' : n.from; b.imp = s.type === 'ImportNamespaceSpecifier' ? '*' : s.type === 'ImportDefaultSpecifier' ? 'default' : s.imported.name; } return;
      case 'ExportNamedDeclaration': if (n.declaration) go(n.declaration, sc); else for (const s of n.specifiers) { if (n.from) m.exports.set(s.exported.name, { from: n.from, name: s.local.name }); else { const b = sc.get(s.local.name); b.exported = true; m.exports.set(s.exported.name, b); } } if (n.declaration) { const add = (id) => m.exports.set(id.name, id.b); if (n.declaration.id) add(n.declaration.id); else for (const v of n.declaration.declarations) pats(v.id, add); } return;
      case 'ExportDefaultDeclaration': go(n.declaration, sc); return;
      case 'BlockStatement': { const s = new Scope(sc, 'block'); n.scope = s; hoist(n.body, s); for (const x of n.body) go(x, s); return; }
      case 'ForStatement': { const s = new Scope(sc, 'block'); n.scope = s; if (n.init?.type === 'VariableDeclaration') hoist([n.init], s); go(n.init, s); go(n.test, s); go(n.update, s); go(n.body, s); return; }
      case 'ForOfStatement': case 'ForInStatement': { go(n.right, sc); const s = new Scope(sc, 'block'); n.scope = s; if (n.left.type === 'VariableDeclaration') { hoist([n.left], s); for (const v of n.left.declarations) pat(v.id, s, n.left.kind); } else pat(n.left, s, null); go(n.body, s); return; }
      case 'SwitchStatement': { go(n.discriminant, sc); const s = new Scope(sc, 'block'); n.scope = s; hoist(n.cases.flatMap((c) => c.consequent), s); for (const c of n.cases) { go(c.test, s); go(c.consequent, s); } return; }
      case 'VariableDeclaration': for (const v of n.declarations) { go(v.init, sc); pat(v.id, sc, n.kind); } return;
      case 'FunctionDeclaration': case 'FunctionExpression': case 'ArrowFunctionExpression': func(n, sc); return;
      case 'ClassDeclaration': case 'ClassExpression': n.mod = m; go(n.superClass, sc); for (const e of n.body.body) { if (e.computed) go(e.key, sc); if (e.value) go(e.value, sc); } return;
      case 'CatchClause': { const s = new Scope(sc, 'block'); n.scope = s; if (n.param) pat(n.param, s, 'let'); hoist(n.body.body, s); n.body.scope = s; for (const x of n.body.body) go(x, s); return; }
      case 'Identifier': ref(n, sc, false); return;
      case 'MemberExpression': go(n.object, sc); if (n.computed) go(n.property, sc); return;
      case 'Property': if (n.computed) go(n.key, sc); go(n.value, sc); return;
      case 'AssignmentExpression': go(n.right, sc); if (n.left.type === 'Identifier') ref(n.left, sc, true); else pat(n.left, sc, null); return;
      case 'UpdateExpression': if (n.argument.type === 'Identifier') ref(n.argument, sc, true); else go(n.argument, sc); return;
      case 'LabeledStatement': go(n.body, sc); return; case 'BreakStatement': case 'ContinueStatement': return; case 'MetaProperty': return;
      default: for (const k in n) { if (k === 'type' || k === 'loc' || k === 'start' || k === 'end' || k === 'b' || k === 'sc' || k === 'scope' || k === 'mod') continue; const v = n[k]; if (v && typeof v === 'object' && (Array.isArray(v) || v.type)) go(v, sc); }
    }
  }; go(m.ast, top);
}
export function resolve(prog, b) { // follows imports to the real binding, or {extern, name}
  while (b && b.kind === 'import') { if (b.from === 'three') return { three: b.imp }; const m = prog.mods.get(b.from); if (m.extern) return { extern: m, name: b.imp }; if (b.imp === '*') return { module: m }; let e = m.exports.get(b.imp); if (!e) throw new Error(`${b.mod.rel} imports ${b.imp} from ${b.from}: not there`); if (e.from) { const m2 = prog.mods.get(e.from); if (m2.extern) return { extern: m2, name: e.name }; e = m2.exports.get(e.name); } b = e; } return b;
}
