// The other languages of KAMODA. The game is written in Turkish; this makes a second js folder out of it with every text a player can read replaced from a table.
//   node dil.mjs list [all]     texts without a translation, file by file (all: every text)
//   node dil.mjs make           writes ../korada/js-en
//   node dil.mjs words          short words the search leaves out, to look through by eye
// en.json: { "Turkish text": "English text" }. {0} {1} … stand for the values inside a text; they may change places. A key "file.js|text" is only for that file.
import fs from 'fs'; import path from 'path'; import { fileURLToPath } from 'url'; import { createRequire } from 'module';
const HERE = path.dirname(fileURLToPath(import.meta.url)), R = path.join(HERE, '../korada/js/'), OUT = path.join(HERE, '../korada/js-en/'); const req = createRequire(process.env.ACORN || import.meta.url); const acorn = req('acorn');
const walkDir = (d, o = []) => { for (const f of fs.readdirSync(d).sort()) { const p = path.join(d, f); if (fs.statSync(p).isDirectory()) walkDir(p, o); else o.push(p); } return o; };
const files = walkDir(R).map((p) => path.relative(R, p).split(path.sep).join('/'));
const J = (f, d) => (fs.existsSync(path.join(HERE, f)) ? JSON.parse(fs.readFileSync(path.join(HERE, f), 'utf8')) : d); const TABLE = J('en.json', {}), SKIP = new Set(J('atla.json', [])), FIX = J('en-kod.json', []);
const CODE = /void main|gl_[A-Z]|\bvec[234]\b|\buniform\b|#(?:define|ifn?def|endif)|\bfloat\b|\bmat3\b/, LET = /[a-zA-ZçğıöşüÇĞİÖŞÜâîû]/;
const KEYS = /^(Key[A-Z]|Arrow\w+|(Control|Shift|Alt)\w*|Digit\d|Escape|Space|Tab|Enter|\w+Error|Float\w+|Uint\w+)$/; const visible = (s) => { const t = s.replace(/\{\d+\}/g, ' ').trim(); if (!LET.test(t) || KEYS.test(t)) return false; return /[çğıöşüÇĞİÖŞÜâîû]/.test(t) || /\{\d+\}[.,:]?\s+[a-z]{3,}|[a-z]{3,}\s+\{\d+\}/.test(s) || /[a-zA-Z]{2,}[.,!?:]?\s+[a-zA-Z]{2,}/.test(t) || /^[“"(]?[A-ZÇĞİÖŞÜ][a-zçğıöşü]{2,}/.test(t); };
// a text with tags is cut into the pieces between them; attributes that are shown count too
function pieces(s) { const o = []; let i = 0; const re = /<[^<>]*>/g; let m; const run = (a, b) => { const x = s.slice(a, b), l = x.match(/^\s*/)[0].length, r = x.match(/\s*$/)[0].length; if (x.trim()) o.push([a + l, b - r]); }; while ((m = re.exec(s))) { run(i, m.index); for (const a of m[0].matchAll(/(?:title|data-tip|aria-label|placeholder|alt|data-t)="([^"]*)"/g)) { const at = m.index + a.index + a[0].indexOf('"') + 1; if (a[1].trim()) o.push([at, at + a[1].length]); } i = m.index + m[0].length; } run(i, s.length); return o; }
const isTag = (s) => /<[a-zA-Z\/!][^<>]*>/.test(s);
export function scan(rel) {
  const src = fs.readFileSync(R + rel, 'utf8'), ast = acorn.parse(src, { ecmaVersion: 'latest', sourceType: 'module' }), hits = [];
  const go = (n, up, key) => { if (!n || typeof n !== 'object') return; if (Array.isArray(n)) { n.forEach((x) => go(x, up, key)); return; } if (!n.type) return; if (n.type === 'ImportDeclaration' || (n.type.startsWith('Export') && n.source)) { if (n.declaration) go(n.declaration, n); return; }
    if (n.type === 'Literal' && typeof n.value === 'string' && !(up?.type === 'Property' && key === 'key') && !CODE.test(n.value)) hits.push({ n, text: n.value, ex: [] });
    if (n.type === 'TemplateLiteral' && up?.type !== 'TaggedTemplateExpression') { let s = ''; n.quasis.forEach((q, i) => { s += q.value.cooked + (i < n.expressions.length ? `{${i}}` : ''); }); if (!CODE.test(s)) hits.push({ n, text: s, ex: n.expressions }); }
    for (const k in n) if (k !== 'type' && k !== 'start' && k !== 'end') go(n[k], n, k); };
  go(ast, null, ''); return { src, hits };
}
const look = (rel, t) => TABLE[rel + '|' + t] ?? TABLE[t]; const units = (h) => (isTag(h.text) ? pieces(h.text) : [[0, h.text.length]].map(([a, b]) => { const x = h.text; return [a + x.match(/^\s*/)[0].length, b - x.match(/\s*$/)[0].length]; })).map(([a, b]) => ({ a, b, t: h.text.slice(a, b) }));
const cmd = process.argv[2]; const quote = (s) => "'" + s.replace(/\\/g, '\\\\').replace(/'/g, "\\'").replace(/\n/g, '\\n') + "'";
if (cmd === 'list' || cmd === 'words') {
  const seen = new Set(); let total = 0; for (const rel of files) { if (!rel.endsWith('.js') || /lib\/|gfx\/glsl/.test(rel)) continue; const { src, hits } = scan(rel); const out = []; for (const h of hits) for (const u of units(h)) { const v = visible(u.t); if (cmd === 'words') { if (v || !LET.test(u.t) || u.t.length > 40 || TABLE[u.t] || SKIP.has(u.t) || seen.has(u.t)) continue; seen.add(u.t); out.push(u.t); continue; } if (!v || SKIP.has(u.t) || SKIP.has(rel + '|' + u.t) || seen.has(u.t)) continue; if (process.argv[3] !== 'all' && look(rel, u.t) !== undefined) continue; seen.add(u.t); total += u.t.length; const ex = [...u.t.matchAll(/\{(\d+)\}/g)].map((m) => src.slice(h.ex[+m[1]].start, h.ex[+m[1]].end).replace(/\s+/g, ' ').slice(0, 60)); out.push(u.t.replace(/\n/g, '\\n') + (ex.length ? '   ## ' + ex.join(' ¦ ') : '')); }
    if (out.length) console.log(cmd === 'words' ? `# ${rel}: ${out.join(' · ')}` : `# ${rel}\n${out.join('\n')}`); }
  if (cmd === 'list') console.log(`## ${seen.size} texts, ${total} signs`);
}
if (cmd === 'make') {
  fs.rmSync(OUT, { recursive: true, force: true }); let miss = 0, put = 0; const used = new Set(); for (const rel of files) {
    const to = OUT + rel; fs.mkdirSync(path.dirname(to), { recursive: true }); if (!rel.endsWith('.js') || /lib\//.test(rel)) { fs.copyFileSync(R + rel, to); continue; }
    const { src, hits } = scan(rel); const cuts = []; // from the inside out: what stands inside a value is translated first
    const render = (a, b) => { let s = '', i = a; for (const c of cuts.filter((c) => c.a >= a && c.b <= b && !cuts.some((d) => d !== c && d.a <= c.a && d.b >= c.b && d.a >= a && d.b <= b && (d.a < c.a || d.b > c.b))).sort((x, y) => x.a - y.a)) { s += src.slice(i, c.a) + c.f(); i = c.b; } return s + src.slice(i, b); };
    for (const h of hits) { const us = units(h).filter((u) => LET.test(u.t)), tr = us.map((u) => look(rel, u.t)); us.forEach((u, i) => { if (tr[i] !== undefined) used.add(TABLE[rel + '|' + u.t] !== undefined ? rel + '|' + u.t : u.t); else if (visible(u.t) && !SKIP.has(u.t) && !SKIP.has(rel + '|' + u.t)) { miss++; console.log('no translation', rel, JSON.stringify(u.t.slice(0, 90))); } }); if (tr.every((x) => x === undefined)) continue; put++;
      let t = '', i = 0; us.forEach((u, k) => { t += h.text.slice(i, u.a) + (tr[k] ?? u.t); i = u.b; }); t += h.text.slice(i);
      cuts.push({ a: h.n.start, b: h.n.end, f: () => (h.n.type === 'Literal' ? quote(t) : '`' + t.split(/(\{\d+\})/).map((x) => { const m = x.match(/^\{(\d+)\}$/); return m ? '${' + render(h.ex[+m[1]].start, h.ex[+m[1]].end) + '}' : x.replace(/\\/g, '\\\\').replace(/`/g, '\\`').replace(/\$\{/g, '\\${'); }).join('') + '`') }); }
    let o = render(0, src.length); for (const [f, a, b, n = 1] of FIX) if (f === rel) { const c = o.split(a).length - 1; if (c !== n) { console.log('place not found', rel, c, JSON.stringify(a.slice(0, 80))); miss++; } o = o.split(a).join(b); } try { acorn.parse(o, { ecmaVersion: 'latest', sourceType: 'module' }); } catch (e) { console.log('BROKEN', rel, e.message, o.slice(Math.max(0, e.pos - 80), e.pos + 40)); miss++; } fs.writeFileSync(to, o);
  }
  const idle = Object.keys(TABLE).filter((k) => !used.has(k)); if (idle.length) console.log('not used:', idle.slice(0, 40).join(' ¦ ')); console.log(`${put} texts placed, ${miss} faults`); process.exit(miss ? 1 : 0);
}
