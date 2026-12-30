// Builds texture arrays from tile sheets on the GPU. Layout: A = colour (sRGB) + roughness (or coverage), N = normal xy + metal (or height).
// Colour sheets are ordinary pictures. The other sheets are grey planes, [ normal x | normal y ] above [ roughness/2 | metal or height/2 | empty ],
// (a chest has its glow in the third place below). It is done so because WebP keeps only a quarter of the colour detail: this is sharper and much smaller than a coloured normal map.
// When the GPU knows S3TC the layers are block compressed by a fragment shader, otherwise they are kept as RGBA8 at half size.
import * as THREE from 'three';
import { HEAD, FULL_VS } from './glsl.js';

const FS_COPY = `out vec4 o; in vec2 vUv; uniform sampler2D a,b; uniform vec4 rc; uniform int mode; uniform float hs;
float P(vec2 u,vec4 r){return textureLod(b,r.xy+u*r.zw,0.).g;} // one grey plane of the sheet
void main(){ vec4 c=textureLod(a,rc.xy+vUv*rc.zw,0.); vec2 u=rc.xy+vUv*rc.zw,w=rc.xy+clamp(vUv,vec2(hs),vec2(1.-hs))*rc.zw;
 if(mode==0)o=vec4(c.rgb,P(w,vec4(0.,2./3.,.25,1./3.))); else if(mode==6)o=vec4(c.rgb,P(w,vec4(.5,2./3.,.25,1./3.))); else if(mode==2)o=c; else if(mode==5)o=vec4(c.rgb,sat((c.a-.27)/.7));
 else { vec2 n=vec2(P(u,vec4(0.,0.,.5,2./3.)),P(u,vec4(.5,0.,.5,2./3.))); float r=P(w,vec4(0.,2./3.,.25,1./3.)),e=P(w,vec4(.25,2./3.,.25,1./3.)); o=mode==1?vec4(n,e,1.):mode==3?vec4(n,r,e):vec4(n,r,1.); } }`;
const FS_MIP = `out vec4 o; in vec2 vUv; uniform sampler2D a; uniform int srgb; uniform float cover;
vec3 L(vec3 c){return mix(c/12.92,pow((c+.055)/1.055,vec3(2.4)),step(.04045,c));} vec3 S(vec3 c){return mix(c*12.92,1.055*pow(c,vec3(1./2.4))-.055,step(.0031308,c));}
void main(){ ivec2 p=ivec2(gl_FragCoord.xy)*2,m=textureSize(a,0)-1; vec4 s=vec4(0.); vec3 w3=vec3(0.); float w=0.; for(int i=0;i<4;i++){ vec4 c=texelFetch(a,min(p+ivec2(i&1,i>>1),m),0); if(srgb==1){c.rgb=L(c.rgb); float k=cover>0.?c.a+.02:1.; w3+=c.rgb*k; w+=k; s.a+=c.a*.25;} else s+=c*.25; }
 if(srgb==1){s.rgb=S(w3/w); if(cover>0.)s.a=sat((s.a-.5)*cover+.5);} o=s; }`;
