/* heads from five sides, sun as it is at 11; the name prefix comes from window.YKN */
window.YKP = '/tmp/claude-0/s/501060920150/scratchpad/yk/'; K.noWild = true; K.player.god = true; K.hideArms = true; clearFig(); const o = [], X = 543, Z = -149; K.player.spawn(X, Z + 9, 0); await SIZE(520, 600); await run(0.4);
const y = gy(X, Z); stand('hero', X, Z, 0, 'idle', 0.05, {});
window.bak = async (n, yaw, h, d, fov = 34, hour = 11, fr = 6) => { const c = [X + Math.sin(yaw) * d, y + h + 0.05 * d, Z + Math.cos(yaw) * d]; cam(c, [X, y + h, Z], fov, hour); await run(0.2); return pic(YKP + n + '.jpg', fr); };
let i = 0; for (const a of [0, 0.7, 1.6, 3.1, -1.4]) o.push(await bak((window.YKN || 'n') + '_k' + i++, a, 1.62, 0.95, 34, 11, 4)); return o;
