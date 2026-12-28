// The server of KORADA on Cloudflare: a Worker at the door and one Durable Object per island.
import { DurableObject } from 'cloudflare:workers';
import { Oda } from './oda.js';

const SEZON = 'a', ADALAR = 5; // a new letter here gives everybody a fresh, empty island
export class Ada extends DurableObject {
  constructor(ctx, env) { super(ctx, env); const sql = ctx.storage.sql; sql.exec('CREATE TABLE IF NOT EXISTS ada(c TEXT PRIMARY KEY, d TEXT NOT NULL) WITHOUT ROWID'); this.oda = new Oda({ now: () => Date.now(), load: () => sql.exec('SELECT c, d FROM ada').toArray().map((r) => [r.c, r.d]), save: (l) => ctx.storage.transactionSync(() => { for (const [c, d] of l) if (d === null) sql.exec('DELETE FROM ada WHERE c = ?', c); else sql.exec('INSERT INTO ada(c, d) VALUES(?, ?) ON CONFLICT(c) DO UPDATE SET d = excluded.d', c, d); }) }); }
  async fetch(req) {
    if (req.headers.get('Upgrade') !== 'websocket') return Response.json(this.oda.state()); const [a, b] = Object.values(new WebSocketPair()); b.accept(); const c = this.oda.open((s) => { try { b.send(s); } catch { this.oda.close(c); } }, (n, why) => { try { b.close(n, why); } catch { /* already gone */ } });
    b.addEventListener('message', (e) => this.oda.msg(c, e.data)); b.addEventListener('close', () => { this.oda.close(c); try { b.close(1000, 'bitti'); } catch { /* already gone */ } }); b.addEventListener('error', () => this.oda.close(c)); return new Response(null, { status: 101, webSocket: a });
  }
}
export default {
  fetch(req, env) {
    const u = new URL(req.url), m = /^\/ada\/(\d)$/.exec(u.pathname), n = m ? +m[1] : 0; if (n < 1 || n > ADALAR) return new Response('KORADA', { headers: { 'content-type': 'text/plain; charset=utf-8' } });
    return env.ADA.get(env.ADA.idFromName(`${SEZON}${n}`), { locationHint: 'eeur' }).fetch(req);
  },
};
