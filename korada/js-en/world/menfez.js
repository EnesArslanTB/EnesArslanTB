// Where a stream runs under the old road: a stone mouth on either side of the bank, with a grating in the dark opening.
import { PAL } from '../gfx/materials.js';
import * as K from './sitekit.js';

export function culvert(P, c) { // the water comes out of, or goes into, the bank along z; y = 0 is its surface
  const top = c.top - c.y + 0.22, gap = Math.min(top - 0.34, 0.95); P.part(0, 0, c.yaw, (k) => {
    k.tint(0.05, 0.1); for (const s of [-1, 1]) { K.slab(k, s * 1.62, (gap - 2) / 2, 0, 0.92, gap + 2, 0.56, 'rock_wall_08', 0, { sharp: true }); for (let i = 0; i < 3; i++) K.slab(k, s * (2.2 + i * 0.5), (top - 0.12 - i * 0.24 - 2) / 2, 0.1 + i * 0.44, 0.74, top + 1.88 - i * 0.24, 0.5, 'rock_wall_08', -s * 0.72, { sharp: true }); }
    K.slab(k, 0, (gap + top) / 2, 0.02, 4.3, top - gap, 0.62, 'rock_wall_08', 0, { sharp: true }); K.slab(k, 0, top + 0.05, 0.02, 4.5, 0.12, 0.76, 'dark_rock'); k.tint(1, 0, 0, PAL.dark / 255); K.slab(k, 0, (gap - 2) / 2, -0.24, 2.4, gap + 2, 0.06, 'dark_rock', 0, { sharp: true });
    k.tint(0.2, 0.3); k.tex('rust_coarse_01'); for (let i = -3; i <= 3; i++) k.tube([[i * 0.3, -1.9, 0.12], [i * 0.3, gap + 0.02, 0.12]], 0.022, 6); k.tube([[-1.16, gap * 0.45, 0.12], [1.16, gap * 0.45, 0.12]], 0.02, 6);
  }, { y: c.y, one: true, moss: 0.45, pad: false }); const G = P.G; for (const n of G.nat.near(P.x, P.z)) if (!n.gone && (n.x - P.x) ** 2 + (n.z - P.z) ** 2 < (3.4 + n.r) ** 2) G.nat.hide(n);
}
