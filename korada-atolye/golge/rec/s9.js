//# night, torch in the hand
K.noWild = true; K.ai.wild = 1e9; K.player.god = true; K.player.spawn(549, 372, 0.4); K.inv.add('mesale', 1); K.inv.sel = K.inv.belt.s.findIndex((s) => s?.id === 'mesale'); K.inv.changed(); K.hour = 23.2; await run(0.9); K.inv.hand.on = true; await run(0.5); await FR(8); return [K.torchOn, K.wx.hour, K.player.pos, K.U.uNL.value];
//# rec
return await REC('torch');
//# inventory open with the figure
K.hour = 10; K.inv.belt.s.fill(null); for (const i of ['mizrak', 'tarama']) K.inv.give(i, 1); K.inv.sel = 1; K.inv.changed(); await run(0.5); KEY('Tab', 1); await run(0.1); KEY('Tab', 0); await FR(26, 1 / 30); return { sel: !!K.inv.hand, at: K.ui.mirror?.at || K.ui.bag?.mirror?.at };
//# rec
return await REC('mirror');
//# sky made anew: noise in slices, small maps
KEY('Tab', 1); await run(0.1); KEY('Tab', 0); await FR(3); const { Sky } = await import('/js/gfx/sky.js'); const s = new Sky(K.gfx, K.q); return await REC('sky', () => s.update(true));
//# trees photographed for the far view
const { Flora } = await import('/js/gfx/flora.js'); FREC.lean = 250; const r = await REC('flora', () => { window.FL = new Flora(K.gfx, { define() {} }, K.tex, K.q, K.packs.trees); K.gfx.r.setRenderTarget(null); }); FREC.lean = 0; return r;
