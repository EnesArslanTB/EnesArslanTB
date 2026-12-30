/* is anything of the old character left? every mesh of the new packs against every mesh of the old packs: how many of its triangles have the same three corners (within 0.1 mm) and how many points lie on an old point. usage: node iz.mjs <old game> <new game> */
import fs from 'node:fs'; const [, , OLD, NEW] = process.argv; globalThis.fetch = async (u) => new Response(fs.readFileSync(u));
fs.writeFileSync(new URL('./pack.mjs', import.meta.url), fs.readFileSync(NEW + '/js/core/pack.js')); const { loadPack } = await import('./pack.mjs');
const cell = (x, y, z) => `${Math.round(x * 2500)},${Math.round(y * 2500)},${Math.round(z * 2500)}`; // 0.4 mm cells
const near = (H, p, i, e) => { for (let a = -1; a < 2; a++) for (let b = -1; b < 2; b++) for (let c = -1; c < 2; c++) { const l = H.get(`${Math.round(p[i] * 2500) + a},${Math.round(p[i + 1] * 2500) + b},${Math.round(p[i + 2] * 2500) + c}`); if (l) for (const q of l) if (Math.hypot(q[0] - p[i], q[1] - p[i + 1], q[2] - p[i + 2]) < e) return q[3]; } return -1; };
for (const f of ['hero', 'wear']) {
  const A = await loadPack(`${OLD}/data/${f}.png`), B = await loadPack(`${NEW}/data/${f}.png`), ga = Object.keys(A.g), gb = Object.keys(B.g); console.log(`== ${f}: old ${ga.length} meshes, new ${gb.length}`);
  for (const g of gb) {
    const M = B.mesh(g), n = M.p.length / 3; let best = [0, '-', 0]; const o = A.g[g] ? [g] : ga;
    for (const h of o) { const O = A.mesh(h), H = new Map(), wid = new Map(); let id = 0; const Q = new Int32Array(O.p.length / 3); for (let i = 0; i < O.p.length; i += 3) { const w = cell(O.p[i], O.p[i + 1], O.p[i + 2]); let v = wid.get(w); if (v === undefined) { wid.set(w, v = id++); (H.get(w) || (H.set(w, []), H.get(w))).push([O.p[i], O.p[i + 1], O.p[i + 2], v]); } Q[i / 3] = v; }
      const T = new Set(); for (let t = 0; t < O.i.length; t += 3) T.add([Q[O.i[t]], Q[O.i[t + 1]], Q[O.i[t + 2]]].sort((x, y) => x - y).join()); const at = new Int32Array(n); let hit = 0; for (let i = 0; i < n; i++) { at[i] = near(H, M.p, i * 3, 1e-4); if (at[i] >= 0) hit++; }
      let same = 0; for (let t = 0; t < M.i.length; t += 3) { const k = [at[M.i[t]], at[M.i[t + 1]], at[M.i[t + 2]]]; if (k[0] >= 0 && k[1] >= 0 && k[2] >= 0 && T.has(k.sort((x, y) => x - y).join())) same++; } if (hit / n > best[0] || same > best[2]) best = [hit / n, h, same]; }
    console.log(g.padEnd(18), 'points', String(n).padStart(6), 'triangles', String(M.i.length / 3).padStart(6), '| on an old point', (best[0] * 100).toFixed(2).padStart(6) + ' %', '| same triangles', String(best[2]).padStart(5));
  }
}
const A = await loadPack(`${OLD}/data/hero.png`), B = await loadPack(`${NEW}/data/hero.png`); let same = 0, all = 0; const diff = [];
for (const k of Object.keys(B.m)) { const a = A.m[k] ? A.get(k) : null, b = B.get(k); all++; if (a && a.length === b.length && a.every((v, i) => v === b[i])) same++; else diff.push(k + (a ? ` (${a.length} -> ${b.length}, largest change ${Math.max(...Array.from(b).slice(0, Math.min(a.length, b.length)).map((v, i) => Math.abs(v - a[i])))})` : ' (new)')); }
console.log('clip streams', all, 'identical', same, 'changed:', diff.join('; ').slice(0, 1200));