const FS_OUT = `out vec4 o; in vec2 vUv; uniform sampler2D a; uniform int srgb; vec3 L(vec3 c){return mix(c/12.92,pow((c+.055)/1.055,vec3(2.4)),step(.04045,c));} void main(){vec4 c=texelFetch(a,ivec2(gl_FragCoord.xy),0); if(srgb==1)c.rgb=L(c.rgb); o=c;}`;
const FS_BC3 = `out uvec4 o; in vec2 vUv; uniform sampler2D a;
uint q565(vec3 c){uvec3 q=uvec3(sat(c)*vec3(31.,63.,31.)+.5);return (q.r<<11)|(q.g<<5)|q.b;} vec3 d565(uint v){return vec3(float(v>>11),float((v>>5)&63u),float(v&31u))/vec3(31.,63.,31.);}
void main(){ ivec2 b=ivec2(gl_FragCoord.xy)*4,m=textureSize(a,0)-1; vec4 t[16]; vec3 av=vec3(0.); float lo=1.,hi=0.; for(int i=0;i<16;i++){t[i]=texelFetch(a,min(b+ivec2(i&3,i>>2),m),0); av+=t[i].rgb; lo=min(lo,t[i].a); hi=max(hi,t[i].a);} av/=16.;
 vec3 c0=vec3(0.),c1=vec3(0.); for(int i=0;i<16;i++){vec3 d=t[i].rgb-av; c0+=d*d; c1+=vec3(d.r*d.g,d.r*d.b,d.g*d.b);} vec3 ax=c0.g>c0.r?(c0.g>c0.b?vec3(c1.r,c0.g,c1.b):vec3(c1.g,c1.b,c0.b)):(c0.r>c0.b?vec3(c0.r,c1.r,c1.g):vec3(c1.g,c1.b,c0.b)); ax+=1e-6;
 for(int i=0;i<3;i++){ax=vec3(dot(vec3(c0.r,c1.r,c1.g),ax),dot(vec3(c1.r,c0.g,c1.b),ax),dot(vec3(c1.g,c1.b,c0.b),ax));ax/=max(max(abs(ax.r),abs(ax.g)),max(abs(ax.b),1e-9));} float al=length(ax); ax=al<1e-4?vec3(.577):ax/al;
 float mn=9.,mx=-9.; for(int i=0;i<16;i++){float d=dot(t[i].rgb-av,ax);mn=min(mn,d);mx=max(mx,d);} float ins=(mx-mn)/24.; mn+=ins; mx-=ins; uint e0=q565(av+ax*mx),e1=q565(av+ax*mn); if(e0<e1){uint x=e0;e0=e1;e1=x;}
 uint ci=0u; if(e0!=e1){vec3 p0=d565(e0),p1=d565(e1),v=p1-p0; float iv=3./dot(v,v); for(int i=0;i<16;i++){int k=int(clamp(dot(t[i].rgb-p0,v)*iv+.5,0.,3.)); uint c=k==0?0u:k==3?1u:k==1?2u:3u; ci|=c<<uint(2*i);}}
 uint a0=uint(hi*255.+.5),a1=uint(lo*255.+.5); uint r=a0|(a1<<8),g=0u; if(a0!=a1){float iv=7./(hi-lo); uint w0=0u,w1=0u; for(int i=0;i<16;i++){int k=int(clamp((hi-t[i].a)*iv+.5,0.,7.)); uint c=k==0?0u:k==7?1u:uint(k+1); int s=3*i; if(s<16){w0|=(c<<uint(s))&65535u; if(s>13)w1|=c>>uint(16-s);} else w1|=c<<uint(s-16);} r|=w0<<16; g=w1;} o=uvec4(r,g,e0|(e1<<16),ci); }`;

