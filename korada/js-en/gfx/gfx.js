// Renderer set-up, fullscreen passes and the uniform objects every world material shares.
import * as THREE from 'three';
import { HEAD, FULL_VS } from './glsl.js';
import { LITE } from '../core/settings.js';

export const U = LITE ? { uNz: { value: null } } : {}; // name -> {value}; the same objects go into every material
export const early = []; // functions that return materials whose programs can be built before any file has arrived
export const uni = (o) => { for (const k in o) U[k] = { value: o[k] }; };
export class Gfx {
  constructor(canvas) {
    const r = this.r = new THREE.WebGLRenderer({ canvas, antialias: false, alpha: false, depth: false, stencil: false, powerPreference: 'high-performance', preserveDrawingBuffer: false });
    this.gl = r.getContext(); r.autoClear = false; r.toneMapping = THREE.NoToneMapping; r.outputColorSpace = THREE.LinearSRGBColorSpace; r.info.autoReset = false; r.sortObjects = true;
    const gl = this.gl, ext = (n) => gl.getExtension(n);
    this.ext = { float: ext('EXT_color_buffer_float'), half: ext('EXT_color_buffer_half_float'), linear: ext('OES_texture_float_linear'), s3tc: ext('WEBGL_compressed_texture_s3tc'), s3srgb: ext('WEBGL_compressed_texture_s3tc_srgb'), aniso: ext('EXT_texture_filter_anisotropic') };
    this.aniso = this.ext.aniso ? Math.min(LITE ? 2 : 8, gl.getParameter(this.ext.aniso.MAX_TEXTURE_MAX_ANISOTROPY_EXT)) : 1; this.hdr = THREE.HalfFloatType;
    const dbg = ext('WEBGL_debug_renderer_info'); this.gpu = dbg ? String(gl.getParameter(dbg.UNMASKED_RENDERER_WEBGL)) : ''; this.soft = /swiftshader|llvmpipe|software|basic render/i.test(this.gpu);
    this.cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1); this.tri = new THREE.BufferGeometry(); this.tri.setAttribute('position', new THREE.BufferAttribute(new Float32Array(9), 3)); this.tri.setDrawRange(0, 3);
    this.mesh = new THREE.Mesh(this.tri); this.mesh.frustumCulled = false; this.fsScene = new THREE.Scene(); this.fsScene.add(this.mesh); this.fsScene.matrixWorldAutoUpdate = false;
  }
  rt(w, h, o = {}) { return new THREE.WebGLRenderTarget(w, h, { type: o.type ?? this.hdr, format: o.format ?? THREE.RGBAFormat, minFilter: o.min ?? THREE.LinearFilter, magFilter: o.mag ?? THREE.LinearFilter, wrapS: o.wrap ?? THREE.ClampToEdgeWrapping, wrapT: o.wrap ?? THREE.ClampToEdgeWrapping, depthBuffer: !!o.depth, generateMipmaps: !!o.mips, count: o.count ?? 1, depthTexture: o.depthTexture ?? null, colorSpace: THREE.NoColorSpace }); }
  // Starts to build the programs of these materials without waiting for them: the browser works on several at once while the files are on their way.
  // three.js finds a finished program again by its source, as long as one of its materials is alive: that is why they are kept.
  warm(list) { if (!this.wm) { this.ws = new THREE.Scene(); this.wm = new THREE.Mesh(this.tri); this.ws.add(this.wm); this.kept = []; } for (const m of list) if (m) { this.wm.material = m; this.r.compile(this.ws, this.cam); this.kept.push(m); } return list[0]; }
  pass(fs, uniforms = {}, o = {}) { return this.warm([new THREE.RawShaderMaterial(this.source(fs, uniforms, o))]); }
  source(fs, uniforms = {}, o = {}) { return { glslVersion: THREE.GLSL3, vertexShader: HEAD + FULL_VS, fragmentShader: HEAD + 'in vec2 vUv; ' + (o.noOut ? '' : 'layout(location=0) out vec4 o; ') + fs, uniforms: LITE ? { uNz: U.uNz, ...uniforms } : uniforms, defines: o.defines || {}, depthTest: false, depthWrite: false, blending: o.blending ?? THREE.NoBlending, ...(o.blending ? { transparent: true } : {}), ...(o.extra || {}) }; }
  draw(mat, target = null, vp = null) {
    const r = this.r; if (target && vp) { target.scissor.set(...vp); target.scissorTest = true; } this.mesh.material = mat; r.setRenderTarget(target); r.render(this.fsScene, this.cam);
    if (target && vp) { target.scissor.set(0, 0, target.width, target.height); target.scissorTest = false; }
  }
}
