// what another player looks like while doing all sorts of things: a acts, y takes the pictures. goz1.mjs [name ...]
import { y, a, wait, LOOP } from '../../duo.mjs'; import fs from 'fs'; import { execFileSync } from 'child_process';
const S = '/tmp/claude-0/s/501060920150/scratchpad/', P = S + 'prev/goz/', only = process.argv.slice(2); fs.mkdirSync(P, { recursive: true }); await Promise.all([y(LOOP), a(LOOP)]); const both = (f) => Promise.all([y(f), a(f)]);
await both(`K.noWild = true; K.ai.wildlife = () => {}; if (K.player.car) K.player.car.own.leave(K.player, true); K.ai.clear(); K.player.god = true; K.net.others.safe = 1e9; K.settings.bright = 1.2; K.wx.given = null; if (!window.HOLDH) { window.HOLDH = 1; const e = K.each; K.each = (dt) => { e?.(dt); K.wx.hour = window.HR || 10; }; } return 1;`); await y(`await SIZE(640, 400); if (!document.querySelector('#ns')) { const e = document.createElement('style'); e.id = 'ns'; e.textContent = '#hud>*{visibility:hidden!important}'; document.head.append(e); } return 1;`);
// name, what a does, ms until it shows, camera: [angle from the front, distance, height, looks at, fov], hour
const X = 543, Z = -149, put = (x = X, z = Z, yaw = 0) => `const P = K.player; if (P.car) { P.car.own.leave(P, true); } P.stopSign?.(); K.signs.stop(); P.lad = null; P.dead = false; P.sleepT = 0; for (const c of ['KeyW', 'ShiftLeft', 'KeyC', 'Space', 'KeyS']) KEY(c, false); BTN(0, false); BTN(2, false); P.third = true; P.pitch = 0; K.inv.load({}); K.inv.wear.s.fill(null); K.inv.changed(); P.spawn(${x}, ${z}, ${yaw}); `;
const gun = (id, more = '', ammo = '') => `K.inv.add('${id}', 1, { quiet: true }); ${ammo ? `K.inv.add('${ammo}', 60, { quiet: true });` : ''} K.inv.sel = K.inv.belt.s.findIndex((q) => q?.id === '${id}'); const w = K.inv.belt.s[K.inv.sel]; if (w && w.a !== undefined) w.a = 8; K.inv.changed(); ${more} return [w?.id];`;
const L = [
  ['kamyon', put(-14, 492) + `const V = K.trucks.list[0]; K.trucks.mend(V); P.spawn(V.p[0] + 2.4, V.p[2], 0); await new Promise((f) => setTimeout(f, 700)); K.trucks.enter(V); return !!P.car;`, 2200, [0.6, 2.9, 1.25, 0.75, 56], 10],
  ['kamyon-yan', `return !!K.player.car;`, 300, [1.75, 2.5, 1.2, 0.75, 56], 10],
  ['kamyon-surus', `KEY('KeyW', true); await new Promise((f) => setTimeout(f, 2600)); return K.player.car?.f;`, 200, [-0.5, 5, 1.6, 0.9, 50], 10],
  ['kayik', put() + `const V = K.boats.list[0]; P.spawn(V.p[0], V.p[2] + 1.5, 0); await new Promise((f) => setTimeout(f, 700)); K.boats.enter(V); await new Promise((f) => setTimeout(f, 500)); KEY('KeyW', true); await new Promise((f) => setTimeout(f, 2300)); return !!P.car;`, 200, [0.9, 3, 1.5, 0.6, 46], 10],
  ['otojir', put() + `const V = K.flyers.list[0]; P.spawn(V.p[0] + 2.4, V.p[2], 0); K.flyers.mend(V); await new Promise((f) => setTimeout(f, 700)); K.flyers.enter(V); return !!P.car;`, 2500, [0.8, 2.8, 1.5, 0.7, 50], 10],
  ['at', put(60, 338) + `const r = K.horses.list[0]; P.spawn(r.x + 1.5, r.z, 0); await new Promise((f) => setTimeout(f, 700)); if (!r.m) K.horses.wake(r); await new Promise((f) => setTimeout(f, 900)); r.tame = true; r.saddle = true; r.who = K.net.uid; const m = r.m; P.spawn(m.pos[0] + 1.5, m.pos[2], 0); await new Promise((f) => setTimeout(f, 400)); K.horses.enter(m); await new Promise((f) => setTimeout(f, 1200)); return [!!P.car, m.pos];`, 600, [0.9, 3.8, 1.2, 0.5, 50], 10],
  ['at-dortnal', `KEY('KeyW', true); KEY('ShiftLeft', true); await new Promise((f) => setTimeout(f, 2200)); return K.player.car?.f;`, 200, [1.5, 4.4, 1, 0.4, 50], 10],
  ['yuzme', put(108, 650) + `KEY('KeyW', true); return P.swim;`, 1500, [1.2, 3.4, 1.5, 1.2, 46], 10],
  ['yuzme-dur', put(108, 650) + `return P.swim;`, 1500, [0.6, 3, 1.6, 1.3, 46], 10],
  ['otur', put() + `K.signs.start('otur'); return P.sign?.id;`, 1800, [0.8, 3.4, 1.9, 0.4, 46], 10],
  ['merdiven', put() + `const q = K.sites.ladders[0]; P.spawn(q.x + q.n[0] * 0.5, q.z + q.n[1] * 0.5, Math.atan2(q.n[0], q.n[1]), q.y0 + 0.1); await new Promise((f) => setTimeout(f, 400)); KEY('KeyW', true); await new Promise((f) => setTimeout(f, 1100)); KEY('KeyW', false); return [!!P.lad, P.pos];`, 300, [2.6, 2.6, 1.5, 1.1, 60], 10],
  ['yay', put() + gun('arbalet', `BTN(2, true);`, 'ok'), 1200, [0.6, 3, 1.5, 1.15, 46], 10],
  ['zipkin', put() + gun('zipkin', `BTN(2, true);`, 'sis'), 1200, [0.6, 3, 1.5, 1.15, 46], 10],
  ['tabanca', put() + gun('tabanca', `BTN(2, true);`, 'm9'), 1200, [0.6, 3, 1.5, 1.15, 46], 10],
  ['cifte', put() + gun('cifte', `BTN(2, true);`, 'fisek'), 1200, [0.6, 3, 1.5, 1.15, 46], 10],
  ['tarama', put() + gun('tarama', `BTN(2, true);`, 'mtufek'), 1200, [0.6, 3, 1.5, 1.15, 46], 10],
  ['tarama-kos', put() + gun('tarama', `KEY('KeyW', true); KEY('ShiftLeft', true);`, 'mtufek'), 1300, [0.9, 3.4, 1.5, 1.05, 46], 10],
  ['mavzer-egil', put() + gun('mavzer', `KEY('KeyC', true); BTN(2, true);`, 'mtufek'), 1300, [0.6, 3, 1.2, 0.8, 46], 10],
  ['zimba-dur', put() + gun('zimba', '', 'm9'), 1000, [0.4, 3, 1.5, 1.05, 46], 10],
  ['q1-egil', put() + gun('mavzer', `KEY('KeyC', true);`, 'mtufek'), 1300, [1.57, 2, 1, 0.75, 46], 10],
  ['q2-egil-nisan', put() + gun('mavzer', `KEY('KeyC', true); BTN(2, true);`, 'mtufek'), 1300, [1.57, 2, 1, 0.75, 46], 10],
  ['q3-egil-tabanca', put() + gun('tabanca', `KEY('KeyC', true); BTN(2, true);`, 'm9'), 1300, [1.57, 2, 1, 0.75, 46], 10],
  ['q4-zimba', put() + gun('zimba', '', 'm9'), 1000, [1.57, 2.2, 1.4, 1.05, 46], 10],
  ['q5-zimba-nisan', put() + gun('zimba', 'BTN(2, true);', 'm9'), 1000, [1.57, 2.2, 1.4, 1.05, 46], 10],
  ['q6-tabanca', put() + gun('tabanca', '', 'm9'), 1000, [1.57, 2.2, 1.4, 1.05, 46], 10],
  ['q7-tarama', put() + gun('tarama', '', 'mtufek'), 1000, [1.57, 2.2, 1.4, 1.05, 46], 10],
  ['q8-egil-yuru', put() + gun('tarama', `KEY('KeyC', true); KEY('KeyW', true);`, 'mtufek'), 1300, [1.57, 2.2, 1, 0.75, 46], 10],
  ['q9-egil-bos', put() + `KEY('KeyC', true); return 1;`, 1300, [1.57, 2, 1, 0.75, 46], 10],
  ['balta', put() + gun('balta', `P.swing('one-hand-slash-combo');`), 420, [0.6, 3, 1.5, 1.05, 46], 10],
  ['kazma', put() + gun('kazma', `P.swing('mining');`), 520, [0.6, 3, 1.5, 1.05, 46], 10],
  ['yapici', put() + gun('plan'), 900, [0.4, 2.8, 1.5, 1.05, 46], 10],
  ['kurek', put() + gun('kurek'), 900, [0.4, 2.8, 1.5, 1.05, 46], 10],
  ['bomba', put() + gun('bomba', `P.swing('grenade-throw');`), 560, [0.7, 3, 1.5, 1.05, 46], 10],
  ['mesale', put() + gun('mesale', `w.on = true; K.inv.changed();`), 1200, [0.5, 3.2, 1.5, 1.1, 46], 21.5],
  ['fener', put() + gun('fener', `w.on = true; K.inv.changed();`), 1200, [0.5, 3.2, 1.5, 1.1, 46], 21.5],
  ['egil', put() + `KEY('KeyC', true); KEY('KeyW', true); return 1;`, 1200, [0.8, 2.8, 1.2, 0.7, 46], 10],
  ['kos', put() + `KEY('KeyW', true); KEY('ShiftLeft', true); return 1;`, 1300, [0.8, 3.2, 1.4, 1, 46], 10],
  ['zipla', put() + `KEY('KeyW', true); KEY('ShiftLeft', true); await new Promise((f) => setTimeout(f, 900)); KEY('Space', true); return 1;`, 330, [1.2, 3.4, 1.4, 1.1, 46], 10],
  ['giysi1', put() + `for (const [i, id] of [[0, 'posu'], [1, 'kepenek'], [2, 'dolak']]) K.inv.wear.s[i] = { id, n: 1, d: 100 }; K.inv.changed(); return 1;`, 1600, [0.4, 3, 1.4, 1, 46], 10],
  ['giysi2', put() + `for (const [i, id] of [[0, 'kbaslik'], [1, 'ktulum'], [2, 'kcizme']]) K.inv.wear.s[i] = { id, n: 1, d: 100 }; K.inv.changed(); return 1;`, 1600, [0.4, 3, 1.4, 1, 46], 10],
  ['giysi3', put() + `for (const [i, id] of [[0, 'sapka'], [1, 'maske'], [2, 'zirh']]) K.inv.wear.s[i] = { id, n: 1, d: 100 }; K.inv.changed(); return 1;`, 1600, [0.4, 3, 1.4, 1, 46], 10],
  ['olu', put() + `P.god = false; K.net.others.safe = 0; P.hurt(9999, { kind: 'dusme', armor: false }); if (P.down) P.hurt(9999, { kind: 'mermi', armor: false }); P.god = true; return P.dead;`, 1700, [0.8, 3.4, 1.9, 0.3, 46], 10],
];
const files = []; for (const [n, code, ms, c, h] of L) {
  if (only.length && !only.some((o) => n.startsWith(o))) continue; await both(`window.HR = ${h}; K.wx.hour = ${h}; return 1;`); const r = await a(code, 60); await y(`const O = [...K.net.others.l.values()][0], q = await (async () => { const e = K.player; e.spawn(...(${JSON.stringify(await a('return [K.player.pos[0] + 7, K.player.pos[2] + 7];'))}), 0); return 1; })(); return 1;`); await wait(ms);
  const s = await y(`window.REAL = false; await new Promise((f) => setTimeout(f, 60)); const O = [...K.net.others.l.values()][0]; if (!O.actor) { window.REAL = true; return 'no figure'; } const A = O.actor, p = A.pos, w = A.yaw + ${c[0]}, cp = [p[0] + Math.sin(w) * ${c[1]}, 0, p[2] + Math.cos(w) * ${c[1]}]; cp[1] = Math.max(p[1] + ${c[2]}, K.isl.height(cp[0], cp[2]) + 0.3); const t = [p[0], p[1] + ${c[3]}, p[2]], d = [t[0] - cp[0], t[1] - cp[1], t[2] - cp[2]]; K.fly({ p: cp, yaw: Math.atan2(-d[0], -d[2]) * 180 / Math.PI, pitch: Math.atan2(d[1], Math.hypot(d[0], d[2])) * 180 / Math.PI, fov: ${c[4]}, h: ${h} }); for (let i = 0; i < 2; i++) K.frame(1 / 60); await pic('${P}${n}.jpg', 2); K.fly(null); window.REAL = true; return [A.base.at(-1)?.c.name, O.held, O.bits, !!O.car];`, 90); console.log(n, JSON.stringify(r), JSON.stringify(s)); files.push(P + n + '.jpg');
}
console.log(execFileSync(S + 'bl/bin/python', [S + 'sheet.py', S + 'prev/goz.jpg', '3', '640', ...files.filter((f) => fs.existsSync(f))]).toString()); process.exit(0);
