//# inventory open with the figure
K.noWild = true; K.ai.wild = 1e9; K.player.god = true; K.player.spawn(549, 372, 0.4); K.hour = 10; K.inv.belt.s.fill(null); for (const i of ['mizrak', 'tarama']) K.inv.give(i, 1); K.inv.sel = 1; K.inv.changed(); await run(0.5); K.ui.show(K.ui.roll); await FR(20, 1 / 30); return { side: K.ui.roll?.side, at: K.ui.mirror?.at, open: K.ui.panel === K.ui.roll };
//# rec
return await REC('mirror');
