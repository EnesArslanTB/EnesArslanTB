//# hud
const w=(ms)=>new Promise(r=>setTimeout(r,ms)); await w(600); K.noWild=true; const I=K.inv; for(const [a,n] of [['odun',640],['tas',420],['lif',130],['demir',160],['kor',12],['bez',14],['et_cig',5],['konserve',2],['sargi',3],['m9',42],['sayfa',3],['yag',12],['komur',40],['kukurt',30],['barut',55],['disli',4],['gaz',9]]) I.add(a,n,{quiet:true}); for(const a of ['balta','kazma','plan','cekic','tabanca','mesale','maske','matara']) I.add(a,1,{quiet:true}); I.changed(); K.ui.begin(); K.events.q.p={ara:2,odun:120}; K.ui.questDirty=true; K.inv.sel=1; K.inv.changed(); K.inv.give('odun',14); K.inv.give('lif',6); K.player.hp=72; K.player.food=44; K.player.water=61; await run(1.4); return 1;
//# inventory
K.ui.show(K.ui.roll); await run(.3); const c=document.querySelector('.bag .cells [data-i="3"], .bag [data-i]'); c?.dispatchEvent(new PointerEvent('pointerdown',{bubbles:true,button:0,pointerType:'mouse'})); c?.dispatchEvent(new PointerEvent('pointerup',{bubbles:true,button:0,pointerType:'mouse'})); c?.click(); await run(.2); return K.ui.busy;
//# craft
K.ui.shut(); K.ui.openCraft(); await run(.3); return 1;
//# guide
K.ui.shut(); K.ui.openGuide(); await run(.3); return 1;
//# plan
K.ui.shut(); K.ui.show(K.ui.plan); await run(.2); return 1;
//# hammer
const p={type:'duvar',tier:1,hp:210,max:300}; const B=K.build; const L=B.linked; B.linked=()=>[p,p,p]; K.ui.shut(); K.ui.show(K.ui.hammer,p); await run(.2); B.linked=L; return 1;
