// flying over the island
clearFig(); await SIZE(640, 360); K.wx.day = 0; K.settings.bright = 1.12; const P = K.player, out = []; if (P.car) P.car.own.leave(P, true); const V = K.flyers.list[0]; let i = 0; V.ok = V.done = true; V.gas = 100; V.hp = 100; V.on = true;
P.spawn(V.p[0] + 2, V.p[2], 0); go(0.2); K.flyers.enter(V); P.third = true;
for (const [x, z, yaw, hour, d, s, u] of [[-420, 330, -0.2, 17.2, 8, 5, 0.8], [330, 460, 2.6, 16.5, 9, -4, 0.6], [-250, 60, 2.9, 9.5, 8, 4, -0.4], [150, 260, 3.2, 18.2, 9, 4, 0.2]]) { V.p = [x, gy(x, z) + 62, z]; V.yaw = yaw; V.air = true; V.w = 1; V.rr = 30; V.thr = 0.8; V.v = [Math.sin(yaw) * 17, 0, Math.cos(yaw) * 17]; KEY('KeyW', true); go(1.2); eye(V.p, V.yaw, d, s, u, 0.9, 50, hour); out.push([V.p.map(Math.round), +V.nose.toFixed(2), +V.w.toFixed(2), await snap('o1_' + i++, 3)]); KEY('KeyW', false); }
return out;
