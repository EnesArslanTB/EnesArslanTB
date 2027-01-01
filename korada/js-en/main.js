// KAMODA – an open world survival game. This file starts everything and runs one frame after the other.
import * as THREE from 'three';
import { ITEMS } from './game/items.js';
import { Gfx, U, early } from './gfx/gfx.js';
import { initUniforms } from './gfx/uniforms.js';
import { PRESETS, TOUCH, LITE, quality, settings, saveSettings, store } from './core/settings.js';
import { Input } from './core/input.js';
import { Emitter, clamp, dist2, qaxis, stumble } from './core/util.js';
import { loadAll } from './gfx/assets.js';
import { Island } from './world/island.js';
import { Sky } from './gfx/sky.js';
import { Shadows } from './gfx/shadow.js';
import { Terrain } from './gfx/terrain.js';
import { Pipeline } from './gfx/pipeline.js';
import { PhonePipeline } from './gfx/hafifhat.js';
import { Water } from './gfx/water.js';
import { Instances } from './gfx/instances.js';
import { Flora } from './gfx/flora.js';
import { Nature } from './world/nature.js';
import { Physics } from './world/physics.js';
import { Weather } from './world/weather.js';
import { setLayers } from './gfx/kit.js';
import { Chars } from './gfx/chars.js';
import { Fx } from './gfx/fx.js';
import { setModels } from './game/models.js';
import { ViewModel } from './game/viewmodel.js';
import { Inventory } from './game/inventory.js';
import { Signs } from './game/signs.js';
import { Boards } from './gfx/boards.js';
import { Player } from './game/player.js';
import { Combat } from './game/combat.js';
import { Build, Ghost } from './game/build.js';
import { Deploy } from './game/deploy.js';
import { Usables, Drops, itemKind } from './game/use.js';
import { Sites } from './world/sites.js';
import { Trucks } from './game/trucks.js';
import { Boats } from './game/boats.js';
import { Horses } from './game/horses.js';
import { Flyers } from './game/flyer.js';
import { AshShip } from './game/ashship.js';
import { Forts } from './game/forts.js';
import { Camp } from './game/camp.js';
import { Mobs } from './game/ai.js';
import { Events } from './game/events.js';
import { Save } from './game/save.js';
import { Online } from './net/online.js';
import { varMi } from './net/giris.js';
import { UI } from './ui/ui.js';
import { show as recolour } from './game/looks.js';
import { host } from './core/host.js';
import { Audio } from './audio/audio.js';

const P = new URLSearchParams(location.search), T0 = performance.now(), TEST = P.has('test'), log = (...a) => { if (TEST || P.has('log')) console.log(((performance.now() - T0) / 1000).toFixed(1) + 's', ...a); };
const G = Object.assign(new Emitter(), { THREE, U, mobs: [], time: 0, busyUI: false, paused: false, torchOn: false, test: TEST, faults: [] }); window.KORADA = G; if (TEST) window.K = G;
const bar = document.getElementById('bar'), say = document.getElementById('loadtext'), step = (f, t) => { if (bar) bar.style.transform = `scaleX(${f})`; moved = performance.now(); if (t && say && t !== stage) { stage = t; say.textContent = t; host?.tell?.('adim', t); } };
const fail = (t, card) => { over = true; document.getElementById('load').classList.add('bad'); if (say) say.textContent = t; host?.tell?.(card ? 'ekran' : 'hata', t); }; // card: the picture is what has failed, the program round the game tries another way of drawing
let stage = '', moved = 0, over = false; const slowly = setInterval(() => { if (G.ready || over) { clearInterval(slowly); return; } const s = Math.round((performance.now() - moved) / 1000); if (s >= 20 && say) say.textContent = `${stage}. The first start can take a while, please wait. (${s} s)`; }, 1000); // a long wait says that it is one
const breathe = () => new Promise((r) => setTimeout(r));

