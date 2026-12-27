// Collision for a world made of ground, boxes and upright cylinders. No engine: a spatial hash, closest-point tests and rays.
import { qmat, clamp } from '../core/util.js';

const C = 6, key = (i, j) => (i + 512) * 1024 + j + 512;
export const STEP = 0.46;
export function mkBox(p, q, h, o = {}) { // oriented box; m holds the axes as columns x, y, z
  const m = qmat(q), ex = Math.abs(m[0]) * h[0] + Math.abs(m[3]) * h[1] + Math.abs(m[6]) * h[2], ey = Math.abs(m[1]) * h[0] + Math.abs(m[4]) * h[1] + Math.abs(m[7]) * h[2], ez = Math.abs(m[2]) * h[0] + Math.abs(m[5]) * h[1] + Math.abs(m[8]) * h[2];
  return { t: 0, p: [...p], q: [...q], h: [...h], m, lo: [p[0] - ex, p[1] - ey, p[2] - ez], hi: [p[0] + ex, p[1] + ey, p[2] + ez], up: m[4] > 0.999, ...o };
}
export const mkCyl = (x, y, z, r, h, o = {}) => ({ t: 1, p: [x, y, z], r, y0: y - 1, y1: y + h, lo: [x - r, y - 1, z - r], hi: [x + r, y + h, z + r], ...o });
function rayBox(c, o, d, max) { // returns t and normal axis or null
  const m = c.m, ox = o[0] - c.p[0], oy = o[1] - c.p[1], oz = o[2] - c.p[2]; let t0 = 0, t1 = max, ax = -1, sg = 0; for (let k = 0; k < 3; k++) { const a = m[k * 3], b = m[k * 3 + 1], e = m[k * 3 + 2], p = ox * a + oy * b + oz * e, v = d[0] * a + d[1] * b + d[2] * e, h = c.h[k]; if (Math.abs(v) < 1e-9) { if (Math.abs(p) > h) return null; continue; } let u = (-h - p) / v, w = (h - p) / v, s = -1; if (u > w) { const x = u; u = w; w = x; s = 1; } if (u > t0) { t0 = u; ax = k; sg = s; } if (w < t1) t1 = w; if (t0 > t1) return null; }
  if (ax < 0) return { t: 0, n: [-d[0], -d[1], -d[2]] }; return { t: t0, n: [m[ax * 3] * sg, m[ax * 3 + 1] * sg, m[ax * 3 + 2] * sg] };
}
function rayCyl(c, o, d, max) {
  const ox = o[0] - c.p[0], oz = o[2] - c.p[2], a = d[0] * d[0] + d[2] * d[2], b = ox * d[0] + oz * d[2], q = ox * ox + oz * oz - c.r * c.r; let best = null; if (a > 1e-9) { const D = b * b - a * q; if (D > 0) { const t = (-b - Math.sqrt(D)) / a; if (t >= 0 && t < max) { const y = o[1] + d[1] * t; if (y > c.y0 && y < c.y1) best = { t, n: [(ox + d[0] * t) / c.r, 0, (oz + d[2] * t) / c.r] }; } } } if (d[1] < -1e-6) { const t = (c.y1 - o[1]) / d[1]; if (t >= 0 && t < max && (!best || t < best.t)) { const x = ox + d[0] * t, z = oz + d[2] * t; if (x * x + z * z < c.r * c.r) best = { t, n: [0, 1, 0] }; } } return best;
}

