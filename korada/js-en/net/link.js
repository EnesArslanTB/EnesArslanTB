// The line to an island. What there is to say is collected and goes out in one piece ten times a second, because the server counts pieces.
export const ROUND = 1e7, when = (now, c) => now + ((((c - (now % ROUND)) % ROUND) + ROUND * 1.5) % ROUND) - ROUND / 2; // in short words the clock starts again after ROUND ms; when: which moment near now is meant

export class Link {
  constructor(url, first, take, gone) { // first: the opening words; take(m): called with everything that comes in; gone(why): the line is down
    this.url = url; this.first = first; this.take = take; this.gone = gone; this.q = []; this.off = 0; this.rtt = 1e9; this.ws = null; this.up = false; this.dead = false; this.heard = 0; this.pingT = 0; this.sent = 0; this.got = 0;
  }
  open() { // { ok: 1 } once the whole island has arrived, or { ok: 0, neden }
    return new Promise((done) => {
      let over = false; const end = (r) => { if (over) return; over = true; clearTimeout(z); if (!r.ok) this.close(); done(r); }, z = setTimeout(() => end({ ok: 0, neden: 'ulasma' }), 25000); let ws; try { ws = this.ws = new WebSocket(this.url); } catch { end({ ok: 0, neden: 'ulasma' }); return; }
      ws.onopen = () => { ws.send(JSON.stringify(this.first)); }; ws.onerror = () => end({ ok: 0, neden: 'ulasma' });
      ws.onclose = () => { const was = this.up && !this.dead; this.up = false; end({ ok: 0, neden: 'ulasma' }); clearInterval(this.beat); if (was) { this.dead = true; this.gone(this.why || ''); } };
      ws.onmessage = (e) => { this.got++; this.heard = performance.now(); const m = JSON.parse(e.data); if (m[0] === 'p') { this.time(m); return; } if (m[0] === 'x') { this.why = m[1]; end({ ok: 0, neden: m[1], sn: m[2] }); return; } if (m[0] === 'w') this.off = m[1].now - Date.now(); this.take(m); if (m[0] === 'W') { this.up = true; this.beat = setInterval(() => this.flush(), 100); end({ ok: 1 }); } };
    });
  }
  time(m) { const now = Date.now(), r = now - m[1]; if (r < this.rtt * 1.5) { this.rtt = Math.min(r, this.rtt * 1.05); this.off = m[2] + r / 2 - now; } } // the shorter the way there and back, the better one knows the server's clock
  now() { return Date.now() + this.off; }
  say(...m) { this.q.push(m); }
  flush() { // no faster than the server listens: 70 messages a second, 300 at once
    if (!this.up) return; const t = performance.now(); if (t - this.pingT > (this.rtt > 1e8 ? 400 : 12000)) { this.pingT = t; this.q.push(['p', Date.now()]); } if (t - this.heard > 40000) { this.ws.close(); return; } this.may = Math.min(300, (this.may ?? 300) + ((t - (this.last || t)) / 1000) * 70); this.last = t; const l = this.q; if (!l.length) return;
    let part = [], size = 0, big = '', i = 0; const out = () => { if (!part.length) return; this.sent++; this.ws.send(part.length === 1 ? part[0] : `[${part.join()}]`); part = []; size = 0; }; for (; i < l.length && this.may >= 1; i++) { const s = JSON.stringify(l[i]); if (l[i][0] === 'b') { big = s; continue; } if (part.length >= 50 || size + s.length > 12000) out(); part.push(s); size += s.length + 1; this.may--; } out(); if (big) { this.sent++; this.ws.send(big); } this.q = l.slice(i);
  }
  close() { const was = this.up; if (was) this.flush(); this.dead = true; this.up = false; clearInterval(this.beat); try { this.ws?.close(); } catch { /* already gone */ } }
}
