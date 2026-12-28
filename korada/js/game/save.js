// Keeps the island as the player left it. Written every now and then and whenever the page is put away.
import { store } from '../core/settings.js';
import { mk } from './inventory.js';

const KEY = 'korada.save.v1';
const BEACH = [108, 567, 1]; // where the sea leaves you: x, z, direction

export class Save {
  constructor(G) { this.G = G; this.t = 0; this.off = G.test; const put = () => { if (G.ready && !this.off && !G.player.dead) this.now(); }; addEventListener('pagehide', put); document.addEventListener('visibilitychange', () => { if (document.hidden) put(); }); G.on('dead', () => this.dead()); }
  wipe() { store.del(KEY); }
  data() { const G = this.G, gone = []; for (const [id, t] of G.combat.gone) gone.push(id, Math.round(G.time - t)); return { v: 1, time: Math.round(G.time), wx: G.wx.save(), p: G.player.save(), inv: G.inv.save(), build: G.build.save(), dep: G.deploy.save().filter((d) => d.id !== 'jenerator'), drops: G.drops.save(), sites: G.sites.save(), gone, tk: G.trucks.save(), by: G.boats.save(), oj: G.flyers.save(), at: G.horses.save(), us: G.forts.save(), kv: G.camp.save(), kg: G.ash.save(), ev: G.events.save(), ai: G.ai.save(), home: G.home || null }; }
  now() { try { const ok = store.set(KEY, this.data()); if (!ok && !this.warned) { this.warned = true; this.G.ui.toast('Tarayıcı kayıt tutmuyor, sayfayı kapatırsan ilerlemen silinir', 'no'); } this.last = this.G.time; return ok; } catch (e) { console.warn('save', e); return false; } }
  tick(dt) { this.t += dt; if (this.t > 40 && !this.G.player.dead && !this.G.events.siege && !this.G.cine) { this.t = 0; if (!this.off) this.now(); } }
  has() { return !!store.get(KEY); }
  load(d = store.get(KEY)) {
    const G = this.G; if (!d || d.v !== 1) return false; try { G.time = d.time || 0; G.wx.load(d.wx); for (let i = 0; i < (d.gone || []).length; i += 2) { const n = G.nat.byId.get(d.gone[i]); if (n) { n.gone = true; G.nat.hide(n); G.combat.gone.set(n.id, G.time - d.gone[i + 1]); } } G.build.load(d.build); G.sites.load(d.sites); G.deploy.load(d.dep); for (const D of G.deploy.list) if (D.id === 'kese' && D.box.name === 'Çantan') D.box.mine = true; G.drops.load(d.drops); G.trucks.load(d.tk); G.boats.load(d.by); G.flyers.load(d.oj); G.horses.load(d.at); G.inv.load(d.inv); G.events.load(d.ev); G.ai.load(d.ai); G.home = d.home; G.player.load(d.p); G.forts.load(d.us); G.camp.load(d.kv); G.ash.load(d.kg); if (!(G.player.hp > 0)) this.wake(null); return true; } catch (e) { console.warn('load', e); return false; }
  }
  fresh() { const G = this.G; G.player.spawn(BEACH[0], BEACH[1], BEACH[2]); G.wx.day = 0; G.wx.hour = 8.2; G.inv.add('kurek', 1, { quiet: true }); G.home = null; G.first = true; }
  // ---- death: what was carried stays where one fell
  dead() { const G = this.G, p = G.player.pos, I = G.inv, l = [...I.belt.s, ...I.bag.s, ...I.wear.s].filter(Boolean), keep = l.filter((s) => s.id === 'mercek' || s.id === 'bobin' || s.id === 'cekirdek'), rest = l.filter((s) => !keep.includes(s)); for (const b of [I.belt, I.bag, I.wear]) b.s.fill(null); for (const s of keep) I.bag.put(s); I.queue.length = 0; if (rest.length) { for (const D of [...G.deploy.list]) if (D.id === 'kese' && D.box.mine && D.box.empty) G.deploy.remove(D); const D = G.deploy.bag(rest, [p[0], p[1], p[2]], 'Çantan', 2400); D.box.mine = true; } I.changed(); G.player.stat.deaths = (G.player.stat.deaths || 0) + 1; }
  wake(D) { // D: bed or null for the beach
    const G = this.G, P = G.player, s = G.isl.pos.spawn; for (const m of [...G.mobs]) if (m.state === 'fight' || Math.hypot(m.pos[0] - (D?.x ?? s[0]), m.pos[2] - (D?.z ?? s[2])) < 40) { if (!m.squad) m.drop(); else m.squad.leave = true; } Object.assign(P, { hp: 70, food: Math.max(45, P.food * 0.6), water: Math.max(45, P.water * 0.6), heat: 100, stam: 100, air: 100, gas: 0, bleed: 0, regen: 0, hurtT: 0 }); if (D) { const a = D.yaw || 0; P.spawn(D.x + Math.sin(a + 1.57) * 1.1, D.z + Math.cos(a + 1.57) * 1.1, a, D.y + 0.15); } else P.spawn(BEACH[0] + (Math.random() - 0.5) * 5, BEACH[1] - Math.random() * 4, BEACH[2]); P.actor && (P.actor.stopAct(), P.actor.play('idle', { fade: 0 })); if (!G.inv.count('kurek') && !G.inv.belt.s.some(Boolean)) G.inv.belt.s[0] = mk('kurek'); G.inv.changed(); G.jump = true; if (!this.off) this.now();
  }
}
