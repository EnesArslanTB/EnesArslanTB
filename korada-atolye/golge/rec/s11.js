//# sky made anew: noise in slices, small maps
K.noWild = true; await FR(3); const { Sky } = await import('/js/gfx/sky.js'); const s = new Sky(K.gfx, K.q); return await REC('sky', () => s.update(true));
