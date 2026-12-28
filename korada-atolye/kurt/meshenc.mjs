// Re-encodes the mesh packs: connectivity walked patch by patch, attributes as differences to the neighbouring triangle.
import fs from 'fs'; import zlib from 'zlib';
export const zz = (d) => (d << 1) ^ (d >> 31), z16 = (d) => { d = (d << 16) >> 16; return ((d << 1) ^ (d >> 31)) & 65535; };
// ---- walk ------------------------------------------------------------------------------------------------------------------
export function walk(I, N, order = 0) {
  const T0 = I.length / 3, tri = []; for (let t = 0; t < T0; t++) { const a = I[t * 3], b = I[t * 3 + 1], c = I[t * 3 + 2]; if (a !== b && b !== c && a !== c) tri.push([a, b, c]); }
  const T = tri.length, E = new Map(), key = (a, b) => a * N + b; tri.forEach((v, t) => { for (let k = 0; k < 3; k++) { const q = key(v[k], v[(k + 1) % 3]); const l = E.get(q); l ? l.push(t) : E.set(q, [t]); } });
  const done = new Uint8Array(T), id = new Int32Array(N).fill(-1), old = [], par = [], sym = [], exp = [], out = [], cnt = T * 3 + 9, gx = new Int32Array(cnt), gy = new Int32Array(cnt), gz = new Int32Array(cnt), open = new Uint8Array(cnt), so = new Int32Array(N).fill(-1), si = new Int32Array(N).fill(-1); let ng = 0, st = [], next = 0;
  const fresh = (v, a, b, c) => { id[v] = old.length; old.push(v); par.push([a, b, c]); return id[v]; }, ref = (v) => { exp.push(old.length - 1 - id[v]); return id[v]; };
  const gate = (x, y, z) => { gx[ng] = x; gy[ng] = y; gz[ng] = z; open[ng] = 1; so[x] = ng; si[y] = ng; st.push(ng++); };
  const side = (p, q, o) => { const r = so[p]; if (r >= 0 && open[r] && gy[r] === q) { open[r] = 0; return; } const l = si[q]; if (l >= 0 && open[l] && gx[l] === p) { open[l] = 0; return; } gate(q, p, o); };
  const emit = (a, b, c, s) => { out.push(a, b, c); if (s) { side(a, b, c); side(b, c, a); side(c, a, b); } else if (order & 1) { side(b, c, a); side(c, a, b); } else { side(c, a, b); side(b, c, a); } }; let left = T;
  while (left) {
    let g = -1; while (st.length) { const k = order & 2 ? st.shift() : st.pop(); if (open[k]) { g = k; break; } }
    if (g < 0) { // next patch: prefer one that touches what is known already
      while (done[next]) next++; let t = next; const v = tri[t]; done[t] = 1; left--; let r = 0; for (let k = 0; k < 3; k++) if (id[v[k]] < 0) { r = k; break; } const q = [v[r], v[(r + 1) % 3], v[(r + 2) % 3]].map((x) => { if (id[x] < 0) { sym.push(0); const p = old.length - 1; return fresh(x, p, p, p); } sym.push(1); return ref(x); }); emit(q[0], q[1], q[2], true); continue;
    }
    open[g] = 0; const x = gx[g], y = gy[g], z = gz[g], l = E.get(key(old[x], old[y])); let t = -1; if (l) for (const k of l) if (!done[k]) { t = k; break; } if (t < 0) { sym.push(4); continue; }
    done[t] = 1; left--; const v = tri[t], ox = old[x], oy = old[y], w = v.find((q) => q !== ox && q !== oy); let d; if (id[w] < 0) { sym.push(0); d = fresh(w, x, y, z); } else { d = id[w]; const r = so[y], l2 = si[x]; if (r >= 0 && open[r] && gy[r] === d) sym.push(1); else if (l2 >= 0 && open[l2] && gx[l2] === d) sym.push(2); else { sym.push(3); ref(w); } }
    emit(x, y, d, false);
  }
  return { N: old.length, T, old, par, sym, exp, idx: out };
}
// ---- cost estimates ---------------------------------------------------------------------------------------------------------
export const ent = (a) => { const h = new Float64Array(256); for (const x of a) h[x]++; let s = 0; for (const c of h) if (c) s -= c * Math.log2(c / a.length); return s / 8; };
export const df = (a) => zlib.deflateSync(Buffer.from(a), { level: 9, memLevel: 9 }).length;
export function planes(n, comps, f) { const o = []; for (let c = 0; c < comps; c++) { const lo = new Uint8Array(n), hi = new Uint8Array(n); for (let i = 0; i < n; i++) { const u = f(i, c); lo[i] = u & 255; hi[i] = u >> 8; } o.push(lo, hi); } return o; }
export const pred = (P, K, a, b, z, c, C) => ((P[a * C + c] + P[b * C + c]) * (4 + K) - 2 * K * P[z * C + c] + 4) >> 3;
export function resid(P, C, par, K) { return planes(par.length, C, (i, c) => { const [a, b, z] = par[i]; return z16(P[i * C + c] - (a < 0 ? 0 : pred(P, K, a, b, z, c, C))); }); }
export function best(P, C, par) { let r = null; for (let K = 0; K <= 6; K++) { const p = resid(P, C, par, K), s = p.reduce((q, x) => q + ent(x), 0); if (!r || s < r.s) r = { s, K, p }; } return r; }
// normals as two octahedral bytes
export const toOct = (x, y, z) => { const l = Math.abs(x) + Math.abs(y) + Math.abs(z) || 1; let u = x / l, v = z / l; if (y < 0) { const t = (1 - Math.abs(v)) * (u >= 0 ? 1 : -1); v = (1 - Math.abs(u)) * (v >= 0 ? 1 : -1); u = t; } return [Math.round(u * 127), Math.round(v * 127)]; };
export function smooth(P, idx, N, weld) { // normals the shape itself suggests
  const S = new Float64Array(N * 3); let G = null; if (weld) { G = new Int32Array(N); const m = new Map(); for (let i = 0; i < N; i++) { const k = P[i * 3] + P[i * 3 + 1] * 65536 + P[i * 3 + 2] * 4294967296; const g = m.get(k); if (g === undefined) { m.set(k, i); G[i] = i; } else G[i] = g; } }
  for (let t = 0; t < idx.length; t += 3) { const a = idx[t] * 3, b = idx[t + 1] * 3, c = idx[t + 2] * 3, ux = P[b] - P[a], uy = P[b + 1] - P[a + 1], uz = P[b + 2] - P[a + 2], vx = P[c] - P[a], vy = P[c + 1] - P[a + 1], vz = P[c + 2] - P[a + 2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; for (const q of [idx[t], idx[t + 1], idx[t + 2]]) { const g = (G ? G[q] : q) * 3; S[g] += nx; S[g + 1] += ny; S[g + 2] += nz; } }
  const o = new Int32Array(N * 2); for (let i = 0; i < N; i++) { const g = (G ? G[i] : i) * 3; [o[i * 2], o[i * 2 + 1]] = toOct(S[g], S[g + 1], S[g + 2]); } return o;
}
