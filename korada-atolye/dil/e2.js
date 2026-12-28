//# map
const w=(ms)=>new Promise(r=>setTimeout(r,ms)); await w(600); K.noWild=true; for(const s of ['wreck','lighthouse','chapel','lakeS']) K.events.found.add(s); K.events.q.p.fener=1; K.ui.show(K.ui.map); await run(.2); return 1;
//# journal
K.events.q.p={ara:2,odun:120,lif:30,tas:50}; for(let i=1;i<4;i++) K.sites.quest['p'+i]=1; K.ui.shut(); K.ui.show(K.ui.book); await run(.2); return 1;
//# controls
K.ui.shut(); K.ui.show(K.ui.menus,'tus'); await run(.2); return 1;
//# settings
K.ui.shut(); K.ui.show(K.ui.menus,'ayar'); await run(.2); return 1;
//# credits
K.ui.shut(); K.ui.show(K.ui.menus,'kim'); await run(.2); return 1;
//# pause
K.ui.shut(); K.ui.show(K.ui.menus); await run(.2); return 1;
//# death
K.ui.shut(); K.player.god=false; K.player.hurt(500,{kind:'isirik',from:[0,0,0]}); await run(.6); await new Promise(r=>setTimeout(r,200)); await run(1); return K.ui.panel===K.ui.death;
