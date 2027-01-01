// Downloads everything, reports progress, builds texture arrays.
import { loadPack } from '../core/pack.js';
import { TextureBuilder, loadBlob, decodeImage } from './textures.js';
import { SKINS, SKIN0 } from './chest.js';
import { shared } from './materials.js';
import { LITE } from '../core/settings.js';
const base = new URL('../../', import.meta.url).href;
export const FOL = ['tree', 'shrub', 'herb'];
export async function loadAll(gfx, q, onProgress) {
  const total = 31.4e6; let got = 0; const tick = (n) => { got += n; onProgress(Math.min(0.92, got / total * 0.92)); }, out = { packs: {}, tex: {} }, T = new TextureBuilder(gfx, LITE && navigator.deviceMemory < 4 ? q.tex / 2 : q.tex), X = out.tex; /* a phone with little memory gets half of the points */
  const packs = Promise.all(['world', 'props', 'trees', 'hero', 'raiders', 'beasts', 'wear', 'cars', 'folk'].map(async (n) => { out.packs[n] = await loadPack(base + 'data/' + n + '.png', tick); }));
  const file = (n) => loadBlob(base + 'tex/' + n + '.webp', tick), wait = []; let free = 3; const turn = async (f) => { if (!free) await new Promise((r) => wait.push(r)); else free--; try { return await f(); } finally { wait.length ? wait.shift()() : free++; } }; // downloads run side by side, unpacked pictures are large: three pairs at a time
  const data = async (n) => { const b = await decodeImage(await file(n)), c = new OffscreenCanvas(b.width, b.height), x = c.getContext('2d', { willReadFrequently: true, colorSpace: 'srgb' }); x.drawImage(b, 0, 0); return x.getImageData(0, 0, b.width, b.height); }; const masks = Promise.all(['m1', 'm2'].map(data)).then((m) => { out.m1 = m[0]; out.m2 = m[1]; });
  const pair = async (a, b, f) => { const l = await Promise.all([file(a), file(b)]); await turn(async () => { const [ia, ib] = await Promise.all(l.map(decodeImage)), A = T.image(ia), B = T.image(ib); f(A, B); T.free(A); T.free(B); ia.close(); ib.close(); await new Promise((r) => setTimeout(r)); }); };
  // a set of tiles from sheets of 2048 pixels; m tells how tile l goes into the two arrays: [mode of the first, coverage, mode of the second]
  const sheet = (name, count, tile, t, m = () => [0, 0, 1]) => { const per = 2048 / tile, all = per * per; return Promise.all(Array.from({ length: Math.ceil(count / all) }, (_, s) => pair(`${name}_a${s}`, `${name}_n${s}`, (A, B) => { const rows = A.h / tile; for (let i = 0; i < all && s * all + i < count; i++) { const l = s * all + i, r = [(i % per) / per, ((i / per) | 0) / rows, 1 / per, 1 / rows], o = m(l); T.tile(t.a, l, A, B, r, o[0], o[1]); T.tile(t.n, l, A, B, r, o[2]); } }))); };
  const whole = [0, 0, 1, 1], one = (a, b, l, t, o = [0, 0, 1]) => pair(a, b, (A, B) => { T.tile(t.a, l, A, B, whole, o[0], o[1]); T.tile(t.n, l, A, B, whole, o[2]); }), set = (n, size, sn = size, o = {}) => { if (LITE && !o.full) { size = Math.min(size, 1024); sn = Math.max(256, Math.min(sn, size) / 2); } /* phones: the ground keeps every point, it fills most of the picture */ return { a: T.array(size, n, { srgb: true, ...o }), n: T.array(sn, n, o) }; }, jobs = [packs, masks];
  X.t = set(13, 1024, 1024, { full: true }); jobs.push(sheet('t', 12, 1024, X.t, () => [0, 0, 3]), one('t_a3', 't_n3', 12, X.t, [0, 0, 3])); // ground
  X.v = set(8, 2048, 1024); for (let i = 0; i < 8; i++) jobs.push(one('v_a' + i, 'v_n' + i, i, X.v)); // vehicles
  X.h = set(11, 1024); X.c = set(3, 1024); X.w = set(4, 1024); jobs.push(sheet('h', 11, 1024, X.h), sheet('c', 3, 1024, X.c), sheet('w', 4, 1024, X.w)); // things in the hand, raiders, clothes
  X.f = set(FOL.length, 1024, 1024, { clamp: true }); FOL.forEach((n, i) => jobs.push(one('f_a_' + n, 'f_n_' + n, i, X.f, [5, { herb: 1.5, shrub: 1.3, tree: 1.22 }[n], 4]))); // leaves
  X.hero = set(3, 2048, 1024); X.g = set(3, 1024); for (let i = 0; i < 3; i++) jobs.push(one('hero_a' + i, 'hero_n' + i, i, X.hero, i < 2 ? undefined : [2, 1.25, 1]), one('g_a' + i, 'g_n' + i, i, X.g, i < 2 ? undefined : [2, 1.15, 1])); // the player and the travellers: skin, cloth, then hair or cut edges
  X.b = set(6, 1024); jobs.push(sheet('b', 6, 1024, X.b, (l) => [2, l === 1 ? 1.25 : l === 5 ? 1.12 : 0, 4])); // animals
  X.k = set(SKINS.length, 2048, 1024); SKINS.forEach((_, i) => jobs.push(one('k_a' + i, 'k_n' + i, i, X.k, [6, 0, 3]))); shared.uKA.value = X.k.a; shared.uKB.value = X.k.n; // the chests
  await packs; const n = out.packs.props.head.layers.length; if (n > SKIN0) throw new Error('SKIN0'); /* the chests' own layer numbers would be taken: a higher one is needed in chest.js */ X.p = set(n, 512); jobs.push(sheet('p', n, 512, X.p)); await Promise.all(jobs); T.done(); out.texBytes = T.bytes; out.bc = T.bc; return out; // walls, wood, metal and everything standing around
}
