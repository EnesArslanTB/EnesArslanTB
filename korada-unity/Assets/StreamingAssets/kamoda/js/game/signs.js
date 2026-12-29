// Talking without words: waving, pointing, clapping, saluting, sitting down, hands up. Our own player is seen from outside meanwhile, and everybody near sees it too.
// One can walk meanwhile. It is over when its time is up or when the player strikes, aims, uses or takes something; who sits gets up by walking, and on a stool or a sofa one may eat and open what is in reach.
import { ITEMS } from './items.js';
import { TAU, clamp, norm, qaxis, qlook, qrot, add, smooth, sub, wrapAngle } from '../core/util.js';

export const SIGNS = [['salla', 'El salla', 2.8], ['goster', 'İleriyi göster', 3], ['alkis', 'Alkışla', 3], ['selam', 'Selam ver', 2.2], ['otur', 'Otur', 0], ['teslim', 'Ellerini kaldır', 0]]; // name, what it is called, seconds (0: until something else is done)
const SEAT = ['kurul', '', 0]; // on a piece of furniture: no sign one picks, it begins with F at a stool or a sofa
const CLIP = { otur: 'sit-ground-idle', kurul: 'sit-ground-idle' }, FAR = 160, STOPS = ['M0', 'M2', 'KeyF', 'KeyE', 'KeyR', 'KeyG', 'KeyT', 'KeyQ'], WALKS = ['KeyW', 'KeyA', 'KeyS', 'KeyD', 'Space', 'KeyC']; // those with a clip of the whole body; metres it is told; keys that end any of them, keys that make one get up
const HANDS = { // in the frame of the body (right is -x, up y, forward z): p where the hand is, f where its fingers point, b where its thumb points; h is where the head is
  salla: (t) => { const s = Math.sin(t * 9.5), c = Math.cos(s * 0.45), e = Math.sin(s * 0.45); return { hand_r: { p: [-0.44 + 0.12 * s, 1.82, 0.16], f: [e, c, 0.1], b: [c, -e, 0], pole: [-1, -0.35, 0], fist: false } }; },
  goster: (t, y, p) => { const d = [Math.sin(y) * Math.cos(p), Math.sin(p), Math.cos(y) * Math.cos(p)]; return { hand_r: { p: [-0.17 + d[0] * 0.62, 1.42 + d[1] * 0.62, 0.02 + d[2] * 0.62], f: d, b: [0.6, 0.8, 0], pole: [-0.6, -1, 0], fist: 1, point: true } }; },
  alkis: (t) => { const g = 0.035 + 0.1 * Math.abs(Math.sin(t * 10.5)); return { hand_r: { p: [-g, 1.31, 0.34], f: [0.1, 0.75, 0.65], b: [0, 0.65, -0.75], pole: [-1, -0.7, 0], fist: false }, hand_l: { p: [g, 1.31, 0.34], f: [-0.1, 0.75, 0.65], b: [0, 0.65, -0.75], pole: [1, -0.7, 0], fist: false } }; },
  selam: (t, y, p, h) => ({ hand_r: { p: [h[0] - 0.15, h[1] + 0.09, h[2] + 0.13], f: [0.9, 0.36, 0.05], b: [0, 0.25, -1], pole: [-1, -0.2, 0.1], fist: false } }),
  teslim: () => ({ hand_r: { p: [-0.36, 1.82, 0.12], f: [0.12, 1, 0.1], b: [1, 0, 0], pole: [-1, -0.2, 0], fist: false }, hand_l: { p: [0.36, 1.82, 0.12], f: [-0.12, 1, 0.1], b: [-1, 0, 0], pole: [1, -0.2, 0], fist: false } }),
};
const of = (id) => (id === SEAT[0] ? SEAT : SIGNS.find((s) => s[0] === id));

