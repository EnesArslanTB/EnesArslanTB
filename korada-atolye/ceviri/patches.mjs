// Modules written by hand in C#, and small changes of the text where the code relies on something C# cannot do.
import { EXTRA } from './load.mjs';
export const EXTERN = { 'core/util.js': 'Util', 'core/host.js': 'Host', 'gfx/assets.js': 'Assets', 'core/pack.js': 'PackIO' };
export const PATCHES = []; const P = (file, from, to, n) => PATCHES.push({ file, from, to, n });
P('world/island.js', "pack.get('h')", "pack.u16('h')");
for (const [k, t] of [['k', 'u8'], ['s', 'u8'], ['r', 'u8'], ['x', 'u16'], ['z', 'u16']]) P('world/nature.js', `pack.get('${k}')`, `pack.${t}('${k}')`);
for (const [k, t] of [['h', 'i16'], ['q', 'i16'], ['t', 'i16']]) P('gfx/chars.js', `this.pack.get(k + '${k}')`, `this.pack.${t}(k + '${k}')`);
for (const [k, t] of [['c', 'u8'], ['j', 'u8'], ['w', 'u8']]) P('gfx/chars.js', `pack.get(k + '${k}')`, `pack.${t}(k + '${k}')`);
for (const [k, t] of [['i', 'u32'], ['l', 'u8'], ['n', 'i8'], ['p', 'f32'], ['u', 'f32']]) P('gfx/kit.js', `pack.get(k + '${k}')`, `pack.${t}(k + '${k}')`);
for (const [k, t] of [['i', 'u32'], ['l', 'u8'], ['n', 'i8'], ['p', 'f32'], ['u', 'f32'], ['c', 'u8']]) P('gfx/flora.js', `pack.get(name + '.${k}')`, `pack.${t}(name + '.${k}')`);
P('audio/audio.js', 'loadPack(new URL(`../../snd/${f}.png`, import.meta.url))', 'loadPack(`snd/${f}.png`)');
// a value with a name, used for uniforms of many types
export const MACROS = [['gfx/pipeline.js', 'V']];
P('gfx/gfx.js', 'export const U = {};', 'export const U = new THREE.Uniforms();');
P('gfx/gfx.js', `constructor(canvas) {
    const r = this.r = new THREE.WebGLRenderer({ canvas, antialias: false, alpha: false, depth: false, stencil: false, powerPreference: 'high-performance', preserveDrawingBuffer: false });
    this.gl = r.getContext(); r.autoClear = false;`, `constructor(gpu) {
    const r = this.r = new THREE.WebGLRenderer(gpu); r.autoClear = false;`);
P('gfx/gfx.js', `const gl = this.gl, ext = (n) => gl.getExtension(n);
    this.ext = { float: ext('EXT_color_buffer_float'), half: ext('EXT_color_buffer_half_float'), linear: ext('OES_texture_float_linear'), s3tc: ext('WEBGL_compressed_texture_s3tc'), s3srgb: ext('WEBGL_compressed_texture_s3tc_srgb'), aniso: ext('EXT_texture_filter_anisotropic') };
    this.aniso = this.ext.aniso ? Math.min(8, gl.getParameter(this.ext.aniso.MAX_TEXTURE_MAX_ANISOTROPY_EXT)) : 1; this.hdr = THREE.HalfFloatType;
    const dbg = ext('WEBGL_debug_renderer_info'); this.gpu = dbg ? String(gl.getParameter(dbg.UNMASKED_RENDERER_WEBGL)) : ''; this.soft = /swiftshader|llvmpipe|software|basic render/i.test(this.gpu);`, `this.aniso = Math.min(8, gpu.MaxAnisotropy); this.hdr = THREE.HalfFloatType; this.gpu = gpu.Name; this.soft = /swiftshader|llvmpipe|software|basic render/i.test(this.gpu);`);
