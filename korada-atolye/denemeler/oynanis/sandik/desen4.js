/* only the camera moves; the chests of desen1.js stand there already */
const X0 = 543, Z0 = -149, y0 = K.isl.height(X0, Z0), f = K.isl.height(X0, Z0) + 0.25, o = []; if (window.OS) await SIZE(...window.OS);
for (const [name, p, t, fov, h, lamp] of window.DP) { K.wx.hour = h ?? 14; K.hour = h ?? 14; cam([X0 + p[0], f + p[1], Z0 + p[2]], [X0 + t[0], f + t[1], Z0 + t[2]], fov, h ?? 14); if (window.OLAMP) { K.fx.unlight(window.OLAMP); window.OLAMP = null; } if (lamp) window.OLAMP = K.fx.light(X0 + lamp[0], f + lamp[1], Z0 + lamp[2], lamp[3] || 9, lamp[4] || [9, 7, 4.6]); await run(0.15, 0.05); o.push(await pic('/tmp/claude-0/s/501060920150/scratchpad/yk/' + name + '.jpg', window.DF || 5)); }
return o.join(' ') + JSON.stringify((window.ERR || []).slice(-3));
