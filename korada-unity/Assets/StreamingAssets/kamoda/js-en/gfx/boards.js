// Words painted on wood: signs, and the names on shops. Only the nearest few are painted at a time, each of them on a layer of its own of one small texture.
import * as THREE from 'three';
import { makeMat, LOOK } from './materials.js';
import { rng } from '../core/util.js';

const W = 512, H = 224, MANY = 12, SEES = 46, PAINT = [226, 220, 204]; // size of one painting, how many there are at once, m from which one is painted, colour
const BW = 1.28, BH = 0.56, OUT = 0.027; // m: the painted part of a board, and how far in front of its middle the paint lies

function face(layer) { // the front and the back of a board
  const p = [], n = [], u = [], l = [], ix = []; for (const s of [1, -1]) { const b = p.length / 3; for (const [a, c] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) { p.push((a * s * BW) / 2, (c * BH) / 2, OUT * s); n.push(0, 0, 127 * s, 0); u.push((a + 1) / 2, (c + 1) / 2); l.push(layer); } ix.push(b, b + 1, b + 2, b, b + 2, b + 3); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(p), 3)); g.setAttribute('normal', new THREE.BufferAttribute(new Int8Array(n), 4, true)); g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(u), 2)); g.setAttribute('layer', new THREE.BufferAttribute(new Uint8Array(l), 1)); g.setAttribute('color', new THREE.BufferAttribute(new Uint8Array(8 * 4), 4, true)); g.setIndex(new THREE.BufferAttribute(new Uint16Array(ix), 1)); g.computeBoundingSphere(); g.computeBoundingBox(); return g;
}
function fit(x, text) { // the largest letters with which it still fits
  const w = W - 40, h = H - 26, parts = text.split('\n').map((t) => t.replace(/(\S{18})(?=\S)/gu, '$1 ').split(' ')); for (let s = 132; ; s -= 6) {
    x.font = `700 ${s}px Jost, sans-serif`; const l = []; for (const p of parts) { let a = ''; for (const q of p) { const t = a ? a + ' ' + q : q; if (a && x.measureText(t).width > w) { l.push(a); a = q; } else a = t; } l.push(a); } if (s <= 30 || (l.length * s * 1.08 <= h && l.every((t) => x.measureText(t).width <= w))) return [s, l];
  }
}
export class Boards {
  constructor(G) { this.G = G; this.l = new Map(); this.slots = Array(MANY).fill(null); this.tex = null; this.t = 0; }
  set(o, text, p, q) { // o: whose board it is, p: its middle, q: which way it faces
    const e = this.l.get(o); if (e && e.text === text && e.p.join() === p.join()) return; this.drop(o); if (!text) return; this.l.set(o, { text, p, q, i: -1, inst: 0, d: 0 }); this.t = 0;
  }
  drop(o) { const e = this.l.get(o); if (!e) return; this.free(e); this.l.delete(o); }
  free(e) { if (e.i < 0) return; this.G.inst.remove(e.inst); this.slots[e.i] = null; e.i = -1; }
  make() {
    const G = this.G; this.data = new Uint8Array(W * H * 4 * MANY); for (let i = 0; i < W * H * MANY; i++) { this.data[i * 4] = PAINT[0]; this.data[i * 4 + 1] = PAINT[1]; this.data[i * 4 + 2] = PAINT[2]; } const t = (this.tex = new THREE.DataArrayTexture(this.data, W, H, MANY)); t.colorSpace = 'srgb'; t.minFilter = THREE.LinearMipmapLinearFilter; t.magFilter = THREE.LinearFilter; t.generateMipmaps = true; t.anisotropy = 4; t.needsUpdate = true;
    const n = new THREE.DataArrayTexture(new Uint8Array(4 * MANY).map((_, i) => [128, 128, 0, 255][i % 4]), 1, 1, MANY); n.needsUpdate = true; /* flat, and no metal */
    this.cv = document.createElement('canvas'); this.cv.width = W; this.cv.height = H; const mat = makeMat({ a: t, n, ...LOOK.paint }); for (let i = 0; i < MANY; i++) G.inst.define('yazi' + i, { lods: [{ geo: face(i), mat, to: SEES + 4 }], order: 12, shadow: 0, top: false, scaleFar: false });
  }
  paint(text, i) {
    const x = this.cv.getContext('2d', { willReadFrequently: true }), [s, l] = fit(x, text); x.clearRect(0, 0, W, H); x.textAlign = 'center'; x.textBaseline = 'middle'; x.fillStyle = '#fff'; l.forEach((t, k) => x.fillText(t, W / 2, H / 2 + (k - (l.length - 1) / 2) * s * 1.02 + s * 0.05, W - 12)); let h = 7; for (const c of text) h = (h * 31 + c.codePointAt(0)) % 65521; const R = rng(h); x.globalCompositeOperation = 'destination-out'; for (let k = 0; k < 420; k++) { x.globalAlpha = 0.25 + R() * 0.75; x.fillRect(R() * W, R() * H, 1 + R() * 5, 1 + R() * 1.6); } x.globalAlpha = 1; x.globalCompositeOperation = 'source-over'; // the weather has been at it
    const im = x.getImageData(0, 0, W, H).data, d = this.data, o = i * W * H * 4; for (let k = 3; k < im.length; k += 4) d[o + k] = im[k]; this.tex.addLayerUpdate(i); this.tex.needsUpdate = true;
  }
  update(dt) { // twice a second: the nearest ones are painted, not more than two at a time
    if ((this.t -= dt) > 0) return; this.t = 0.5; if (!this.l.size) return; if (!this.tex) this.make(); const G = this.G, c = G.cam.position, L = [...this.l.values()]; for (const e of L) e.d = Math.hypot(e.p[0] - c.x, e.p[1] - c.y, e.p[2] - c.z); L.sort((a, b) => a.d - b.d); L.forEach((e, k) => { if (k >= MANY || e.d > SEES) this.free(e); }); let n = 0; for (const e of L.slice(0, MANY)) if (e.i < 0 && e.d < SEES) { const i = this.slots.indexOf(null); if (i < 0) break; if (++n > 2) { this.t = 0.05; break; } this.slots[i] = e; e.i = i; this.paint(e.text, i); e.inst = G.inst.add('yazi' + i, ...e.p, e.q, 1); }
  }
}
