// Doors: one leaf of boards, one armoured leaf of iron, and a pair of leaves patched together from ship plate.
// A leaf hangs at x = 0, reaches to its free edge along x, stands on y = 0 and has its outside towards +Z.
import { PAL } from './materials.js';

export const LEAF = 1.2, LEAFH = 2.17, WING = 1.14, WINGH = 2.3; // single leaf, and each of the two wide ones
const pin = (k, x, y, z, r = 0.015) => { k.at(x, y, z, 0, Math.PI / 2); k.lathe([[r, 0], [r * 0.75, r * 0.45], [0.001, r * 0.62]], 5); k.end(); };
const slab = (k, x, y, z, w, h, d, b = 0.004) => { k.at(x, y, z); k.box(w, h, d, { bevel: b }); k.end(); };
const sides = (k, f) => { for (const s of [1, -1]) { k.at(0, 0, 0, s > 0 ? 0 : Math.PI); f(s); k.end(); } }; // inside, x runs the other way: use s * x
const dark = (k, wear = 0.4) => k.tex('rust_coarse_01').tint(0, wear).pal(PAL.dark);
const ember = (k, g = 1) => k.tex('metal_plate').tint(0, 0, g).pal(PAL.ember); // burns while there is a lock on the door

export function lockBox(k, x, y, z, lod) { // a lock carved out of stone, held by two iron straps: twelve keys and a display of four digits
  k.tex('dark_rock').tint(0, 0.7).pal(PAL.stone); slab(k, x, y, z + 0.032, 0.18, 0.29, 0.07, 0.016); if (lod) { k.pal().tint(); return; } dark(k, 0.8); for (const v of [-0.122, 0.122]) { slab(k, x, y + v, z + 0.034, 0.188, 0.022, 0.074, 0.004); for (const u of [-0.07, 0.07]) pin(k, x + u, y + v, z + 0.071, 0.008); }
  k.tex('metal_plate').tint(0.3).pal(PAL.powder); slab(k, x, y + 0.078, z + 0.068, 0.112, 0.05, 0.006, 0.002); ember(k, 0.75); for (let i = 0; i < 4; i++) slab(k, x - 0.038 + i * 0.0253, y + 0.078, z + 0.0715, 0.0145, 0.028, 0.002, 0);
  for (let r = 0; r < 4; r++) for (let c = 0; c < 3; c++) { k.tex('metal_plate').tint(0, 0.7).pal(r === 3 && c !== 1 ? PAL.red : PAL.paper); slab(k, x - 0.037 + c * 0.037, y + 0.031 - r * 0.036, z + 0.069, 0.029, 0.027, 0.012, 0.003); } k.pal().tint();
}
export const lockSpot = (wide) => (wide ? [-(WING - 0.17), 1.03] : [LEAF - 0.24, 1.13]); // where it sits on the leaf: along it, and how high
export const lockOn = (k, z, lod) => { for (const a of [0, Math.PI]) { k.at(0, 0, 0, a); lockBox(k, 0, 0, z, lod); k.end(); } }; // both faces of a door, z from its middle
const pull = (k, x, y, z, r = 0.012) => { dark(k, 0.9); k.tube([[x, y - 0.11, z], [x, y - 0.1, z + 0.06], [x, y + 0.1, z + 0.06], [x, y + 0.11, z]], r, 6); for (const v of [-0.115, 0.115]) slab(k, x, y + v, z + 0.004, 0.045, 0.05, 0.01); };
const hinges = (k, m, ys, d, reach) => { dark(k, 0.7); for (const y of ys) { k.tube([[0, y - 0.075, 0], [0, y + 0.075, 0]], d + 0.012, 8, { caps: true }); for (const s of [1, -1]) slab(k, m * reach * 0.5, y, s * (d + 0.004), reach, 0.07, 0.014); } };