function preset(g) { const q = P.get('q') || settings.preset || (Date.now() - settings.foundT < 6048e5 && settings.found); if (PRESETS[q]) return q; const s = g.gpu; if (g.soft) return 'low'; if (TOUCH || LITE) return /apple|immortalis|xclipse|adreno[^\d]*(6[3-9]0|7[2-5]\d|8\d\d)|mali-g(7[6-9]|6[1-9]\d|7\d\d)/i.test(s) ? 'medium' : 'low'; if (/rtx|radeon rx|radeon pro|apple m\d|arc(\(tm\))? a\d/i.test(s)) return 'high'; if (/intel|uhd|iris|mali|adreno|radeon(\(tm\))? (vega \d+ |r\d |\d+m |)graphics|geforce (mx|gt |[89][1-4]0m)/i.test(s)) return 'medium'; return /nvidia|geforce|radeon|amd/i.test(s) ? 'high' : 'medium'; } // graphics that share the memory of the processor get the middle one

function lost() { // the graphics driver took the picture away: save and start again, one step lighter if it happened soon
  if (!G.ready) { fail('The graphics card dropped the picture. Close other programs and start the game again.', true); return; } if (G.lost) return; G.lost = true; if (!G.player.dead && !G.save.off) G.save.now(); if (G.net.live) store.set('korada.basla', 'online');
  if (performance.now() - T0 < 240000) { const L = Object.keys(PRESETS), i = L.indexOf(G.preset); if (i > 0) { settings.found = L[i - 1]; settings.foundT = Date.now(); if (settings.preset) settings.preset = L[i - 1]; saveSettings(); } }
  const d = document.createElement('div'); d.id = 'load'; d.className = 'bad'; d.innerHTML = '<h1>Kamoda</h1><p>The graphics card dropped the picture. Your game is saved and opens again by itself. If it doesn\'t, close the game and start it.</p>'; document.body.append(d); document.exitPointerLock?.(); setTimeout(() => location.reload(), 1800);
}