export class Signs {
  constructor(G) { this.G = G; this.say = 0; G.net.others.acts.E = (O, id, ...at) => { if (O) this.seen(O, id, at); }; }
  sit(D, l) { // D: what one sits on, l: its places in its own frame. at: place, turn, and how high it stands
    const G = this.G, P = G.player, p = P.pos, q = qaxis([], 0, 1, 0, D.yaw), yaw = D.id === 'tabure' ? wrapAngle(P.yaw + Math.PI) /* a round one has no front: one goes on looking where one looked */ : D.yaw; let b = null, bd = 99; if (P.sign?.at) { this.stop(); return false; } for (const s of l) { const v = qrot([], q, s), at = [D.x + v[0], D.y + v[1], D.z + v[2], yaw, D.y].map((x) => Math.round(x * 1000) / 1000), d = Math.hypot(at[0] - p[0], at[2] - p[2]); let n = false; for (const O of G.net.others.l.values()) if (O.here && O.sign?.at && Math.hypot(O.sign.at[0] - at[0], O.sign.at[2] - at[2]) < 0.3) n = true; if (!n && d < bd) { b = at; bd = d; } }
    if (!b) { G.ui.toast('Burada boş yer yok', 'no'); G.audio.play('olmaz', null, 0.5); return false; } if (!this.start(SEAT[0], b)) return false; P.sign.D = D; P.sign.l = l; G.audio.play('giy', b, 0.4); return true;
  }
  start(id, at) { const G = this.G, P = G.player, s = of(id); if (!s || P.dead || P.car || P.swim || P.down || P.lad || P.sleepT > 0 || (CLIP[id] && !P.ground)) return false; if (P.sign) this.stop(); P.ads = false; P.sign = { id, t: 0, T: s[2], third: P.third, sel: G.inv.sel, at }; P.third = true; this.say = 5; G.net.others.act(FAR, 'E', id, ...(at || [])); if (id === 'goster') G.net.ping.point(); /* the team sees what is meant */ return true; }
  stop() { const P = this.G.player, S = P.sign; if (!S) return; P.sign = null; P.third = S.third; P.stance = null; this.G.net.others.act(FAR, 'E', ''); }
  seen(O, id, l) { const s = of(id), at = s === SEAT ? (l.length > 4 && l.every(Number.isFinite) && Math.hypot(l[0] - O.pos[0], l[2] - O.pos[2]) < 9 ? l : null) : undefined; if (!s || at === null) O.sign = null; else if (O.sign?.id !== id || s[2] || at?.[0] !== O.sign.at?.[0] || at?.[2] !== O.sign.at?.[2]) O.sign = { id, t: 0, T: s[2], at }; const S = this.G.player.sign; if (at && S?.at && O.pid < this.G.net.pid && Math.hypot(S.at[0] - at[0], S.at[2] - at[2]) < 0.3) { this.stop(); this.sit(S.D, S.l); } } // somebody else has made one. Both on one place at the same moment: whoever came to the island first keeps it
  update(dt) { // our own ends with the next thing the player does
    const G = this.G, P = G.player, S = P.sign, I = G.input; if (!S) return; const t = I.touch, up = CLIP[S.id] && (WALKS.some((k) => I.k[k]) || Math.abs(t.x) + Math.abs(t.y) > 0.15 || t.jump), eats = !!S.D && ['yemek', 'saglik'].includes(ITEMS[G.inv.hand?.id]?.cat); if (up || (S.D ? !G.deploy.list.has(S.D) || (!eats && (t.fire || I.hit.has('M0'))) || I.hit.has('M2') : t.fire || G.inv.sel !== S.sel || STOPS.some((k) => I.hit.has(k)))) { this.stop(); return; } if (!S.T && (this.say -= dt) < 0) { this.say = 5; G.net.others.act(FAR, 'E', S.id, ...(S.at || [])); } // for those who have only just come
  }
}
export function signing(P, dt) { // once per frame for every player: the sign that is being made, if any
  const S = P.sign; if (!S) return null; S.t += dt; const up = CLIP[S.id] && (P.speed > 0.8 || !P.ground || P.crouch > 0.5); if (!((S.T && S.t > S.T) || P.dead || P.car || P.swim || P.lad || P.sleepT > 0 || (S.t > 0.7 && (up || P.ads)))) return S; if (P.far) P.sign = null; else P.G.signs.stop(); return null;
}
export const signClip = (S) => CLIP[S.id];
export function perch(at, q, low) { // sitting upright, the feet on the floor in front, the hands on the thighs. at: from the frame of the body into the world, q: its turn, low: the floor, seen from the hips
  const br = Math.sin(performance.now() / 900) * 0.004, foot = (s) => ({ p: at([s * 0.13, low + 0.1, 0.43 + s * 0.03]), flat: 0, pole: [s * 0.25, 1, 0.6] }), hand = (s) => ({ p: at([s * 0.15, 0.2 + br, 0.27]), q: qlook([], qrot([], q, norm([-s * 0.25, -0.25, 1])), qrot([], q, norm([-s, 0.1, 0]))), w: 1, pole: [s, -0.6, -0.4], fist: 0.2 }); return { hand_r: hand(-1), hand_l: hand(1), foot_r: foot(-1), foot_l: foot(1) };
}
function seated(a, S, P) {
  const [x, y, z, yaw, low] = S.at, q = qaxis([], 0, 1, 0, yaw); a.pos[0] = x; a.pos[1] = y; a.pos[2] = z; a.yaw = yaw; a.pitch = 0; a.lookYaw = clamp(wrapAngle(P.yaw + Math.PI - yaw), -1.2, 1.2); a.reach = perch((v) => add([x, y, z], qrot([], q, v)), q, low - y);
}
export function pose(a, S, P) { // the hands go there and come back
  if (S.at) { seated(a, S, P); return; } const f = HANDS[S.id]; if (!f) return; const w = smooth(0, 0.3, S.t) * (S.T ? 1 - smooth(S.T - 0.35, S.T, S.t) : 1), q = qaxis([], 0, 1, 0, a.yaw), h = f(S.t, a.lookYaw, clamp(P.pitch, -0.9, 0.9), qrot([], qaxis([], 0, 1, 0, -a.yaw), sub(a.headAt(), a.pos))); for (const k in h) { const o = h[k]; o.p = add(a.pos, qrot([], q, o.p)); o.q = qlook([], qrot([], q, norm(o.f)), qrot([], q, norm(o.b))); o.w = w; } a.reach = h;
  if (S.id === 'alkis') { const n = Math.floor((S.t * 10.5) / (TAU / 2)); if (n !== S.n) { S.n = n; if (n > 0) { clap(P.G.audio); P.G.audio.play('alkis', [a.pos[0], a.pos[1] + 1.3, a.pos[2]], 0.55, 0.92 + Math.random() * 0.2); } } }
}
function clap(A) { const c = A.ctx; if (!c || A.bufs.has('alkis')) return; const sr = 22050, n = Math.floor(0.12 * sr), b = c.createBuffer(1, n, sr), d = b.getChannelData(0); let a = 0, e = 0; for (let i = 0; i < n; i++) { const t = i / sr, w = Math.random() * 2 - 1; a += (w - a) * 0.55; e += (a - e) * 0.12; d[i] = (a - e) * (Math.exp(-t * 60) + 0.5 * Math.exp(-Math.abs(t - 0.011) * 300)) * Math.min(1, i / 12) * 0.8; } A.bufs.set('alkis', [b]); }
