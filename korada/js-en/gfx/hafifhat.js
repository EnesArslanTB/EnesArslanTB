// The way of the picture on phones: everything is drawn into one picture, then glow, exposure and film curve straight onto the screen. Same face to the outside as Pipeline in pipeline.js.
// Nothing reads the depth again and nothing is mixed with the picture before: a phone draws in small tiles, every return to a finished picture costs it dearly.
import * as THREE from 'three';
import { U } from './gfx.js';
import { HEAD } from './glsl.js';
import { clamp } from '../core/util.js';

const FIN_VS = `uniform sampler2D e; out vec2 vUv; flat out float vE; void main(){ vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2); vUv=p; vE=texelFetch(e,ivec2(0),0).r; gl_Position=vec4(p*2.-1.,0.,1.); }`;
// The film curve (AgX) as a small block of colours that is looked up, 32 steps each way: the same formulas as in pipeline.js, once for every colour instead of once for every point of the picture. Its sides are the square root of c/(1+c).
export function film(n = 32) {
  const d = new Uint8Array(n * n * n * 4), M = [[0.842479062253094, 0.0784335999999992, 0.0792237451477643], [0.0423282422610123, 0.878468636469772, 0.0791661274605434], [0.0423756549057051, 0.0784336, 0.879142973793104]], E = [[1.19687900512017, -0.0980208811401368, -0.0990297440797205], [-0.0528968517574562, 1.15190312990417, -0.0989611768448433], [-0.0529716355144438, -0.0980434501171241, 1.15107367264116]];
  const V = Array.from({ length: n }, (_, i) => { const x = Math.min(0.9999, (i / (n - 1)) ** 2); return x / (1 - x); }), dot = (r, a) => r[0] * a[0] + r[1] * a[1] + r[2] * a[2]; let k = 0;
  for (const b of V) for (const g of V) for (const r of V) {
    const c = [r, g, b]; let a = M.map((m) => { const v = (clamp(Math.log2(Math.max(dot(m, c), 1e-10)), -12.47393, 4.026069) + 12.47393) / 16.5, x = v * v, y = x * x; return 15.5 * y * x - 40.14 * y * v + 31.96 * y - 6.868 * x * v + 0.4298 * x + 0.1191 * v - 0.00232; });
    const l = dot([0.2126, 0.7152, 0.0722], a); a = a.map((v) => l + (Math.max(v, 0) ** 1.13 - l) * 1.16); a = E.map((m) => clamp(dot(m, a))); let t = clamp(l / 0.4); t = 1 - t * t * (3 - 2 * t); a[0] *= 1 - 0.03 * t; a[1] += 0.003 * t; a[2] += (0.02 * a[2] + 0.008) * t; for (let i = 0; i < 3; i++) d[k++] = Math.round(255 * clamp(a[i])); d[k++] = 255; /* power 2.2 and back to the screen's own curve cancel each other, near enough */
  }
  const T = new THREE.WebGL3DRenderTarget(1, 1, 1).texture.constructor, t = new T(d, n, n, n); t.format = THREE.RGBAFormat; t.type = THREE.UnsignedByteType; t.minFilter = t.magFilter = THREE.LinearFilter; t.wrapS = t.wrapT = t.wrapR = THREE.ClampToEdgeWrapping; t.unpackAlignment = 1; t.needsUpdate = true; return t;
}
const FIN_FS = `in vec2 vUv; flat in float vE; layout(location=0) out vec4 o; uniform sampler2D t,b; uniform highp sampler3D f; uniform float uTime,uHurt,uCold,uUnder,uFade,uSat,uExpo,uBlur,uDark,uDim,uSharp,uGam; uniform vec3 uTint; uniform vec2 uPx;
vec3 T(vec2 u){ vec3 c=texture(t,u).rgb*vE; return c/(1.+c); } float Q(vec3 c){ float l=dot(c,vec3(.25,.6,.15))*vE; return sqrt(l/(1.+l)); }
void main(){ vec2 u=vUv; if(uUnder>.01)u+=vec2(sin(u.y*22.+uTime*2.1),cos(u.x*19.+uTime*1.7))*.0028*uUnder; vec2 q=u-.5,h=.5*uPx; vec3 c=texture(t,u).rgb; float r2=dot(q,q),m=Q(c),l1=Q(texture(t,u+vec2(-h.x,h.y)).rgb),l2=Q(texture(t,u+h).rgb),l3=Q(texture(t,u-h).rgb),l4=Q(texture(t,u+vec2(h.x,-h.y)).rgb),lo=min(m,min(min(l1,l2),min(l3,l4))),hi=max(m,max(max(l1,l2),max(l3,l4)));
 if(hi-lo<max(.035,hi*.11)){ float a=(l1+l2+l3+l4)*.25,y=m*m+1e-6,z=min(y+clamp((y-a*a)*uSharp,-.05,.05),.996); c*=vE*max(z*(1.-y)/(y*(1.-z)),.3); } /* fine detail is made crisp */
 else { vec2 d=vec2((l3+l4)-(l1+l2),(l1+l3)-(l2+l4)); d=clamp(d/(min(abs(d.x),abs(d.y))+max((l1+l2+l3+l4)*.03125,.0078)),-8.,8.)*uPx; vec3 a=.5*(T(u-d*.1667)+T(u+d*.1667)),b2=a*.5+.25*(T(u-d*.5)+T(u+d*.5)); float y=sqrt(dot(b2,vec3(.25,.6,.15))); c=min(y<lo||y>hi?a:b2,.996); c=c/(1.-c); } /* steps along an edge are smoothed along it */
 if(uBlur>.01){ vec3 s=c; for(int i=0;i<6;i++){ float a=float(i)*2.4,k=sqrt(float(i)+.5)*3.6*uBlur; s+=texture(t,u+vec2(cos(a),sin(a))*k*uPx).rgb*vE; } c=mix(c,s/7.,sat(uBlur)); }
 c=c*(1.-.05*uUnder)+texture(b,u).rgb*(vE*(.032+.05*uUnder)); /* only a little glow: more of it lay like a veil over everything dark */ c*=uTint*(uExpo*(1.-r2*.55)); if(uDark>.01){ float L=dot(c,vec3(.25,.6,.15)); c=mix(c,vec3(.50,.72,1.10)*L,uDark*.62*exp(-L*5.)); } if(uUnder>.01)c=mix(c,c*vec3(.52,.86,.90),uUnder);
 vec3 a=textureLod(f,sqrt(c/(1.+c))*.96875+.015625,0.).rgb; if(abs(uSat-1.)>.004)a=mix(vec3(dot(a,vec3(.2126,.7152,.0722))),a,uSat);
 if(uHurt>.005)a=mix(a,vec3(.26,.015,.01)*(.4+dot(a,vec3(.2126,.7152,.0722))),smoothstep(.12,.62,r2*1.9+.09*vnoise(u*9.+uTime*.2))*uHurt*.85); if(uCold>.005)a=mix(a,vec3(.80,.90,.96),smoothstep(.16,.75,r2*1.8+.3*fbm(u*13.)-.07)*uCold*.5);
 if(uDim>.005){ a=mix(a,vec3(dot(a,vec3(.3,.6,.1)))*vec3(.98,1.,1.),uDim*.38); a=mix(a,a*mix(.50,.27,smoothstep(.08,.52,abs(vUv.x-.5)))*(1.-.25*smoothstep(.55,.0,vUv.y))+vec3(.012,.017,.017),uDim); } if(abs(uGam-1.)>.004)a=pow(max(a,0.),vec3(uGam)); a+=(ign(gl_FragCoord.xy)-.5)*.006; o=vec4(a*(1.-uFade),1.); }`;
