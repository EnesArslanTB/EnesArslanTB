// how one lies in both beds: the figure as the game poses it (page s, fresh)
const X = 543, Z = -149, out = [], P = K.player; K.noWild = true; P.god = true; K.settings.bright = 1.1; K.wx.hour = 14; K.stopClock = true; P.spawn(X, Z + 6, 0); for (let i = 0; i < 20; i++) { K.skip = true; K.frame(1 / 30); K.skip = false; }
window.BB ||= [['uyku', X, 0], ['yatak', X + 2.4, 0.6]].map(([id, x, yaw]) => K.deploy.add(id, x, K.isl.height(x, Z), Z, yaw, {})); window.FF ||= []; for (const a of FF) K.chars.remove(a); FF.length = 0;
const T = { uyku: 0.02, yatak: 0.43 }, lie = (b) => [b.x - Math.sin(b.yaw) * 0.15, b.y + T[b.id] + (window.DY?.[b.id] || 0), b.z - Math.cos(b.yaw) * 0.15, b.yaw + Math.PI];
for (const b of BB) { const a = K.chars.spawn('hero'), l = lie(b); a.pos = l.slice(0, 3); a.yaw = l[3] + Math.PI; a.shown = true; a.play('sleeping', { loop: true, fade: 0 }); a.reach = P.folded(a); FF.push(a); }
K.fly({ p: [X + 1.2, undefined, Z + 5], yaw: 0, pitch: -15, up: 2, fov: 50 }); for (let i = 0; i < 24; i++) { K.skip = true; for (const a of FF) a.reach = P.folded(a); K.frame(1 / 30); K.skip = false; }
const shot = async (n, k = 3) => { for (let i = 0; i < k; i++) { for (const a of FF) a.reach = P.folded(a); K.frame(1 / 30); } await pic(`/tmp/claude-0/s/501060920150/scratchpad/prev/uyku/${n}.jpg`); };
for (const [i, b] of BB.entries()) { const s = Math.sin(b.yaw), c = Math.cos(b.yaw); K.fly({ p: [b.x + 2.0 * c, undefined, b.z - 2.0 * s], yaw: 90 + b.yaw * 57.3, pitch: -24, up: 1.4, fov: 52 }); await shot(b.id + '_yan3'); K.fly({ p: [b.x + 1.7 * s, undefined, b.z + 1.7 * c], yaw: b.yaw * 57.3, pitch: -50, up: 2.3, fov: 55 }); await shot(b.id + '_ayak3'); }
K.fly(null); return out;
