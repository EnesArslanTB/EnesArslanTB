// Small math helpers shared by every module. Vectors are plain arrays or typed arrays, quaternions are [x,y,z,w].
export const TAU = Math.PI * 2, DEG = Math.PI / 180;
export const clamp = (x, a = 0, b = 1) => (x < a ? a : x > b ? b : x);
export const lerp = (a, b, t) => a + (b - a) * t;
export const smooth = (a, b, x) => { const t = clamp((x - a) / (b - a)); return t * t * (3 - 2 * t); };
export const damp = (a, b, rate, dt) => a + (b - a) * (1 - Math.exp(-rate * dt));
export const wrapAngle = (a) => { a = (a + Math.PI) % TAU; return (a < 0 ? a + TAU : a) - Math.PI; };
export const dampAngle = (a, b, rate, dt) => a + wrapAngle(b - a) * (1 - Math.exp(-rate * dt));
export const dist2 = (ax, az, bx, bz) => (ax - bx) * (ax - bx) + (az - bz) * (az - bz);
const falls = new Map(); export function stumble(k, e) { const n = (falls.get(k) || 0) + 1; falls.set(k, n); if (n < 4 || n % 3600 === 0) console.error(`${k} (${n})`, e?.stack || e); } // a fault in one part of the game is told a few times, not in every frame

export function rng(seed) { // mulberry32
  let s = seed >>> 0;
  const f = () => { s = (s + 0x6d2b79f5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
  f.range = (a, b) => a + (b - a) * f();
  f.int = (a, b) => a + Math.floor(f() * (b - a + 1));
  f.pick = (l) => l[Math.floor(f() * l.length)];
  f.gauss = () => Math.sqrt(-2 * Math.log(f() + 1e-9)) * Math.cos(TAU * f());
  f.weighted = (l, w) => { let t = 0; for (const e of l) t += w(e); t *= f(); for (const e of l) { t -= w(e); if (t <= 0) return e; } return l[l.length - 1]; };
  return f;
}
export const hash2 = (x, y) => { let h = Math.imul(x | 0, 374761393) + Math.imul(y | 0, 668265263); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
export function noise2(x, y) { // value noise, 0..1
  const ix = Math.floor(x), iy = Math.floor(y); let fx = x - ix, fy = y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
  return lerp(lerp(hash2(ix, iy), hash2(ix + 1, iy), fx), lerp(hash2(ix, iy + 1), hash2(ix + 1, iy + 1), fx), fy);
}
export const fbm2 = (x, y, o = 4) => { let s = 0, a = 0.5, n = 0; for (let i = 0; i < o; i++) { s += a * noise2(x, y); n += a; a *= 0.5; x = x * 2.03 + 17.1; y = y * 2.03 - 9.7; } return s / n; };

// quaternions
export const qset = (o, x, y, z, w) => { o[0] = x; o[1] = y; o[2] = z; o[3] = w; return o; };
export const qmul = (o, a, b) => { const ax = a[0], ay = a[1], az = a[2], aw = a[3], bx = b[0], by = b[1], bz = b[2], bw = b[3]; return qset(o, aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz); };
export const qinv = (o, a) => qset(o, -a[0], -a[1], -a[2], a[3]);
export const qaxis = (o, x, y, z, ang) => { const s = Math.sin(ang / 2); return qset(o, x * s, y * s, z * s, Math.cos(ang / 2)); };
export const qrot = (o, q, v) => { const x = v[0], y = v[1], z = v[2], qx = q[0], qy = q[1], qz = q[2], qw = q[3]; const tx = 2 * (qy * z - qz * y), ty = 2 * (qz * x - qx * z), tz = 2 * (qx * y - qy * x); o[0] = x + qw * tx + qy * tz - qz * ty; o[1] = y + qw * ty + qz * tx - qx * tz; o[2] = z + qw * tz + qx * ty - qy * tx; return o; };
export const qnlerp = (o, a, b, t) => { const s = a[0] * b[0] + a[1] * b[1] + a[2] * b[2] + a[3] * b[3] < 0 ? -t : t, r = 1 - t; const x = a[0] * r + b[0] * s, y = a[1] * r + b[1] * s, z = a[2] * r + b[2] * s, w = a[3] * r + b[3] * s, l = 1 / Math.hypot(x, y, z, w); return qset(o, x * l, y * l, z * l, w * l); };
export const qeuler = (o, pitch, yaw, roll) => { const a = [0, 0, 0, 1], b = [0, 0, 0, 1]; qaxis(o, 0, 1, 0, yaw); qaxis(a, 1, 0, 0, pitch); qmul(o, o, a); qaxis(b, 0, 0, 1, roll); return qmul(o, o, b); };
export const qbetween = (o, a, b) => { // shortest turn from unit a to unit b
  const d = a[0] * b[0] + a[1] * b[1] + a[2] * b[2]; if (d < -0.9999) { const x = Math.abs(a[0]) < 0.8 ? [1, 0, 0] : [0, 1, 0]; const c = norm(cross(a, x)); return qset(o, c[0], c[1], c[2], 0); }
  const c = cross(a, b), w = 1 + d, l = 1 / Math.hypot(c[0], c[1], c[2], w); return qset(o, c[0] * l, c[1] * l, c[2] * l, w * l);
};
export const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
export const norm = (a) => { const l = 1 / (Math.hypot(a[0], a[1], a[2]) || 1); return [a[0] * l, a[1] * l, a[2] * l]; };
export const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
export const add = (a, b, k = 1) => [a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k];
export const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
export const len = (a) => Math.hypot(a[0], a[1], a[2]);
export const qmat = (q) => { const [x, y, z, w] = q; return [1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w), 2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w), 2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y)]; };
export const qlook = (o, f, up = [0, 1, 0]) => { // rotation that takes +Z to f
  const z = norm(f), x = norm(cross(up, z)), y = cross(z, x), m00 = x[0], m11 = y[1], m22 = z[2], t = m00 + m11 + m22;
  if (t > 0) { const s = 0.5 / Math.sqrt(t + 1); return qset(o, (y[2] - z[1]) * s, (z[0] - x[2]) * s, (x[1] - y[0]) * s, 0.25 / s); }
  if (m00 > m11 && m00 > m22) { const s = 2 * Math.sqrt(1 + m00 - m11 - m22); return qset(o, 0.25 * s, (y[0] + x[1]) / s, (z[0] + x[2]) / s, (y[2] - z[1]) / s); }
  if (m11 > m22) { const s = 2 * Math.sqrt(1 + m11 - m00 - m22); return qset(o, (y[0] + x[1]) / s, 0.25 * s, (z[1] + y[2]) / s, (z[0] - x[2]) / s); }
  const s = 2 * Math.sqrt(1 + m22 - m00 - m11); return qset(o, (z[0] + x[2]) / s, (z[1] + y[2]) / s, 0.25 * s, (x[1] - y[0]) / s);
};
export class Emitter { constructor() { this.map = {}; } on(k, f) { (this.map[k] ||= []).push(f); return this; } emit(k, ...a) { for (const f of this.map[k] || []) f(...a); } }
