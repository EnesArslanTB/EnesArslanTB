#!/bin/bash
# captures every state again from the frozen copy: starts the game, writes snap/*.json, stops the game, renders the references
cd /tmp/claude-0/s/501060920150/scratchpad/dom
timeout 2400 node tools/repl.mjs > repl.log 2>&1 &
for i in $(seq 1 90); do grep -q ready repl.log && break; sleep 1; done
timeout 900 node tools/states.mjs - 1920x1080,1366x768,1280x720 > cap1.log 2>&1
timeout 400 node tools/states.mjs '^(hud_play|hud_msgs|hud_new|inv|inv_pick|craft|guide|plan|hammer|map|trade|menu_ana|menu_ayar|book|death)$' 844x390,412x915 > cap2.log 2>&1
# pointer over things, dragging
P() { curl -s -m 60 -X POST "http://127.0.0.1:7801$1"; }; EV() { curl -s -m 100 --data-binary "$1" http://127.0.0.1:7801/eval; }
P '/size?w=1920&h=1080'; node tools/states.mjs '^inv$' 1920x1080 >> cap3.log 2>&1
cat > hov.js <<'J'
import http from 'http'; import fs from 'fs'; const D = '/tmp/claude-0/s/501060920150/scratchpad/dom/';
const post = (p, body) => new Promise((ok, no) => { const r = http.request({ host: '127.0.0.1', port: 7801, path: p, method: 'POST' }, (s) => { let t = ''; s.on('data', (c) => t += c); s.on('end', () => ok(t.trim())); }); r.on('error', no); r.end(body || ''); });
const at = async (sel, n = 0) => JSON.parse((await post('/eval', `const e=document.querySelectorAll(${JSON.stringify(sel)})[${n}], r=e.getBoundingClientRect(); return [Math.round(r.left+r.width/2), Math.round(r.top+r.height/2)];`)).replace(/ \(\d+ ms\)$/, ''));
const mv = (p) => post(`/mouse?x=${p[0]}&y=${p[1]}`); const snap = async (n, p) => { await post(`/snap?n=${n}`); if (p) { const f = D + 'snap/' + n + '.json', o = JSON.parse(fs.readFileSync(f, 'utf8')); o.mouse = p; fs.writeFileSync(f, JSON.stringify(o)); } console.log(n, p); };
const w8 = (ms) => new Promise((r) => setTimeout(r, ms));
let p = await at('.bag .pk', 3); await mv(p); await w8(400); await snap('1920_hov_slot', p);
p = await at('.acts button, .roll header button', 0); await mv(p); await w8(400); await snap('1920_hov_btn', p);
p = await at('.x'); await mv(p); await w8(400); await snap('1920_hov_x', p);
p = await at('.bag .pk', 1); await mv(p); await post('/mouse?down=left'); let q = await at('.bag .pk', 27); await mv([p[0] + 20, p[1] + 9]); await mv(q); await w8(300); await snap('1920_drag', q); await mv([900, 60]); await w8(300); await snap('1920_drag_out', [900, 60]); await mv(p); await post('/mouse?up=left');
await post('/eval', `K.ui.shut(); K.ui.show(K.ui.menus); return 1`); await w8(500); p = await at('.menu nav button', 2); await mv(p); await w8(300); await snap('1920_hov_menu', p);
await post('/eval', `K.ui.shut(); K.ui.openCraft(); return 1`); await w8(500); p = await at('.recs button', 4); await mv(p); await w8(300); await snap('1920_hov_rec', p); p = await at('.recipe .acts .pri'); await mv(p); await w8(300); await snap('1920_hov_pri', p); await post('/key?k=Tab'); await post('/key?k=Tab'); await w8(100); await snap('1920_focus', [5, 5]);
J
mv hov.js tools/hov.mjs; timeout 200 node tools/hov.mjs > cap4.log 2>&1
timeout 300 node tools/states.mjs - 1920x1080,1280x720,844x390,412x915 touch > cap5.log 2>&1
P /quit; sleep 1
timeout 900 node tools/ref.mjs . ref > ref.log 2>&1; echo finished >> ref.log
