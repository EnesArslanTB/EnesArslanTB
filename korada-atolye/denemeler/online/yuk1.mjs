// do both games have the loads at the same place, to the centimetre? Each lets eighty fall around the lighthouse, the other tells where it sees them
import { y, a, ok, end, wait, LOOP } from "../../duo.mjs";
await Promise.all([y(LOOP), a(LOOP)]); await Promise.all([y(`K.noWild = true; K.player.god = true; return 1;`), a(`K.noWild = true; K.player.god = true; return 1;`)]);
const L = await y(`const L = K.sites.lamp; return [L.x, L.z];`); for (const s of [y, a]) await s(`K.player.spawn(${L[0]} + 14, ${L[1]} + 14, 0); return 1;`); await wait(1500);
const see = `return K.events.crates.map((C) => [C.nid, C.x, C.z, C.y, C.land ? 1 : 0, C.own ?? null]).sort((p, q) => (p[0] < q[0] ? -1 : 1));`;
for (const [n, from] of [['y', y], ['a', a]]) {
  const mine = await from(`const E = K.events, n = E.crates.length; for (let i = 0; i < 40; i++) K.net.lamp.gifts(2); return E.crates.slice(n).map((C) => [C.x, C.z]);`);
  await wait(1500); const p = await y(see), q = await a(see); let far = 0, m = 0; const odd = []; for (const c of p) { const e = q.find((r) => r[0] === c[0]); if (!e) { odd.push(['only y', c]); continue; } m++; const d = Math.max(Math.abs(e[1] - c[1]), Math.abs(e[2] - c[2])); far = Math.max(far, d); if (d > 0.006) odd.push([c, e]); }
  ok(`${n} lets eighty fall: both have them at the same place`, m === p.length && p.length === q.length && far < 0.006, { let: mine.length, y: p.length, a: q.length, both: m, far: +far.toFixed(4) }, odd.slice(0, 4));
}
end();
