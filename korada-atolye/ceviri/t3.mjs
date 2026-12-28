import { load } from './load.mjs'; import * as I from './infer.mjs'; import * as Y from './types.mjs'; import { PATCHES, EXTERN, MACROS, HINTS } from './patches.mjs';
const p = load('main.js', PATCHES, new Set(Object.keys(EXTERN)), MACROS); const S = I.infer(p, EXTERN, HINTS); const l = Y.log.filter((x) => !x.note); console.log(l.length, 'clashes'); const by = new Map();
for (const x of l) { const k = x.text.replace(/\d+/g, '#').slice(0, 110); const e = by.get(k) || by.set(k, []).get(k); e.push(I.W2(x.why)); }
for (const [k, e] of [...by].sort((a, b) => b[1].length - a[1].length).slice(0, +(process.argv[2] || 60))) console.log(e.length, k, ' @', e.slice(0, 3).join(' '));
