// The figure on the inventory screen: the castaway as they look right now, drawn straight onto the picture of the game where the page leaves room for it.
import * as THREE from 'three';
import { U } from './gfx.js';
import { makeMat, LOOK } from './materials.js';
import { itemGeo, hasModel } from '../game/models.js';
import { ITEMS } from '../game/items.js';
import { SHOWN } from '../game/player.js';
import { studio } from './icons.js';
import { qrot } from '../core/util.js';

const REST = { lamp: [[0, 1, 0.1], [0.1, -0.1, 1], [-0.27, 1.06, 0.3]], gun: [[0.1, 0.55, 0.8], [0.3, -0.8, 0.5], [-0.2, 1.02, 0.26]] }; // held low here, so that they do not hide the face: up, forward, place of the grip

export class Mirror {
  constructor(G, el) {
    this.G = G; this.el = el; const g = G.gfx; this.scene = new THREE.Scene(); this.scene.matrixWorldAutoUpdate = false; this.cam = new THREE.PerspectiveCamera(25, 0.7, 0.1, 30); this.turn = 0; this.wait = 0; this.look = 0; this.at = [0, 0, 0, 0]; this.rt = null;
    const a = this.a = G.chars.spawn('hero'); G.chars.actors.delete(a); for (const [m, s] of a.meshes) s.remove(m); this.scene.add(a.main); a.main.visible = true; a.pos = [0, 600, 0]; a.play('idle', { loop: true }); this.mat = makeMat({ a: G.tex.p.a, n: G.tex.p.n, ...LOOK.one }); this.item = new THREE.Mesh(itemGeo('odun'), this.mat); this.item.frustumCulled = false; this.item.matrixAutoUpdate = false; this.item.visible = false; this.scene.add(this.item);
    this.fin = g.pass(`uniform sampler2D t; uniform vec2 p; uniform float uIn; void main(){ vec4 c=vec4(0.); for(int y=0;y<2;y++)for(int x=0;x<2;x++){ vec4 s=texture(t,vUv+(vec2(x,y)-.5)*p); float a=s.a>0.||dot(s.rgb,vec3(1.))>0.?1.:0.; c+=vec4(min(s.rgb,vec3(20.))*a,a); } c/=4.; vec3 k=c.a>0.?c.rgb/c.a:vec3(0.); k*=.56; k=k*(2.51*k+.03)/(k*(2.43*k+.59)+.14); k=pow(k,vec3(1./2.2)); vec2 e=(vUv-vec2(.5,.052))/vec2(.40,.034); float sh=.62*exp(-dot(e,e)*1.6)*(1.-c.a); o=vec4(k*c.a,c.a+sh)*uIn; }`, { t: { value: null }, p: { value: new THREE.Vector2() }, uIn: { value: 0 } }, { blending: THREE.CustomBlending, extra: { blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor, blendEquation: THREE.AddEquation } });
  }
  place() { // the rectangle of the page element in pixels of the canvas, measured from the lower left
    const b = this.el.getBoundingClientRect(), W = this.G.pipe.W, H = this.G.pipe.H, k = W / innerWidth, q = H / innerHeight; this.at = [Math.round(b.left * k), Math.round((innerHeight - b.bottom) * q), Math.max(2, Math.round(b.width * k)), Math.max(2, Math.round(b.height * q))];
    const [, , w, h] = this.at, s = h > 700 ? 1.4 : 2, rw = Math.round(w * s), rh = Math.round(h * s); if (!this.rt || this.rt.width !== rw || this.rt.height !== rh) { this.rt?.dispose(); this.rt = this.G.gfx.rt(rw, rh, { depth: true }); this.fin.uniforms.t.value = this.rt.texture; this.fin.uniforms.p.value.set(1 / rw, 1 / rh); this.wait = 0; } this.cam.aspect = w / h; this.cam.updateProjectionMatrix();
  }
  update(dt) {
    const G = this.G, g = G.gfx, r = g.r; if ((this.look -= dt) <= 0) { this.look = 0.25; this.place(); } const [x, y, w, h] = this.at; if (w < 8 || h < 8) return; this.acc = (this.acc || 0) + dt; if ((this.wait -= dt) <= 0) { this.wait = 0.03; this.shoot(); }
    this.fin.uniforms.uIn.value = G.ui.dimV; r.setRenderTarget(null); r.setViewport(x, y, w, h); g.draw(this.fin, null); r.setViewport(0, 0, G.pipe.W, G.pipe.H);
  }
  shoot() {
    const G = this.G, a = this.a, r = G.gfx.r, st = G.inv.hand, it = st && ITEMS[st.id], c = this.cam; G.chars.wear?.(a, G.inv); a.arms(it?.held === 'bow' || (it?.held === 'gun' && !it.small) ? it : null, { up: 0 }, Math.min(this.acc, 0.1)); const rest = st?.id === 'fener' ? REST.lamp : it?.small ? REST.gun : null;
    a.yaw = 0.35 + this.turn; a.reach = rest || SHOWN[it?.held] || st?.id === 'mesale' ? G.player.porter(a, rest ? { rest } : it, 1) : null; a.advance(this.acc); this.acc = 0; a.solve(); const id = st && hasModel(st.id) && it.held && it.held !== 'place' ? st.id : null; if (id !== this.id) { this.id = id; this.item.visible = !!id; if (id) this.item.geometry = itemGeo(id); } if (id) { const q = [0, 0, 0, 1], p = a.gripAt(it.held === 'bow' ? 'l' : 'r', q); if (it.thrust) { const f = qrot([], q, [0, 1, 0]); for (let i = 0; i < 3; i++) p[i] -= f[i] * 0.33; } /* the spear stands on the ground */ this.mat.uniforms.uObjA.value.set(p[0], p[1], p[2], 1); this.mat.uniforms.uObjQ.value.set(...q); }
    G.chars.tex.needsUpdate = true; const hi = it?.thrust ? 1.1 : 0.98, d = hi / Math.tan((25 * Math.PI) / 360); c.position.set(0, 599.9 + hi, d); c.rotation.set(0, 0, 0); c.updateMatrixWorld(); const back = studio(); U.uCam.value.copy(c.position); r.setRenderTarget(this.rt); r.setClearColor(0, 0); r.clear(true, true, false); r.render(this.scene, c); back();
  }
}