async function boot() {
  const cv = document.getElementById('view'); cv.addEventListener('webglcontextlost', (e) => { e.preventDefault(); lost(); }); let g; try { g = new Gfx(cv); } catch { fail(host ? 'The graphics card could not open the game. Update your graphics driver.' : 'The graphics card could not start the game. Update the graphics driver and your browser and turn on hardware acceleration.', true); return; } if (!g.gl.createVertexArray) { fail('This game needs WebGL 2.', true); return; } host?.tell?.('kart', g.gpu);
  if (LITE) g.r.debug.onShaderError = (gl, p, v, f) => { const t = [gl.getProgramInfoLog(p), gl.getShaderInfoLog(f), gl.getShaderInfoLog(v)].filter(Boolean).join(' ').trim() || 'bos'; G.faults.push(t.slice(0, 120)); if (/uniform vec4 uGL\[13\]/.test(gl.getShaderSource(f) || '')) G.noGround = true; console.error('SHADER', t); }; // what a phone cannot build is told on the page of the settings
  initUniforms(); const name = preset(g), q = quality(name, g.soft && !P.has('q')); if (P.has('tex')) q.tex = +P.get('tex'); if (P.has('res')) settings.res = P.get('res'); Object.assign(G, { gfx: g, q, preset: name }); log('gpu', g.gpu, name); step(0.02, 'Loading the island'); const load = loadAll(g, q, (f) => step(0.02 + f * 0.8)); g.r.resetState(); for (const f of early) g.warm([f()].flat()); const sky = G.sky = new Sky(g, q), sh = G.sh = new Shadows(g, q); G.pipe = new (LITE ? PhonePipeline : Pipeline)(g, q); G.pipe.scale = sharp(); const A = await load; G.packs = A.packs; G.tex = A.tex; log('assets', (A.texBytes / 1e6 | 0) + 'MB'); step(0.84, 'Raising mountains'); await breathe();
  const isl = G.isl = new Island(A.packs.world, A.m1, A.m2); setLayers(A.packs.props.head.layers); setModels(A.packs.props); G.ter = new Terrain(g, isl, A.tex.t); G.wat = new Water(g, isl, q); sky.update(true); step(0.88, 'Growing forests'); await breathe();
  const inst = G.inst = new Instances(sh); G.flora = new Flora(g, inst, A.tex, q, A.packs.trees); G.nat = new Nature(inst, isl, A.packs, A.tex, g, q); log('nature', G.nat.nodes.length); step(0.92, 'Building ruins'); await breathe(); G.phys = new Physics(isl); G.phys.nature = G.nat; G.wx = new Weather(sky, G.wat, isl); G.fx = new Fx(g, q); G.chars = new Chars(g, sh, A.packs, A.tex, q);
  const sc = G.scene = new THREE.Scene(); sc.matrixWorldAutoUpdate = false; sc.add(G.ter.mesh, sky.mesh, inst.scene, G.flora.grass.scene, G.chars.scene); G.cam = new THREE.PerspectiveCamera(settings.fov, 1, 0.06, 6000); G.fr = new THREE.Frustum(); G.m4 = new THREE.Matrix4();
  G.input = new Input(cv); G.net = new Online(G); G.audio = new Audio(G); G.use = new Usables(G); G.drops = new Drops(G); G.inv = new Inventory(G); G.ghost = new Ghost(G); G.build = new Build(G); G.deploy = new Deploy(G); G.sites = new Sites(G); G.trucks = new Trucks(G); G.forts = new Forts(G); G.camp = new Camp(G); G.boats = new Boats(G); G.flyers = new Flyers(G); step(0.96, 'Waking the wolves'); await breathe(); G.player = new Player(G); G.signs = new Signs(G); G.boards = new Boards(G); G.vm = new ViewModel(g, G.chars, A.packs, A.tex); recolour(G); G.combat = new Combat(G); G.ai = new Mobs(G); G.horses = new Horses(G); G.events = new Events(G); G.ash = new AshShip(G); G.ui = new UI(G); G.save = new Save(G);
  G.nat.blocked = (x, z) => G.build.covers(x, z) || G.sites.covers(x, z); G.nat.crags((x, z) => G.sites.covers(x, z) || G.forts.covers(x, z)); G.nat.litter((x, z) => G.sites.covers(x, z) || G.forts.covers(x, z)); G.nat.reeds((x, z) => G.sites.covers(x, z) || G.forts.covers(x, z)); G.deploy.fixtures(); log('crags', G.nat.nodes.length); size(); addEventListener('resize', size); log('built'); if (P.has('new')) G.save.wipe(); const how = store.get('korada.basla'), on = varMi && how === 'online', go = !on && (TEST ? !P.has('online') : !!how); store.del('korada.basla'); if (go) G.land(); else G.ui.home(); frame(1 / 60, true); if (LITE) proof(); G.ui.icons(); step(1, ''); await breathe(); document.getElementById('load').classList.add('done'); setTimeout(() => document.getElementById('load').remove(), 1400); G.input.active = true; G.ready = true; window.READY = true; log('ready'); host?.tell?.('hazir', name); if (on) G.ui.cover.join(); if (!TEST) { if (go) G.ui.begin(); last = performance.now(); requestAnimationFrame(loop); }
}
function proof() { // phones differ too much to trust them: is the picture there, and is the ground in it?
  try { if (G.pipe.small && G.pipe.look() < 0.004) { G.faults.push('renk'); G.pipe.small = null; G.pipe.setScale(G.pipe.scale, true); frame(1 / 60, true); } const a = G.noGround ? 1 : G.ter.there(); /* a program that could not be built draws with the one before it: looking is not enough then */ if (a > 0.06) { G.ter.plain(); const b = G.ter.there(); G.faults.push(`yer:${Math.round(a * 100)}/${Math.round(b * 100)}`); } } catch (e) { stumble('proof', e); G.faults.push('bakma'); } log('proof', G.faults.join(', ') || 'ok');
}
function size() { const w = Math.max(2, innerWidth), h = Math.max(2, innerHeight); G.pipe.resize(w, h); G.cam.aspect = w / h; G.cam.updateProjectionMatrix(); G.ui?.resize?.(); }

