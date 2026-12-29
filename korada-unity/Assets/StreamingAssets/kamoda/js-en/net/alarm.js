// Somebody strikes at our walls while we are somewhere else: the server tells every blow to every game on the island, so one hears of it wherever one is. The place stays on the chart for a few minutes.
const HOME = new Set(['ocak', 'sandik', 'sandikb', 'firin', 'tezgah1', 'tezgah2', 'nobetci', 'yatak', 'dukkan', 'raf', 'silahlik']), FAR = 45, ROUND = 40, STAYS = 240, AGAIN = 90; // m: nearer than this one hears it oneself, blows within ROUND are one attack; s: how long it stays on the chart, how long until it is said once more

import { host } from '../core/host.js';
export class Alarm {
  constructor(N) { this.N = N; this.l = []; } // l: { x, z, end, say }
  struck(pid, r) { // a row of the table has lost strength or is broken: r as in the server, pid whose game says so (0: only the weather)
    const N = this.N, P = N.G.player, t = N.G.time; if (!N.ready || !pid || pid === N.pid || !r || !(r[1] === 'b' || (r[1] === 'd' && HOME.has(r[8]?.i)))) return; const own = r[6] === N.uid; if (!own && !N.team.has(r[6])) return; if (Math.hypot(r[2] - P.pos[0], r[3] - P.pos[2]) < FAR) return;
    let a = this.l.find((q) => Math.hypot(q.x - r[2], q.z - r[3]) < ROUND); if (!a) this.l.push((a = { x: r[2], z: r[3], say: 0 })); a.end = t + STAYS; if (t < a.say) return; a.say = t + AGAIN; N.G.audio.play('boru', null, 0.45, 1.1); host?.call?.(); N.G.ui.title(own ? 'Your house is under attack' : 'Your team\'s house is under attack', 'The place is marked in red on the map.');
  }
  marks() { const t = this.N.G.time; if (this.l.length) this.l = this.l.filter((a) => a.end > t); return this.l.map((a) => ({ x: a.x, z: a.z, k: 'saldiri', t: 'Attack' })); }
  // ---- what happened while one was away
  count() { const N = this.N; let n = 0; for (const r of N.rows.values()) if (r[1] === 'b' && r[6] === N.uid) n++; return n; } // the pieces that are ours, kept with the character
  land(was) { const n = (was || 0) - this.count(); if (n > 0) this.N.G.later(5, () => this.N.G.ui.title('While you were away', `${n} pieces of your house are gone. Without a burning hearth walls rot, and somebody may have attacked.`)); }
}
