//# hud
const w=(ms)=>new Promise(r=>setTimeout(r,ms)); await w(600); K.noWild=true; const I=K.inv; for(const [a,n] of [['odun',640],['tas',420],['lif',130],['demir',160],['kor',12],['bez',14],['et_cig',5],['konserve',2],['sargi',3],['m9',42],['sayfa',3],['yag',12],['komur',40],['kukurt',30],['barut',55],['disli',4],['gaz',9]]) I.add(a,n,{quiet:true}); for(const a of ['balta','kazma','plan','cekic','tabanca','mesale','maske','matara']) I.add(a,1,{quiet:true}); I.changed(); K.ui.begin(); K.events.q.p={ara:2,odun:120}; K.ui.questDirty=true; K.inv.sel=1; K.inv.changed(); K.inv.give('odun',14); K.inv.give('lif',6); K.player.hp=72; K.player.food=44; K.player.water=61; await run(1.4); return 1;
//# inventory
K.ui.show(K.ui.roll); await run(.3); const c=document.querySelector('.bag .cells [data-i="3"], .bag [data-i]'); c?.dispatchEvent(new PointerEvent('pointerdown',{bubbles:true,button:0,pointerType:'mouse'})); c?.dispatchEvent(new PointerEvent('pointerup',{bubbles:true,button:0,pointerType:'mouse'})); c?.click(); await run(.2); return K.ui.busy;
//# chest
K.ui.shut(); { const P=K.player; const D=K.deploy.add('ates',P.pos[0]+1,P.pos[1],P.pos[2]+1,0); D.box.s[0]={id:'odun',n:20}; K.ui.openBox(D.box); } await run(.3); return 1;
//# trade
K.ui.shut(); K.ui.trade.open&&K.ui.show(K.ui.trade,K.camp.folk?K.camp.folk[0]:[...(K.camp.men||K.camp.list||[])][0]); await run(.3); return document.querySelector('.trade h2')?.textContent;
//# prompt
K.ui.shut(); const o=[]; const P=K.player; for (const id of ['ates','firin','tezgah1','sandik','nobetci','ekim','telsiz','sokum','uyku','fici']) { const D=K.deploy.add(id,P.pos[0],K.isl.height(P.pos[0],P.pos[2]-2.1),P.pos[2]-2.1,0); look(D.use.x,D.use.y,D.use.z); await run(0.25); o.push(document.querySelector('#prompt').innerText.replace(/\n+/g,' / ')); K.deploy.remove(D); } return o;
