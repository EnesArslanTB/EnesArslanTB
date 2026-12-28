// The same server on any computer with Node: node yerel.mjs [port] [folder for the island]. Used for the tests, and good enough for a game among friends on one network.
import http from 'node:http'; import fs from 'node:fs'; import path from 'node:path';
import { WebSocketServer } from 'ws';
import { Oda } from './oda.js';

export function sunucu(port = 8787, dir = '', now = () => Date.now()) {
  const rooms = new Map(), room = (n) => { if (!rooms.has(n)) { const f = dir && path.join(dir, `ada-${n}.json`), d = new Map(f && fs.existsSync(f) ? JSON.parse(fs.readFileSync(f, 'utf8')) : []); rooms.set(n, new Oda({ now, load: () => [...d], save: (l) => { for (const [c, s] of l) if (s === null) d.delete(c); else d.set(c, s); if (f) { fs.mkdirSync(dir, { recursive: true }); fs.writeFileSync(f + '.yeni', JSON.stringify([...d])); fs.renameSync(f + '.yeni', f); } } })); } return rooms.get(n); };
  const of = (url) => { const m = /^\/ada\/([1-5])$/.exec(url.split('?')[0]); return m ? +m[1] : 0; }, srv = http.createServer((q, r) => { const n = of(q.url); r.writeHead(200, { 'content-type': n ? 'application/json' : 'text/plain' }); r.end(n ? JSON.stringify(room(n).state()) : 'KORADA'); }), wss = new WebSocketServer({ server: srv, maxPayload: 65536 });
  wss.on('connection', (ws, q) => { const n = of(q.url); if (!n) { ws.close(4004, 'yok'); return; } const o = room(n), c = o.open((s) => { if (ws.readyState === 1) ws.send(s); }, (k, why) => ws.close(k, why)); ws.on('message', (d, bin) => o.msg(c, bin ? null : d.toString())); ws.on('close', () => o.close(c)); ws.on('error', () => o.close(c)); });
  return new Promise((ok) => srv.listen(port, () => ok({ port: srv.address().port, room, rooms, stop: () => { for (const o of rooms.values()) o.flush(); wss.close(); for (const s of wss.clients) s.terminate(); srv.close(); } })));
}
if (process.argv[1] && path.resolve(process.argv[1]) === import.meta.filename) { const s = await sunucu(+(process.argv[2] || 8787), process.argv[3] || 'veri'); console.log(`KORADA sunucusu: ws://localhost:${s.port}/ada/1`); for (const k of ['SIGINT', 'SIGTERM']) process.on(k, () => { s.stop(); process.exit(0); }); }