// ---- helpers other modules call
G.land = () => { G.landed = true; if (G.net.live) G.net.land(); else if (G.save.load()) G.nat.spare(G.build); else G.save.fresh(); G.player.third = settings.third; }; // into the kept game, or a new one
G.drink = (n) => { const p = G.player; p.water = Math.min(100, p.water + n); G.audio.play('ic'); G.emit('drank'); };
G.takeNode = (n) => { n.gone = true; G.nat.hide(n); if (G.net.live) G.net.node(n); else G.combat.gone.set(n.id, G.time); };
G.respawnNodes = () => { if (G.net.live) return; const p = G.player.pos; for (const [id, t] of G.combat.gone) { const n = G.nat.byId.get(id); if (!n) { G.combat.gone.delete(id); continue; } const w = n.kind === 'mush' || n.kind === 'berry' || n.kind === 'fibre' ? 620 : n.kind === 'pine' || n.kind === 'birch' ? 1500 : 1300; if (G.time - t > w && dist2(n.x, n.z, p[0], p[2]) > 75 && !G.build.near(n.x, n.z, 5).length) { n.hp = 0; G.nat.show(n); G.combat.gone.delete(id); } } };
G.alarm = (p, r, src) => G.ai.hear(p, r, src);
G.shelter = (p) => { if (G.time - (G.shT || -9) > 0.4) { G.shT = G.time; G.shV = G.build.indoor(p); } return G.shV; };
G.hold = (a, id) => { // puts an item into the hand of a figure
  if (id && !a.shown && !a.showItem) id = null; if (a.itemId !== id) { if (a.itemInst !== undefined) G.inst.remove(a.itemInst); a.itemInst = undefined; a.itemId = id; if (id) a.itemInst = G.inst.add(itemKind(G, id), a.pos[0], a.pos[1], a.pos[2], undefined, 1); } if (a.itemInst !== undefined) a.after = () => { const q = [0, 0, 0, 1], p = a.gripAt(ITEMS[id].held === 'bow' ? 'l' : 'r', q); G.inst.place(a.itemInst, p[0], p[1], p[2], q); }; else a.after = null;
};
G.sleepIn = (D) => { const p = G.player, w = G.wx; if (G.net.live) { G.net.bed(D); return; } if (G.ai.danger(p.pos, 34)) { G.ui.toast('You can\'t sleep with enemies nearby', 'no'); return; } const night = w.hour > 18.2 || w.hour < 5.4; G.home = [D.x, D.y, D.z]; p.sleep(night ? (30 - w.hour + 0.4) % 24 : 1); G.ui.fade(1, 1.1); setTimeout(() => { if (p.sleepT <= 0) { G.ui.fade(0, 0.8); return; } const h = p.sleepH; w.skip(h); p.food = Math.max(12, p.food - h * 2.4); p.water = Math.max(10, p.water - h * 3); p.hp = Math.min(100, p.hp + h * 7); p.heat = 100; G.time += h * 60; G.emit('slept', h); G.save.now(); }, 2100); setTimeout(() => { p.wake(); G.ui.fade(0, 1.4); }, 3400); };
G.saveSettings = saveSettings; G.settings = settings; G.store = store;

