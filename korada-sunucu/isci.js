// The server of KAMODA on Cloudflare: a Worker at the door, one Durable Object that knows the accounts, and one Durable Object per island.
import { DurableObject } from 'cloudflare:workers';
import { Oda } from './oda.js'; import { Hesaplar } from './hesap.js';
import paket from './paket.bin'; // the small file with which the programs renew their game, put here by yukle.mjs; env.PAKET tells of it: {v: version, en: the oldest program that can use it, b: bytes, h: sum}

const SEZON = 'a', ADALAR = 5, HEAD = { 'content-type': 'application/json', 'access-control-allow-origin': '*', 'cache-control': 'no-store' }; // a new letter here gives everybody a fresh, empty island; the accounts stay
export class Hesap extends DurableObject {
  constructor(ctx, env) { super(ctx, env); const sql = ctx.storage.sql; sql.exec('CREATE TABLE IF NOT EXISTS hesap(ad TEXT PRIMARY KEY, d TEXT NOT NULL) WITHOUT ROWID'); this.h = new Hesaplar({ now: () => Date.now(), get: (k) => { const r = sql.exec('SELECT d FROM hesap WHERE ad = ?', k).toArray()[0]; return r ? JSON.parse(r.d) : null; }, put: (k, v) => { sql.exec('INSERT OR REPLACE INTO hesap(ad, d) VALUES(?, ?)', k, JSON.stringify(v)); } }); }
  gir(ad, key, from) { return this.h.gir(ad, key, from); }
  yonet(ad, iz) { return this.h.yonet(ad, iz); }
  yasak(ad, till) { return this.h.yasak(ad, till); }
}
const ada = (env, n) => env.ADA.get(env.ADA.idFromName(`${SEZON}${n}`), { locationHint: 'eeur' }); let last = { t: 0, kisi: 0 }; // last: how many are playing, asked for again after ten seconds at the earliest
const pay = (env) => { try { return JSON.parse(env.PAKET || '{}'); } catch { return {}; } };
const kapi = (env) => env.HESAP.get(env.HESAP.idFromName('hesap'), { locationHint: 'eeur' });
export class Ada extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env); const sql = ctx.storage.sql; sql.exec('CREATE TABLE IF NOT EXISTS ada(c TEXT PRIMARY KEY, d TEXT NOT NULL) WITHOUT ROWID'); sql.exec('CREATE TABLE IF NOT EXISTS kisi(u TEXT PRIMARY KEY, d TEXT NOT NULL) WITHOUT ROWID');
    this.oda = new Oda({ now: () => Date.now(), load: () => sql.exec('SELECT c, d FROM ada').toArray().map((r) => [r.c, r.d]), body: (u) => sql.exec('SELECT d FROM kisi WHERE u = ?', u).toArray()[0]?.d ?? null, hesap: (ad, key, from) => kapi(env).gir(ad, key, from), yonet: (ad, iz) => kapi(env).yonet(ad, iz), yasak: (ad, till) => kapi(env).yasak(ad, till), kod: env.YONETICI || '', son: env.SURUM || '', save: (l, b) => ctx.storage.transactionSync(() => { for (const [c, d] of l) if (d === null) sql.exec('DELETE FROM ada WHERE c = ?', c); else sql.exec('INSERT OR REPLACE INTO ada(c, d) VALUES(?, ?)', c, d); for (const [u, d] of b) sql.exec('INSERT OR REPLACE INTO kisi(u, d) VALUES(?, ?)', u, d); }) });
  }
  async fetch(req) {
    if (req.headers.get('Upgrade') !== 'websocket') return new Response(JSON.stringify(this.oda.state()), { headers: HEAD }); const [a, b] = Object.values(new WebSocketPair()); b.accept(); const c = this.oda.open((s) => { try { b.send(s); } catch { this.oda.close(c); } }, (n, why) => { try { b.close(n, why); } catch { /* already gone */ } }, req.headers.get('CF-Connecting-IP') || '');
    b.addEventListener('message', (e) => this.oda.msg(c, e.data)); b.addEventListener('close', () => { this.oda.close(c); try { b.close(1000, 'bitti'); } catch { /* already gone */ } }); b.addEventListener('error', () => this.oda.close(c)); return new Response(null, { status: 101, webSocket: a });
  }
}
export default {
  async fetch(req, env) {
    const u = new URL(req.url); if (u.pathname === '/giris' && req.method === 'POST') { let j = {}; try { const t = await req.text(); if (t.length < 2000) j = JSON.parse(t) || {}; } catch { /* not for us */ } return new Response(JSON.stringify(await kapi(env).gir(j.ad, j.key, req.headers.get('CF-Connecting-IP') || '')), { headers: HEAD }); }
    if (u.pathname === '/durum') { const now = Date.now(); if (now - last.t > 10e3) { let k = 0; for (let i = 1; i <= ADALAR; i++) { const s = await (await ada(env, i).fetch('https://ada/')).json(); k += s.kisi; if (s.kisi < s.max) break; } last = { t: now, kisi: k }; } return new Response(JSON.stringify({ kisi: last.kisi, son: env.SURUM || '', en: pay(env).en || '' }), { headers: HEAD }); } // for the first page of the game: the islands fill up one after the other; son: the newest version, set by yukle.mjs
    if (u.pathname === '/yenile') return new Response(env.PAKET || '{}', { headers: HEAD }); if (u.pathname.startsWith('/yenile/')) return pay(env).h && u.pathname.slice(8) === pay(env).h.slice(0, 16) ? new Response(paket, { headers: { ...HEAD, 'content-type': 'application/octet-stream' } }) : new Response(null, { status: 404 });
    const m = /^\/ada\/(\d)$/.exec(u.pathname), n = m ? +m[1] : 0; if (n < 1 || n > ADALAR) return new Response('KAMODA', { headers: { 'content-type': 'text/plain; charset=utf-8' } });
    return ada(env, n).fetch(req);
  },
};