export class TextureBuilder {
  constructor(gfx, scale = 1) {
    this.g = gfx; const gl = this.gl = gfx.gl; this.bc = !!(gfx.ext.s3tc && gfx.ext.s3srgb); this.scale = this.bc ? scale : scale * 0.5; this.fb = gl.createFramebuffer(); this.fb2 = gl.createFramebuffer();
    const prog = (fs) => { const p = gl.createProgram(), sh = (t, s) => { const o = gl.createShader(t); gl.shaderSource(o, '#version 300 es\n' + HEAD + s); gl.compileShader(o); gl.attachShader(p, o); return o; }; sh(gl.VERTEX_SHADER, FULL_VS); const f = sh(gl.FRAGMENT_SHADER, fs.replace('out vec4 o;', 'layout(location=0) out vec4 o;').replace('out uvec4 o;', 'layout(location=0) out uvec4 o;')); gl.linkProgram(p); let u = null; return { p, get u() { if (!u) { if (!gl.getProgramParameter(p, gl.LINK_STATUS) && !gl.isContextLost()) throw new Error(gl.getShaderInfoLog(f) || gl.getProgramInfoLog(p)); u = {}; const n = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); for (let i = 0; i < n; i++) { const a = gl.getActiveUniform(p, i); u[a.name] = gl.getUniformLocation(p, a.name); } } return u; } }; }; // linked in the background, asked for its uniforms when it is first used
    this.pCopy = prog(FS_COPY); this.pMip = prog(FS_MIP); this.pOut = prog(FS_OUT); if (this.bc) this.pBc = prog(FS_BC3); this.vao = gl.createVertexArray(); this.chain = {}; this.pbo = gl.createBuffer(); this.bytes = 0;
  }
  array(size, layers, { srgb = false, clamp = false } = {}) {
    const gl = this.gl, s = Math.max(4, Math.round(size * this.scale)), lv = Math.log2(s) + 1 | 0, t = gl.createTexture(); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D_ARRAY, t);
    const f = this.bc ? (srgb ? this.g.ext.s3srgb.COMPRESSED_SRGB_ALPHA_S3TC_DXT5_EXT : this.g.ext.s3tc.COMPRESSED_RGBA_S3TC_DXT5_EXT) : srgb ? gl.SRGB8_ALPHA8 : gl.RGBA8; gl.texStorage3D(gl.TEXTURE_2D_ARRAY, lv, f, s, s, layers);
    gl.texParameteri(gl.TEXTURE_2D_ARRAY, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR); gl.texParameteri(gl.TEXTURE_2D_ARRAY, gl.TEXTURE_MAG_FILTER, gl.LINEAR); const w = clamp ? gl.CLAMP_TO_EDGE : gl.REPEAT; gl.texParameteri(gl.TEXTURE_2D_ARRAY, gl.TEXTURE_WRAP_S, w); gl.texParameteri(gl.TEXTURE_2D_ARRAY, gl.TEXTURE_WRAP_T, w); if (this.g.aniso > 1) gl.texParameterf(gl.TEXTURE_2D_ARRAY, this.g.ext.aniso.TEXTURE_MAX_ANISOTROPY_EXT, clamp ? 2 : this.g.aniso);
    this.bytes += s * s * layers * (this.bc ? 1 : 4) * 1.33; const tex = new THREE.DataArrayTexture(null, s, s, layers); tex.generateMipmaps = false; const pr = this.g.r.properties.get(tex); pr.__webglTexture = t; pr.__webglInit = true; tex.userData = { gl: t, fmt: f, size: s, lv, srgb }; return tex;
  }
  image(img) { const gl = this.gl, t = gl.createTexture(); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, t); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); gl.pixelStorei(gl.UNPACK_COLORSPACE_CONVERSION_WEBGL, gl.NONE); gl.pixelStorei(gl.UNPACK_ALIGNMENT, 4); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, img); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE); return { t, w: img.width, h: img.height }; }
  levels(s) { // scratch chain of RGBA8 textures s, s/2 ... 1 and one RGBA32UI target per level for blocks
    if (this.chain[s]) return this.chain[s]; const gl = this.gl, l = []; const mk = (f, w) => { const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t); gl.texStorage2D(gl.TEXTURE_2D, 1, f, w, w); for (const p of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, p, gl.NEAREST); return t; };
    for (let w = s; w >= 1; w >>= 1) l.push({ w, t: mk(gl.RGBA8, w), b: this.bc ? mk(gl.RGBA32UI, Math.max(1, w >> 2)) : null }); return (this.chain[s] = l);
  }
  // writes one sheet tile into a layer. a = colour sheet, b = plane sheet, rect = the tile as [x, y, w, h] in parts of the sheet
  // mode: 0 colour + rough, 1 normal + metal, 2 colour + alpha, 3 normal + rough + height, 4 normal + rough, 5 colour + alpha stored with a floor of a quarter, 6 colour + glow
  tile(tex, layer, a, b, rect, mode, cover = 0) {
    const gl = this.gl, d = tex.userData, L = this.levels(d.size), at = (t) => { gl.bindFramebuffer(gl.FRAMEBUFFER, this.fb); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0); }; gl.bindVertexArray(this.vao); gl.disable(gl.BLEND); gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE); gl.disable(gl.SCISSOR_TEST); gl.colorMask(true, true, true, true);
    const use = (p) => { gl.useProgram(p.p); return p.u; }, bind = (n, t, loc) => { gl.activeTexture(gl.TEXTURE0 + n); gl.bindTexture(gl.TEXTURE_2D, t); if (loc) gl.uniform1i(loc, n); }; const go = (w) => { gl.viewport(0, 0, w, w); gl.drawArrays(gl.TRIANGLES, 0, 3); }; bind(1, null); bind(0, null);
    at(L[0].t); let u = use(this.pCopy); bind(0, a.t, u.a); bind(1, b.t, u.b); gl.uniform4f(u.rc, ...rect); gl.uniform1f(u.hs, 0.5 / (rect[2] * b.w * 0.25)); gl.uniform1i(u.mode, mode); go(d.size);
    bind(1, null); u = use(this.pMip); gl.uniform1i(u.srgb, d.srgb ? 1 : 0); gl.uniform1f(u.cover, cover); for (let i = 1; i < L.length; i++) { at(L[i].t); bind(0, L[i - 1].t, u.a); go(L[i].w); }
    if (this.bc) {
      u = use(this.pBc); for (const l of L) { at(l.b); bind(0, l.t, u.a); go(Math.max(1, l.w >> 2)); } let o = 0; gl.bindBuffer(gl.PIXEL_PACK_BUFFER, this.pbo); if (!this.pboSize || this.pboSize < d.size * d.size * 1.4 + 512) { this.pboSize = d.size * d.size * 1.4 + 512 | 0; gl.bufferData(gl.PIXEL_PACK_BUFFER, this.pboSize, gl.STREAM_COPY); }
      for (const l of L) { at(l.b); const n = Math.max(1, l.w >> 2); l.o = o; gl.readPixels(0, 0, n, n, gl.RGBA_INTEGER, gl.UNSIGNED_INT, o); o += n * n * 16; } gl.bindBuffer(gl.PIXEL_PACK_BUFFER, null); gl.bindBuffer(gl.PIXEL_UNPACK_BUFFER, this.pbo); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D_ARRAY, d.gl);
      L.forEach((l, i) => { const n = Math.max(1, l.w >> 2); gl.compressedTexSubImage3D(gl.TEXTURE_2D_ARRAY, i, 0, 0, layer, l.w, l.w, 1, d.fmt, n * n * 16, l.o); }); gl.bindBuffer(gl.PIXEL_UNPACK_BUFFER, null);
    } else { u = use(this.pOut); gl.uniform1i(u.srgb, d.srgb ? 1 : 0); L.forEach((l, i) => { gl.bindFramebuffer(gl.FRAMEBUFFER, this.fb2); gl.framebufferTextureLayer(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, d.gl, i, layer); bind(0, l.t, u.a); go(l.w); }); gl.framebufferTextureLayer(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, null, 0, 0); }
    gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.bindVertexArray(null);
  }
  free(i) { this.gl.deleteTexture(i.t); }
  done() { const gl = this.gl; for (const s in this.chain) for (const l of this.chain[s]) { gl.deleteTexture(l.t); if (l.b) gl.deleteTexture(l.b); } this.chain = {}; gl.deleteBuffer(this.pbo); gl.deleteFramebuffer(this.fb); gl.deleteFramebuffer(this.fb2); this.g.r.resetState(); }
}
export const loadBlob = async (url, onBytes) => { const r = await fetch(url); if (!r.ok) throw new Error(url + ' ' + r.status); const b = await r.blob(); onBytes?.(b.size); return b; };
export const decodeImage = (b) => createImageBitmap(b, { premultiplyAlpha: 'none', colorSpaceConversion: 'none' });
