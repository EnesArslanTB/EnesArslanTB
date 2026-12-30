/* the same in harder places: doors, windows, low walls, triangles, stairs, furniture, a floor halfway up, two old chests, outside, a new wall across it, saving and loading */
{
const f0 = await room(1); let f = f0; const near = (t, w, x) => { const q = B.near(X + x[0], Z + x[1], 0.5).find((p) => p.type === t); return q; };
const put = (id, x, z, a, o) => D.add(id, X + x, f, Z + z, a, o || {}), un = (...l) => l.forEach((d) => D.list.has(d) && D.remove(d));
/* two old ones side by side */
let a = put('sandik', -0.68, 0.6, 0), b = put('sandik', 0.66, 0.62, 0.03); await run(0.9, 0.1); say('iki eski 1', a, 1); say('iki eski 2', b, 1); un(a, b);
a = put('sandik', -0.68, 0.6, 0); b = put('ates', 0.7, 0.9, 0); await run(0.9, 0.1); say('yaninda ates', a, 1); un(a, b);
a = put('sandik', 0, 0.6, 0); b = put('ates', 0.1, 1.35, 0); await run(0.9, 0.1); say('onunde ates', a); un(a, b);
a = put('sandik', 0, 0.6, 0); b = put('sandikb', 0.72, 2.0, 0); await run(0.9, 0.1); say('onunde buyuk sandik', a, 1); un(a, b);
a = put('sandik', 0.1, 2.2, 0.4); await run(0.9, 0.1); say('ortada eski', a); un(a);
a = put('sandik', 1.05, 1.0, -1.57); await run(0.9, 0.1); say('yan duvarda eski', a); un(a);
/* a door in the front wall of a house of one cell */
wipe(); f = await room(1, 1, 1); const kw = B.add('kapi', 1, X, y, Z + 3, 0, {}), dr = B.add('kapik', 1, X, y, Z + 3, 0, {}); await run(0.2, 0.1); a = put('sandik', 0, 0.6, 0); await run(0.9, 0.1); say('tek oda, karsida kapi', a, 1); un(a); a = put('sandik', -1.05, 1.5, 1.57); await run(0.9, 0.1); say(' kapinin sol yaninda (menteşe)', a); un(a); a = put('sandik', 1.05, 1.5, -1.57); await run(0.9, 0.1); say(' kapinin sag yaninda', a); un(a);
B.remove(dr); B.remove(kw); B.add('kapig', 1, X, y, Z + 3, 0, {}); B.add('kapic', 3, X, y, Z + 3, 0, {}); await run(0.2, 0.1); a = put('sandik', 1.05, 1.2, -1.57); await run(0.9, 0.1); say(' genis kapinin yaninda', a); un(a); a = put('sandik', 0, 2.55, 3.14); await run(0.9, 0.1); say(' genis kapinin onunde', a); un(a);
/* window and low wall */
wipe(); f = await room(1, 1, 2); B.remove(near('duvar', 0, [0, 0])); B.add('pencere', 1, X, y, Z, 0, {}); a = put('sandik', 0, 0.6, 0); await run(0.9, 0.1); say('pencere alti', a, 1); un(a); B.remove(near('pencere', 0, [0, 0])); B.add('yarim', 1, X, y, Z, 0, {}); await run(0.2, 0.1); a = put('sandik', 0, 0.6, 0); await run(0.9, 0.1); say('alcak duvar', a, 1); un(a);
/* no wall at all behind, then one goes up */
B.remove(near('yarim', 0, [0, 0])); let c = await look(0, 4, 0, 0, 0.4, f); say('duvarsiz', c); a = D.add('sandik', c.x, c.y, c.z, c.yaw, { e: Math.round(c.w * 100) }); const nw = B.add('duvar', 1, X, y, Z, 0, {}); D.makeRoom({ ...nw, type: 'duvar' }); say(' arkasina duvar', a, 1); un(a);
/* halfway up */
a = null; for (const p of [...B.list]) if (p.type === 'tavan') B.remove(p); B.add('tavan', 1, X, y + 1.5, Z + 1.5, 0, {}); await run(0.2, 0.1); const fm = K.phys.support(X, Z + 1.5, y + 2.2, 0, 1).y; const under = await look(0, 4, 0, 0, 0.6, f); say('ara katin alti', under, 1); a = D.add('sandik', X, fm, Z + 0.6, 0, {}); await run(0.9, 0.1); say('ara katin ustu ' + (fm - f).toFixed(2), a, 1); un(a);
/* stairs */
wipe(); f = await room(1, 1, 2); B.add('merdiven', 1, X, y, Z + 1.5, 0, {}); await run(0.2, 0.1); a = put('sandik', 0, 0.6, 0); await run(0.9, 0.1); say('merdivenin altinda eski', a, 1); un(a); c = await look(0, 5.6, 0, 0.1, 3.4, f); say(' merdivenin onu', c); a = put('sandik', 1.05, 4.2, -1.57); await run(0.9, 0.1); say(' merdivenin yani', a); un(a);
/* two cells wide, open plan: both walls, rows of chests */
wipe(); f = await room(1, 2, 2); c = await look(1.5, 3.6, 0.2, 0, 0.6, f); say('genis oda sol', c); a = D.add('sandik', c.x, c.y, c.z, c.yaw, { e: Math.round(c.w * 100) }); c = await look(1.5, 3.6, 2.8, 0, 0.6, f); say('genis oda sag', c); un(a); c = await look(1.5, 3.6, 1.5, 0, 0.6, f); say('genis oda tam orta', c);
/* triangle */
wipe(); const T = B.add('ucgen', 1, X, y, Z, 0, {}), E = B.edges(T); for (const e of E) B.add('duvar', 1, e.x, y, e.z, e.a, {}); await run(0.2, 0.1); f = K.phys.support(X, Z, y + 1, 0, 1.5).y; for (const e of E) { const i = Math.atan2(X - e.x, Z - e.z); a = D.add('sandik', e.x + Math.sin(i) * 0.6, f, e.z + Math.cos(i) * 0.6, i, {}); await run(0.9, 0.1); say('ucgen oda', a); un(a); }
/* outside on the ground */
wipe(); f = await room(1, 1, 1); c = await look(0, -4, 0, 1, 0, f); say('disarida duvar dibi', c); c = await look(6, 8, 9, -0.6, 9, f); say('cayirda', c); c = await look(0, 3, 0, 0, 0.7, f); a = D.add('sandik', c.x, c.y, c.z, c.yaw, { e: Math.round(c.w * 100), s: [{ id: 'tas', n: 7 }] }); const sv = JSON.parse(JSON.stringify(D.save())); const before = [a.x, a.z, a.yaw, a.w, a.e]; const mine = sv.find((o) => o.id === 'sandik'); out.push('kayit ' + JSON.stringify({ e: mine.e, x: mine.x - X, z: mine.z - Z, a: mine.a })); D.load(sv); await run(0.9, 0.1); const a2 = [...D.list].find((q) => q.id === 'sandik'); say('yuklendi', a2, 1); out.push('ayni mi ' + [a2.x - before[0], a2.z - before[1], a2.w === before[3], a2.box.s[0]?.n].join(' '));
}
return out.join('\n') + '\n' + JSON.stringify((window.ERR || []).slice(-3));