// ---- one frame
let todo = []; G.later = (t, f) => { todo.push([G.time + t, f]); }; // things that happen a moment later, in game time
let n = 0, last = 0, avg = 16, slow = 0, tune = 0; const Q0 = [0, 0, 0, 1];
G.part = (k, f, a) => { if (TEST && !G.soft) { f(a); return; } try { f(a); } catch (e) { stumble(k, e); } }; // a fault in one part must not take the rest of the game along with it
const PARTS = [['combat', (d) => G.combat.update(d)], ['build', (d) => G.build.update(d)], ['deploy', (d) => G.deploy.update(d)], ['drops', (d) => G.drops.update(d)], ['ai', (d) => G.ai.update(d)], ['events', (d) => G.events.update(d)], ['sites', (d) => G.sites.update(d)], ['trucks', (d) => G.trucks.update(d)], ['boats', (d) => G.boats.update(d)], ['flyers', (d) => G.flyers.update(d)], ['ash', (d) => G.ash.update(d)], ['horses', (d) => G.horses.update(d)], ['forts', (d) => G.forts.update(d)], ['camp', (d) => G.camp.update(d)], ['inv', (d) => G.inv.tick(d)], ['boards', (d) => G.boards.update(d)]];
export function frame(dt, first = false) {
  n++; const g = G.gfx, cam = G.cam, pl = G.player, gt = G.paused ? 0 : dt; U.uFrame.value = n % 64; first = first || n < 3; let jump = !!G.jump; if (!G.title) G.time += gt; G.part('input', () => G.ui.input(dt)); if (gt > 0 && todo.length) { const now = todo.filter((x) => x[0] <= G.time); if (now.length) { todo = todo.filter((x) => x[0] > G.time); for (const x of now) G.part('later', x[1]); } }
  if (gt > 0) { if (G.title) { G.ui.cover.fly(cam, gt); jump = jump || !!G.jump; } else { if (pl.sleepT > 0) pl.sleepT -= dt; G.part('player', () => pl.update(gt)); if (G.cine) G.cine(cam, dt); } if (!G.freeze && !G.title) { for (const [k, f] of PARTS) G.part(k, f, gt); if (n % 240 === 0) G.respawnNodes(); G.part('save', () => G.save.tick(gt)); } if (!G.stopClock) G.wx.update(gt, cam, first || G.jump); G.jump = false; } G.wx.expo(G.pipe); G.pipe.fx.uGam.value = 1 / settings.bright; G.part('fx', () => G.fx.update(gt, cam)); U.uCam.value.copy(cam.position); G.part('net', () => G.net.update(dt)); G.part('audio', () => G.audio.update(dt)); G.each?.(dt);
  if (G.skip) { cam.updateMatrixWorld(); G.chars.update(gt, cam, G.fr, []); G.ui.update(dt); G.input.end(); return; }
  const fxu = G.pipe.fx, hp = pl.hp; if (fxu) { fxu.uHurt.value = G.title ? 0 : clamp(pl.hurtT * 0.8 + (hp < 30 ? (1 - hp / 30) * (0.45 + 0.15 * Math.sin(performance.now() / 260)) : 0) + pl.gas * 0.3); fxu.uCold.value = G.title ? 0 : clamp((38 - pl.heat) / 38) * 0.8; const wl = G.isl.water(cam.position.x, cam.position.z), sea = wl < 0.5, und = cam.position.y < wl + (sea ? G.wat.wave(cam.position.x, cam.position.z) : 0) - 0.03 ? 1 : 0; fxu.uUnder.value = und; G.wat.level.value = cam.position.y < wl + 0.1 ? wl : -999; if (sea) G.pipe.uw.value.set(0.012, 0.066, 0.074, und); else G.pipe.uw.value.set(0.020, 0.056, 0.048, und); fxu.uFade.value = G.ui.fadeV; fxu.uBlur.value = G.ui.blurV; fxu.uDim.value = G.ui.dimV; fxu.uAds.value = pl.ads && pl.zoom > 1.2 ? 1 : 0; }
  const T = G.flora.grass.tread.value; if (pl.car) T[0].set(pl.car.p[0], pl.car.p[1], pl.car.p[2], 1.9); else T[0].set(pl.pos[0], pl.pos[1], pl.pos[2], pl.ground ? 0.55 : 0.1); for (let i = 1; i < 4; i++) { const m = G.ai.closest?.[i - 1]; if (m) T[i].set(m.pos[0], m.pos[1], m.pos[2], 0.6); else T[i].y = -99; }
  cam.updateMatrixWorld(); G.pipe.jitter(cam); G.m4.multiplyMatrices(cam.projectionMatrix, cam.matrixWorldInverse); G.fr.setFromProjectionMatrix(G.m4); G.sky.update(first || jump); G.ter.sunShadow(first || jump); const list = G.sh.plan(cam, first || jump); G.nat.update(cam); G.chars.update(gt, cam, G.fr, list); G.inst.update(cam, G.fr, list, G.q.veg); G.flora.grass.update(cam, G.fr, G.isl); G.sh.render(list); G.ter.update(cam, G.fr); g.r.info.reset();
  G.pipe.run(cam, () => { if (!G.hideArms) g.r.render(G.vm.scene, cam); g.r.render(G.scene, cam); }, (B, A2) => { G.wat.draw(g.r, cam, A2, G.pipe.w, G.pipe.h); G.fx.draw(g.r, cam, A2, G.pipe.w, G.pipe.h); }, Math.max(gt, 1e-3)); G.part('ui', () => G.ui.update(dt)); G.input.end(); void Q0;
}
// Keeps the game smooth without making it blurred: when frames take too long, first a few points fewer are drawn, which can hardly be seen, and then the next lighter setting takes over. Only the lightest one may go down
// to half of the points per side. When there is room the points come back, and a number that was too much is not tried again for a while. If fewer points do not help at all, something else sets the pace (a browser saving power, for example) and the sharp picture comes back.
const even = { cap: 0, scale: 0, sum: 0, n: 0, cpu: 0, base: 16.7, min: 99, last: 0, bad: 9, rest: 0, back: 30, up: false, good: 0, over: 0, from: 0, top: 0, steps: 0, flat: 0, hold: 180, at: 0, wait: 40, born: 0, off: 0 }; // see steady()
let bad = 9, rest = 0, back = 20, worst = 0, up = false, born = 0, from = 0, same = 0, flat = 0, wait = 120;
function sharp() { return settings.res === 'oto' ? (LITE && even.scale) || G.q.scale : clamp(+settings.res || 1, 0.4, 1); } // the share of points the player wants, or the one of the setting
G.sharpen = () => { even.scale = 0; even.bad = bad = 9; rest = from = flat = worst = same = 0; back = 20; G.pipe.setScale(sharp()); };
function beat(t) { const d = t - even.last; even.last = t; if (d > 5 && d < even.min) even.min = d; } // how often this screen changes its picture
function steady(ms, cpu) { // phones: thirty even pictures a second, as sharp as that allows, are worth more than forty uneven ones. Sixty only where they hold by themselves, which is tried now and then
  const E = even, now = performance.now(), p = G.pipe; E.born ||= now; if (now - E.born < 2500) return; E.sum += ms; E.cpu += cpu; E.n++; if (ms > (Math.ceil((1000 / (E.cap || 60) - 1) / E.base) + 0.5) * E.base) E.off++; if (E.sum < 1500) return; const m = E.sum / E.n, c = E.cpu / E.n, off = E.off / E.n; E.sum = E.cpu = E.n = E.off = 0; if (E.min < 40) E.base = clamp(E.min, 6.5, 17); E.min = 99; E.rest -= 1.5; if (!E.cap) { E.cap = 60; return; }
  const goal = Math.ceil((1000 / E.cap - 1) / E.base) * E.base, late = off > 0.06, much = m > goal * 1.35, auto = settings.res === 'oto', s = p.scale, go = (v) => { p.setScale(v); E.scale = p.scale; };
  if (late) {
    E.good = 0; if (++E.over < (much ? 1 : 2)) return; E.over = 0; if (E.cap === 60) { E.cap = 30; if (E.at) E.wait = Math.min(900, E.wait * 2); E.at = now; return; }
    if (!auto || (E.flat && now - E.flat < E.hold * 1000)) return; if (!E.steps) { E.from = m; E.top = s; }
    if (E.steps > 1 && m > E.from * 0.94) { E.flat = now; E.hold = Math.min(1800, E.hold * 2); E.steps = 0; go(E.top); return; } /* fewer points do not help: the processor is what sets the pace, so the picture may as well be sharp */
    if (s > G.q.least + 0.001) { E.steps++; if (E.up) E.back = Math.min(900, E.back * 2); E.up = false; E.bad = s; E.rest = E.back; go(Math.max(G.q.least, s - (much ? 0.12 : 0.06))); }
    else { const L = Object.keys(PRESETS), next = settings.preset ? '' : L[L.indexOf(G.preset) - 1]; if (next && much) { E.scale = 0; G.ui.preset(next); settings.found = next; settings.foundT = Date.now(); saveSettings(); } else if (much && !next && !E.thin) { E.thin = true; G.q.veg *= 0.75; G.q.grass *= 0.5; } } /* the last thing that can go: some of the trees and half of the grass */
  } else {
    E.over = E.steps = 0; E.good++; if (auto && E.good > 3 && s < 0.99 && off < 0.02 && (s + 0.05 < E.bad - 0.03 || E.rest <= 0)) { E.good = 0; E.up = true; go(Math.min(1, s + 0.05)); return; }
    if (E.cap === 30 && c < 13 && E.good > 5 && now - E.at > E.wait * 1000) { E.cap = 60; E.good = 0; }
  }
}
function pace(ms) {
  const now = performance.now(); born ||= now; if (settings.res !== 'oto' || now - born < 5000 || (tune += ms) < 1300) return; const p = G.pipe, top = G.q.scale, L = Object.keys(PRESETS), next = settings.preset ? '' : L[L.indexOf(G.preset) - 1], least = next || avg > 36 ? G.q.least : Math.max(G.q.least, 0.58); rest -= tune / 1000; tune = 0;
  if (avg > 24) {
    slow = 0; const stuck = flat && now - flat < wait * 1000; from = Math.max(from, avg);
    if (p.scale > least + 0.001 && !stuck) { worst = 0; if (up) back = Math.min(600, back * 2); up = false; bad = p.scale; rest = back; p.setScale(Math.max(least, p.scale - (avg > 34 ? 0.12 : 0.06))); }
    else if (!stuck && avg > from * 0.93 && ++same > 1) { same = 0; wait = flat ? Math.min(1800, wait * 2) : 120; flat = now; from = 0; bad = 9; p.setScale(top); }
    else if (next && (stuck ? avg > 40 && ++worst > 4 : ++worst > 1)) { tune = -2000; G.ui.preset(next); settings.found = next; settings.foundT = Date.now(); saveSettings(); G.ui.toast(`Graphics set to ${PRESETS[next].name.toLowerCase()} to keep the game smooth`); }
  } else { worst = same = from = 0; if (avg < 17.6 && p.scale < top - 0.01 && (p.scale + 0.05 < bad - 0.005 || rest <= 0) && ++slow > 3) { slow = 0; up = true; p.setScale(Math.min(top, p.scale + 0.05)); } }
}
function loop(t) {
  requestAnimationFrame(loop); if (document.hidden) { last = t; return; } let ms = t - last; if (LITE) beat(t); const cap = settings.cap || even.cap; if (cap && ms < 1000 / cap - 1) return; last = t; ms = Math.min(ms, 250); const t0 = LITE ? performance.now() : 0; frame(Math.min(ms, 60) / 1000); avg += (ms - avg) * (ms > avg * 3 ? 0.012 : 0.05); G.fps = 1000 / avg; if (LITE) steady(ms, performance.now() - t0); else pace(ms);
}
if (TEST) { // hooks for automatic checks
  G.frame = (dt = 1 / 30) => frame(dt); let was = null; Object.defineProperty(G, 'hour', { set(h) { G.wx.hour = h; G.jump = true; G.stopClock = false; }, get() { return G.wx.hour; } });
  G.set = (o) => { if (o.h !== undefined) { G.wx.hour = o.h; G.jump = true; } if (o.p) { const p = G.player; p.spawn(o.p[0], o.p[2], ((o.yaw ?? 0) * Math.PI) / 180, o.p[1] ?? undefined); p.pitch = ((o.pitch ?? 0) * Math.PI) / 180; p.third = !!o.third; p.camD = p.third ? 2.9 : 0; } };
  G.fly = (o) => { was = o; G.hideArms = !!o; if (!o) { G.cine = null; return; } G.player.actor && (G.player.actor.force = true); G.cine = (cam) => { const y = o.p[1] ?? G.isl.height(o.p[0], o.p[2]) + (o.up ?? 1.7); cam.position.set(o.p[0], y, o.p[2]); cam.rotation.set(((o.pitch ?? 0) * Math.PI) / 180, ((o.yaw ?? 0) * Math.PI) / 180, 0, 'YXZ'); cam.fov = o.fov ?? 60; cam.updateProjectionMatrix(); }; if (o.h !== undefined) { G.wx.hour = o.h; G.jump = true; } }; void was; void qaxis;
}
boot().catch((e) => { console.error(e); fail('Something went wrong: ' + (e?.message || e) + (host ? '. Close the game and open it again.' : '. Try reloading the page.')); });
