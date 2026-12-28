// notes: common bases, records with free names of several kinds
import { load } from './load.mjs'; import * as I from './infer.mjs'; import * as Y from './types.mjs'; import { PATCHES, EXTERN, MACROS, HINTS } from './patches.mjs';
const p = load('main.js', PATCHES, new Set(Object.keys(EXTERN)), MACROS); const S = I.infer(p, EXTERN, HINTS); const src = (w) => { if (!w || !w.n) return ''; const s = w.m.src; return s ? s.slice(Math.max(0, w.n.start - 40), Math.min(w.n.end, w.n.start + 90)).replace(/\s+/g, ' ') : ''; };
for (const x of Y.log.filter((x) => x.note)) console.log(I.W2(x.why), '|', x.text.slice(0, 260), '|', src(x.why));
