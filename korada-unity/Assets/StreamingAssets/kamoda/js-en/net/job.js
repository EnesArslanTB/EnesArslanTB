// The work of the island: one thing a day that everybody does together, chosen by the server (korada-sunucu/is.js). What one's own player does of it is counted here and told every other second;
// once it is done everybody who has helped gets a reward and points. The HUD shows it below the tasks, the ranking (key L) says more.
import { ITEMS } from '../game/items.js';

export const JOBS = { odun: ['Cut wood', 'wood'], tas: ['Mine stone and ore', 'stone'], kul: ['Beat Ashmen', 'kul'], hay: ['Hunt', 'hay'], ara: ['Search crates', 'ara'], lif: ['Gather fiber plants', 'lif'], demir: ['Smelt iron', 'eri'] }; // what the HUD says, and which of the player's numbers counts
const PRIZE = { odun: ['demir', 40], tas: ['barut', 30], kul: ['ilkyardim', 2], hay: ['konserve', 3], ara: ['disli', 2], lif: ['bez', 8], demir: ['celik', 10] }, KOR = 2; // the reward of each, and ember stones besides; whoever has helped most gets twice as many of those
export class Jobs {
  constructor(N) {
    this.N = N; const G = (this.G = N.G); this.w = null; this.at = 0; this.t = 0; this.ver = 0; this.till = 0; this.won = [];
    const one = (k) => { const s = G.player.stat; s[k] = (s[k] || 0) + 1; }; G.on('searched', () => one('ara')); G.on('gathered', (k) => { if (k === 'fibre') one('lif'); }); G.on('cooked', (id) => { if (id === 'demir') one('eri'); });
  }
  sum() { return this.w ? this.G.player.stat[JOBS[this.w.k][1]] || 0 : 0; }
  land() { this.w = null; this.won.length = 0; this.ver++; this.again(); } // just arrived
  again() { this.N.say('n', 'is'); }
  hear(w) {
    if (!w || !JOBS[w.k]) return; const was = this.w; this.w = w; this.till = this.N.link.now() + w.s * 1000; this.ver++; this.G.ui.questDirty = true; if (!was || was.no !== w.no) { this.at = this.sum(); this.t = 2; }
    if (was && was.no !== w.no) this.G.ui.toast(`The island's new job: ${JOBS[w.k][0]}`, 'task'); else if (was && w.f && !was.f && w.m < w.h) this.G.ui.toast('The island\'s job is done', 'task');
  }
  prize(k, place) { if (PRIZE[k]) this.won.push([k, place]); }
  update(dt) {
    const G = this.G, P = G.player, w = this.w; if (this.won.length && !P.dead && !P.down) { const [k, place] = this.won.shift(), l = [PRIZE[k], ['kor', place === 1 ? KOR * 2 : KOR]]; for (const [id, n] of l) G.inv.give(id, n); G.ui.title(place === 1 ? 'The island\'s job is done, and you did the most' : 'The island\'s job is done', `Your reward: ${l.map(([id, n]) => `${n} ${ITEMS[id].name}`).join(', ')}`); G.audio.play('bitti'); this.N.soon(0.5); }
    if (!w || w.f || (this.t -= dt) > 0) return; this.t = 2; const v = Math.floor(this.sum() - this.at); if (v > 0) { this.at += v; this.N.say('n', 'is', w.k, v); }
  }
  line() { const w = this.w; return this.N.ready && w && !w.f ? { t: JOBS[w.k][0], n: w.n, g: w.g } : null; } // for the HUD
}
