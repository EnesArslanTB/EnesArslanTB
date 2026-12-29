// helpers for the store pictures: figures that stand still in a chosen moment of a movement
window.P0 = '/tmp/claude-0/s/501060920150/scratchpad/prev/itch/'; K.noWild = true; K.player.god = true; K.stopClock = false; K.ui.hud.root.style.display = 'none';
window.FIG = window.FIG || []; const items = (await import('/js/game/items.js')).ITEMS;
window.gy = (x, z) => K.isl.height(x, z);
window.stand = (type, x, z, yaw, clip, t = 0, o = {}) => { const a = K.chars.spawn(type); if (!a) return null; a.pos = [x, o.y ?? gy(x, z), z]; a.yaw = yaw; a.shown = true; a.force = true; a.shadow = true; if (o.wear) K.chars.dress(a, o.wear); a.play(clip, { loop: true, start: t, speed: 0 }); a.lookYaw = o.look || 0; a.lookPitch = o.pitch || 0; const f = { a, o, x, z }; f.tick = (dt) => { a.play(clip, { loop: true, start: t, speed: 0 }); if (o.over) { if (!a.over) a.act(o.over, { loop: true, start: o.at || 0, speed: 0 }); } if (o.gun) { a.arms(items[o.gun], { up: 1, draw: o.draw || 0, yaw: a.lookYaw, pitch: a.lookPitch, on: true }, 1); a.aim = a.lookPitch; } if (o.item || o.gun) K.hold(a, o.item || o.gun); }; FIG.push(f); return f; };
window.clearFig = () => { for (const f of FIG.splice(0)) { K.hold(f.a, null); if (f.a.itemInst !== undefined) { K.inst.remove(f.a.itemInst); f.a.itemInst = undefined; } K.chars.dress(f.a, []); K.chars.remove(f.a); } };
K.each = (dt) => { for (const f of FIG) f.tick(dt); };
window.cam = (p, t, fov, h) => { const d = [t[0] - p[0], t[1] - p[1], t[2] - p[2]]; K.fly({ p, yaw: Math.atan2(-d[0], -d[2]) * 180 / Math.PI, pitch: Math.atan2(d[1], Math.hypot(d[0], d[2])) * 180 / Math.PI, fov, h }); };
return 'ok';
