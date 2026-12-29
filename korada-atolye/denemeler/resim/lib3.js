const items = (await import('/js/game/items.js')).ITEMS;
window.house = (X, Z, yaw, y, cells, walls, roof, tier = 2) => { const B = K.build, c = Math.cos(yaw), s = Math.sin(yaw), at = (x, z) => [X + x * c + z * s, Z - x * s + z * c]; const P = []; for (const [i, j, t] of cells) { const [x, z] = at(i * 3, j * 3); P.push(B.add('temel', t ?? tier, x, y, z, yaw, {})); }
  for (const [type, i, j, side, lv = 0, t, o] of walls) { const a = side * Math.PI / 2, [x, z] = at(i * 3 + Math.sin(a) * 1.5, j * 3 + Math.cos(a) * 1.5); P.push(B.add(type, t ?? tier, x, y + lv * 3, z, yaw + a, o || {})); }
  for (const [type, i, j, side, lv = 1, t] of roof) { const [x, z] = at(i * 3, j * 3); P.push(B.add(type, t ?? 1, x, y + lv * 3, z, yaw + side * Math.PI / 2, {})); } return { P, at }; };
window.clearHouse = () => { K.net.quiet++; for (const p of [...K.build.list]) if (!p.foe) K.build.remove(p, false); for (const D of [...K.deploy.list]) if (!D.foe && !D.fixed) K.deploy.remove(D, false); K.net.quiet--; };
return Object.values(items).filter((i) => i.place).map((i) => i.id + ':' + i.name).join(', ');
