/* the face from near: front, three quarters */
clearFig(); const o = [], X = 543, Z = -149; await SIZE(700, 700); const y = gy(X, Z); stand('hero', X, Z, 0, 'idle', 0.05, {}); await run(0.2); const h = [X, y + 1.625, Z - 0.02];
const V = (n, yaw, d, up, fov) => { const c = [h[0] + Math.sin(yaw) * d, h[1] + 0.04 + up, h[2] + Math.cos(yaw) * d]; cam(c, [h[0], h[1] + 0.04, h[2]], fov, 11); return run(0.1).then(() => pic(YKP + n + '.jpg', 5)); };
o.push(await V((window.YKN || 'n') + '_y0', 0.0, 0.62, 0.02, 30)); o.push(await V((window.YKN || 'n') + '_y1', 0.6, 0.62, 0.02, 30)); return [o, h, X, y, Z];
