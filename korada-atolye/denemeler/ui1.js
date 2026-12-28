//# start
const w=(ms)=>new Promise(r=>setTimeout(r,ms)); await w(1500); K.noWild=true; const I=K.inv; for(const [a,n] of [['odun',640],['tas',420],['lif',130],['demir',160],['kor',12],['bez',14],['et_cig',5],['konserve',2],['sargi',3],['m9',42],['sayfa',3],['yag',12],['komur',40]]) if((await import('/js/game/items.js')).ITEMS[a]) I.add(a,n,{quiet:true}); for(const a of ['balta','kazma','plan','cekic','tabanca','mesale','maske']) I.add(a,1,{quiet:true}); I.changed(); K.ui.begin(); await run(1.2); return I.belt.s.map(s=>s&&s.id);
//# hud
K.events.q.p={ara:2,odun:120}; K.ui.questDirty=true; K.inv.sel=1; K.inv.changed(); K.inv.give('odun',14); K.inv.give('lif',6); K.ui.toast('Kapı kilitli','no'); K.player.hp=72; K.player.food=44; K.player.water=61; await run(.6); return 1;
//# roll
K.ui.show(K.ui.roll); await run(.3); for(let i=0;i<4;i++){K.frame(1/30); await new Promise(r=>setTimeout(r,60));} return K.ui.busy;
//# plan
K.ui.show(K.ui.plan); await run(.2); return 1;
