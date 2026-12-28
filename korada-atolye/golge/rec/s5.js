//# day
K.set({ h: 10, p: [0, null, 0] }); await FR(6);
//# rec
return await REC('day1');
//# noon meadow, looking down a slope with grass
K.set({ h: 13, p: [120, null, 60], yaw: 200, pitch: -8 }); await FR(8); return { w: K.pipe.w, h: K.pipe.h, pos: K.player.pos };
//# rec
return await REC('noon');
