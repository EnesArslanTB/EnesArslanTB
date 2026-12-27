// The shaving mirror in the tool roll: the castaway as they look right now, drawn into a small picture of its own.
import * as THREE from 'three';
import { U } from './gfx.js';
import { makeMat } from './materials.js';
import { itemGeo, hasModel } from '../game/models.js';
import { ITEMS } from '../game/items.js';
import { studio } from './icons.js';

export class Mirror {
  constructor(G, cv) {
    this.G = G; this.cv = cv; this.w = cv.width; this.h = cv.height; const g = G.gfx, S = 2; this.rt = g.rt(this.w * S, this.h * S, { depth: true }); this.out = g.rt(this.w, this.h, { type: THREE.UnsignedByteType }); this.scene = new THREE.Scene(); this.scene.matrixWorldAutoUpdate = false; this.cam = new THREE.PerspectiveCamera(25, this.w / this.h, 0.1, 30); this.x = cv.getContext('2d'); this.im = this.x.createImageData(this.w, this.h); this.px = new Uint8Array(this.w * this.h * 4); this.turn = 0; this.wait = 0; this.busy = false;
    const a = this.a = G.chars.spawn('hero'); G.chars.actors.delete(a); for (const [m, s] of a.meshes) s.remove(m); this.scene.add(a.main); a.main.visible = true; a.pos = [0, 600, 0]; a.play('idle', { loop: true }); this.mat = makeMat({ a: G.tex.p.a, n: G.tex.p.n, defines: { PROP: 1, TWOSIDE: 1 }, side: THREE.DoubleSide }); this.item = new THREE.Mesh(itemGeo('odun'), this.mat); this.item.frustumCulled = false; this.item.matrixAutoUpdate = false; this.item.visible = false; this.scene.add(this.item);
    this.fin = g.pass(`uniform sampler2D t; uniform vec2 p; void main(){ vec4 c=vec4(0.); for(int y=0;y<2;y++)for(int x=0;x<2;x++){ vec4 s=texture(t,vUv+(vec2(x,y)-.5)*p); float a=s.a>0.||dot(s.rgb,vec3(1.))>0.?1.:0.; c+=vec4(min(s.rgb,vec3(20.))*a,a); } c/=4.; vec3 k=c.a>0.?c.rgb/c.a:vec3(0.); k*=.6; k=k*(2.51*k+.03)/(k*(2.43*k+.59)+.14); k=pow(k,vec3(1./2.2)); o=vec4(k,c.a); }`, { t: { value: this.rt.texture }, p: { value: new THREE.Vector2(1 / (this.w * S), 1 / (this.h * S)) } });
  }
  update(dt) {
    this.wait -= dt; this.acc = (this.acc || 0) + dt; if (this.busy || this.wait > 0) return; this.wait = 0.045; const G = this.G, a = this.a, g = G.gfx, r = g.r, st = G.inv.hand, it = st && ITEMS[st.id], c = this.cam; G.chars.wear?.(a, G.inv); const s = !it ? null : it.held === 'gun' ? (it.small ? 'pistol-idle-aim' : 'rifle-idle') : it.held === 'torch' ? (st.id === 'fener' ? 'idle-lantern' : 'idle-torch') : it.held === 'bow' ? 'rifle-idle' : null; if (s !== this.st) { this.st = s; if (s) a.act(s, { loop: true }); else a.stopAct(); }
    a.yaw = 0.35 + this.turn; a.advance(this.acc); this.acc = 0; a.solve(); const id = st && hasModel(st.id) && it.held && it.held !== 'place' ? st.id : null; if (id !== this.id) { this.id = id; this.item.visible = !!id; if (id) this.item.geometry = itemGeo(id); } if (id) { const q = [0, 0, 0, 1], p = a.gripAt('r', q); this.mat.uniforms.uObjA.value.set(p[0], p[1], p[2], 1); this.mat.uniforms.uObjQ.value.set(...q); }
    G.chars.tex.needsUpdate = true; c.position.set(0, 601.02, 4.75); c.rotation.set(-0.02, 0, 0); c.updateMatrixWorld(); const back = studio(); U.uCam.value.copy(c.position); r.setRenderTarget(this.rt); r.setClearColor(0, 0); r.clear(true, true, false); r.render(this.scene, c); g.draw(this.fin, this.out); back(); r.setRenderTarget(null); this.busy = true;
    const put = () => { const W = this.w * 4, d = this.im.data; for (let y = 0; y < this.h; y++) d.set(this.px.subarray((this.h - 1 - y) * W, (this.h - y) * W), y * W); this.x.putImageData(this.im, 0, 0); this.busy = false; }; if (r.readRenderTargetPixelsAsync) r.readRenderTargetPixelsAsync(this.out, 0, 0, this.w, this.h, this.px).then(put, () => { this.busy = false; }); else { r.readRenderTargetPixels(this.out, 0, 0, this.w, this.h, this.px); put(); }
  }
}
