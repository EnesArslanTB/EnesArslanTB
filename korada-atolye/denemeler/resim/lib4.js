// more helpers: let the game run without drawing, put the camera near a thing, draw a few frames
window.go = (sec, f) => { K.skip = true; for (let t = 0; t < sec; t += 1 / 30) { K.frame(1 / 30); f?.(t); } K.skip = false; };
window.eye = (at, yaw, dist, side, up, look, fov, h) => { const s = Math.sin(yaw), c = Math.cos(yaw), p = [at[0] + s * dist + c * side, 0, at[2] + c * dist - s * side]; p[1] = Math.max(at[1] + up, gy(p[0], p[2]) + 0.35); cam(p, [at[0], at[1] + look, at[2]], fov, h); return p; }; // dist: in front of the thing, side: to its left
window.snap = async (n, k = 4) => pic(P0 + n + '.jpg', k);
window.calm = (x, z, r, kinds) => { let n = 0; for (const q of K.nat.near(x, z)) if (Math.hypot(q.x - x, q.z - z) < r && (!kinds || kinds.includes(q.kind))) { K.nat.hide(q); n++; } return n; };
return [K.nat.near(60, 335).slice(0, 3).map((n) => n.kind), K.trucks.list.length, K.flyers.list.length, K.horses.list.length, K.forts.list.map((f) => [f.name, f.x, f.z])];
