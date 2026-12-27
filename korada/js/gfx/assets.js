// Downloads everything, reports progress, builds texture arrays.
import { loadPack } from '../core/pack.js';
import { TextureBuilder, loadImage } from './textures.js';
const base = new URL('../../', import.meta.url).href;
export const FOL = ['tree', 'shrub', 'herb'];
export async function loadAll(gfx, q, onProgress) {
  const total = 38.5e6; let got = 0; const tick = (n) => { got += n; onProgress(Math.min(0.92, got / total * 0.92)); }; const J = (n) => loadPack(base + 'data/' + n + '.json', tick), I = (n) => loadImage(base + 'tex/' + n + '.webp', tick);
  const out = { packs: {}, tex: {} }; const T = new TextureBuilder(gfx, q.tex), X = out.tex;
  const packs = Promise.all(['world', 'props', 'trees', 'hero', 'raiders', 'beasts'].map(async (n) => { out.packs[n] = await J(n); }));
  const data = async (n) => { const b = await I(n), c = new OffscreenCanvas(b.width, b.height), x = c.getContext('2d', { willReadFrequently: true, colorSpace: 'srgb' }); x.drawImage(b, 0, 0); return x.getImageData(0, 0, b.width, b.height); }; const masks = Promise.all(['m1', 'm2'].map(data)).then((m) => { out.m1 = m[0]; out.m2 = m[1]; });
  const props = packs.then(() => out.packs.props.head.layers.length); const pair = async (a, b, f) => { const [ia, ib] = await Promise.all([I(a), I(b)]); const A = T.image(ia), B = T.image(ib); f(A, B); T.free(A); T.free(B); ia.close(); ib.close(); await new Promise((r) => setTimeout(r)); };
  const sheet = async (name, count, tile, sheets, ta, tn) => { const per = 2048 / tile; for (let s = 0; s < sheets; s++) await pair(`${name}_a${s}`, `${name}_n${s}`, (A, B) => { for (let i = 0; i < per * per && s * per * per + i < count; i++) { const r = [(i % per) * tile, ((i / per) | 0) * tile, tile, tile], l = s * per * per + i; T.tile(ta, l, A, B, r, 0); T.tile(tn, l, A, B, r, 1); } }); };
  X.t = { a: T.array(1024, 12, { srgb: true }), n: T.array(1024, 12) }; const terr = (async () => { const hi = T.image(await I('t_h')); for (let s = 0; s < 3; s++) await pair(`t_a${s}`, `t_n${s}`, (A, B) => { for (let i = 0; i < 4; i++) { const l = s * 4 + i, r = [(i & 1) * 1024, (i >> 1) * 1024, 1024, 1024]; T.tile(X.t.a, l, A, B, r, 0); T.tile(X.t.n, l, B, hi, r, 3, 0, [(l % 4) * 512, ((l / 4) | 0) * 512, 512, 512]); } }); T.free(hi); })();
  X.h = { a: T.array(1024, 16, { srgb: true }), n: T.array(1024, 16) }; const held = sheet('h', 16, 1024, 4, X.h.a, X.h.n); X.c = { a: T.array(1024, 3, { srgb: true }), n: T.array(1024, 3) }; const coat = sheet('c', 3, 1024, 1, X.c.a, X.c.n);
  X.f = { a: T.array(1024, FOL.length, { srgb: true, clamp: true }), n: T.array(1024, FOL.length, { clamp: true }) }; const fol = Promise.all(FOL.map((n, i) => pair('f_a_' + n, 'f_n_' + n, (A, B) => { const r = [0, 0, 1024, 1024]; T.tile(X.f.a, i, A, B, r, 5, { herb: 1.5, shrub: 1.3, tree: 1.22 }[n]); T.tile(X.f.n, i, A, B, r, 4); })));
  X.hero = { a: T.array(2048, 3, { srgb: true }), n: T.array(1024, 3) }; const hero = (async () => { for (let i = 0; i < 3; i++) await pair('hero_a' + i, 'hero_n' + i, (A, B) => { const f = (t) => [0, 0, t.w, t.h]; if (i < 2) T.tile(X.hero.a, i, A, B, f(A), 0, 0, f(B)); else T.tile(X.hero.a, i, A, B, f(A), 2, 1.25); T.tile(X.hero.n, i, A, B, f(A), 1, 0, f(B)); }); })();
  X.b = { a: T.array(1024, 5, { srgb: true }), n: T.array(1024, 5) }; const beast = pair('b_a', 'b_n', (A, B) => { for (let i = 0; i < 5; i++) { const r = [(i & 1) * 1024, (i >> 1) * 1024, 1024, 1024]; T.tile(X.b.a, i, A, B, r, 2, i === 1 ? 1.25 : 0); T.tile(X.b.n, i, A, B, r, 4); } });
  const n = await props; X.p = { a: T.array(512, n, { srgb: true }), n: T.array(512, n) }; const prop = sheet('p', n, 512, 8, X.p.a, X.p.n); await Promise.all([packs, masks, terr, held, coat, fol, hero, beast, prop]); T.done(); out.texBytes = T.bytes; out.bc = T.bc; return out;
}
