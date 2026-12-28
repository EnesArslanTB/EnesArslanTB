import http from 'http'; import fs from 'fs';
const post = (p, body) => new Promise((ok, no) => { const r = http.request({ host: '127.0.0.1', port: 7801, path: p, method: 'POST' }, (s) => { const t = []; s.on('data', (c) => t.push(c)); s.on('end', () => ok(Buffer.concat(t).toString())); }); r.on('error', no); r.end(body || ''); });
const D = '/tmp/claude-0/s/501060920150/scratchpad/dom/canv/';
const grab = async (n, js) => { let r = await post('/eval', js); r = r.replace(/ \(\d+ ms\)\n$/, ''); if (r.startsWith('THROW')) { console.log(n, r); return; } const o = JSON.parse(r); if (o.png) fs.writeFileSync(D + n + '.png', Buffer.from(o.png.split(',')[1], 'base64')); if (o.raw) { fs.writeFileSync(D + n + '.raw', Buffer.from(o.raw, 'base64')); delete o.raw; } delete o.png; fs.writeFileSync(D + n + '.json', JSON.stringify(o)); console.log(n, o.w, o.h, o.log.length); };
for (const [w, h] of [[1920, 1080], [1280, 720]]) { await post(`/size?w=${w}&h=${h}`); await post('/eval', `K.ui.shut(); K.player.dead=false; document.querySelector('.story')?.remove(); K.player.spawn(300,470,.6); await run(.2); return 1`);
  await grab(`compass_${w}`, `K.ui.hud.cy=null; K.ui.hud.mt=0; return CGET(K.ui.hud.cv,()=>K.ui.hud.compass())`);
  await grab(`compassb_${w}`, `K.player.yaw=2.13; K.ui.hud.cy=null; K.ui.hud.mt=0; const r=CGET(K.ui.hud.cv,()=>K.ui.hud.compass()); K.player.yaw=.6; return r;`);
  await grab(`map_${w}`, `K.ui.map.z=1; K.ui.map.at=[20,-10]; K.ui.show(K.ui.map); const r=CGET(K.ui.map.cv,()=>K.ui.map.draw()); return r;`);
  await grab(`mapz_${w}`, `K.ui.map.z=2.6; K.ui.map.at=[150,300]; K.ui.map.draw(); const r=CGET(K.ui.map.cv,()=>K.ui.map.draw()); K.ui.shut(); return r;`);
}
await grab('base', `K.ui.map.base=null; window.CLOG.length=0; window.CON=true; K.ui.map.make(); window.CON=false; const c=K.ui.map.base; let s=''; const d=window.CIM.data; for(let i=0;i<d.length;i+=8192) s+=String.fromCharCode(...d.subarray(i,i+8192)); return {w:c.width,h:c.height,id:window.CIDS.get(c),log:window.CLOG.slice(),png:c.toDataURL(),raw:btoa(s)};`);