P('gfx/pipeline.js', `gl = g.gl, u = (m, k, v) =>`, `u = (m, k, v) =>`);
P('gfx/pipeline.js', `const pa = r.properties.get(this.A).__webglFramebuffer, pb = r.properties.get(this.B).__webglFramebuffer; gl.bindFramebuffer(gl.READ_FRAMEBUFFER, pa); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, pb); gl.disable(gl.SCISSOR_TEST); gl.blitFramebuffer(0, 0, this.w, this.h, 0, 0, this.w, this.h, gl.DEPTH_BUFFER_BIT, gl.NEAREST); r.state.reset(); r.setRenderTarget(null); r.setRenderTarget(this.B);`, `r.copyDepth(this.A, this.B); r.setRenderTarget(null); r.setRenderTarget(this.B);`);
P('gfx/kit.js', `R = (i) => (typeof r === 'number' ? r : r[i])`, `R = (i) => JS.NumAt(r, i)`);
P('gfx/kit.js', `n > 65535 ? new Uint32Array(this.i) : new Uint16Array(this.i)`, `JS.Indices(n, this.i)`);
P('gfx/kit.js', `n > 65535 ? a.i : new Uint16Array(a.i)`, `JS.Indices(n, a.i)`);
P('game/use.js', `call = (f) => (typeof f === 'function' ? f() : f)`, `call = (f) => f?.Get()`);
P('game/boats.js', `c = (v) => (typeof v === 'function' ? v() : v)`, `c = (v) => v?.Get()`);
const SAY = { name: 'Say', hint: 'Say', altHint: 'Say', info: 'Say' };
export const HINTS = [['gfx/kit.js', 'Kit.tex', 0, 'any'], ['gfx/kit.js', 'Kit.tube', 1, 'any'], ['game/items.js', 'def', 3, { two: 'any' }], ['game/use.js', 'Usables.add', 0, SAY], ['gfx/chars.js', 'Actor.bone', 0, 'any']];

P('gfx/chars.js', `new a.array.constructor(nv * a.itemSize); let p = 0; for (const g of list) { A.set(g.attributes[k].array, p); p += g.attributes[k].array.length; }`, `Geo.Join(list, k);`);
P('gfx/chars.js', `new (nv > 65535 ? Uint32Array : Uint16Array)(ni); let v = 0, i = 0; for (const g of list) { const x = g.index.array; for (let q = 0; q < x.length; q++) I[i++] = x[q] + v; v += g.attributes.position.count; }`, `Geo.JoinIndex(list);`);
P('gfx/chars.js', `let nv = 0, ni = 0; for (const g of list) { nv += g.attributes.position.count; ni += g.index.count; } for`, `for`);
P('gfx/fx.js', `(p.z - c.z) ** 2, p]); for`, `(p.z - c.z) ** 2, p, null]); for`); P('gfx/fx.js', `(s[2] - c.z) ** 2, s]);`, `(s[2] - c.z) ** 2, null, s]);`);
P('gfx/fx.js', `for (const [d, p] of all) {`, `for (const [d, p, still] of all) {`); P('gfx/fx.js', `if (Array.isArray(p)) { for (let j = 0; j < 16; j++) b[o + j] = p[j]; continue; }`, `if (still) { for (let j = 0; j < 16; j++) b[o + j] = still[j]; continue; }`);
P('game/inventory.js', `add(id, n = 1, o = {}) { // returns how many did not fit
    const st = typeof id === 'object' ? { ...id } : { ...mk(id, n), ...o }, N`, `add(id, n = 1, o = {}) { return this.addAll({ ...mk(id, n), ...o }, !!o.quiet); }
  addAll(from, quiet) { // returns how many did not fit
    const st = { ...from }, N`); P('game/inventory.js', `if (!o.quiet) this.G.emit`, `if (!quiet) this.G.emit`); P('game/inventory.js', `{ ...(typeof id === 'object' ? id : mk(id, left)), n: left }`, `mk(id, left)`); P('game/inventory.js', `this.add(st, 0, { quiet: true })`, `this.addAll(st, true)`); P('game/use.js', `G.inv.add(o.st)`, `G.inv.addAll(o.st, false)`);
for (const f of ['trucks', 'flyers']) P(`game/${f === 'trucks' ? f : 'flyer'}.js`, `get alt() { return cans() ? () => G.${f}.fill(V) : null; }`, `altOf: () => (cans() ? () => G.${f}.fill(V) : null)`);
P('game/horses.js', `get alt() { return H.hint(this.m)[3]; }`, `altOf: () => H.hint(this)[3]`); P('game/use.js', `alt: best.alt,`, `alt: best.altOf ? best.altOf() : best.alt,`);

