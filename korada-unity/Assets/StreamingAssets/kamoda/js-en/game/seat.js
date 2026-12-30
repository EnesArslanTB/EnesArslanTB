// Where the long chest stands. Against a wall it takes the whole free stretch, its back at the boards and its ends at the next walls; aimed at one end of the wall it takes half of that, so that two can share it.
// In the open it takes the largest size there is room for, and the small one where nothing else fits. The same surroundings give the same answer in every game, as the shared island needs it.
import { mkBox } from '../world/physics.js';
import { DEEP, NARROW, SMALL, TALL } from '../gfx/chest.js';
import { hitPoly } from './build.js';
import { clamp, qaxis, wrapAngle } from '../core/util.js';

const BACK = { duvar: 1, pencere: 1, yarim: 1 }, HALF = 1.5, r2 = (v) => Math.round(v * 100) / 100, yq = (a) => qaxis([], 0, 1, 0, a);
const FACE = [0.078, 0.147, 0.162, 0.105], POST = [0.085, 0, 0.195, 0.113], PAST = [0, 0, 0.012, 0.02]; // by material: how far a wall stands out from its middle, half the post at its ends, and how much the wall that ends the stretch stands out beyond its collider
const WAYS = { kapi: [[-0.66, -0.9], [0.66, -0.9], [0.66, 0.9], [-0.66, 0.9]], kapig: [[-1.2, -0.9], [1.2, -0.9], [1.2, 0.9], [-1.2, 0.9]], kapik: [[-0.86, 0], [0.62, 0], [0.62, -0.32], [0.26, -0.9], [-0.6, -1.26], [-0.86, -1.24]], kapic: [[-1.4, 0], [1.4, 0], [1.4, -1.2], [-1.4, -1.2]] }; // what stays free: the way through, and where a door swings
export const sizeOf = (w) => (w ? [w, TALL, DEEP] : SMALL), extOf = (w) => sizeOf(w).map((v) => v / 2);

