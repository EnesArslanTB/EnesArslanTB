// node states.mjs [filter] [WxH,...]
import http from 'http';
const post = (p, body) => new Promise((ok, no) => { const r = http.request({ host: '127.0.0.1', port: 7801, path: p, method: 'POST' }, (s) => { let t = ''; s.on('data', (c) => t += c); s.on('end', () => ok(t.trim())); }); r.on('error', no); r.end(body || ''); });
const filt = process.argv[2] && process.argv[2] !== '-' ? new RegExp(process.argv[2]) : /./, sizes = (process.argv[3] || '1920x1080,1366x768,1280x720').split(',').map((s) => s.split('x').map(Number));
const close = `K.ui.pad||0; if(K.ui.panel===K.ui.death){K.player.dead=false;} K.ui.shut(); for(const q of ['#toasts','#caps','#feed']) document.querySelector(q).innerHTML=''; K.ui.hud.feedL.clear(); const t=K.ui.hud; t.titleT=0; t.titles=[]; document.querySelector('#title').classList.remove('on'); document.querySelector('.story')?.remove(); t.banner(''); t.hitT=0; document.querySelector('#cross').className=''; document.querySelector('#work').hidden=true; K.player.bleed=0; K.player.damp=0; K.player.gas=0; K.player.air=100; K.player.heat=90; K.player.hp=100; K.player.stam=100; K.input.hit.clear(); `;
const FILL = `const G=K.inv; const IT=(await import("/js/game/items.js")).ITEMS; G.bag.s.fill(null); G.belt.s.fill(null); G.wear.s.fill(null); const M=await import('/js/game/inventory.js'); const mk=M.mk; `;
const BAG = FILL + `const L=[['odun',840],['tas',950],['lif',210],['demirc',320],['demir',140],['kukurt',90],['bez',64],['halat',12],['deri',40],['yag',22],['ok',38],['fisek',60],['etp',6],['sargi',5],['sandik',1],['ates',1],['kor',4],['kepenek',1],['kbaslik',1],['matara',1],['sis',7],['kemik',18]]; L.forEach(([id,n],i)=>{ if(IT[id]) G.bag.s[i]=mk(id,n); }); ['kurek','balta','mavzer','cekic','plan','mesale'].forEach((id,i)=>{ G.belt.s[i]=mk(id,1); }); G.belt.s[0].hp=40; G.belt.s[1].hp=300; G.belt.s[2].mag=5; const mt=G.bag.s.find(s=>s&&s.id==='matara'); if(mt) mt.w=60; G.wear.s[0]=mk('posu'); G.wear.s[3]=mk('dolak'); G.sel=1; G.changed(); `;
const S = [
  ['hud_play', BAG + `K.player.hp=76; K.player.stam=62; K.player.food=55; K.player.water=34; K.player.heat=71; await run(1.2); await wait(700); K.ui.hud.titleT=0; document.querySelector('#title').classList.remove('on'); await wait(800); await run(0.05);`],
  ['hud_gun', BAG + `G.sel=2; G.changed(); await run(.2); await wait(100);`],
  ['hud_plan', BAG + `G.sel=4; G.changed(); await run(.2); K.build.type='duvar'; await run(.1); await wait(100);`],
  ['hud_msgs', BAG + `K.ui.toast('Odun topla','task'); K.ui.toast('Önce yakıt koy: odun ya da kömür','no'); K.ui.toast('Kamyon yola çekildi'); K.ui.caption('Kurt uluması',[K.player.pos[0]+20,0,K.player.pos[2]-30]); K.ui.caption('Yakında ayak sesleri'); K.emit('got',{id:'odun',n:24}); K.emit('got',{id:'tas',n:12}); K.emit('got',{id:'kor',n:1}); K.player.bleed=3; K.player.damp=.8; K.player.gas=.3; K.ui.hud.banner('Fener dayanmalı', .62, '2 dakika 14 saniye'); K.player.hp=24; K.player.food=12; K.emit('work',{c:3}); K.emit('hitmark',false); K.ui.hud.workT=99; K.ui.hud.hitT=99; await run(.1); await wait(500);`],
  ['hud_prompt', BAG + `K.use.look0=K.use.look; K.use.look=()=>({name:'Kamyon kasası',hint:'Aç',act(){},alt(){},altHint:'Depoyu doldur',info:'Yarı dolu'}); await run(.1); await wait(300); K.use.look=K.use.look0;`],
  ['hud_title', BAG + `K.use.look0=K.use.look; K.use.look=()=>null; K.ui.hud.show('Dağın Nefesi','Kor Dağı homurdanıyor. Birazdan kor taşları düşecek, kazmanı hazırla.'); K.wx.hour=18; await run(.1); await wait(900); K.use.look=K.use.look0;`],
  ['hud_car', BAG + `const V=K.trucks.list[0]; V.ok=true;V.hp=62;V.gas=14; K.trucks.enter(V); await run(.3); await wait(300);`, `if(K.player.car) K.trucks.leave(K.player,true);`],
  ['hud_air', BAG + `const F=K.flyers,V=F.list[1],P=K.player; V.ok=true; V.done=true; V.hp=88; V.gas=77; V.p=[30,K.isl.height(30,250)+60,250]; V.yaw=.5; V.air=true; P.spawn(30,250,0,V.p[1]); F.enter(V); V.v=[9,0,18]; V.rr=1; V.thr=.6; V.air=true; await run(.1,1/60); await wait(300);`, `if(K.player.car) K.flyers.leave(K.player,true); K.player.spawn(300,470,.6);`],
  ['hud_night', BAG + `K.wx.hour=23; K.player.food=8; K.player.heat=10; await run(.2); await wait(400); K.wx.hour=11;`],
  ['inv', BAG + `K.ui.show(K.ui.roll); await run(.2); await wait(600);`],
  ['inv_pick', BAG + `K.ui.show(K.ui.roll); K.ui.roll.pick={k:'belt',i:2,B:G.belt}; K.ui.roll.draw(); await run(.2); await wait(600);`],
  ['inv_pick2', BAG + `K.ui.show(K.ui.roll); K.ui.roll.pick={k:'bag',i:17,B:G.bag}; K.ui.roll.draw(); await run(.2); await wait(600);`],
  ['inv_queue', BAG + `G.queue=[{id:'halat',left:3,t:.8},{id:'balta_tas',left:1,t:0},{id:'sargi',left:12,t:0}]; G.changed(); K.ui.show(K.ui.roll); await run(.1); await wait(600);`, `K.inv.queue=[];`],
  ['inv_chest', BAG + `const P=K.player.pos; const A=window.CH||(window.CH=K.deploy.add('sandikb',P[0]+1,P[1],P[2]+1,0)); A.box.s.fill(null); [['odun',1000],['odun',1000],['tas',640],['cifte',1],['fisek',22],['zirh',1],['bez',12],['balta',1]].forEach(([id,n],i)=>{ if(IT[id]) A.box.s[i*2]=mk(id,n); }); K.ui.openBox(A.box); await run(.2); await wait(600);`],
  ['inv_fire', BAG + `const P=K.player.pos; const A=window.AT||(window.AT=K.deploy.add('ates',P[0]-1,P[1],P[2]+1,0)); A.box.s.fill(null); A.box.s[0]=mk('odun',20); A.box.s[1]=mk('et_cig',3); A.box.s[3]=mk('komur',9); A.lit=false; K.deploy.toggle(A); A.cook[0]=3; K.ui.openBox(A.box); await run(.2); await wait(600);`],
  ['inv_scrap', BAG + `const P=K.player.pos; const A=window.SK||(window.SK=K.deploy.add('sokum',P[0]-1,P[1],P[2]-1,0)); A.box.s.fill(null); A.box.s[0]=mk('zimba',1); A.box.s[1]=mk('balta',1); A.box.s[7]=mk('demir',45); A.box.s[8]=mk('disli',2); K.ui.openBox(A.box); await run(.2); await wait(600);`],
  ['craft', BAG + `K.ui.openCraft(); K.ui.roll.cat='hepsi'; K.ui.roll.rec='balta_tas'; K.ui.roll.book(); await run(.2); await wait(600);`],
  ['craft2', BAG + `G.queue=[{id:'halat',left:3,t:.8},{id:'balta_tas',left:1,t:0}]; K.ui.openCraft(); K.ui.roll.cat='silah'; K.ui.roll.rec='tarama'; K.ui.roll.book(); await run(.1); await wait(600);`, `K.inv.queue=[];`],
  ['craft_scroll', BAG + `K.ui.openCraft(); K.ui.roll.cat='hepsi'; K.ui.roll.book(); document.querySelector('.recs').scrollTop=180; await run(.1); await wait(600);`],
  ['plan', BAG + `K.build.type='duvar'; K.ui.planMenu(); await run(.1); await wait(600);`],
  ['hammer', BAG + `const P=K.player.pos; const y=K.isl.height(P[0]+6,P[2]+6); const p=window.PC||(window.PC=[K.build.add('temel',1,P[0]+6,y+.5,P[2]+6,0,{}),K.build.add('temel',1,P[0]+9,y+.5,P[2]+6,0,{}),K.build.add('pencere',1,P[0]+6,y+.85,P[2]+7.5,0,{})]); p[0].hp=p[0].max*.6; K.ui.hammerCard(p[0]); await run(.1); await wait(600);`],
  ['hammer_all', BAG + `const p=window.PC; K.ui.hammer.all=true; K.ui.hammerCard(p[0]); await run(.1); await wait(600); K.ui.hammer.all=false;`],
  ['map', BAG + `K.events.found.add('wreck'); K.events.found.add('village'); K.events.found.add('mine'); K.events.pins.length=0; K.events.pins.push([120,300,1],[-300,-120,2]); K.ui.map.z=1; K.ui.map.at=[20,-10]; K.ui.show(K.ui.map); K.ui.map.draw(); await wait(700);`],
  ['map_zoom', BAG + `K.events.pins.length=0; K.ui.map.z=2.6; K.ui.map.at=[150,300]; K.ui.show(K.ui.map); K.ui.map.draw(); await wait(700);`],
  ['trade', BAG + `const p=K.camp.people[0]; p.pos=[K.player.pos[0]+1,K.player.pos[1],K.player.pos[2]+1]; K.ui.show(K.ui.trade,p); await wait(900);`],
  ['trade2', BAG + `const p=K.camp.people[1]; p.pos=[K.player.pos[0]+1,K.player.pos[1],K.player.pos[2]+1]; K.ui.show(K.ui.trade,p); document.querySelector('.deals').scrollTop=60; await wait(900);`],
  ['menu_ana', BAG + `K.ui.show(K.ui.menus); await wait(600);`],
  ['menu_sure', BAG + `K.ui.show(K.ui.menus); K.ui.menus.sure=true; K.ui.menus.draw(); await wait(600);`],
  ['menu_tus', BAG + `K.ui.show(K.ui.menus,'tus'); await wait(600);`],
  ['menu_tus2', BAG + `K.ui.show(K.ui.menus,'tus'); document.querySelector('.menu .page').scrollTop=400; await wait(600);`],
  ['menu_ayar', BAG + `K.ui.show(K.ui.menus,'ayar'); await wait(600);`],
  ['menu_ayar2', BAG + `K.ui.show(K.ui.menus,'ayar'); document.querySelector('.menu .page').scrollTop=999; await wait(600);`],
  ['menu_kim', BAG + `K.ui.show(K.ui.menus,'kim'); await wait(600);`],
  ['book', BAG + `K.events.q.p.ara=2; K.events.q.p.odun=57; K.events.q.p.lif=30; K.sites.quest.p1=1; K.sites.quest.p2=1; K.sites.quest.p3=1; K.ui.show(K.ui.book); await wait(600);`],
  ['death', BAG + `const P=K.player.pos; window.BD||(window.BD=K.deploy.add('uyku',P[0]+31,P[1],P[2]+17,0)); K.player.dead=true; K.ui.show(K.ui.death,{kind:'isirik'}); await wait(600);`, `K.ui.shut(); K.player.dead=false;`],
  ['story1', BAG + `K.ui.story(['Fener yandı. Işığı kırk mil öteden gördüler.','Korada'],()=>{}); await wait(2900);`, `document.querySelector('.story')?.remove();`],
  ['story2', BAG + `K.ui.story(['Korada'],()=>{}); await wait(2600);`, ``],
  ['story3', `await wait(2900);`, `document.querySelector('.story')?.remove();`, 1],
  ['inv_tip', BAG + `K.ui.show(K.ui.roll); await run(.2); await wait(500); const q=document.querySelector('.bag .pk[data-tip="demir"]')||document.querySelector('.bag .pk[data-tip]'), r=q.getBoundingClientRect(); K.ui.tip.hide(); K.ui.tip.move({target:q,clientX:Math.round(r.left+r.width/2),clientY:Math.round(r.top+r.height/2)}); await wait(200);`, `K.ui.tip.hide();`],
  ['inv_tip2', BAG + `K.ui.show(K.ui.roll); await run(.2); await wait(500); const q=document.querySelector('.stats [data-tip]'), r=q.getBoundingClientRect(); K.ui.tip.hide(); K.ui.tip.move({target:q,clientX:Math.round(r.left+30),clientY:Math.round(r.top+12)}); await wait(200);`, `K.ui.tip.hide();`],
  ['guide', BAG + `K.ui.roll.of='hepsi'; K.ui.roll.what='mavzer'; K.ui.show(K.ui.roll,'rehber'); await run(.2); await wait(600);`],
  ['guide2', BAG + `K.ui.roll.of='ham'; K.ui.roll.what='demir'; K.ui.show(K.ui.roll,'rehber'); await run(.2); await wait(600);`],
  ['hud_new', BAG + `K.inv.seen.delete('kor'); K.inv.seen.delete('deri'); K.emit('got',{id:'odun',n:24}); K.inv.seen.delete('kor'); K.emit('got',{id:'kor',n:1}); K.inv.seen.delete('deri'); K.emit('got',{id:'deri',n:3}); K.ui.toast('Kamyon yola çekildi'); K.ui.hud.held=null; K.ui.hud.belt(); await run(.1); await wait(400);`],
  ['load', `const d=document.createElement('div'); d.id='load'; d.innerHTML='<h1>Korada</h1><div class="track"><div id="bar" style="transform:scaleX(0.533)"></div></div><p id="loadtext">Ormanlar büyüyor</p>'; document.body.append(d); await wait(400);`, `document.querySelector('#load')?.remove();`],
  ['load_bad', `const d=document.createElement('div'); d.id='load'; d.className='bad'; d.innerHTML='<h1>Korada</h1><p>Ekran kartı görüntüyü bıraktı. Oyunun kaydedildi, sayfa yeniden açılıyor. Açılmazsa sayfayı yenile.</p>'; document.body.append(d); await wait(400);`, `document.querySelector('#load')?.remove();`],
];
const T = [
  ['touch', BAG + `K.ui.touch(); await run(.3); await wait(400);`],
  ['touch_inv', BAG + `K.ui.show(K.ui.roll); await run(.2); await wait(600);`],
  ['touch_car', BAG + `const V=K.trucks.list[0]; V.ok=true;V.hp=62;V.gas=14; K.trucks.enter(V); await run(.3); await wait(300);`, `if(K.player.car) K.trucks.leave(K.player,true);`],
];
const out = []; const touch = process.argv[4] === 'touch';
for (const [w, h] of sizes) { console.log(await post(`/size?w=${w}&h=${h}`)); for (const [n, js, after, keep] of touch ? T : S) { if (!filt.test(n)) continue; const r = await post('/eval', (keep ? '' : close + 'await run(.05); ') + js + ' return 1;'); if (!/^1 /.test(r)) console.log(n, r.slice(0,300)); const o = await post(`/snap?n=${w}_${n}`); out.push(o); if (after) { const q = await post('/eval', after + ' return 1;'); if (!/^1 /.test(q)) console.log('after', n, q); } } }

console.log(out.join('\n'));
