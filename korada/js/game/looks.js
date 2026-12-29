// What a castaway looks like: the colours somebody has chosen for skin, hair, ear muffs, top and trousers, kept as one number with three bits for each (0: the one they came with).
import { DYES } from '../gfx/materials.js';
import { saveSettings, settings } from '../core/settings.js';

export const pickOf = (q, k) => (q >> (k * 3)) & 7; // which colour of part k
export const withPick = (q, k, i) => (q & ~(7 << (k * 3))) | (i << (k * 3));
export function sane(q) { let r = 0; for (let k = 0; k < DYES.length; k++) { const i = pickOf(q | 0, k); if (i < DYES[k][2].length) r = withPick(r, k, i); } return r; }
export function told(l) { for (const s of l) if (typeof s === 'string' && s[0] === '%') return sane(parseInt(s.slice(1), 36) || 0); return 0; } // from the list of clothes the others send
export const word = (q) => '%' + q.toString(36);
export function dice(q) { let r = q; while (r === q) { r = 0; for (let k = 0; k < DYES.length; k++) r = withPick(r, k, Math.floor(Math.random() * DYES[k][2].length)); } return r; }

export function choose(G, q, who) { // a new look, chosen by the player who is signed in as who
  settings.gor = sane(q); settings.gorT = Date.now(); settings.gorK = who; saveSettings(); show(G); G.net.soon(1);
}
export function show(G) { // on everything that shows our own player
  const q = settings.gor | 0; if (G.player.actor) G.chars.dye(G.player.actor, q); if (G.ui?.mirror) G.chars.dye(G.ui.mirror.a, q); for (const a of G.vm?.arms || []) a.mesh.matrixWorld.elements[14] = q;
}
export function found(G, q, t, who) { // the look that came with the character: whichever was chosen later for this name counts. What was chosen here before anybody had signed in belongs to the first who does
  const mine = !settings.gorK || settings.gorK === who, keep = mine && settings.gorT >= (t || 0); if (keep && settings.gorK === who) return; if (!keep) { settings.gor = sane(q || 0); settings.gorT = t || 0; } settings.gorK = who; saveSettings(); show(G);
}
