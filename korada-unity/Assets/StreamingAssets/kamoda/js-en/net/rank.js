// How far everybody has come on the island. The game counts what its own player does and tells the server now and then (letter n); the server keeps the list with the island (korada-sunucu/sira.js),
// and whoever opens it (key L) gets it from there.
import { isMan } from '../game/ai.js';

const DAY = 2280, EVERY = 20, FRESH = 6; // seconds of play a day on the island has; how often the numbers are told, how often an open list is fetched again
export class Ranks {
  constructor(N) {
    this.N = N; const G = (this.G = N.G); this.l = []; this.place = this.all = 0; this.me = null; this.first = ''; this.ver = 0; this.t = EVERY; this.askT = 0; this.last = '';
    const one = (k) => { const s = G.player.stat; s[k] = (s[k] || 0) + 1; this.t = Math.min(this.t, 1.5); }; G.on('killed', (k) => one(isMan(k) ? 'kul' : 'hay')); G.on('claimed', () => one('us')); G.on('shipdown', () => one('gemi')); G.on('dead', () => { G.player.stat.sag = 0; });
  }
  land() { this.last = ''; this.t = 1; } // just arrived
  sum() { const s = this.G.player.stat; return [s.kul || 0, s.hay || 0, s.us || 0, s.gemi || 0, this.G.events.found.size, Math.floor((s.uzun || 0) / DAY)]; }
  update(dt) { // sag: seconds since one last fell, uzun: the longest time so far
    const P = this.G.player, s = P.stat; if (!P.dead) { s.sag = (s.sag || 0) + dt; if (s.sag > (s.uzun || 0)) s.uzun = s.sag; } if ((this.t -= dt) > 0) return; this.t = EVERY; const l = this.sum(), k = l.join(); if (k === this.last) return; this.last = k; this.N.say('n', l);
  }
  ask(dt) { if ((this.askT -= dt) > 0) return; this.askT = FRESH; this.t = 0; this.update(0); this.N.say('n'); } // while the list is open; what one has done just now goes first
  hear(w, ...m) {
    if (w === 'liste') { this.l = Array.isArray(m[0]) ? m[0] : []; this.place = m[1] | 0; this.all = m[2] | 0; this.me = m[3] || null; this.ver++; } else if (w === 'yer') this.G.ui.toast(m[0] === 1 ? 'You are the first of the island now' : `You are number ${m[0]} in the ranking now`, 'task'); else if (w === 'bas') { this.first = String(m[0]); this.ver++; }
  }
}
