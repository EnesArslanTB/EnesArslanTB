// Ties the interface together: which sheet is open, what the keys do, the pictures of the items.
import { Hud, el } from './hud.js';
import { host } from '../core/host.js';
import { Roll } from './panels.js';
import { Plan, Hammer, Keypad } from './sheets.js';
import { MapSheet } from './map.js';
import { Trade } from './trade.js';
import { Tip } from './tip.js';
import { Menus, Journal, Death, Touch, story } from './menus.js';
import { Cover } from './cover.js';
import { Crew, Fallen, TeamSheet } from './team.js';
import { ShopSheet } from './shop.js';
import { BoardSheet } from './board.js';
import { RankSheet } from './rank.js';
import { SignBar } from './signs.js';
import { LookSheet } from './looks.js';
import { show as recolour } from '../game/looks.js';
import { Chat } from './chat.js';
import { ITEMS } from '../game/items.js';
import { yon } from '../game/events.js';
import { quality } from '../core/settings.js';
import { makeIcons } from '../gfx/icons.js';
import { makeMat, LOOK } from '../gfx/materials.js';
import { Mirror } from '../gfx/mirror.js';
import { PIECES, pieceGeo } from '../gfx/pieces.js';
import { itemGeo, hasModel, iconView } from '../game/models.js';
import { OUTFIT } from '../gfx/chars.js';
import { clamp, damp, qeuler } from '../core/util.js';

