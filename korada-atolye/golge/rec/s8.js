//# find a room
K.noWild = true; K.ai.wild = 1e9; K.player.god = true; K.player.spawn(543, 375, 0); await run(0.6); const best = []; for (let i = 0; i < 4000; i++) { const x = 543 + (Math.random() - 0.5) * 80, z = 375 + (Math.random() - 0.5) * 80, y = K.isl.height(x, z); const g = K.phys.ray([x, y + 1.6, z], [0, 1, 0], 9), d0 = K.phys.ray([x, y + 1.6, z], [0, -1, 0], 3); if (!g || g.ground || !d0 || Math.abs(d0.t - 1.6) > 0.5) continue; let walls = 0, far = 0, yaw = 0; for (let k = 0; k < 16; k++) { const a = (k / 16) * Math.PI * 2, h = K.phys.ray([x, y + 1.6, z], [-Math.sin(a), 0, -Math.cos(a)], 12); if (h && !h.ground) { walls++; if (h.t > far) { far = h.t; yaw = a; } } } if (walls >= 11) best.push([walls + far * 0.5, x, y + 1.6 - d0.t, z, yaw, far, g.t]); } best.sort((a, b) => b[0] - a[0]); window.B = best[0]; return best.slice(0, 4);
//# people in it
const [, x, y, z, yaw, far] = B; const f = [-Math.sin(yaw), -Math.cos(yaw)], r = [f[1], -f[0]]; ['gezgin_a', 'guard', 'raider_b'].forEach((t, i) => { const a = K.chars.spawn(t); a.pos = [x + f[0] * Math.min(2.6 + i * 0.5, far - 0.6) + r[0] * (i - 1) * 0.9, y, z + f[1] * Math.min(2.6 + i * 0.5, far - 0.6) + r[1] * (i - 1) * 0.9]; a.yaw = yaw; a.play('idle-a', { loop: true }) || a.play('idle', { loop: true }); if (t !== 'gezgin_a') { K.hold(a, 'tabanca'); a.held = 1; } }); K.fly({ p: [x, y + 1.6, z], yaw: (yaw * 180) / Math.PI, pitch: -4, h: 11, fov: 70 }); await FR(12); return [x, y, z, K.isl.height(x, z)];
//# rec
return await REC('inside');
//# the same place by night, torch in the hand
K.fly(null); K.hideArms = false; K.inv.add('mesale', 1); K.inv.sel = K.inv.belt.s.findIndex((s) => s?.id === 'mesale'); K.inv.changed(); K.player.spawn(B[1], B[3], B[4]); K.hour = 23.2; await run(0.9); BTN(0, 1); await run(0.05); BTN(0, 0); await run(0.6); await FR(8); return [K.torchOn, K.wx.hour, K.player.pos];
//# rec
return await REC('torch');