export function woodDoor(k, t, o) { // boards with a cross brace; the heavier kind carries bands of iron
  const W = LEAF, H = LEAFH, R = o.R, n = 6, D = t === 1 ? 0.045 : 0.07; for (let i = 0; i < n; i++) { k.tex(t === 1 ? (i % 2 ? 'weathered_brown_planks' : 'weathered_planks') : 'medieval_wood').tint(R() * 0.2, R() * 0.4); slab(k, (i + 0.5) * (W / n), H / 2 + 0.01 - (t === 1 && !o.lod ? R() * 0.012 : 0), 0, W / n - 0.007, H - 0.035, D, 0.007); } k.tint();
  if (t === 1) sides(k, (s) => { k.tex('rough_wood').tint(0, 0.4).pal(PAL.wood); for (const y of [0.33, 1.84]) slab(k, s * W * 0.5, y, 0.036, W - 0.07, 0.14, 0.03, 0.006); const a = [s * 0.12, 0.41, 0.037], b = [s * (W - 0.12), 1.76, 0.037]; k.beam(a, b, 0.026, 0.12); if (!o.lod) { dark(k, 0.8); for (const y of [0.33, 1.84]) for (const x of [0.1, 0.35, 0.6, 0.85, 1.1]) pin(k, s * x, y, 0.051, 0.011); } });
  else sides(k, (s) => { dark(k, 0.5); for (const y of [0.25, 0.85, 1.45, 1.98]) { slab(k, s * W * 0.5, y, D / 2 + 0.005, W - 0.02, 0.075, 0.012, 0.003); if (!o.lod) for (const x of [0.1, 0.37, 0.64, 0.9]) pin(k, s * x, y, D / 2 + 0.011, 0.013); } });
  hinges(k, 1, t === 1 ? [0.33, 1.84] : [0.25, 1.98], D / 2 + (t === 1 ? 0.028 : 0.008), 0.42); const z = D / 2 + 0.004; if (!o.lod) sides(k, (s) => pull(k, s * (W - 0.1), 1.13, z)); k.tint();
}
export function ironDoor(k, o) { // three plates of armour one above the other, a slit with shutters, bolts as thick as an arm
  const W = LEAF, H = LEAFH, R = o.R; dark(k, 0.3); slab(k, W / 2, H / 2 + 0.01, 0, W - 0.012, H - 0.02, 0.07);
  sides(k, (s) => {
    const X = (x) => s * x; dark(k, 0.75); slab(k, X(W / 2), 0.075, 0.045, W - 0.02, 0.11, 0.03, 0.006); slab(k, X(W / 2), H - 0.06, 0.045, W - 0.02, 0.1, 0.03, 0.006); for (const x of [0.055, W - 0.055]) slab(k, X(x), H / 2, 0.045, 0.09, H - 0.2, 0.03, 0.006);
    for (const [y0, y1, z, p] of [[0.15, 0.78, 0.043, 0], [0.75, 1.42, 0.053, 1], [1.39, 2.04, 0.046, 0]]) { k.tex('metal_plate_02').tint(0.05 + R() * 0.1, 0.25 + R() * 0.4).pal(p ? PAL.steel : PAL.cel); slab(k, X(W / 2), (y0 + y1) / 2, z, W - 0.2, y1 - y0, 0.02, 0.006); if (o.lod) continue; dark(k, 1); for (const y of [y0 + 0.05, y1 - 0.05]) for (let i = 0; i < 8; i++) pin(k, X(0.155 + i * 0.127), y, z + 0.01, 0.0145); }
    dark(k, 0.8); for (const [x, y, w, h] of [[0.6, 1.815, 0.5, 0.03], [0.6, 1.605, 0.5, 0.03], [0.365, 1.71, 0.03, 0.2], [0.835, 1.71, 0.03, 0.2]]) slab(k, X(x), y, 0.068, w, h, 0.03, 0.005); ember(k, 0.5); slab(k, X(0.6), 1.71, 0.056, 0.44, 0.18, 0.004, 0); if (!o.lod) { dark(k, 0.5); for (let i = 0; i < 5; i++) { k.at(X(0.6), 1.642 + i * 0.034, 0.068, 0, 0.6); k.box(0.44, 0.026, 0.006, { sharp: true }); k.end(); } }
    if (!o.lod) { ember(k); for (let i = 0; i < 15; i++) { const y = [0.27, 0.33, 0.52, 0.6, 0.9, 0.94, 1.0, 1.3, 1.31, 1.52, 1.93, 0.41, 0.66, 1.24, 1.89][i] + R() * 0.012, w = 0.04 + R() * R() * 0.26, x = 0.16 + w / 2 + R() * (0.84 - w), z = y > 0.76 && y < 1.41 ? 0.0635 : y > 1.4 ? 0.0565 : 0.0535; if (y > 0.98 && y < 1.3 && x + w / 2 > 0.82) continue; slab(k, X(x), y, z, w, 0.007 + (i % 3) * 0.004, 0.002, 0); } } // broken lines, like writing nobody can read any more
    if (!o.lod) for (const y of [0.46, 1.5]) { k.tex('metal_plate').tint(0, 0.9).pal(PAL.steel); k.tube([[X(0.72), y, 0.085], [X(W - 0.015), y, 0.085]], 0.021, 8, { caps: true }); dark(k, 0.8); for (const x of [0.8, 1.07]) slab(k, X(x), y, 0.078, 0.05, 0.075, 0.055, 0.008); }
    if (!o.lod) pull(k, X(W - 0.1), 1.13, 0.058, 0.014);
  }); hinges(k, 1, [0.3, 1.1, 1.87], 0.062, 0.2); k.tint();
}
const RUSTY = [PAL.soil, PAL.leather, PAL.copper]; // the browns of old hull plate
export function wing(k, m, o) { // one half of the wide door, m = 1: hangs on the left, m = -1: on the right
  const W = WING, H = WINGH, R = o.R, C = W - 0.02; k.tex('rust_coarse_01').tint(0.2, 0.3).pal(PAL.soil); slab(k, m * W / 2, H / 2 + 0.01, 0, C, H - 0.02, 0.05);
  sides(k, (s) => {
    const X = (x) => s * m * x, patch = (p, z, c) => { const q = p.map(([x, y]) => [X(x), y]), a = q.reduce((v, [x, y], i) => { const [u, w] = q[(i + 1) % q.length]; return v + x * w - u * y; }, 0); if (a < 0) q.reverse(); k.tex(c === 1 ? 'rusty_metal_04' : 'rust_coarse_01').tint(0.05 + R() * 0.15, 0.3 + R() * 0.6).pal(RUSTY[c]); k.at(0, 0, z); k.extrude(q, 0.016); k.end(); if (o.lod) return; const cx = p.reduce((v, a2) => v + a2[0], 0) / p.length, cy = p.reduce((v, a2) => v + a2[1], 0) / p.length; dark(k, 1); for (const [x, y] of p) { const l = Math.hypot(cx - x, cy - y) || 1; pin(k, X(x + ((cx - x) / l) * 0.045), y + ((cy - y) / l) * 0.045, z + 0.008, 0.012); } };
    patch([[0.08, 1.74], [0.5, 1.7], [0.47, 2.23], [0.08, 2.23]], 0.034, 0); patch([[0.52, 1.72], [0.86, 1.76], [0.83, 2.23], [0.5, 2.23]], 0.04, 1); patch([[0.88, 1.7], [1.06, 1.74], [1.06, 2.23], [0.86, 2.23]], 0.033, 0); patch([[0.08, 0.38], [0.44, 0.42], [0.4, 0.7], [0.08, 0.7]], 0.036, 0); patch([[0.08, 0.07], [0.4, 0.07], [0.42, 0.4], [0.08, 0.36]], 0.032, 1); patch([[0.72, 0.38], [1.06, 0.34], [1.06, 0.7], [0.68, 0.7]], 0.039, 0); patch([[0.7, 0.07], [1.06, 0.07], [1.06, 0.32], [0.73, 0.36]], 0.033, 2);
    for (let i = 0; i < 3; i++) { k.tex(i % 2 ? 'weathered_planks' : 'weathered_brown_planks').tint(R() * 0.2, 0.3 + R() * 0.4).pal(i === 1 ? PAL.leather : PAL.wood); slab(k, X(0.485 + i * 0.075), 0.385, 0.033, 0.07, 0.62 - (i % 2) * 0.05, 0.014, 0.004); } // a hole closed with boards
    for (let i = 0; i < 4; i++) { k.tex('corrugated_iron_02').tint(0, 0.5 + R() * 0.5).pal(PAL.orange); slab(k, X(0.66 + (i % 2) * 0.012), 1.25 + i * 0.122, 0.04, 0.76, 0.102, 0.036, 0.016); } for (let i = 0; i < 4; i++) { k.tex('metal_plate').tint(0, 0.8).pal(PAL.red); slab(k, X(0.1 + i * 0.048), 1.43 - (i % 2) * 0.02, 0.038, 0.032, 0.46, 0.028, 0.008); }
    for (let i = 0; i < 3; i++) { k.tex('corrugated_iron_02').tint(0, 0.5 + R() * 0.4).pal(PAL.pale); slab(k, X(0.56), 0.85 + i * 0.096, 0.038, 0.94, 0.08, 0.03, 0.014); } k.tex('metal_plate_02').tint(0, 0.9).pal(PAL.steel); for (const y of [0.755, 1.145]) slab(k, X(W / 2), y, 0.046, W - 0.03, 0.06, 0.05, 0.008);
    dark(k, 0.7); slab(k, X(0.035), H / 2, 0.034, 0.05, H - 0.06, 0.036, 0.006); slab(k, X(W - 0.035), H / 2, 0.034, 0.05, H - 0.06, 0.036, 0.006); for (const y of [0.04, H - 0.04]) slab(k, X(W / 2), y, 0.034, W - 0.04, 0.05, 0.036, 0.006); if (!o.lod) { dark(k, 1); for (const y of [0.755, 1.145]) for (const x of [0.06, 0.32, 0.58, 0.8]) pin(k, X(x), y, 0.071, 0.016); }
    k.tex('metal_plate').tint(0, 0.8).pal(PAL.steel); slab(k, X(W - 0.17), 1.0, 0.072, 0.23, 0.42, 0.03, 0.01); if (m * s > 0) { k.tex('metal_plate').tint(0, 0.7).pal(PAL.red); slab(k, X(W - 0.17), 0.93, 0.09, 0.17, 0.2, 0.012, 0.004); if (!o.lod) { dark(k, 0.9); k.at(X(W - 0.17), 0.93, 0.096, 0, Math.PI / 2); k.lathe([[0.052, 0], [0.052, 0.012], [0.03, 0.018], [0.001, 0.02]], 14); k.end(); ember(k); k.at(X(W - 0.17), 0.93, 0.112, 0, Math.PI / 2); k.lathe([[0.02, 0], [0.014, 0.006], [0.001, 0.008]], 10); k.end(); } } if (!o.lod) pull(k, X(W - 0.31), 1.0, 0.056, 0.014);
  }); hinges(k, m, [0.3, 1.145, 1.95], 0.058, 0.3); k.tint();
}