const rect = (x, z, yaw, a, b) => { const k = Math.cos(yaw), s = Math.sin(yaw); return [[-a, -b], [a, -b], [a, b], [-a, b]].map(([u, v]) => [x + u * k + v * s, z - u * s + v * k]); };
const ways = (G, c) => { const o = []; for (const p of G.build.near(c.x, c.z, 5)) { const W = WAYS[p.type]; if (!W || p.y > c.y + TALL - 0.05 || p.y + 2.2 < c.y + 0.05) continue; const k = Math.cos(p.yaw), s = Math.sin(p.yaw); o.push(W.map(([u, v]) => [p.x + u * k + v * s, p.z - u * s + v * k])); } return o; };
function busy(G, x, y, z, yaw, [a, h, b], W, o = {}) { // what stands in the way of a box there, its middle at (x, z)
  const c = G.phys.overlap(mkBox([x, y + h + 0.04, z], yq(yaw), [a, h - 0.06, b]), (q) => !q.water && !q.pass && (!q.dep || (q.dep !== o.skip && q.dep.id !== 'hali')) && (!q.piece || q.piece !== o.wall)); if (c) return c; const P = rect(x, z, yaw, a, b); return W.some((q) => hitPoly(P, q)) ? W : null;
}
export function seat(G, c, o = {}) { // c: where it is meant to be. o: look the wall that is meant for certain, turn how far it may be turned away from a wall, stray how far it may move along it, half, skip itself
  let best = null, bs = 99; for (const p of G.build.near(c.x, c.z, 3)) {
    if (!BACK[p.type]) continue; const up = c.y - p.y; if (up < -0.3 || up + TALL > (p.type === 'yarim' ? 1.1 : 2.95)) continue; const s = Math.sin(p.yaw), k = Math.cos(p.yaw), dx = c.x - p.x, dz = c.z - p.z, a = dx * k - dz * s, b = dx * s + dz * k; if (Math.abs(a) > HALF) continue;
    const side = b < 0 ? -1 : 1, yaw = wrapAngle(side > 0 ? p.yaw : p.yaw + Math.PI), turn = Math.abs(wrapAngle(c.yaw - yaw)), gap = Math.abs(b) - FACE[p.tier] - DEEP / 2; if (gap > 0.45 || (p !== o.look && turn > (o.turn ?? 0.85))) continue; const q = Math.abs(gap) * 0.6 + turn - (p === o.look ? 9 : 0); if (q < bs - 1e-6) { bs = q; best = { p, s, k, a, side, yaw }; }
  } if (!best) return null; const { p, s, k, a, side, yaw } = best, n = (FACE[p.tier] + DEEP / 2 + 0.004) * side, at = (u) => [p.x + k * u + s * n, p.z - s * u + k * n], W = ways(G, c), O = { skip: o.skip, wall: p };
  const hit = (u, v) => { const [x, z] = at((u + v) / 2); return busy(G, x, c.y, z, yaw, [(v - u) / 2, TALL / 2, DEEP / 2 - 0.02], W, O); }, end = (e) => { const x = p.x + k * HALF * e, z = p.z - s * HALF * e, q = G.build.posts.find((q) => Math.abs(q.x - x) < 0.1 && Math.abs(q.z - z) < 0.1 && q.y < c.y + TALL && q.y + (q.low ? 1.05 : 3) > c.y + 0.05); return (HALF - (q ? POST[q.tier] || 0 : 0)) * e; };
  const r = NARROW / 2, L = end(-1), R = end(1), free = (u) => u - r >= L - 1e-6 && u + r <= R + 1e-6 && !hit(u - r, u + r); if (R - L < NARROW) return null; let u = clamp(a, L + r, R - r); if (!free(u)) { let f = null; for (let d = 0.06; d <= (o.stray ?? 1.5) && f === null; d += 0.06) for (const e of [-1, 1]) if (free(u + d * e)) { f = u + d * e; break; } if (f === null) return null; u = f; }
  const grow = (e) => { let lo = r, hi = e > 0 ? R - u : u - L, c = null; const t = (d) => (e > 0 ? hit(u + r - 0.2, u + d) : hit(u - d, u - r + 0.2)); if (hi <= lo || !(c = t(hi))) return Math.max(lo, hi); for (let i = 0; i < 9; i++) { const m = (lo + hi) / 2, q = t(m); if (q) { hi = m; c = q; } else lo = m; } return lo - (c.piece ? PAST[c.piece.tier] : c.dep ? 0.012 : 0); };
  let lo = u - grow(-1), hi = u + grow(1); if (o.half && hi - lo >= NARROW * 2 + 0.03) { const m = (lo + hi) / 2, v = a - m; if (Math.abs(v) > (hi - lo) * 0.24) { if (v < 0) hi = m - 0.004; else lo = m + 0.004; } }
  const w = Math.floor((hi - lo - 0.008) * 50 + 1e-6) / 50; if (w < NARROW) return null; const [x, z] = at((lo + hi) / 2); return { x: r2(x), z: r2(z), yaw, w, wall: p };
}
export function level(G, q, w, most = 0.4) { // how high it stands on uneven ground, or null
  const [a, , b] = extOf(w); let lo = 99, hi = -99; for (const [x, z] of rect(q.x, q.z, q.yaw, a * 0.8, b * 0.8)) { const y = G.isl.height(x, z); lo = Math.min(lo, y); hi = Math.max(hi, y); } return hi - lo > most ? null : lo + (hi - lo) * 0.35;
}
export function place(G, c, o = {}) { // the same where there is no wall to stand at. o: sizes to try, ground, skip
  const W = ways(G, c); for (const w of o.sizes || [1.9, 1.6, NARROW, 0]) {
    const ext = extOf(w), q = { x: c.x, y: c.y, z: c.z, yaw: c.yaw, ext, w }; for (let i = 0; i < 2; i++) for (const p of G.build.near(q.x, q.z, 4)) { const v = G.deploy.apart(q, p); if (v) { q.x += v[0]; q.z += v[1]; } }
    if (o.ground) { const y = level(G, q, w, w ? 0.4 : 0.55); if (y === null) continue; q.y = y; } if (!busy(G, q.x, q.y, q.z, q.yaw, [ext[0] - 0.03, ext[1], ext[2] - 0.03], W, o)) return { x: r2(q.x), y: q.y, z: r2(q.z), yaw: q.yaw, w };
  } return null;
}
export const inside = (q, p, r) => { const k = Math.cos(q.yaw), s = Math.sin(q.yaw), x = p[0] - q.x, z = p[2] - q.z, [a, h, b] = extOf(q.w), u = Math.max(0, Math.abs(x * k - z * s) - a), v = Math.max(0, Math.abs(x * s + z * k) - b); return u * u + v * v < r * r && p[1] < q.y + h * 2 - 0.05 && p[1] + 1.7 > q.y + 0.05; }; // does somebody stand where it is going to be
