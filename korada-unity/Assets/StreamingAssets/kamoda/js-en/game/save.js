// Keeps the island as the player left it. Written every now and then and whenever the page is put away.
import { store } from '../core/settings.js';
import { mk } from './inventory.js';
import { yon } from './events.js';
import { TAU } from '../core/util.js';

const KEY = 'korada.save.v1';
// Where one wakes up. A new game begins on one of the beaches, where the sea has left you; after a death it can be any quiet corner of the island.
const SPOTS = [[108, 567], [-229, 492], [-127, 531], [49, 562], [195, 583], [325, 598], [647, 288], [707, 176], [780, -14], [749, -139], [715, -246], [-285, 456], [240, 72], [208, 280], [-484, 438], [-508, 236], [352, 376], [368, -168], [32, 168], [-144, 200]], BEACHES = 12, PLACE = 'korada.yer';

export class Save {
  constructor(G) { this.G = G; this.t = 0; this.off = G.test; const put = () => { if (G.ready && !this.off && !G.player.dead) this.now(); }; addEventListener('pagehide', put); document.addEventListener('visibilitychange', () => { if (document.hidden) put(); }); G.on('dead', () => this.dead()); }
  wipe() { store.del(KEY); }
  data() { const G = this.G, gone = []; for (const [id, t] of G.combat.gone) gone.push(id, Math.round(G.time - t)); return { v: 1, time: Math.round(G.time), wx: G.wx.save(), p: G.player.save(), inv: G.inv.save(), build: G.build.save(), dep: G.deploy.save().filter((d) => d.id !== 'jenerator'), drops: G.drops.save(), sites: G.sites.save(), gone, tk: G.trucks.save(), by: G.boats.save(), oj: G.flyers.save(), at: G.horses.save(), us: G.forts.save(), kv: G.camp.save(), kg: G.ash.save(), ev: G.events.save(), ai: G.ai.save(), home: G.home || null }; }
  now() { if (!this.G.landed) return false; if (this.G.net.live) return this.G.net.keep(); try { const ok = store.set(KEY, this.data()); if (!ok && !this.warned) { this.warned = true; this.G.ui.toast('The game cannot be saved, your progress is lost when you close it', 'no'); } this.last = this.G.time; return ok; } catch (e) { console.warn('save', e); return false; } }
  tick(dt) { if (this.G.net.live) return; this.t += dt; if (this.t > 40 && !this.G.player.dead && !this.G.events.siege && !this.G.cine) { this.t = 0; if (!this.off) this.now(); } }
  has() { return !!store.get(KEY); }
  peek() { const d = store.get(KEY); return d && d.v === 1 ? { day: d.wx.day + 1, x: d.p.pos[0], z: d.p.pos[2] } : null; } // what the first page says about the kept game
  load(d = store.get(KEY)) {
    const G = this.G; if (!d || d.v !== 1) return false; try { G.time = d.time || 0; G.wx.load(d.wx); for (let i = 0; i < (d.gone || []).length; i += 2) { const n = G.nat.byId.get(d.gone[i]); if (n) { n.gone = true; G.nat.hide(n); G.combat.gone.set(n.id, G.time - d.gone[i + 1]); } } G.build.load(d.build); G.sites.load(d.sites); G.deploy.load(d.dep); for (const D of G.deploy.list) if (D.id === 'kese' && D.box.name === 'Your bag') D.box.mine = true; G.drops.load(d.drops); G.trucks.load(d.tk); G.boats.load(d.by); G.flyers.load(d.oj); G.horses.load(d.at); G.inv.load(d.inv); G.events.load(d.ev); G.ai.load(d.ai); G.home = d.home; G.player.load(d.p); G.forts.load(d.us); G.camp.load(d.kv); G.ash.load(d.kg); if (!(G.player.hp > 0)) this.wake(null); return true; } catch (e) { console.warn('load', e); return false; }
  }
  birth(from) { // a different place every time: none of the last ones, nothing near the place one fell, no enemy close by
    const G = this.G, I = G.isl, used = store.get(PLACE) || [], calm = (p) => !G.net.built(p[0], p[1], 30) && (!from || Math.hypot(p[0] - from[0], p[1] - from[2]) > 170) && !G.mobs.some((m) => !m.dead && m.foe && Math.hypot(m.pos[0] - p[0], m.pos[2] - p[1]) < 60); let l = [];
    for (let k = 0; k < 3 && !l.length; k++) for (let i = 0; i < (from ? SPOTS.length : BEACHES); i++) if ((k > 1 || calm(SPOTS[i])) && (k > 0 || !used.includes(i))) l.push(i); const n = l[Math.floor(Math.random() * l.length)], p = SPOTS[n]; store.set(PLACE, [n, ...used.filter((i) => i !== n)].slice(0, 7));
    let x = p[0], z = p[1]; for (let i = 0; i < 40; i++) { const r = i * 0.2 + 0.5, a = Math.random() * TAU, X = p[0] + Math.sin(a) * r, Z = p[1] + Math.cos(a) * r, h = I.height(X, Z); if (h < 0.6 || I.slope(X, Z) > 0.45 || I.water(X, Z) > h || G.build.near(X, Z, 3).length || G.phys.near(X - 1, Z - 1, X + 1, Z + 1, []).some((c) => !c.pass)) continue; x = X; z = Z; break; }
    return [x, z, Math.atan2(x, z) + (n < BEACHES ? 0.87 : 0.35) + (Math.random() - 0.5) * 0.4, n < BEACHES ? 1 : 0]; // the sea on the left, the land ahead
  }
  fresh() { const G = this.G, b = G.test ? [SPOTS[0][0], SPOTS[0][1], 1] : this.birth(null); G.player.spawn(b[0], b[1], b[2]); G.wx.day = 0; G.wx.hour = 8.2; G.inv.add('kurek', 1, { quiet: true }); G.home = null; G.first = true; }
  // ---- death: what was carried stays where one fell
  dead() { const G = this.G, p = G.player.pos, I = G.inv, l = [...I.belt.s, ...I.bag.s, ...I.wear.s].filter(Boolean), keep = l.filter((s) => s.id === 'mercek' || s.id === 'bobin' || s.id === 'cekirdek'), rest = l.filter((s) => !keep.includes(s)); for (const b of [I.belt, I.bag, I.wear]) b.s.fill(null); for (const s of keep) I.bag.put(s); I.queue.length = 0; if (rest.length) { for (const D of [...G.deploy.list]) if (D.id === 'kese' && D.box.mine && D.box.empty) G.deploy.remove(D); const D = G.deploy.bag(rest, [p[0], p[1], p[2]], 'Your bag', 2400); D.box.mine = true; } I.changed(); G.player.stat.deaths = (G.player.stat.deaths || 0) + 1; if (G.net.live) G.net.keep(); }
  wake(D) { // D: bed, or null for somewhere on the island
    const G = this.G, P = G.player, b = D ? [D.x, D.z, 0, 0] : this.birth(P.pos); for (const m of [...G.mobs]) if (!m.far && (m.state === 'fight' || Math.hypot(m.pos[0] - b[0], m.pos[2] - b[1]) < 40)) { if (m.squad) m.squad.leave = true; else if (!G.net.herd.leave(m)) m.drop(); } Object.assign(P, { hp: 70, food: Math.max(45, P.food * 0.6), water: Math.max(45, P.water * 0.6), heat: 100, stam: 100, air: 100, gas: 0, bleed: 0, regen: 0, hurtT: 0 }); if (D) { const a = D.yaw || 0; P.spawn(D.x + Math.sin(a + 1.57) * 1.1, D.z + Math.cos(a + 1.57) * 1.1, a, D.y + 0.15); } else P.spawn(b[0], b[1], b[2]); P.actor && (P.actor.stopAct(), P.actor.play('idle', { fade: 0 })); if (!G.inv.count('kurek') && !G.inv.belt.s.some(Boolean)) G.inv.belt.s[0] = mk('kurek'); G.inv.changed(); G.jump = true; if (!D) G.ui.title(G.isl.region(b[0], b[1]), `You woke up on the ${yon(Math.atan2(b[0], b[1]))} ${b[3] ? 'shore' : 'side'} of the island`); if (!this.off || G.net.live) this.now();
  }
}