export class UI {
  constructor(G) {
    this.G = G; this.root = document.getElementById('ui'); this.fadeV = 0; this.blurV = 0; this.dimV = 0; this.fadeT = null; this.panel = null; this.sheetV = 0; this.pos = {}; this.questDirty = true; this.aimed = null; this.escT = -9999; this.hintT = 0; this.was = [0, 0]; const n = ['roll', 'plan', 'hammer', 'code', 'map', 'trade', 'menus', 'book', 'team', 'looks', 'shop', 'board', 'rank', 'death', 'cover']; this.veil = el('<div id="veil" hidden></div>'); this.plan = new Plan(this); this.hud = new Hud(this); this.roll = new Roll(this); this.hammer = new Hammer(this); this.code = new Keypad(this); this.map = new MapSheet(this); this.trade = new Trade(this); this.menus = new Menus(this); this.book = new Journal(this); this.team = new TeamSheet(this); this.looks = new LookSheet(this); this.shop = new ShopSheet(this); this.board = new BoardSheet(this); this.rank = new RankSheet(this); this.death = new Death(this); this.cover = new Cover(this); this.root.append(this.veil); for (const k of n) { this[k].root.hidden = true; this.veil.append(this[k].root); } this.crew = new Crew(this); this.fallen = new Fallen(this); this.signs = new SignBar(this); this.chat = new Chat(this); this.tip = new Tip(this);
    this.hint = el('<div id="hint" hidden><b>Click the screen to play</b><span>W A S D walks, F takes and opens, E inventory, Tab map. Esc pauses.</span></div>'); this.root.append(this.hint); this.veil.addEventListener('mousedown', (e) => { if (e.target === this.veil && this.panel !== this.death) this.close(); }); this.veil.addEventListener('contextmenu', (e) => e.preventDefault());
    if (host?.shot) addEventListener('keydown', (e) => { if (e.code === 'F12' && !e.repeat) { e.preventDefault(); this.photo(); } });
    G.on('dead', (o) => { this.shut(); G.input.release(); setTimeout(() => { if (G.player.dead) this.show(this.death, o); }, G.test ? 0 : 1900); }); G.on('placed', (D) => { const p = D.id === 'dukkan' ? this.shop : D.id === 'tabela' ? this.board : null; if (p) G.later(0.35, () => { if (!this.panel && G.deploy.list.has(D)) this.show(p, D); }); }); /* it wants to be filled, or written on */ G.on('killed', () => { const s = G.player.stat; s.kills = (s.kills || 0) + 1; }); G.on('inv', () => { if (this.panel === this.hammer) this.hammer.draw(); }); G.input.onLock = (on) => { if (on || this.busy || !G.ready || G.title || G.player.dead || G.cine || G.input.free) return; if (this.chat.on) { this.escT = performance.now(); this.chat.stop(); } if (performance.now() - this.escT < 800) { G.input.wanted = true; return; } /* that Esc was meant for the window it has just closed */ this.show(this.menus); }; addEventListener('touchstart', () => this.touch(), { once: true, passive: true }); if (matchMedia('(pointer: coarse)').matches && !matchMedia('(any-pointer: fine)').matches) this.touch(); for (const cv of [this.roll.glass, this.looks.glass]) { let px = null; cv.addEventListener('pointerdown', (e) => { px = e.clientX; cv.setPointerCapture(e.pointerId); }); cv.addEventListener('pointermove', (e) => { if (px !== null && this.mirror) { this.mirror.turn += (e.clientX - px) * 0.012; px = e.clientX; } }); cv.addEventListener('pointerup', () => { px = null; }); cv.addEventListener('pointercancel', () => { px = null; }); }
  }
  get busy() { return !!this.panel; }
  touch() { if (this.pad) return; const G = this.G; G.input.touch.on = true; this.root.classList.add('pad'); this.pad = new Touch(this); }
  // ---- sheets
  show(p, a) { const P = this.G.player; if (P.dead && p !== this.death) return; if (P.down && (p === this.roll || p === this.plan || p === this.hammer || p === this.code || p === this.trade || p === this.shop || p === this.board)) return; /* on the ground, waiting for somebody */ if (this.panel === p) return; this.shut(true); this.panel = p; this.G.busyUI = true; this.veil.hidden = false; this.root.classList.add('busy'); this.root.dataset.p = p.root.classList[0]; p.root.hidden = false; this.G.input.release(); this.G.paused = p === this.menus && !this.G.test && !this.G.title && !this.G.net.live; /* the shared island does not wait */ p.open?.(a); p.draw?.(); this.veil.dataset.p = p.root.className; if (p === this.menus && !this.G.test) this.G.save.now(); if (p !== this.death && p !== this.cover) this.G.audio.play(p === this.roll ? 'canta' : 'kagit', null, 0.5); requestAnimationFrame(() => p.root.classList.add('in')); }
  shut(swap) { const p = this.panel; if (!p) return; this.tip.hide(); p.closing?.(); p.root.hidden = true; p.root.classList.remove('in'); if (p === this.roll) { this.roll.drop(); this.G.deploy.open = null; this.G.net.closed(this.roll.box); } this.panel = null; if (!swap) { this.veil.hidden = true; this.G.busyUI = false; this.root.classList.remove('busy'); this.root.dataset.p = ''; this.G.paused = false; } this.G.input.hit.clear(); }
  close() { if (!this.panel || this.panel === this.death) return; if (this.G.title) { if (this.panel !== this.cover) this.show(this.cover); return; } this.shut(); this.G.audio.play('kagit', null, 0.35); this.capture(); }
  capture() { const I = this.G.input; if (!this.G.test) I.capture(); }
  openBox(b) { if (this.G.net.open(b)) return; if (b.dep) this.G.audio.play('sandik'); this.show(this.roll, b); }
  openCraft() { this.show(this.roll, 'defter'); }
  openGuide() { this.show(this.roll, 'rehber'); this.G.paused = !this.G.test && !this.G.net.live; }
  planMenu() { this.show(this.plan); }
  hammerCard(p) { this.show(this.hammer, p); }
  keypad(p) { this.show(this.code, p); }
  journal() { this.show(this.book); }
  dirty() { this.roll.dirty = true; }
  // ---- words
  async photo() { const f = await host.shot(), t = f ? 'Picture saved: folder KAMODA in your Pictures' : 'The picture could not be saved'; if (f) this.G.audio.play('mekanizma', null, 0.5); if (this.G.title) this.cover.tell(t, !f); else this.toast(t, f ? '' : 'no'); } // F12, only in the application
  toast(t, k) { this.hud.toast(t, k); } caption(t, p) { this.hud.caption(t, p); } title(a, b) { this.hud.title(a, b); } banner(t, k, s) { this.hud.banner(t, k, s); }
  story(l, done) { this.shut(); story(this, l, done); }
  fade(v, s = 1) { this.fadeT = { a: this.fadeV, b: v, t: 0, s }; }
  // ---- pictures
  figure(glass, dt) { if (this.G.skip) return; if (!this.mirror) { this.mirror = new Mirror(this.G, glass); recolour(this.G); } const M = this.mirror; if (M.el !== glass) { M.el = glass; M.look = 0; } M.update(dt); } // the castaway, where a page leaves room for them
  icon(id) { const p = this.pos[id]; return p ? `<i class="ic" style="background-position:${p}"></i>` : '<i class="ic none"></i>'; }
  pieceIcon(t, k, c = '') { const p = this.pos['#' + t + k]; return p ? `<i class="ic ${c}" style="background-position:${p}"></i>` : `<i class="ic none ${c}"></i>`; }
  slot(s) { const d = ITEMS[s.id]; return `${d.dur ? `<u style="--v:${clamp(s.hp / d.dur).toFixed(2)}" class="${s.hp < d.dur * 0.25 ? 'low' : ''}"></u>` : d.water ? `<u class="w" style="--v:${(s.w / 100).toFixed(2)}"></u>` : ''}${this.icon(s.id)}${s.n > 1 ? `<b>×${s.n}</b>` : d.held === 'gun' ? `<b>${s.mag}</b>` : ''}`; }
  async icons() {
    const G = this.G, mat = makeMat({ a: G.tex.p.a, n: G.tex.p.n, ...LOOK.one }), list = []; for (const id in ITEMS) if (hasModel(id) && !OUTFIT[id]) list.push({ id, geo: itemGeo(id === 'yay' ? 'yayli' : id), q: iconView(id, ITEMS[id].held) }); const q = qeuler([], 0.42, 0.62, 0); for (const t of PIECES) for (let k = 0; k < 4; k++) { const geo = pieceGeo(t, k, 0); if (geo) list.push({ id: '#' + t + k, geo, q }); } const cm = makeMat({ a: G.tex.w.a, n: G.tex.w.n, defines: { PROP: 1, TWOSIDE: 1 }, side: 2 }); const hung = G.chars.stand(Object.keys(OUTFIT)); for (const id in hung) list.push({ id, geo: hung[id], q: qeuler([], 0.06, -0.42, 0), mat: cm, z: 1.06 }); const s = await makeIcons(G.gfx, mat, list, 144); for (const id in s.pos) this.pos[id] = `${((s.pos[id][0] / (s.cols - 1)) * 100).toFixed(3)}% ${((s.pos[id][1] / (s.rows - 1)) * 100).toFixed(3)}%`; const r = document.documentElement.style; r.setProperty('--sheet', `url(${s.url})`); r.setProperty('--sheet-size', `${s.cols * 100}% ${s.rows * 100}%`); for (const e of list) if (e.id[0] === '#' || hung[e.id]) e.geo.dispose(); this.sheetV++; this.roll.dirty = true;
  }
  preset(n) { const G = this.G, q = quality(n, G.gfx.soft); for (const k of ['scale', 'least', 'maxPix', 'veg', 'ao', 'ssr', 'fur', 'parts', 'bloom', 'grass']) G.q[k] = q[k]; G.pipe.resize(innerWidth, innerHeight); G.sharpen(); G.preset = n; }
  // ---- start
  back() { const G = this.G; if (this.chat.on) { this.chat.stop(); return true; } if (!G.ready || (G.title && this.panel === this.cover)) return false; G.input.hit.add('Escape'); return true; } // the back key of a phone; false: there is nothing left to go back from
  home() { const G = this.G; this.shut(); if (G.net.live) { G.net.leave(); return; } this.was = [G.wx.day, G.wx.hour]; G.title = true; G.hideArms = true; this.fadeV = 1; this.cover.start(); this.show(this.cover); } // the first page, over the living island
  ashore() { // from there into the game
    const G = this.G, kept = !!G.landed; G.title = false; G.hideArms = false; this.shut(); if (!G.events.burns) G.events.beam.k = 0; if (kept) { G.wx.day = this.was[0]; G.wx.hour = this.was[1]; } else G.land(); G.jump = true; G.pipe.first = true; if (kept) this.fade(0, 1.4); else this.begin(); this.root.classList.add('live');
  }
  begin() { const G = this.G; this.fadeV = 1; this.fade(0, 2.4); if (G.first) { const p = G.player.pos; this.title('Kamoda', `Your ship sank and the sea threw you onto the ${yon(Math.atan2(p[0], p[2]))} shore of the island. Start with the crates on the beach.`); } else this.title(`Day ${G.wx.day + 1}`, G.isl.region(G.player.pos[0], G.player.pos[2])); this.root.classList.add('live'); }
  resize() { if (this.panel === this.map) this.map.draw(); }
  // ---- once per frame, before the game
  input(dt) {
    const G = this.G, I = G.input, P = G.player, h = I.hit; const now = performance.now(), real = G.test ? dt : Math.min(0.2, (now - (this.lastNow || now)) / 1000); this.lastNow = now; if (this.fadeT) { const f = this.fadeT; f.t += real / f.s; this.fadeV = f.a + (f.b - f.a) * clamp(f.t); if (f.t >= 1) this.fadeT = null; } const p = this.panel; this.blurV = damp(this.blurV, p === this.roll ? 2.6 : p && p !== this.death && p !== this.trade && p !== this.shop && p !== this.cover ? 1.6 : 0, 14, dt); this.dimV = damp(this.dimV, p === this.roll || p === this.looks ? 1 : 0, 16, dt);
    if (G.net.broken) { h.clear(); return; } if (this.chat.on) { this.aimed = null; I.b[0] = I.b[1] = I.b[2] = false; I.wheel = 0; h.clear(); return; } /* the keys belong to what is being written */ this.crew.key(h); if (!p && I.slip) this.toast('Press C to crouch. Ctrl and W together close the tab', 'no');
    if (p) { this.aimed = null; if (p === this.death) return; if (h.has('Escape')) { this.escT = now; if (p === this.menus && this.menus.back()) { h.clear(); return; } } const bag = h.has('KeyE') || h.has('KeyI'), map = h.has('Tab') || h.has('KeyM'); if (h.has('Escape') || (p !== this.menus && (bag ? p !== this.map : map ? p !== this.roll : (h.has('KeyQ') && p === this.roll && this.roll.side === 'defter') || (h.has('KeyJ') && p === this.book) || (h.has('KeyB') && p === this.team) || (h.has('KeyL') && p === this.rank) || (h.has('KeyF') && ((p === this.roll && this.roll.box) || p === this.trade || p === this.shop))))) { h.clear(); this.close(); return; } if (bag && p === this.map) { h.clear(); this.show(this.roll); return; } if (map && p === this.roll) { h.clear(); this.show(this.map); return; } if (p === this.plan) this.plan.key(h); else if (p === this.code) this.code.key(h); else if (p === this.roll) { if (h.has('KeyQ')) this.roll.tab('defter'); let n = -1; for (let i = 0; i < 6; i++) if (h.has('Digit' + (i + 1))) n = i; this.roll.numKey = n; } return; }
    if (P.down || P.bed) { this.aimed = null; if (h.has('Tab') || h.has('KeyM')) this.show(this.map); else if (h.has('KeyB')) this.show(this.team); else if (h.has('KeyL')) this.show(this.rank); else if (h.has('Enter') || h.has('NumpadEnter')) this.chat.start(); else if (h.has('Escape')) this.show(this.menus); return; }
    if (P.dead || P.sleepT > 0 || G.cine) { this.aimed = null; return; } this.aimed = G.use.look(); const a = this.aimed, inv = G.inv; const s = inv.hand, lamp = () => { if (s?.id === 'fener') { s.on = !s.on; G.audio.play('tik'); inv.changed(); } }; if (h.has('KeyF')) { if (a?.act) a.act(); else lamp(); } if (h.has('KeyT')) { if (a?.alt) a.alt(); else lamp(); } if (this.panel) return;
    this.signs.key(h); if (h.has('KeyK') || h.has('M1')) G.net.ping.point(); for (let i = 0; i < 6; i++) if (h.has('Digit' + (i + 1)) && inv.sel !== i) { inv.sel = i; inv.changed(); G.audio.play('al', null, 0.25); } if (I.wheel) { inv.sel = (((inv.sel + Math.sign(I.wheel)) % 6) + 6) % 6; inv.changed(); G.audio.play('al', null, 0.2); } if (h.has('KeyE') || h.has('KeyI')) this.show(this.roll); else if (h.has('KeyQ')) this.openCraft(); else if (h.has('Tab') || h.has('KeyM')) this.show(this.map); else if (h.has('KeyJ')) this.show(this.book); else if (h.has('KeyB')) this.show(this.team); else if (h.has('KeyL')) this.show(this.rank); else if (h.has('Enter') || h.has('NumpadEnter')) this.chat.start(); else if (h.has('KeyH')) this.show(this.menus, 'tus'); else if (h.has('Escape')) this.show(this.menus); if (h.has('KeyV') && !P.sign) { P.third = !P.third; G.settings.third = P.third; G.saveSettings(); } if (h.has('KeyG') && inv.hand) { const s = inv.hand, all = I.k.ShiftLeft || s.n === 1; G.drops.drop(all ? s : { ...s, n: 1 }); if (all) inv.belt.s[inv.sel] = null; else s.n--; inv.changed(); G.audio.play('dus'); }
  }
  // ---- once per frame, after the picture
  update(dt) {
    const G = this.G, I = G.input; I.touch.fireHit = I.touch.aimHit = false; this.hud.update(dt); this.crew.update(dt); this.fallen.update(); this.signs.update(dt); this.chat.update(dt); if (this.pad) { if (this.pad.say.hidden === G.net.ready) this.pad.say.hidden = this.pad.sign.hidden = !G.net.ready; const h = !!G.player.car || !G.horses.mine.length; if (this.pad.call.hidden !== h) this.pad.call.hidden = h; this.pad.mode(G.player.car, this.aimed); } const p = this.panel; if (p === this.roll) { this.roll.update(); if (this.roll.side === 'canta') this.figure(this.roll.glass, dt); } else if (p === this.looks) this.figure(this.looks.glass, dt); else if (p === this.map) this.map.update(); else if (p === this.trade) this.trade.update(); else if (p === this.team || p === this.shop || p === this.board || p === this.rank) p.update(dt); const nl = !I.locked && !I.free && !I.touch.on && !this.busy && !G.player.dead && !G.cine && !G.test; this.hintT = nl ? this.hintT + dt : 0; const w = nl && (!I.wanted || this.hintT > 1.4); if (this.hint.hidden === w) this.hint.hidden = !w; const off = !!G.cine || !!G.title || p === this.menus || p === this.death; if (this.off !== off) { this.off = off; this.hud.root.classList.toggle('off', off); }
  }
}
