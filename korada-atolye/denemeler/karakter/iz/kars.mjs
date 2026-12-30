/* the packs' points as plain numbers for the comparison with the original file */
import fs from 'node:fs'; const [, , GAME, OUT] = process.argv; globalThis.fetch = async (u) => new Response(fs.readFileSync(u)); const { loadPack } = await import('./pack.mjs'); const o = {};
for (const f of ['hero', 'wear']) { const A = await loadPack(`${GAME}/data/${f}.png`); for (const g of Object.keys(A.g)) { const M = A.mesh(g); o[g] = { p: Array.from(M.p, (x) => +x.toFixed(6)), i: Array.from(M.i) }; } } fs.writeFileSync(OUT, JSON.stringify(o));
