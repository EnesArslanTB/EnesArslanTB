// The same server on any computer with Node: node yerel.mjs [port] [folder for the islands]. Used for the tests, and good enough for a game among friends on one network.
import http from 'node:http'; import fs from 'node:fs'; import path from 'node:path';
import { WebSocketServer } from 'ws';
import { Oda } from './oda.js'; import { Hesaplar } from './hesap.js';

export function sunucu(port = 8787, dir = '', now = () => Date.now(), kod = process.env.YONETICI || '') { // kod: what the owner types to be known as the owner (yonetim.js)
  const read = (n, no) => { const f = dir && path.join(dir, n + '.json'); return f && fs.existsSync(f) ? JSON.parse(fs.readFileSync(f, 'utf8')) : no; }, write = (n, v) => { if (!dir) return; const f = path.join(dir, n + '.json'); fs.mkdirSync(dir, { recursive: true }); fs.writeFileSync(f + '.yeni', JSON.stringify(v)); fs.renameSync(f + '.yeni', f); };
  const acc = new Map(read('hesap', [])), hesap = new Hesaplar({ now, get: (k) => acc.get(k) || null, put: (k, v) => { acc.set(k, v); write('hesap', [...acc]); } });
  const rooms = new Map(), room = (n) => { if (!rooms.has(n)) { const d = new Map(read('ada-' + n, [])), B = new Map(read('kisi-' + n, [])); rooms.set(n, new Oda({ now, load: () => [...d], body: (u) => B.get(u) ?? null, hesap: (a, k, from) => hesap.gir(a, k, from), yonet: (a, iz) => hesap.yonet(a, iz), yasak: (a, till) => hesap.yasak(a, till), kod, save: (l, b) => { for (const [c, s] of l) if (s === null) d.delete(c); else d.set(c, s); if (l.length) write('ada-' + n, [...d]); for (const [u, s] of b) B.set(u, s); if (b.length) write('kisi-' + n, [...B]); } })); } return rooms.get(n); };
  const of = (url) => { const m = /^\/ada\/([1-5])$/.exec(url.split('?')[0]); return m ? +m[1] : 0; }, say = (r, code, type, t) => { r.writeHead(code, { 'content-type': type, 'access-control-allow-origin': '*' }); r.end(t); };
  const srv = http.createServer((q, r) => {
    if (q.url === '/giris' && q.method === 'POST') { let t = ''; q.on('data', (b) => { if (t.length < 2000) t += b; }); q.on('end', async () => { let j = {}; try { j = JSON.parse(t) || {}; } catch { /* not for us */ } say(r, 200, 'application/json', JSON.stringify(await hesap.gir(j.ad, j.key, q.socket.remoteAddress))); }); return; }
    if (q.url === '/durum') { say(r, 200, 'application/json', JSON.stringify({ kisi: [...rooms.values()].reduce((s, o) => s + o.state().kisi, 0), son: process.env.SURUM || '' })); return; }
    const n = of(q.url); say(r, 200, n ? 'application/json' : 'text/plain', n ? JSON.stringify(room(n).state()) : 'KAMODA');
  }), wss = new WebSocketServer({ server: srv, maxPayload: 131072 });
  wss.on('connection', (ws, q) => { const n = of(q.url); if (!n) { ws.close(4004, 'yok'); return; } const o = room(n), c = o.open((s) => { if (ws.readyState === 1) ws.send(s); }, (k, why) => ws.close(k, why), q.socket.remoteAddress); ws.on('message', (d, bin) => o.msg(c, bin ? null : d.toString())); ws.on('close', () => o.close(c)); ws.on('error', () => o.close(c)); });
  return new Promise((ok) => srv.listen(port, () => ok({ port: srv.address().port, room, rooms, hesap, stop: () => { for (const o of rooms.values()) o.flush(); wss.close(); for (const s of wss.clients) s.terminate(); srv.close(); } })));
}
if (process.argv[1] && path.resolve(process.argv[1]) === import.meta.filename) { const s = await sunucu(+(process.argv[2] || 8787), process.argv[3] || 'veri'); console.log(`KAMODA sunucusu: ws://localhost:${s.port}/ada/1`); for (const k of ['SIGINT', 'SIGTERM']) process.on(k, () => { s.stop(); process.exit(0); }); }