export class Physics {
  constructor(isl) { this.isl = isl; this.cells = new Map(); this.nature = null; this.stamp = 0; this.buf = []; }
  add(c) { const i0 = Math.floor(c.lo[0] / C), i1 = Math.floor(c.hi[0] / C), j0 = Math.floor(c.lo[2] / C), j1 = Math.floor(c.hi[2] / C); c.cells = []; c.s = 0; for (let i = i0; i <= i1; i++) for (let j = j0; j <= j1; j++) { const k = key(i, j); let l = this.cells.get(k); if (!l) this.cells.set(k, (l = [])); l.push(c); c.cells.push(k); } return c; }
  remove(c) { if (!c?.cells) return; for (const k of c.cells) { const l = this.cells.get(k), i = l ? l.indexOf(c) : -1; if (i >= 0) l.splice(i, 1); } c.cells = null; }
  nodeCol(n) { // trees and stones get their collider the first time somebody comes near
    if (n.col !== undefined) return n.col; if (!n.r) return (n.col = null); if (n.kind === 'pine' || n.kind === 'birch' || n.kind === 'dead') n.col = mkCyl(n.x, n.gy, n.z, n.r, n.h * 0.85, { node: n, mat: 'wood' }); else if (n.kind === 'column') n.col = mkCyl(n.x, n.gy, n.z, n.r * 0.92, n.h * 0.78, { node: n, mat: 'stone' }); else if (n.box) { const b = n.box, s = n.sc, k = n.kind === 'drift' || n.kind === 'stump' ? 0.8 : 0.76, c = [(b.a[0] + b.b[0]) / 2 * s, (b.a[1] + b.b[1]) / 2 * s, (b.a[2] + b.b[2]) / 2 * s], m = qmat(n.q); n.col = mkBox([n.x + m[0] * c[0] + m[3] * c[1] + m[6] * c[2], n.y + m[1] * c[0] + m[4] * c[1] + m[7] * c[2], n.z + m[2] * c[0] + m[5] * c[1] + m[8] * c[2]], n.q, [(b.b[0] - b.a[0]) / 2 * s * k, (b.b[1] - b.a[1]) / 2 * s * 0.88, (b.b[2] - b.a[2]) / 2 * s * k], { node: n, mat: n.kind === 'drift' || n.kind === 'stump' ? 'wood' : 'stone' }); } else n.col = null; if (n.col) n.col.s = 0; return n.col;
  }
  near(x0, z0, x1, z1, out = this.buf) { // colliders whose cells touch the rectangle
    out.length = 0; const st = ++this.stamp, i0 = Math.floor(x0 / C), i1 = Math.floor(x1 / C), j0 = Math.floor(z0 / C), j1 = Math.floor(z1 / C); for (let i = i0; i <= i1; i++) for (let j = j0; j <= j1; j++) { const l = this.cells.get(key(i, j)); if (l) for (const c of l) if (c.s !== st && !c.off) { c.s = st; out.push(c); } }
    if (this.nature) { const g = this.nature.grid; for (let i = Math.floor((x0 - 4) / 16); i <= Math.floor((x1 + 4) / 16); i++) for (let j = Math.floor((z0 - 4) / 16); j <= Math.floor((z1 + 4) / 16); j++) { const l = g.get((i + 512) * 1024 + j + 512); if (l) for (const n of l) { if (n.gone || n.x < x0 - 4 || n.x > x1 + 4 || n.z < z0 - 4 || n.z > z1 + 4) continue; const c = this.nodeCol(n); if (c) out.push(c); } } } return out;
  }
  surface(c, x, z, from) { // height of the upper side of a collider under (x,z), or -Infinity
    if (x < c.lo[0] || x > c.hi[0] || z < c.lo[2] || z > c.hi[2] || c.lo[1] > from) return -Infinity; if (c.t === 1) { const dx = x - c.p[0], dz = z - c.p[2]; return dx * dx + dz * dz < c.r * c.r ? c.y1 : -Infinity; } if (c.up) { const dx = x - c.p[0], dz = z - c.p[2], m = c.m, u = dx * m[0] + dz * m[2], v = dx * m[6] + dz * m[8]; return Math.abs(u) <= c.h[0] && Math.abs(v) <= c.h[2] ? c.p[1] + c.h[1] : -Infinity; } const top = c.hi[1] + 0.5, h = rayBox(c, [x, top, z], [0, -1, 0], 400); return h && h.n[1] > 0.45 ? top - h.t : -Infinity;
  }
  // what a walker stands on: returns {y, c, n}
  support(x, z, feet, r = 0.2, step = STEP, list = this.near(x - 1, z - 1, x + 1, z + 1)) {
    const I = this.isl, lim = feet + step; let y = I.height(x, z), col = null; for (const c of list) { if (c.pass || c.water) continue; let s = this.surface(c, x, z, lim); if (s <= lim && s > y) { y = s; col = c; } if (r > 0) for (let k = 0; k < 4; k++) { s = this.surface(c, x + (k === 0 ? r : k === 1 ? -r : 0), z + (k === 2 ? r : k === 3 ? -r : 0), lim); if (s <= lim && s > y && c.up !== false) { y = s; col = c; } } } return { y, c: col };
  }
  push(p, r, y0, y1, list) { // moves the point p out of everything between the heights y0 and y1; returns true when touched
    let hit = false; for (let it = 0; it < 3; it++) { let any = false; for (const c of list) {
      if (c.pass || c.lo[1] > y1 || c.hi[1] < y0 || p[0] + r < c.lo[0] || p[0] - r > c.hi[0] || p[2] + r < c.lo[2] || p[2] - r > c.hi[2]) continue;
      if (c.t === 1) { const dx = p[0] - c.p[0], dz = p[2] - c.p[2], R = r + c.r, d = Math.hypot(dx, dz); if (d < R) { const k = d > 1e-4 ? (R - d) / d : 0; p[0] += d > 1e-4 ? dx * k : R; p[2] += dz * k; any = true; } continue; }
      const m = c.m; if (c.up) { const dx = p[0] - c.p[0], dz = p[2] - c.p[2], u = dx * m[0] + dz * m[2], v = dx * m[6] + dz * m[8], cu = clamp(u, -c.h[0], c.h[0]), cv = clamp(v, -c.h[2], c.h[2]); let eu = u - cu, ev = v - cv; const d = Math.hypot(eu, ev); if (d >= r) continue; if (d > 1e-5) { const k = (r - d) / d; eu *= k; ev *= k; } else { const a = c.h[0] - Math.abs(u), b = c.h[2] - Math.abs(v); if (a < b) { eu = (a + r) * Math.sign(u || 1); ev = 0; } else { eu = 0; ev = (b + r) * Math.sign(v || 1); } } p[0] += eu * m[0] + ev * m[6]; p[2] += eu * m[2] + ev * m[8]; any = true; continue; }
      // tilted box: nearest point between the body's axis and the box
      let t = (y0 + y1) / 2, best = null; for (let k = 0; k < 5; k++) { const ox = p[0] - c.p[0], oy = t - c.p[1], oz = p[2] - c.p[2], a = clamp(ox * m[0] + oy * m[1] + oz * m[2], -c.h[0], c.h[0]), b = clamp(ox * m[3] + oy * m[4] + oz * m[5], -c.h[1], c.h[1]), e = clamp(ox * m[6] + oy * m[7] + oz * m[8], -c.h[2], c.h[2]); best = [c.p[0] + a * m[0] + b * m[3] + e * m[6], c.p[1] + a * m[1] + b * m[4] + e * m[7], c.p[2] + a * m[2] + b * m[5] + e * m[8]]; t = clamp(best[1], Math.min(y0 + r, y1), Math.max(y1 - r, y0)); }
      const ex = p[0] - best[0], ey = t - best[1], ez = p[2] - best[2], d = Math.hypot(ex, ey, ez); if (d < r && d > 1e-5) { const k = (r - d) / d; if (Math.abs(ey) < d * 0.8) { p[0] += ex * k; p[2] += ez * k; any = true; } } } if (!any) break; hit = true; } return hit;
  }
  ceiling(x, z, from, to, list) { let y = to; for (const c of list) { if (c.pass || c.t === 1 || x < c.lo[0] - 0.15 || x > c.hi[0] + 0.15 || z < c.lo[2] - 0.15 || z > c.hi[2] + 0.15 || c.hi[1] < from) continue; for (const [a, b] of [[0, 0], [0.18, 0], [-0.18, 0], [0, 0.18], [0, -0.18]]) { const h = rayBox(c, [x + a, from, z + b], [0, 1, 0], to - from); if (h && h.t > 0) y = Math.min(y, from + h.t); } } return y; }
  ray(o, d, max, f = null) { // nearest hit of ground, buildings and nature: {t, n, p, c, ground}
    let best = null; const g = this.isl.raycast(o, d, max, 0.5); if (g >= 0) { best = { t: g, ground: true }; } let lim = best ? best.t : max; const x1 = o[0] + d[0] * lim, z1 = o[2] + d[2] * lim, L = Math.hypot(x1 - o[0], z1 - o[2]), n = Math.max(1, Math.ceil(L / 12)); const seen = new Set(); for (let i = 0; i < n; i++) { const a = i / n, b = (i + 1) / n; if (a * lim > (best ? best.t : max) + 1) break; const xa = o[0] + d[0] * lim * a, xb = o[0] + d[0] * lim * b, za = o[2] + d[2] * lim * a, zb = o[2] + d[2] * lim * b; for (const c of this.near(Math.min(xa, xb), Math.min(za, zb), Math.max(xa, xb), Math.max(za, zb))) { if (seen.has(c) || c.ghost) continue; seen.add(c); if (f && !f(c)) continue; const h = c.t === 1 ? rayCyl(c, o, d, best ? best.t : max) : rayBox(c, o, d, best ? best.t : max); if (h && (!best || h.t < best.t)) best = { t: h.t, n: h.n, c }; } }
    if (!best) return null; best.p = [o[0] + d[0] * best.t, o[1] + d[1] * best.t, o[2] + d[2] * best.t]; if (best.ground) best.n = this.isl.normal(best.p[0], best.p[2]); return best;
  }
  reach(o, d, max, f = null) { // like ray, for tools: a stone counts up to its visible outline, which is larger than its collider
    let best = this.ray(o, d, max, f); if (best && !best.ground) return best; for (const c of this.near(o[0] - max, o[2] - max, o[0] + max, o[2] + max)) { const n = c.node; if (!n || !n.box || c.t !== 0) continue; const h = rayBox({ m: c.m, p: c.p, h: [c.h[0] * 1.25, c.h[1] * 1.08, c.h[2] * 1.25] }, o, d, max); if (h && h.t > 0.05 && (!best || h.t < best.t)) best = { t: h.t, n: h.n, c, p: [o[0] + d[0] * h.t, o[1] + d[1] * h.t, o[2] + d[2] * h.t] }; } return best;
  }
  clear(a, b, f = null) { const d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], l = Math.hypot(...d); if (l < 0.05) return true; const h = this.ray(a, [d[0] / l, d[1] / l, d[2] / l], l - 0.05, f); return !h; } // can a see b
  overlap(box, f) { // does an oriented box touch any collider (separating axis test)
    const near = this.near(box.lo[0], box.lo[2], box.hi[0], box.hi[2], []); for (const c of near) { if (f && !f(c)) continue; if (c.lo[1] > box.hi[1] || c.hi[1] < box.lo[1]) continue; const b = c.t === 1 ? mkBox([c.p[0], (c.y0 + c.y1) / 2, c.p[2]], [0, 0, 0, 1], [c.r * 0.8, (c.y1 - c.y0) / 2, c.r * 0.8]) : c; if (sat(box, b)) return c; } return null;
  }
}
function sat(a, b) { const A = a.m, B = b.m, T = [b.p[0] - a.p[0], b.p[1] - a.p[1], b.p[2] - a.p[2]]; const test = (x, y, z) => { const l = x * x + y * y + z * z; if (l < 1e-6) return true; let ra = 0, rb = 0; for (let k = 0; k < 3; k++) { ra += a.h[k] * Math.abs(A[k * 3] * x + A[k * 3 + 1] * y + A[k * 3 + 2] * z); rb += b.h[k] * Math.abs(B[k * 3] * x + B[k * 3 + 1] * y + B[k * 3 + 2] * z); } return Math.abs(T[0] * x + T[1] * y + T[2] * z) < ra + rb; }; for (let i = 0; i < 3; i++) { if (!test(A[i * 3], A[i * 3 + 1], A[i * 3 + 2]) || !test(B[i * 3], B[i * 3 + 1], B[i * 3 + 2])) return false; for (let j = 0; j < 3; j++) { const p = A.slice(i * 3, i * 3 + 3), q = B.slice(j * 3, j * 3 + 3); if (!test(p[1] * q[2] - p[2] * q[1], p[2] * q[0] - p[0] * q[2], p[0] * q[1] - p[1] * q[0])) return false; } } return true; }
export { rayBox };
