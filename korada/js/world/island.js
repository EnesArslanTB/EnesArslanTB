// The island as data: heights on a 1 m grid, biome masks, water levels, paths. Rendering and gameplay both read from here.
import { clamp, fbm2, hash2, lerp, smooth } from '../core/util.js';

export const SIZE = 2048, HALF = 1024, SEA = 0, LAKE = { x: 170, z: 95, r: 62 }, VOLCANO = { x: -70, z: -300, rim: 200, floor: 137 };
export const LAYERS = ['sand', 'pebble', 'grass', 'forest', 'leaves', 'moss', 'cliff', 'rock', 'ash', 'snow', 'mud', 'mossrock'];

export class Island {
  constructor(pack, m1, m2) {
    const meta = this.meta = pack.head.meta; this.pos = meta.pos; this.lake = meta.lake; this.streams = meta.streams; this.paths = meta.paths; this.kinds = meta.kinds; this.m1 = m1; this.m2 = m2; // ImageData 1024x1024 at 2 m
    const n = 1024, q = Float32Array.from(pack.get('h')), N = SIZE, tmp = new Float32Array(N * n), H = this.H = new Float32Array(N * N), w = [];
    for (const t of [0.25, 0.75]) { const a = t * t, b = a * t; w.push([-0.5 * b + a - 0.5 * t, 1.5 * b - 2.5 * a + 1, -1.5 * b + 2 * a + 0.5 * t, 0.5 * b - 0.5 * a]); } // Catmull-Rom at the two phases of the 2 m -> 1 m resample
    { // sea cliffs jump sixty metres between two samples; spread the drop over a few of them so the edge does not break into needles
      let a = q; for (let pass = 0; pass < 3; pass++) { const o = Float32Array.from(a); for (let z = 1; z < n - 1; z++) for (let x = 1; x < n - 1; x++) { const i = z * n + x, c = a[i]; let lo = c, hi = c, s = 0; for (let j = -1; j < 2; j++) for (let k = -1; k < 2; k++) { const v = a[i + j * n + k]; if (v < lo) lo = v; if (v > hi) hi = v; s += v; } const w = clamp((hi - lo - 1800) / 1600); if (w > 0) o[i] = c + (s / 9 - c) * w; } a = o; } q.set(a); }
    for (let z = 0; z < n; z++) for (let x = 0; x < N; x++) { const u = x / 2 - 0.5, i = Math.floor(u), k = w[u - i < 0.5 ? 0 : 1], r = z * n; let s = 0; for (let j = 0; j < 4; j++) s += k[j] * q[r + clamp(i - 1 + j, 0, n - 1)]; tmp[z * N + x] = s / 200 - 64; }
    for (let z = 0; z < N; z++) { const u = z / 2 - 0.5, i = Math.floor(u), k = w[u - i < 0.5 ? 0 : 1], a = [0, 1, 2, 3].map((j) => clamp(i - 1 + j, 0, n - 1) * N); for (let x = 0; x < N; x++) H[z * N + x] = k[0] * tmp[a[0] + x] + k[1] * tmp[a[1] + x] + k[2] * tmp[a[2] + x] + k[3] * tmp[a[3] + x]; }
    // small relief the 2 m data cannot hold: stronger on steep rock, none on paths and building ground
    const T = new Float32Array(65536); for (let y = 0; y < 256; y++) for (let x = 0; x < 256; x++) { let s = 0, a = 0.5; for (let o = 0; o < 4; o++) { const f = 256 >> o, p = (256 / f) * 1; void p; const g = 6 - o, px = x / (1 << g) * 1, py = y / (1 << g), ix = Math.floor(px), iy = Math.floor(py), m = 256 >> g; let fx = px - ix, fy = py - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); const h = (i, j) => hash2(((i % m) + m) % m + o * 977, ((j % m) + m) % m); s += a * (lerp(lerp(h(ix, iy), h(ix + 1, iy), fx), lerp(h(ix, iy + 1), h(ix + 1, iy + 1), fx), fy) - 0.5); a *= 0.62; } T[y * 256 + x] = s; }
    const site = Object.keys(meta.sites).map((k) => [this.pos[k]?.[0], this.pos[k]?.[2], { village: 74, salt: 66, geo: 60, mine: 52, observatory: 44, lighthouse: 26 }[k] || 20]).filter((s) => s[0] !== undefined); const calm = new Uint8Array(1024 * 1024).fill(255);
    for (const [sx, sz, r] of site) for (let z = Math.max(0, (sz - r + HALF) >> 1); z < Math.min(1024, (sz + r + HALF) >> 1); z++) for (let x = Math.max(0, (sx - r + HALF) >> 1); x < Math.min(1024, (sx + r + HALF) >> 1); x++) { const d = Math.hypot(x * 2 - HALF - sx, z * 2 - HALF - sz) / r; calm[z * 1024 + x] = Math.min(calm[z * 1024 + x], 255 * smooth(0.7, 1, d)); }
    for (let z = 1; z < N - 1; z++) for (let x = 1; x < N - 1; x++) { const i = z * N + x, h = H[i]; if (h < -6) continue; const s = Math.abs(tmp[(z >> 1) * N + Math.min(N - 1, x + 1)] - tmp[(z >> 1) * N + x]) + 0.001, c = (z >> 1) * 1024 + (x >> 1), k = calm[c] / 255 * (1 - m2.data[c * 4] / 280); H[i] = h + T[((z & 255) << 8) | (x & 255)] * (0.22 + 1.1 * Math.min(1, s * 0.9)) * k; }
    this.normals();
  }
  normals() { // rgba8: normal x, normal z, cavity, steepness
    const N = SIZE, H = this.H, o = this.N = new Uint8Array(N * N * 4), c = 256, B = new Float32Array(c * c); for (let z = 0; z < c; z++) for (let x = 0; x < c; x++) { let s = 0; for (let j = 0; j < 8; j += 2) for (let i = 0; i < 8; i += 2) s += H[(z * 8 + j) * N + x * 8 + i]; B[z * c + x] = s / 16; }
    for (let z = 0; z < N; z++) for (let x = 0; x < N; x++) { const i = z * N + x, a = H[x ? i - 1 : i], b = H[x < N - 1 ? i + 1 : i], d = H[z ? i - N : i], e = H[z < N - 1 ? i + N : i], nx = (a - b) / 2, nz = (d - e) / 2, l = 1 / Math.sqrt(nx * nx + 1 + nz * nz); o[i * 4] = nx * l * 127 + 128; o[i * 4 + 1] = nz * l * 127 + 128; const u = clamp(x / 8 - 0.5, 0, c - 1.01), v = clamp(z / 8 - 0.5, 0, c - 1.01), iu = u | 0, iv = v | 0, fu = u - iu, fv = v - iv, q = iv * c + iu, m = (B[q] * (1 - fu) + B[q + 1] * fu) * (1 - fv) + (B[q + c] * (1 - fu) + B[q + c + 1] * fu) * fv; o[i * 4 + 2] = clamp(128 + (H[i] - m) * 26, 0, 255); o[i * 4 + 3] = clamp((1 - l) * 255 * 1.6, 0, 255); }
  }
  height(x, z) { const u = clamp(x + HALF, 0, SIZE - 1.001), v = clamp(z + HALF, 0, SIZE - 1.001), i = u | 0, j = v | 0, f = u - i, g = v - j, k = j * SIZE + i, H = this.H; return (H[k] * (1 - f) + H[k + 1] * f) * (1 - g) + (H[k + SIZE] * (1 - f) + H[k + SIZE + 1] * f) * g; }
  normal(x, z, o = [0, 1, 0]) { const a = this.height(x - 0.6, z) - this.height(x + 0.6, z), b = this.height(x, z - 0.6) - this.height(x, z + 0.6), l = 1 / Math.hypot(a, 1.2, b); o[0] = a * l; o[1] = 1.2 * l; o[2] = b * l; return o; }
  slope(x, z) { return Math.hypot(this.height(x - 1, z) - this.height(x + 1, z), this.height(x, z - 1) - this.height(x, z + 1)) / 2; }
  mask(m, c, x, z) { const u = clamp((x + HALF) / 2 - 0.5, 0, 1022.99), v = clamp((z + HALF) / 2 - 0.5, 0, 1022.99), i = u | 0, j = v | 0, f = u - i, g = v - j, k = (j * 1024 + i) * 4 + c, d = m.data; return ((d[k] * (1 - f) + d[k + 4] * f) * (1 - g) + (d[k + 4096] * (1 - f) + d[k + 4100] * f) * g) / 255; }
  forest(x, z) { return this.mask(this.m1, 0, x, z); } birch(x, z) { return this.mask(this.m1, 1, x, z); } ash(x, z) { return this.mask(this.m1, 2, x, z); }
  path(x, z) { return this.mask(this.m2, 0, x, z); } sulphur(x, z) { return this.mask(this.m2, 1, x, z); } moist(x, z) { return this.mask(this.m2, 2, x, z); }
  water(x, z) { // surface height of the water above this point, or -Infinity on dry land
    const h = this.height(x, z); if ((x - LAKE.x) ** 2 + (z - LAKE.z) ** 2 < (LAKE.r + 14) ** 2 && h < this.lake) return this.lake; if (h < SEA) return SEA;
    for (const s of this.streams) for (let i = 0; i < s.length - 1; i++) { const a = s[i], dx = x - a[0], dz = z - a[2]; if (dx * dx + dz * dz < 64) { const b = s[i + 1], ex = b[0] - a[0], ez = b[2] - a[2], t = clamp((dx * ex + dz * ez) / (ex * ex + ez * ez + 1e-6)), y = lerp(a[1], b[1], t); if (Math.hypot(dx - ex * t, dz - ez * t) < a[3] + 0.8 && h < y) return y; } }
    return -Infinity;
  }
  groundKind(x, z) { // for footsteps and particles
    const h = this.height(x, z), s = this.slope(x, z); if (this.water(x, z) > h + 0.05) return 'water'; if (s > 0.85) return 'rock'; if (h < 2.7) return 'sand'; if (this.ash(x, z) > 0.5) return 'ash'; if (this.path(x, z) > 0.45) return 'dirt'; if (this.birch(x, z) > 0.35 || this.forest(x, z) > 0.45) return 'leaves'; return 'grass';
  }
  region(x, z) { // names shown on the map and in the compass line
    const near = (k, r) => { const p = this.pos[k]; return p && (p[0] - x) ** 2 + (p[2] - z) ** 2 < r * r; }; const names = [['lighthouse', 60, 'Fener Adacığı'], ['village', 95, 'Sessiz Liman'], ['salt', 85, 'Tuzla'], ['observatory', 70, 'Rasathane'], ['geo', 80, 'Buhar Santrali'], ['mine', 75, 'Bazalt Ocağı'], ['airship', 60, 'Düşen Zeplin'], ['wreck', 60, 'Batık'], ['chapel', 34, 'Yıkık Şapel'], ['radio', 34, 'Telsiz İstasyonu'], ['spring', 45, 'Kükürt Kaynağı'], ['camp1', 32, 'Dere Kampı'], ['camp2', 32, 'Yamaç Kampı'], ['camp3', 32, 'Yarık Kampı'], ['cove', 40, 'Kuzey Burnu']];
    for (const [k, r, n] of names) if (near(k, r)) return n; const d = Math.hypot(x - VOLCANO.x, z - VOLCANO.z); if (d < 80) return 'Kor Krateri'; if (d < 290) return 'Kor Dağı'; if ((x - LAKE.x) ** 2 + (z - LAKE.z) ** 2 < 100 ** 2) return 'Ayna Gölü'; const h = this.height(x, z); if (h < 0.2) return 'Açık Deniz'; if (h < 4) return 'Kara Kumsal'; if (this.birch(x, z) > 0.35) return 'Kor Huşu Ormanı'; if (this.forest(x, z) > 0.4) return 'Çam Ormanı'; if (this.ash(x, z) > 0.4) return 'Kül Yamaçları'; return z < -350 ? 'Kuzey Falezleri' : x < -350 ? 'Batı Yaylası' : x > 350 ? 'Doğu Yaylası' : 'Funda Düzlüğü';
  }
  raycast(o, d, max, step = 0.6) { // ray against the ground; returns distance or -1
    let t = 0, py = o[1] - this.height(o[0], o[2]); if (py < 0) return 0; while (t < max) { const s = Math.max(step, py * 0.45); t = Math.min(max, t + s); const y = o[1] + d[1] * t - this.height(o[0] + d[0] * t, o[2] + d[2] * t); if (y < 0) { let a = t - s, b = t; for (let i = 0; i < 10; i++) { const m = (a + b) / 2; if (o[1] + d[1] * m < this.height(o[0] + d[0] * m, o[2] + d[2] * m)) b = m; else a = m; } return b; } py = y; if (t >= max) break; } return -1;
  }
}
export const macro = (x, z) => fbm2(x * 0.011, z * 0.011, 3);