P('world/island.js', /(?<=\[)((?:0|1)\.?\d*), (?=\[-?\d)/g, '[$1, 0], ', 12); P('world/island.js', `for (const [hw, ...p] of w)`, `for (const [[hw], ...p] of w)`);

P('game/viewmodel.js', `const w = it.two || [0, 0, 0.28]`, `const w = JS.Vec(it.two) || [0, 0, 0.28]`);
P('game/trucks.js', `new a.n.constructor(n * 4)`, `new Int8Array(n * 4)`); P('game/trucks.js', `new a.u.constructor(n * 2)`, `new Float32Array(n * 2)`); P('game/trucks.js', `new a.l.constructor(n)`, `new Uint8Array(n)`);
P('game/ai.js', `pick = (l) => l[Math.floor(R() * l.length)], SEEN`, `SEEN`); P('game/ai.js', / pick\(/g, ' JS.Pick(', 0); P('game/events.js', `pick = (l) => l[Math.floor(R() * l.length)]`, `pick = 0`);
HINTS.push(['game/deploy.js', 'Deploy.actions', -1, SAY], ['game/trucks.js', 'door', -1, SAY], ['game/flyer.js', 'door', -1, SAY], ['game/boats.js', 'u@61', null, SAY]);

// ---- the start of the game: the page around it does not exist here
P('main.js', `const P = new URLSearchParams(location.search), T0 = performance.now(), TEST = P.has('test'), log = (...a) => { if (TEST || P.has('log')) console.log(((performance.now() - T0) / 1000).toFixed(1) + 's', ...a); };
const G = Object.assign(new Emitter(), { THREE, U, mobs: [], time: 0, busyUI: false, paused: false, torchOn: false, test: TEST }); window.KORADA = G; if (TEST) window.K = G;`, `class Game extends Emitter { constructor() { super(); } }
const P = Host.args, T0 = performance.now(), TEST = P.has('test'), log = (a) => { Host.log(((performance.now() - T0) / 1000).toFixed(1) + 's ' + a); };
export const G = Object.assign(new Game(), { U, mobs: [], time: 0, busyUI: false, paused: false, torchOn: false, test: TEST });`);
P('main.js', `const breathe = () => new Promise((r) => setTimeout(r));`, `const breathe = () => Host.breathe();`);
P('main.js', /function lost\(\) \{[\s\S]*?\n\}\n/, '');
P('main.js', ` cv.addEventListener('webglcontextlost', (e) => { e.preventDefault(); lost(); }); let g; try { g = new Gfx(cv); } catch { fail('Tarayıcın WebGL 2 açamadı. Güncel Chrome, Edge ya da Firefox ile dene ve donanım hızlandırmayı aç.'); return; } if (!g.gl.createVertexArray) { fail('Bu oyun için WebGL 2 gerekiyor.'); return; }`, ` const g = new Gfx(Host.gpu);`);
P('main.js', `log('gpu', g.gpu, name)`, `log('gpu ' + g.gpu + ' ' + name)`); P('main.js', `g.r.resetState(); for (const f of early) g.warm([f()].flat());`, `for (const f of early) g.warm(f());`);
P('main.js', `log('assets', (A.texBytes / 1e6 | 0) + 'MB')`, `log('assets ' + (A.texBytes / 1e6 | 0) + 'MB')`); P('main.js', `log('nature', G.nat.nodes.length)`, `log('nature ' + G.nat.nodes.length)`); P('main.js', `log('crags', G.nat.nodes.length)`, `log('crags ' + G.nat.nodes.length)`);
P('main.js', `window.READY = true;`, ``); P('main.js', `Object.defineProperty(G, 'hour', { set(h) { G.wx.hour = h; G.jump = true; G.stopClock = false; }, get() { return G.wx.hour; } });`, ``);
P('main.js', `G.saveSettings = saveSettings; G.settings = settings; G.store = store;`, `G.saveSettings = saveSettings; G.settings = settings;`);
P('main.js', `boot().catch((e) => { console.error(e); fail('Bir şey ters gitti: ' + (e?.message || e) + '. Sayfayı yenilemeyi dene.'); });`, `export const start = () => boot(); export const failed = (e) => fail('Bir şey ters gitti: ' + e);`);
P('main.js', `(D.x - 0)`, `(D.x - 0)`, 0); PATCHES.pop();
// materials that can be made before any file has arrived: always a list
P('gfx/terrain.js', `early.push(() => new THREE.RawShaderMaterial(SRC));`, `early.push(() => [new THREE.RawShaderMaterial(SRC)]);`); P('gfx/fx.js', `early.push(() => new THREE.RawShaderMaterial(SRC));`, `early.push(() => [new THREE.RawShaderMaterial(SRC)]);`); P('gfx/beam.js', `early.push(() => new THREE.RawShaderMaterial(SRC));`, `early.push(() => [new THREE.RawShaderMaterial(SRC)]);`);
P('gfx/flora.js', `early.push(() => new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, ...CARD }), () => new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, ...BLADE }));`, `early.push(() => [new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, ...CARD }), new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, ...BLADE })]);`);
// ---- keys and mouse
P('core/input.js', `const MAC = /mac|iphone|ipad/i.test(navigator.platform || '');`, `const MAC = Host.mac;`);
P('core/input.js', `try { const p = this.el.requestPointerLock({ unadjustedMovement: false }); p?.catch?.((e) => { if (e.name === 'SecurityError' || e.name === 'NotSupportedError') this.refused(true); }); } catch { this.refused(true); }`, `this.el.requestPointerLock();`);
// ---- pictures of the items
P('gfx/icons.js', /const c = document\.createElement\('canvas'\);[\s\S]*?rt\.texture\.dispose\(\);\n  const blob = await new Promise\(\(ok\) => c\.toBlob\(ok, 'image\/png'\)\); /, `rt.dispose(); out.dispose(); rt.texture.dispose(); `); P('gfx/icons.js', `return { url: URL.createObjectURL(blob), canvas: c, pos, cols, rows, px };`, `return { url: Host.picture(px8, W, H), pos, cols, rows, px };`);
// ---- the interface: every sheet is opened by its own function
P('ui/ui.js', `p.open?.(a);`, `if (a) a();`); P('ui/ui.js', `this.show(this.death, o)`, `this.show(this.death, () => this.death.open(o))`); P('ui/ui.js', `this.show(this.menus);`, `this.show(this.menus, () => this.menus.open());`, 2); P('ui/ui.js', `this.show(this.menus, 'tus')`, `this.show(this.menus, () => this.menus.open('tus'))`);
P('ui/ui.js', `this.show(this.roll, b);`, `this.show(this.roll, () => this.roll.open(b));`); P('ui/ui.js', `this.show(this.roll, 'defter');`, `this.show(this.roll, () => this.roll.openTab('defter'));`); P('ui/ui.js', `this.show(this.roll, 'rehber');`, `this.show(this.roll, () => this.roll.openTab('rehber'));`); P('ui/ui.js', `this.show(this.roll);`, `this.show(this.roll, () => this.roll.open(null));`, 2);
P('ui/ui.js', `this.show(this.hammer, p);`, `this.show(this.hammer, () => this.hammer.open(p));`); P('ui/ui.js', `journal() { this.show(this.book); }`, `journal() { this.show(this.book, () => this.book.open()); }`); P('ui/ui.js', `this.show(this.book);`, `this.show(this.book, () => this.book.open());`); P('ui/ui.js', `this.show(this.map);`, `this.show(this.map, () => this.map.open());`, 2);
P('game/camp.js', `G.ui.show(C.G.ui.trade, this)`, `G.ui.show(C.G.ui.trade, () => C.G.ui.trade.open(this))`);
P('ui/ui.js', `p.draw?.();`, `p.draw();`);
P('ui/panels.js', `open(box) { const tab = box === 'defter' || box === 'rehber'; this.box = tab ? null : box || null; this.side = tab ? box : 'canta';`, `openTab(k) { this.open(null); this.tab(k); }
  open(box) { this.box = box || null; this.side = 'canta';`);
P('ui/ui.js', `const n = ['roll', 'plan', 'hammer', 'map', 'trade', 'menus', 'book', 'death']; `, ``); P('ui/ui.js', `for (const k of n) { this[k].root.hidden = true; this.veil.append(this[k].root); }`, `for (const k of [this.roll, this.plan, this.hammer, this.map, this.trade, this.menus, this.book, this.death]) { k.root.hidden = true; this.veil.append(k.root); }`);
P('ui/ui.js', `this.root.dataset.p = p.root.classList[0];`, `this.root.dataset.p = p.root.getAttribute('class').split(' ')[0];`);
P('ui/hud.js', `export class Hud {`, `import { Kept } from '../core/host.js'; export class Hud extends Kept {`); P('ui/hud.js', `constructor(ui) {
    this.ui = ui; const G`, `constructor(ui) {
    super(); this.ui = ui; const G`); P('ui/hud.js', `this.$ = (s) => r.querySelector(s); this.c = {};`, `this.$ = (s) => r.querySelector(s);`); P('ui/hud.js', `set(id, v, f) { if (this.c[id] !== v) { this.c[id] = v; f(v); } }`, ``);
P('ui/hud.js', `g.className.baseVal = v ? 'moon' : '';`, `g.setAttribute('class', v ? 'moon' : '');`);
// ---- sounds
P('audio/audio.js', `this.raw[k] = l.map((q) => p.get(q));`, `this.raw[k] = l;`); P('audio/audio.js', `const C = window.AudioContext || window.webkitAudioContext; if (!C) return; let c; try { c = this.ctx = new C({ latencyHint: 'interactive' }); } catch { return; }`, `const c = this.ctx = new AudioContext();`);
P('audio/audio.js', /await loadPack\(`snd\/\$\{f\}\.png`\)/, `Host.sounds(f)`); P('audio/audio.js', `import { loadPack } from '../core/pack.js';`, ``);
P('audio/audio.js', `const at = pos && (pos.length ? pos : [pos.x, pos.y, pos.z]),`, `const at = JS.Vec(pos),`);
P('audio/audio.js', `if (P && Math.abs(P.pan) > 0.04 && c.createStereoPanner)`, `if (P && Math.abs(P.pan) > 0.04)`); P('audio/audio.js', `if (c.createStereoPanner) {`, `{`); P('audio/audio.js', `c.createStereoPanner ? c.createStereoPanner() : null`, `c.createStereoPanner()`);
// ---- everything one can ride or drive
EXTRA.set('game/vehicle.js', `// What a truck, a boat, an autogiro and a horse have in common.\nexport class Vehicle { constructor() { } }\n`);
for (const f of ['trucks', 'boats', 'flyer']) { P(`game/${f}.js`, `V = { own: this,`, `V = Object.assign(new Vehicle(), { own: this,`); }
P('game/trucks.js', `hitT: new Map(), puff: 0 };`, `hitT: new Map(), puff: 0 });`); P('game/boats.js', `sus: 0, ear: 0, tk: true };`, `sus: 0, ear: 0, tk: true });`); P('game/flyer.js', `lamp: [0, 1.2, 2.2], alt: 0, puff: 0 };`, `lamp: [0, 1.2, 2.2], alt: 0, puff: 0 });`);
for (const f of ['trucks', 'boats', 'flyer', 'ai']) P(`game/${f}.js`, /\n(import .*;)\n/, `\n$1 import { Vehicle } from './vehicle.js';\n`, -1); P('game/ai.js', `export class Mob {`, `export class Mob extends Vehicle {`);
P('game/horses.js', `  get p() { return this.pos; }
  to(p) { const o = qrot([], this.q, p); return [this.pos[0] + o[0], this.pos[1] + o[1], this.pos[2] + o[2]]; }
`, ''); P('game/horses.js', `this.lamp = [0, 1.9, 0.9]; this.box = r.box; this.dress();`, `this.lamp = [0, 1.9, 0.9]; this.box = r.box; this.p = this.pos; this.to = (p) => { const o = qrot([], this.q, p); return [this.pos[0] + o[0], this.pos[1] + o[1], this.pos[2] + o[2]]; }; this.dress();`);
P('game/horses.js', /\bthis\.beat\b/g, 'this.gait', 0); P('game/horses.js', /\bm\.beat\b/g, 'm.gait', 0);
// ---- who did it: a word for the player and the machines, the mob itself for the rest
HINTS.push(['game/combat.js', 'Combat.throwAt', 3, 'any'], ['game/combat.js', 'Combat.explode', 4, 'any'], ['game/ai.js', 'Mobs.hear', 2, 'any']);

P('core/settings.js', /export const store = \{[\s\S]*?\n\};\n/, ''); P('core/settings.js', `store.get(KEY) || {}`, `Store.get(KEY) || {}`); P('core/settings.js', `store.set(KEY, settings)`, `Store.set(KEY, settings)`);
for (const f of ['game/save.js', 'ui/hud.js', 'ui/map.js', 'ui/menus.js', 'game/quests.js', 'game/events.js']) P(f, /(?<![\w.])store\.(?=get|set|del)/g, 'Store.', -1);

P('game/horses.js', /\bthis\.use\b/g, 'this.grab', 0); P('game/horses.js', `m.use.off = true`, `m.grab.off = true`);
for (const f of ['ai', 'horses']) P(`game/${f}.js`, /\bsteer\(/g, 'goTo(', 0);
P('game/flyer.js', /\bV\.drop\b/g, 'V.dropT', 0); P('game/forts.js', `this.add('temel', t, i, j, 0, 0)`, `this.add('temel', t, i, j, '0', 0)`); P('game/forts.js', `this.add('tavan', t, i, j, 0, l)`, `this.add('tavan', t, i, j, '0', l)`);
P('game/ai.js', `src: this, stick`, `src: 'mob', stick`); P('ui/map.js', / x\.imageSmoothingQuality = '\w+';/, '', -1);
P('gfx/water.js', `early.push(() => new THREE.RawShaderMaterial(SRC));`, `early.push(() => [new THREE.RawShaderMaterial(SRC)]);`); P('gfx/chars.js', `const i = pack.get(k + 'i');`, `const i = pack.u32(k + 'i');`); P('gfx/chars.js', `n > 65535 ? i : new Uint16Array(i)`, `JS.Indices(n, i)`); P('gfx/chars.js', `pack.get(k + 'l')`, `pack.u8(k + 'l')`);
P('gfx/pieces.js', /\bR = o\.R\b/g, 'R = JS.Rnd(o.R)', 0); P('world/sites.js', `const R = P.R; for (const [u, v, r] of [[0, 0, 4.2]`, `const R = JS.Rnd(P.R); for (const [u, v, r] of [[0, 0, 4.2]`); P('world/sites.js', `const L = path.pts || path;`, `const L = path;`);
HINTS.push(['core/settings.js', 'settings', null, { '*': 'any' }], ['game/use.js', 'Usables.look', -1, { u: 'any' }]);
P('game/build.js', `(o) => o.node || o.solidSite || o.dep`, `(o) => !!(o.node || o.solidSite || o.dep)`, 2); P('game/build.js', /\(o\) => o\.dep\)/g, '(o) => !!o.dep)', -1);

// ---- the tasks count events; every event is told as a word and a number
P('game/quests.js', `for (const e of E) G.on(e, (...a) => this.feed(e, a));`, `void E; const f = (e, id = '', n = 1) => this.feed(e, id, n); G.on('got', (x) => f('got', x.id, x.n)); G.on('placed', (D) => f('placed', D.id)); G.on('lit', (D) => f('lit', D.id)); G.on('built', (p) => f('built', p.type)); G.on('searched', (C) => f('searched', C.car ? 'arac' : ''));
    for (const e of ['made', 'cooked', 'found', 'part']) G.on(e, (x) => f(e, x)); for (const e of ['upgraded', 'traded', 'tamed', 'claimed', 'fixed', 'flew', 'scrapped', 'lampseen', 'shipdown', 'lampset', 'lamplit']) G.on(e, () => f(e));`);
P('game/quests.js', `feed(e, a) {`, `feed(e, id, n) {`); P('game/quests.js', `f(...a) || 0`, `f(id, n) || 0`); P('game/quests.js', `const n = CHAPTERS[this.ch]; if (n) G.later(2.6, () => G.ui.title(n.t, n.d));`, `const nx = CHAPTERS[this.ch]; if (nx) G.later(2.6, () => G.ui.title(nx.t, nx.d));`);
P('game/quests.js', `const got = (id) => ({ got: (e) => (e.id === id ? e.n : 0) }), made = (id) => ({ made: (x) => +(x === id) }), placed = (id) => ({ placed: (D) => +(D.id === id) });`, `const got = (id) => ({ got: (x, n) => (x === id ? n : 0) }), made = (id) => ({ made: (x) => +(x === id) }), placed = (id) => ({ placed: (x) => +(x === id) });`);
P('game/quests.js', `searched: (C) => +!!C?.car`, `searched: (x) => +(x === 'arac')`); P('game/quests.js', /\bp\.type ===/g, 'p ===', 0); P('game/quests.js', /\bD\.id === '/g, "D === '", 0);
P('game/camp.js', `|| this.unknown());`, `|| !!this.unknown());`); P('game/boats.js', `kind: paint,`, `tone: paint,`);
P('ui/panels.js', `I.add(x, 0, { quiet: true })`, `I.addAll(x, true)`, -1);
HINTS.push(['world/sites.js', 'Place', 'R', 'Rng'], ['audio/audio.js', 'n@53', null, 'AudioNode'], ['audio/audio.js', 'n@56', null, 'AudioNode'], ['audio/audio.js', 'g@30', 1, 'AudioNode'], ['audio/music.js', 'n@34', null, 'AudioNode']);
P('world/sites.js', /\bR = P\.R\b/g, 'R = JS.Rnd(P.R)', -1);

for (const [k, t] of [['p', 'f32'], ['u', 'f32'], ['n', 'i8']]) P('gfx/chars.js', `pack.get(k + '${k}')`, `pack.${t}(k + '${k}')`, -1);

// ---- small things C# has to be told
P('gfx/uniforms.js', `Object.assign(Object.fromEntries(LIT.map((k) => [k, U[k]])), extra)`, `Geo.Pick(U, LIT, extra)`); P('gfx/sky.js', `Object.fromEntries(k.map((n) => [n, U[n]]))`, `Geo.Pick(U, k, null)`);
P('game/ai.js', ` if (this.k.beast !== false && this.fear?.(X, Z)) t = Math.min(t, 0.5);`, ``); P('game/ashship.js', `for (const i of [e].flat())`, `for (const i of JS.Flat(e))`);
P('game/ashship.js', `{ kolay: 0.6, normal: 1, zor: 1.4 }[G.settings?.difficulty] ?? 1`, `(G.settings.difficulty === 'kolay' ? 0.6 : G.settings.difficulty === 'zor' ? 1.4 : 1)`); P('game/ai.js', `({ kolay: 0.6, normal: 1, zor: 1.4 })[G.settings?.difficulty] ?? 1`, `(G.settings.difficulty === 'kolay' ? 0.6 : G.settings.difficulty === 'zor' ? 1.4 : 1)`);
P('gfx/chars.js', `new Float32Array(r.J.flat())`, `JS.FlatF(r.J)`); P('game/viewmodel.js', `this.held = packs.props.head.held`, `this.held = JS.Strs(packs.props.head.held)`);
P('main.js', /await breathe\(\)/g, 'await Host.breathe()', 0); P('main.js', `const breathe = () => Host.breathe();`, ``); P('main.js', `const load = loadAll(g, q, (f) =>`, `Host.load(q.tex, (f) =>`); P('main.js', `const A = await load;`, `const A = await Host.loaded();`);
P('ui/hud.js', `this.set('where', G.isl.region(P.pos[0], P.pos[2])`, `this.set('where', '' + G.isl.region(P.pos[0], P.pos[2])`);
P('gfx/icons.js', `b = g.boundingBox || (g.computeBoundingBox(), g.boundingBox)`, `b = Geo.Box(g)`);

// ---- names of shader values that mean different things in different materials
P('gfx/beam.js', /\buD\b/g, 'uBeamD', 0); P('gfx/flora.js', /\buDim\b/g, 'uDims', 0); P('gfx/mirror.js', /\buIn\b/g, 'uInner', 0);
P('gfx/pipeline.js', `, u = (m, k, v) => { m.uniforms[k].value = v; };`, `;`);
// ---- the arrays of shapes
P('gfx/terrain.js', `const a = this.patches.array,`, `const a = Geo.F(this.patches),`); P('gfx/flora.js', `const p = g.attributes.position.array.slice(), l = g.attributes.layer.array, I = g.index.array,`, `const p = Geo.F(g.attributes.position).slice(), l = Geo.U8(g.attributes.layer), I = Geo.Ix(g),`);
P('gfx/flora.js', `const p = g.attributes.position.array, l = g.attributes.layer.array; const t = [], ix = g.index.array,`, `const p = Geo.F(g.attributes.position), l = Geo.U8(g.attributes.layer); const t = [], ix = Geo.Ix(g),`); P('gfx/flora.js', `a = L.at.array;`, `a = Geo.F(L.at);`);
P('gfx/chars.js', `P = g.attributes.position.array.slice(), N = g.attributes.normal.array.slice(), I = g.attributes.skinI.array, W = g.attributes.skinW.array,`, `P = Geo.F(g.attributes.position).slice(), N = Geo.I8(g.attributes.normal).slice(), I = Geo.U8(g.attributes.skinI), W = Geo.U8(g.attributes.skinW),`);
P('game/viewmodel.js', `p = src.attributes.position.array.slice(), m = src.attributes.normal.array.slice(), ix = src.index.array.slice();`, `p = Geo.F(src.attributes.position).slice(), m = Geo.I8(src.attributes.normal).slice(), ix = Geo.Ix(src);`);
P('game/viewmodel.js', `const p = g.attributes.position.array, ix = g.index?.array,`, `const p = Geo.F(g.attributes.position), ix = Geo.Ix(g),`); P('game/viewmodel.js', `const l = g.attributes.layer.array;`, `const l = Geo.U8(g.attributes.layer);`); P('gfx/icons.js', `const p = g.attributes.position.array;`, `const p = Geo.F(g.attributes.position);`);
for (const f of ['instances', 'materials', 'chars']) P(`gfx/${f}.js`, /\.userData\.depth\b/g, '.depth', -1);
P('gfx/materials.js', `const d = { ...(o.defines || {}) };`, `const d = JS.Defs(o.defines);`);
P('game/forts.js', `can = F.st.free || this.key(F);`, `can = F.st.free || !!this.key(F);`); P('game/boats.js', `'tahta' in this.G.audio.bufs ? 'tahta' : 'odun'`, `'odun'`);
for (const f of ['mirror', 'icons']) { P(`gfx/${f}.js`, `uniform vec2 p;`, `uniform vec2 uPix;`); P(`gfx/${f}.js`, `-.5)*p);`, `-.5)*uPix);`); P(`gfx/${f}.js`, `p: { value: new THREE.Vector2(`, `uPix: { value: new THREE.Vector2(`); } P('gfx/mirror.js', `this.fin.uniforms.p.value`, `this.fin.uniforms.uPix.value`);
for (const f of ['materials', 'chars', 'shadow', 'sky', 'flora', 'fx', 'kit', 'pieces', 'pipeline', 'terrain', 'water', 'beam', 'instances', 'mirror', 'icons', 'glsl']) { try { P(`gfx/${f}.js`, /\bdefines: \{([^}]*)\}/g, (m, a) => `defines: JS.Defs({${a.replace(/: (\d+)/g, ": '$1'")}})`, -1); } catch { } }
P('gfx/materials.js', /\bd\.(\w+) = 1\b/g, "d.$1 = '1'", 0); P('gfx/gfx.js', `defines: o.defines || {}`, `defines: JS.Defs(o.defines)`);
P('ui/ui.js', /\bdefines: \{([^}]*)\}/g, (m, a) => `defines: JS.Defs({${a.replace(/: (\d+)/g, ": '$1'")}})`, -1);
P('game/inventory.js', `this.name = ''; Object.assign(this, o); }`, `this.name = o.name || ''; this.rule = o.rule || null; this.dep = o.dep || null; }`);
