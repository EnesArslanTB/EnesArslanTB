/* the plant guards (merged suit on the castaway's skeleton), sitting on a stool, on the ladder */
const o = []; clearFig(); K.fly(null); K.hideArms = true; K.noWild = true; K.player.god = true; const X = 543, Z = -149; await SIZE(420, 520); K.wx.hour = 11; K.hour = 11; K.player.spawn(X, Z + 40, 0); await run(0.3); const y = gy(X, Z);
const V = [['nob1', 'guard', 'idle', 0.5], ['nob2', 'guard', 'rifle-run', 2.4], ['mer', 'hero', 'climb-ladder', 2.5], ['mer2', 'hero', 'climb-ladder', 0.8]];
for (const [n, t, c, a] of V) { clearFig(); const f = stand(t, X, Z, 0, c, 0.5, {}); cam([X + Math.sin(a) * 2.7, y + 1.45, Z + Math.cos(a) * 2.7], [X, y + 1.0, Z], 44, 11); await run(0.3); o.push(await pic(YKP + 'nb_' + n + '.jpg', 3)); }
clearFig(); return o;
