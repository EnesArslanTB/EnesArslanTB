//# start
const w=(ms)=>new Promise(r=>setTimeout(r,ms)); await w(1500); K.noWild=true; const I=K.inv; for(const [a,n] of [['odun',640],['tas',120],['demir',60]]) I.add(a,n,{quiet:true}); I.add('cekic',1,{quiet:true}); I.changed(); return 1;
//# hammer
const p={type:'duvar',tier:1,hp:210,max:300}; const B=K.build; const L=B.linked; B.linked=()=>[p,p,p]; K.ui.show(K.ui.hammer,p); await run(.2); B.linked=L; return Object.keys(K.ui.pos).length;
//# map
for(const s of ['wreck','lighthouse','chapel','lakeS']) K.events.found.add(s); K.events.q.p.fener=1; K.ui.show(K.ui.map); await run(.2); return 1;
//# journal
K.events.q.p={ara:2,odun:120,lif:30,tas:50}; for(let i=1;i<4;i++) K.sites.quest['p'+i]=1; K.ui.show(K.ui.book); await run(.2); return 1;
//# menu
K.ui.show(K.ui.menus,'ayar'); await run(.2); return 1;
//# death
K.ui.shut(); K.player.hurt(500,{kind:'isirik',from:[0,0,0]}); await run(.6); await new Promise(r=>setTimeout(r,200)); await run(1); return K.ui.panel===K.ui.death;
