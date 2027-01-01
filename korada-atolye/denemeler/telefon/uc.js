// three more sights with the new glow: fire at night, wet road in the rain, the lake
const D='/tmp/claude-0/s/501060920150/scratchpad/yk/h/', T=window.TAG, P=K.player, out=[]; clearFig(); K.fly(null); K.noWild=true; K.ai.clear(); P.god=true; K.hideArms=true; await SIZE(915,412); K.settings.fov=75; K.set({third:false});
const {mk}=await import('/js/game/inventory.js');
K.stopClock=false; K.wx.hour=23; K.jump=true; P.spawn(70,346.5,Math.PI); await run(0.6,0.05); if(!window.ATES){ const A=window.ATES=K.deploy.add('ates',70,gy(70,351),351,0); A.box.s[0]=mk('odun',40); K.deploy.toggle(A,true); } await stand('hero',71.2,351.6,-2.6,'idle',0); await run(2,0.05); K.stopClock=true; look(70,gy(70,351)+0.7,351); await pic(D+T+'_gece.png',6); out.push(K.wx.hour);
clearFig(); K.stopClock=false; K.wx.hour=12; K.jump=true; await run(0.5,0.05); K.stopClock=true; P.spawn(112,95,-Math.PI/2); await run(0.4,0.05); look(170,43.5,95); await pic(D+T+'_gol.png',6); out.push(K.faults?.length||0); return out;
