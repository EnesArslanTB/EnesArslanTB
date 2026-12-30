window.YKP = '/tmp/claude-0/s/501060920150/scratchpad/yk/'; K.noWild = true; K.player.god = true; K.hideArms = true; clearFig(); const o = [], X = 543, Z = -149; K.player.spawn(X, Z + 9, 0); await SIZE(760, 1000); await run(0.6);
const y = gy(X, Z); stand('hero', X, Z, 0, 'idle', 0.05, {}); 
window.bak = async (n, yaw, h, d, fov = 34, hour = 11, fr = 6) => { const c = [X + Math.sin(yaw) * d, y + h + 0.05 * d, Z + Math.cos(yaw) * d]; cam(c, [X, y + h, Z], fov, hour); await run(0.25); return pic(YKP + n + '.jpg', fr); };
o.push(await bak('es_a', 0.45, 0.95, 3.6)); o.push(await bak('es_b', 0.35, 1.6, 1.15)); return o;
