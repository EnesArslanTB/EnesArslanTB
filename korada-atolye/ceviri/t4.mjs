// the first clashes in time order, with the line of code
import { load } from './load.mjs'; import * as I from './infer.mjs'; import * as Y from './types.mjs'; import { PATCHES, EXTERN, MACROS, HINTS } from './patches.mjs';
const p = load('main.js', PATCHES, new Set(Object.keys(EXTERN)), MACROS); const S = I.infer(p, EXTERN, HINTS); const l = Y.log.filter((x) => !x.note); const from = +(process.argv[2] || 0), n = +(process.argv[3] || 40);
const src = (w) => { if (!w || !w.n) return ''; const m = w.m, s = m.src; return s ? s.slice(Math.max(0, w.n.start - 10), Math.min(w.n.end, w.n.start + 90)).replace(/\s+/g, ' ') : ''; };
let last = ''; let c = 0; for (const x of l.slice(from)) { const k = I.W2(x.why) + x.text; if (k === last) continue; last = k; console.log(I.W2(x.why), '|', x.text.slice(0, 200), '|', src(x.why)); if (++c >= n) break; }
console.log(l.length);