export class PhonePipeline {
  constructor(gfx, q) {
    const V = (v) => ({ value: v }), px = () => V(new THREE.Vector2()); this.g = gfx; this.q = q; this.frame = 0; this.scale = q.scale; this.w = this.h = this.W = this.H = this.full = this.fullH = 0; this.first = true; this.exp = [0, 1].map(() => gfx.rt(1, 1)); this.uw = V(new THREE.Vector4()); this.bloom = [];
    this.fx = { uHurt: V(0), uCold: V(0), uUnder: V(0), uFade: V(0), uSat: V(1), uTint: V(new THREE.Vector3(1, 1, 1)), uExpo: V(1), uBlur: V(0), uAds: V(0), uDark: V(0), uDim: V(0), uGam: V(1) };
    this.pDown = gfx.pass(`uniform sampler2D t; uniform vec2 uPx; uniform float uK; vec3 S(vec2 d){ vec3 c=min(textureLod(t,vUv+d*uPx,0.).rgb,vec3(400.)); return uK>.5?c/(1.+max(c.r,max(c.g,c.b))*.12):c; } void main(){ o=vec4((S(vec2(-1.,-1.))+S(vec2(1.,-1.))+S(vec2(-1.,1.))+S(vec2(1.,1.)))*.25,1.); }`, { t: V(null), uPx: px(), uK: V(0) });
    this.pUp = gfx.pass(`uniform sampler2D t; uniform vec2 uPx; void main(){ o=vec4((textureLod(t,vUv+vec2(-.8,-.8)*uPx,0.).rgb+textureLod(t,vUv+vec2(.8,-.8)*uPx,0.).rgb+textureLod(t,vUv+vec2(-.8,.8)*uPx,0.).rgb+textureLod(t,vUv+vec2(.8,.8)*uPx,0.).rgb)*.18,1.); }`, { t: V(null), uPx: px() }, { blending: THREE.AdditiveBlending });
    this.pExp = gfx.pass(`uniform sampler2D t,p; uniform float dt,uRst,uKey,uLo,uHi; void main(){ float s=0.,w=0.; for(int y=0;y<8;y++)for(int x=0;x<8;x++){ vec2 u=(vec2(x,y)+.5)/8.; float k=1.-.6*length(u-vec2(.5,.45)); vec3 c=textureLod(t,u,0.).rgb; s+=log2(max(dot(c,vec3(.25,.6,.15)),1e-4))*k; w+=k; } float e=clamp(uKey/exp2(s/w),uLo,uHi); float q=textureLod(p,vec2(.5),0.).r; float r=e<q?2.6:1.1; o=vec4(uRst>.5?e:q*exp2((log2(e)-log2(q))*(1.-exp(-dt*r))),0.,0.,1.); }`, { t: V(null), p: V(null), dt: V(0.016), uRst: V(1), uKey: V(0.16), uLo: V(0.05), uHi: V(9) });
    this.pFin = gfx.warm([new THREE.RawShaderMaterial({ glslVersion: THREE.GLSL3, vertexShader: HEAD + FIN_VS, fragmentShader: HEAD + FIN_FS, uniforms: { t: V(null), b: V(null), e: V(null), f: V(film()), uTime: U.uTime, uNz: U.uNz, uPx: px(), uSharp: V(1.2), ...this.fx }, depthTest: false, depthWrite: false, blending: THREE.NoBlending })]);
    this.small = this.probe(); // eleven bits for a colour are enough and half of the memory to move, if the phone can draw into that
  }
  probe() { const g = this.g, gl = g.gl, r = g.r; if (!g.ext.float) return null; const o = { type: 35899, format: 1022 }, t = g.rt(4, 4, o); let ok = false; try { r.setRenderTarget(t); r.clear(true, false, false); ok = gl.checkFramebufferStatus(gl.FRAMEBUFFER) === gl.FRAMEBUFFER_COMPLETE; } catch { ok = false; } r.setRenderTarget(null); t.dispose(); while (gl.getError()) { /* a refusal is no fault */ } return ok ? o : null; }
  look() { // how bright the last picture is as a whole, between 0 and 1. Nothing at all: this phone cannot draw into what it was given
    const g = this.g, n = 16, t = g.rt(n, n, { type: THREE.UnsignedByteType }), b = new Uint8Array(n * n * 4), f = this.fx.uFade, k = f.value; f.value = 0; g.draw(this.pFin, t); f.value = k; g.r.readRenderTargetPixels(t, 0, 0, n, n, b); g.r.setRenderTarget(null); t.dispose(); let s = 0; for (let i = 0; i < b.length; i += 4) s += b[i] + b[i + 1] + b[i + 2]; return s / (n * n * 765);
  }
  mk(w, h, o = {}) { return this.g.rt(Math.max(1, w), Math.max(1, h), { ...(this.small || {}), ...o }); }
  resize(w, h) { const d = Math.min(4, globalThis.devicePixelRatio || 1); w = Math.round(w * d); h = Math.round(h * d); this.real = w; const k = Math.min(1, Math.sqrt(this.q.maxPix / (w * h))); this.full = Math.round(w * k); this.fullH = Math.round(h * k); this.g.r.setPixelRatio(1); this.setScale(this.scale, true); this.first = true; }
  setScale(s, force) { // the picture on the page has exactly the points that are drawn; the system enlarges it
    s = clamp(s, 0.4, 1); const w = Math.max(2, Math.round(this.full * s)), h = Math.max(2, Math.round(this.fullH * s)); if (!force && w === this.w) return; this.scale = s; this.w = this.W = w; this.h = this.H = h; this.g.r.setSize(w, h, false); U.uMip.value = 0.8; this.pFin.uniforms.uSharp.value = 0.9 + 0.9 * clamp(1.6 - (1.6 * w) / this.real); this.pFin.uniforms.uPx.value.set(1 / w, 1 / h);
    this.A?.dispose(); this.A = this.mk(w, h, { depth: true }); for (const t of this.bloom) t.dispose(); this.bloom = []; for (let i = 0, a = w >> 2, b = h >> 2; i < 4 && b > 6; i++, a >>= 1, b >>= 1) this.bloom.push(this.mk(a, b));
  }
  jitter(cam) { cam.updateProjectionMatrix(); cam.projectionMatrixInverse.copy(cam.projectionMatrix).invert(); U.uInvVP.value.copy(cam.matrixWorld).multiply(cam.projectionMatrixInverse); const w = this.uw.value, f = U.uFogB.value; f.w = w.w; if (w.w > 0.5) U.uFogCol.value.set(w.x, w.y, w.z); } // below the surface the haze is water
  run(cam, drawOpaque, drawAfter, dt) {
    const g = this.g, r = g.r, gl = g.gl, u = (m, k, v) => { m.uniforms[k].value = v; }; r.setRenderTarget(this.A); r.setClearColor(0, 0); r.clear(true, true, false); drawOpaque(this.A); drawAfter(this.A, this.A); r.setRenderTarget(this.A); gl.invalidateFramebuffer(gl.FRAMEBUFFER, [gl.DEPTH_ATTACHMENT]);
    let src = this.A; this.bloom.forEach((b, i) => { u(this.pDown, 't', src.texture); this.pDown.uniforms.uPx.value.set(1 / src.width, 1 / src.height); u(this.pDown, 'uK', i ? 0 : 1); g.draw(this.pDown, b); src = b; });
    const e = this.pExp; u(e, 't', src.texture); u(e, 'p', this.exp[0].texture); u(e, 'dt', dt); u(e, 'uRst', this.first ? 1 : 0); g.draw(e, this.exp[1]); this.exp.reverse(); for (let i = this.bloom.length - 1; i > 0; i--) { const b = this.bloom[i]; u(this.pUp, 't', b.texture); this.pUp.uniforms.uPx.value.set(1 / b.width, 1 / b.height); g.draw(this.pUp, this.bloom[i - 1]); }
    const f = this.pFin; u(f, 't', this.A.texture); u(f, 'b', this.bloom[0].texture); u(f, 'e', this.exp[0].texture); g.draw(f, null); this.first = false; this.frame++;
  }
}
