/* the inventory page with the castaway in the middle, bare and in armour */
const P = K.player, I = K.inv, o = []; clearFig(); K.fly(null); P.god = true; K.noWild = true; await SIZE(1280, 720); P.spawn(543, -109, 0); for (const s of [I.belt, I.bag]) s.s.fill(null); for (const [i, n] of [['balta', 1], ['kazma', 1], ['yay', 1], ['ok', 40], ['odun', 900], ['tas', 700], ['lif', 200]]) I.add(i, n); I.changed(); await run(0.6);
KEY('KeyE', true); await run(0.1); KEY('KeyE', false); await run(1.6); await PAGE(YKP + 'en_a.jpg'); o.push(!!K.ui.open || !!K.ui.panel);
return o;
