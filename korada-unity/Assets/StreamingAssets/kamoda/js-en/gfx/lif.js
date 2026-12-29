// The fibre plant: a tall clump of sword leaves in clear light green with pale plumes above it, so that nobody mistakes it for the autumn grass.
import { Kit } from './kit.js';
import { rng, norm, cross } from '../core/util.js';

export function fibrePlant(seed, lod) { // colour channels: shade at the foot, from dark to light, how far it bends, how much it flutters
  const R = rng(seed), k = new Kit(), n = [46, 24, 13][lod], m = [6, 3, 2][lod], W = [0.036, 0.058, 0.1][lod]; k.tex('rough_linen');
  const leaf = (o, a, el, l, w, dr, pale) => {
    const ca = Math.cos(a), sa = Math.sin(a), sd = [-sa, 0, ca], cols = lod || pale ? [-1, 1] : [-1, 0, 1], base = k.count, hue = R.range(-0.12, 0.16), at = (t) => { const out = Math.cos(el) * l * t + dr * 0.7 * t * t * l, up = Math.sin(el) * l * t - dr * t * t * l * 0.55; return [o[0] + ca * out, o[1] + up, o[2] + sa * out]; };
    for (let i = 0; i <= m; i++) { const t = i / m, p = at(t), q = at(t + 0.02), g = norm([q[0] - p[0], q[1] - p[1], q[2] - p[2]]), nr = cross(g, sd), f = nr[1] < 0 ? -1 : 1, w2 = w * Math.min(1, 0.5 + 2 * t) * (1 - t ** 4 * 0.97); for (const s of cols) { const v = s ? 0 : -w * 0.35 * f; k.v([p[0] + sd[0] * w2 * s + nr[0] * v, p[1] + nr[1] * v, p[2] + sd[2] * w2 * s + nr[2] * v], norm([nr[0] * f * 0.7 + ca * 0.35 + sd[0] * s * 0.3, nr[1] * f * 0.7 + 0.5, nr[2] * f * 0.7 + sa * 0.35 + sd[2] * s * 0.3]), pale ? 0.5 : (s + 1) / 2, pale ? 20 : t * l * 3, [pale ? 0 : 0.7 * (1 - t) ** 2, pale ? 1 : Math.min(1, Math.max(0, t * 0.85 + 0.1 + hue)), 0.85, 0.75 * t * t]); } }
    const c = cols.length; for (let i = 0; i < m; i++) for (let j = 0; j < c - 1; j++) { const q = base + i * c + j; k.tri(q, q + 1, q + c); k.tri(q + 1, q + c + 1, q + c); } return at(1);
  };
  for (let i = 0; i < n; i++) { const a = i * 2.39996 + R.range(-0.3, 0.3), u = (i + 0.5) / n, r = 0.03 + 0.1 * Math.sqrt(u); leaf([Math.cos(a) * r, -0.06, Math.sin(a) * r], a, 1.48 - 0.55 * u + R.range(-0.08, 0.08), R.range(1.45, 1.95) * (1.08 - 0.28 * u), W * R.range(0.8, 1.2), 0.04 + 0.3 * u * R.range(0.6, 1.3), false); }
  const s = [7, 6, 4][lod]; for (let i = 0; i < s; i++) { const a = i * 2.1 + R.range(-0.4, 0.4), top = leaf([Math.cos(a) * 0.04, 0, Math.sin(a) * 0.04], a, R.range(1.36, 1.5), R.range(2.0, 2.35), [0.008, 0.014, 0.024][lod], 0.06, false); for (let j = 0; j < [9, 5, 3][lod]; j++) { const b = j * 2.4 + a; leaf([top[0], top[1] - [0.03, 0.05, 0.09][lod] * j, top[2]], b, R.range(0.7, 1.25), R.range(0.16, 0.25), [0.018, 0.034, 0.06][lod], 0.5, true); } }
  return k.build();
}
