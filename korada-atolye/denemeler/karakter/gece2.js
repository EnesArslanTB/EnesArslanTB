/* evening and night, lantern and torch, third person */
const o = []; clearFig(); K.fly(null); K.hideArms = true; K.noWild = true; K.player.god = true; const X = 543, Z = -149; await SIZE(420, 520); K.player.spawn(X, Z + 40, 0); await run(0.3); const y = gy(X, Z);
const V = [['aksam', 19.2, 'idle', null, 0.6], ['fener', 23, 'idle-lantern', 'fener', 0.5], ['mesale', 23, 'idle-torch', 'mesale', 0.5], ['ates', 23, 'sit-ground-idle', null, 0.4]];
for (const [n, h, c, it, a] of V) { clearFig(); K.wx.hour = h; K.hour = h; stand('hero', X, Z, 0, c, 0.6, it ? { item: it } : {}); if (n === 'ates') { window.ATS = K.deploy.add('ates', X + 0.5, y, Z + 1.3, 0); ATS.box && (ATS.box.s[0] = { id: 'odun', n: 50 }); K.deploy.toggle?.(ATS, true); } cam([X + Math.sin(a) * 2.7, y + 1.45, Z + Math.cos(a) * 2.7], [X, y + (n === 'ates' ? 0.75 : 1.0), Z], 44, h); await run(0.5); o.push(await pic(YKP + 'gc_' + n + '.jpg', 4)); if (n === 'ates') K.deploy.remove(ATS); }
clearFig(); return o;
