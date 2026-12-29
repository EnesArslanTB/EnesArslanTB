// Pointing something out to the team: the middle mouse button, the key K or the sign "İleriyi göster" puts a mark on what one is looking at.
// For a short while the others of the team see it through everything, at the edge of the picture when it lies outside, with the distance, and they hear it.
import { glyph } from '../ui/glyphs.js';
import { el } from '../ui/hud.js';
import { clamp } from '../core/util.js';

const STAY = 12, FAR = 600, MANY = 3, KIND = ['takimisaret', 'dusman', 'dusman', 'canta', 'dost'], WORD = ['', 'Enemy', 'Animal', 'Item', 'Player'], TAKE = new Set(['Take', 'Open', 'Search', 'Open with the key']); // seconds, metres, at most so many of one player; the sign and the word for: a place, an enemy, an animal, something to take, another player; what is said of things that hold something

export class Pings {
  constructor(N) { this.N = N; this.G = N.G; this.l = []; this.last = -9; this.root = null; this.hinted = false; N.others.hears.F = (O, x, y, z, k) => { if (O?.mate) this.put(O.pid, O.name, x, y, z, k); }; }
  target() { // what lies in the middle of the picture: [x, y, z, kind], or null when that is only sky
    const G = this.G, P = G.player, c = G.cam, m = c.matrixWorld.elements, e = P.eyePos, d = [-m[8], -m[9], -m[10]], s = P.third || P.car || P.sign ? Math.hypot(m[12] - e[0], m[13] - e[1], m[14] - e[2]) + 0.7 : 0, o = [m[12] + d[0] * s, m[13] + d[1] * s, m[14] + d[2] * s];
    const h = G.phys.ray(o, d, FAR, (q) => !q.pass && !q.water), b = G.combat.mobRay(o, d, h ? h.t : FAR, 0.12); let t = h ? h.t : -1; const w = d[1] < 0 ? -o[1] / d[1] : -1; if (w > 0 && (t < 0 || t > w)) t = w; /* the sea, not its ground */ if (t > FAR) t = -1;
    if (b && b.m !== P && (t < 0 || b.t < t)) { const q = b.m; if (q.mate) return null; return [q.pos[0], q.pos[1] + (q.dead ? 0.5 : (q.mid || 0.8) * 1.75), q.pos[2], q.dead ? 3 : q.kind === 'oyuncu' ? 4 : q.k.man ? 1 : 2]; }
    if (t < 0) return null; const x = o[0] + d[0] * t, y = o[1] + d[1] * t, z = o[2] + d[2] * t; for (const u of G.use.near(x, z, 1.2)) if (!u.off && Math.hypot(u.x - x, u.y - y, u.z - z) < (u.r ?? 0.25) + 0.45 && TAKE.has(typeof u.hint === 'function' ? u.hint() : u.hint)) return [u.x, u.y + 0.35, u.z, 3]; return [x, y + 0.25, z, 0];
  }
  point() { // our own
    const G = this.G, N = this.N, T = N.team.t; if (!N.ready || G.time - this.last < 0.6) return; const q = this.target(); if (!q) { G.audio.play('olmaz', null, 0.5); return; } this.last = G.time; const p = q.map((v, i) => (i < 3 ? Math.round(v * 10) / 10 : v)); this.put(0, '', ...p); let n = 0; if (T) for (const [uid, , pid] of T.l) if (pid && uid !== N.uid) { N.say('q', pid, 'F', ...p); n++; } if (!n && !this.hinted) { this.hinted = true; G.ui.toast('When your team is on the island, they will see this mark too'); }
  }
  put(pid, name, x, y, z, k) {
    if (![x, y, z].every(Number.isFinite) || Math.abs(x) > 1300 || Math.abs(z) > 1300 || Math.abs(y) > 700) return; const G = this.G, own = this.l.filter((q) => q.pid === pid); if (own.length >= MANY) this.drop(own[0]); k = KIND[k] ? k : 0; if (!this.root) { this.root = el('<div id="pings" aria-hidden="true"></div>'); G.ui.hud.root.prepend(this.root); } const e = el(`<p class="k${k}">${glyph(KIND[k])}<b></b><span></span></p>`); e.querySelector('b').textContent = name; this.root.append(e); this.l.push({ pid, name, x, y, z, k, t: G.time, e, far: -1 }); blip(G.audio); G.audio.play('isaret', null, pid ? 0.7 : 0.4, k === 1 ? 0.8 : 1);
  }
  drop(q) { q.e.remove(); this.l.splice(this.l.indexOf(q), 1); }
  clear() { for (const q of [...this.l]) this.drop(q); }
  marks() { return this.l.map((q) => ({ x: q.x, z: q.z, k: 'takimisaret', t: q.name || 'Marker' })); }
  update() { // where they are in the picture
    if (!this.l.length) return; const G = this.G, cam = G.cam, w = innerWidth, h = innerHeight; cam.updateMatrixWorld(); const V = cam.matrixWorldInverse.elements, M = cam.projectionMatrix.elements, me = G.player.pos;
    for (const q of [...this.l]) {
      const age = G.time - q.t; if (age > STAY || age < 0) { this.drop(q); continue; } const X = V[0] * q.x + V[4] * q.y + V[8] * q.z + V[12], Y = V[1] * q.x + V[5] * q.y + V[9] * q.z + V[13], Z = V[2] * q.x + V[6] * q.y + V[10] * q.z + V[14], f = Z < -0.2; let a = (M[0] * X) / Math.max(0.2, Math.abs(Z)), b = (M[5] * Y) / Math.max(0.2, Math.abs(Z));
      if (!f && Math.abs(a) < 0.05) a = 0.05; const out = Math.max(Math.abs(a) / 0.9, Math.abs(b) / (b > 0 ? 0.66 : 0.6)), edge = !f || out > 1; if (edge) { a /= out; b /= out; } /* kept inside the picture, clear of the compass and the belt */
      const d = Math.round(Math.hypot(q.x - me[0], q.y - me[1] - 1, q.z - me[2])); if (d !== q.far) { q.far = d; q.e.querySelector('span').textContent = (WORD[q.k] ? WORD[q.k] + ' ' : '') + `${d} m`; } q.e.classList.toggle('edge', edge); q.e.style.opacity = clamp(Math.min(age * 6, (STAY - age) * 1.2), 0, 1).toFixed(2); q.e.style.transform = `translate(${((a * 0.5 + 0.5) * w).toFixed(1)}px,${((0.5 - b * 0.5) * h).toFixed(1)}px) translate(-50%,-26px) scale(${(1 + 0.5 * Math.max(0, 1 - age * 5)).toFixed(2)})`;
    }
  }
}
function blip(A) { const c = A.ctx; if (!c || A.bufs.has('isaret')) return; const sr = 22050, n = Math.floor(0.32 * sr), b = c.createBuffer(1, n, sr), d = b.getChannelData(0); for (let i = 0; i < n; i++) { const t = i / sr, u = t - 0.09; d[i] = (Math.sin(t * 5529) * Math.exp(-t * 22) + (u > 0 ? Math.sin(u * 7389) * Math.exp(-u * 17) * 0.8 : 0)) * 0.34 * Math.min(1, i / 40); } A.bufs.set('isaret', [b]); } // two short notes
