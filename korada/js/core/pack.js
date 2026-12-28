// Reads the packed files in data/ and snd/. Each one is a grey PNG whose pixels are plain bytes: [length of the directory][directory, JSON][streams].
// Meshes are stored as a walk from triangle to triangle; every vertex is the difference to what the triangle next to it suggests.
async function pixels(f) { // the bytes inside an 8 bit grey PNG with unfiltered rows
  const v = new DataView(f.buffer, f.byteOffset), W = v.getUint32(16), parts = []; for (let p = 8; p < f.length;) { const n = v.getUint32(p); if (v.getUint32(p + 4) === 0x49444154) parts.push(f.subarray(p + 8, p + 8 + n)); p += 12 + n; }
  const b = new Uint8Array(await new Response(new Blob(parts).stream().pipeThrough(new DecompressionStream('deflate'))).arrayBuffer()), H = b.length / (W + 1); for (let y = 0; y < H; y++) b.copyWithin(y * W, y * (W + 1) + 1, (y + 1) * (W + 1)); return b.subarray(0, H * W);
}
export async function fetchBytes(url, onBytes) {
  const r = await fetch(url); if (!r.ok) throw new Error(url + ' ' + r.status);
  if (!r.body || !onBytes) { const b = await r.arrayBuffer(); onBytes?.(b.byteLength); return new Uint8Array(b); }
  const rd = r.body.getReader(), parts = []; let n = 0;
  for (;;) { const { done, value } = await rd.read(); if (done) break; parts.push(value); n += value.length; onBytes(value.length); }
  const o = new Uint8Array(n); let p = 0; for (const c of parts) { o.set(c, p); p += c.length; } return o;
}
export async function loadPack(url, onBytes) {
  const b = await pixels(await fetchBytes(url, onBytes)), n = new DataView(b.buffer, b.byteOffset).getUint32(0, true); return new Pack(JSON.parse(new TextDecoder().decode(b.subarray(4, 4 + n))), b.subarray(4 + n));
}
const unz = (u) => (u >>> 1) ^ -(u & 1), byte = (v) => (v << 24) >> 24;
const oct = (x, y, z, o, i) => { const l = Math.abs(x) + Math.abs(y) + Math.abs(z) || 1; let u = x / l, v = z / l; if (y < 0) { const t = (1 - Math.abs(v)) * (u >= 0 ? 1 : -1); v = (1 - Math.abs(u)) * (v >= 0 ? 1 : -1); u = t; } o[i] = Math.round(u * 127); o[i + 1] = Math.round(v * 127); };
function walk(b, o, N, T, ns, order) { // -> triangles and, for every vertex, the three it is predicted from
  const I = new Uint32Array(T * 3), A = new Int32Array(N), B = new Int32Array(N), C = new Int32Array(N), M = T * 3 + 9, gx = new Int32Array(M), gy = new Int32Array(M), gz = new Int32Array(M), open = new Uint8Array(M), so = new Int32Array(N).fill(-1), si = new Int32Array(N).fill(-1), st = new Int32Array(M);
  let ng = 0, nv = 0, i = 0, xo = o + ns.s, s = o, top = 0, low = 0; const X = ns.x;
  const fresh = (x, y, z) => { A[nv] = x; B[nv] = y; C[nv] = z; return nv++; }, ref = () => { const d = b[xo] | (b[xo + X] << 8); xo++; return nv - 1 - d; };
  const side = (p, q, k) => { const r = so[p]; if (r >= 0 && open[r] && gy[r] === q) { open[r] = 0; return; } const l = si[q]; if (l >= 0 && open[l] && gx[l] === p) { open[l] = 0; return; } gx[ng] = q; gy[ng] = p; gz[ng] = k; open[ng] = 1; so[q] = ng; si[p] = ng; st[top++] = ng++; };
  while (i < I.length) {
    let g = -1; while (top > low) { const k = order & 2 ? st[low++] : st[--top]; if (open[k]) { g = k; break; } } let x, y, d;
    if (g < 0) { const v = [0, 0, 0]; for (let k = 0; k < 3; k++) v[k] = b[s++] ? ref() : fresh(nv - 1, nv - 1, nv - 1); [x, y, d] = v; I[i++] = x; I[i++] = y; I[i++] = d; side(x, y, d); side(y, d, x); side(d, x, y); continue; }
    open[g] = 0; const c = b[s++]; if (c === 4) continue; x = gx[g]; y = gy[g]; d = c === 0 ? fresh(x, y, gz[g]) : c === 1 ? gy[so[y]] : c === 2 ? gx[si[x]] : ref(); I[i++] = x; I[i++] = y; I[i++] = d; if (order & 1) { side(y, d, x); side(d, x, y); } else { side(d, x, y); side(y, d, x); }
  }
  return { I, A, B, C };
}
class Pack {
  constructor(j, b) { this.head = j; this.m = j.m; this.g = j.g || {}; this.b = b; this.last = new Map(); }
  mesh(k) { // all streams of one mesh; the last few stay unpacked because they are asked for one after the other
    const L = this.last; if (L.has(k)) return L.get(k); const e = this.g[k]; if (!e) throw new Error('missing ' + k); const b = this.b, { v: N, t: T } = e, { I, A, B, C } = walk(b, e.o, N, T, e, e.f), r = { i: I }; let q = e.o + e.s + e.x * 2;
    const ints = (D, K) => { const P = new Uint16Array(N * D); for (let c = 0; c < D; c++) { for (let i = 0; i < N; i++) { const x = A[i], d = unz(b[q + i] | (b[q + N + i] << 8)); P[i * D + c] = (x < 0 ? 0 : ((P[x * D + c] + P[B[i] * D + c]) * (4 + K) - 2 * K * P[C[i] * D + c] + 4) >> 3) + d; } q += 2 * N; } return P; };
    const bytes = (D, from) => { const P = new Uint8Array(N * D); for (let c = from; c < D; c++) { for (let i = 0; i < N; i++) P[i * D + c] = b[q + i] + (A[i] < 0 ? 0 : P[A[i] * D + c]); q += N; } return P; };
    const P = ints(3, e.p[4]), s = e.p[3], p = (r.p = new Float32Array(N * 3)); for (let i = 0; i < N * 3; i++) p[i] = e.p[i % 3] + P[i] * s;
    { // normals: the shape of the mesh already gives a good guess
      const S = new Float64Array(N * 3), O = [0, 0], n = (r.n = new Int8Array(N * 4)); let G = null; if (e.n) { G = new Int32Array(N); const m = new Map(); for (let i = 0; i < N; i++) { const h = P[i * 3] + P[i * 3 + 1] * 65536 + P[i * 3 + 2] * 4294967296, g = m.get(h); if (g === undefined) { m.set(h, i); G[i] = i; } else G[i] = g; } }
      for (let t = 0; t < I.length; t += 3) { const a = I[t] * 3, h = I[t + 1] * 3, c = I[t + 2] * 3, ux = P[h] - P[a], uy = P[h + 1] - P[a + 1], uz = P[h + 2] - P[a + 2], vx = P[c] - P[a], vy = P[c + 1] - P[a + 1], vz = P[c + 2] - P[a + 2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; for (let k = 0; k < 3; k++) { const j = I[t + k], g = (G ? G[j] : j) * 3; S[g] += nx; S[g + 1] += ny; S[g + 2] += nz; } }
      for (let i = 0; i < N; i++) { const g = (G ? G[i] : i) * 3; oct(S[g], S[g + 1], S[g + 2], O, 0); let x = byte(O[0] + unz(b[q + i])) / 127, z = byte(O[1] + unz(b[q + N + i])) / 127; const y = 1 - Math.abs(x) - Math.abs(z); if (y < 0) { const t = (1 - Math.abs(z)) * (x >= 0 ? 1 : -1); z = (1 - Math.abs(x)) * (z >= 0 ? 1 : -1); x = t; } const l = 127 / Math.hypot(x, y, z); n[i * 4] = Math.round(x * l); n[i * 4 + 1] = Math.round(y * l); n[i * 4 + 2] = Math.round(z * l); } q += 2 * N;
    }
    if (e.u) { const Q = ints(2, e.u[3]), u = (r.u = new Float32Array(N * 2)); for (let i = 0; i < N * 2; i++) u[i] = e.u[i % 2] + Q[i] * e.u[2]; }
    if (e.l !== undefined) r.l = e.l < 0 ? bytes(1, 0) : new Uint8Array(N).fill(e.l); if (e.c) r.c = bytes(4, 0); if (e.j) { r.j = bytes(4, 0); const w = (r.w = bytes(4, 1)); for (let i = 0; i < N * 4; i += 4) w[i] = 255 - w[i + 1] - w[i + 2] - w[i + 3]; }
    L.set(k, r); if (L.size > 3) L.delete(L.keys().next().value); return r;
  }
  has(k) { if (k in this.m) return true; const i = k.lastIndexOf('.'), e = this.g[k.slice(0, i)], s = k.slice(i + 1); return !!e && ('pni'.includes(s) || (s === 'w' ? !!e.j : s === 'l' ? e.l !== undefined : !!e[s])); }
  get(k) {
    const e = this.m[k]; if (!e) { const i = k.lastIndexOf('.'), r = this.mesh(k.slice(0, i))[k.slice(i + 1)]; if (!r) throw new Error('missing ' + k); return r; } const b = this.b, o = e.o, n = e.n;
    if (e.t === 'b') { let v = 0; const out = new Uint8Array(n); for (let i = 0; i < n; i++) { v = (v + b[o + i]) & 255; out[i] = v; } return out; }
    if (e.t === 's') { // clips: every number continues the movement of the two before it
      const c = e.c, t = n * c, out = new Int16Array(t), h = e.h || 0; for (let j = 0; j < c; j++) { let v = 0, w = 0; for (let i = 0; i < n; i++) { const p = o + j * n + i, x = v + Math.floor((v - w) * 0.7 + 0.5) + unz(b[p] | (b[p + t] << 8)); w = i ? v : x; v = x; out[i * c + j] = Math.max(-32767, Math.min(32767, v * (1 << h))); } } return out;
    }
    if (e.t === 'w') { const out = new Uint16Array(n); for (let i = 0; i < n; i++) out[i] = b[o + i] | (b[o + n + i] << 8); return out; }
    if (e.t === 'h') { // square height field with plane prediction
      const t = n * n, out = new Uint16Array(t);
      for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { const i = y * n + x, u = b[o + i] | (b[o + t + i] << 8), w = x ? out[i - 1] : 0, a = y ? out[i - n] : 0, d = x && y ? out[i - n - 1] : 0; out[i] = a + w - d + unz(u); }
      return out;
    }
    if (e.t === 'r') return b.slice(o, o + n); // as it is
    throw new Error('type ' + e.t);
  }
}
