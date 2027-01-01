// Shadow atlas: three sun cascades and one straight-down map that tells how much sky each point can see.
import * as THREE from 'three';
import { U } from './gfx.js';
import { LITE } from '../core/settings.js';

const TOP = 256; // points of the map from above on phones: half a metre each, so that it is soft by itself

export class Shadows {
  constructor(gfx, q) {
    this.g = gfx; this.q = q; const s = this.size = q.atlas; const d = new THREE.DepthTexture(s, s, LITE ? 1012 : THREE.UnsignedIntType); /* 1012: sixteen bits */ d.compareFunction = THREE.LessEqualCompare; d.minFilter = d.magFilter = THREE.LinearFilter; this.rt = new THREE.WebGLRenderTarget(s, s, { format: THREE.RedFormat, type: THREE.UnsignedByteType, depthTexture: d, depthBuffer: true, minFilter: THREE.NearestFilter, magFilter: THREE.NearestFilter }); U.uShTex.value = d;
    this.cams = [0, 1, 2, 3].map(() => { const c = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 500); c.matrixAutoUpdate = false; return c; }); this.scenes = [0, 1, 2, 3].map(() => { const c = new THREE.Scene(); c.matrixWorldAutoUpdate = false; return c; }); this.radius = [11, 34, 120, 60]; this.center = this.cams.map(() => new THREE.Vector3(1e9, 0, 0)); this.frame = 0; this.dirtyTop = true; this.skip = 0;
    const o = s / 2; [[0, 0], [o, 0], [0, o], [o, o]].forEach((p, i) => U.uShPar.value[i].set(p[0] / s, p[1] / s, 0.5, 1)); U.uShInf.value.set(q.casc, 1.35 / o, 1, LITE ? 0.8 / TOP : 2.6 / (2 * this.radius[3])); if (LITE) U.uShPar.value[3].z = TOP / s; this.tmp = { v: new THREE.Vector3(), m: new THREE.Matrix4(), b: new THREE.Matrix4().set(0.5, 0, 0, 0.5, 0, 0.5, 0, 0.5, 0, 0, 0.5, 0.5, 0, 0, 0, 1), up: new THREE.Vector3(), f: new THREE.Vector3() };
  }
  plan(cam, force) { // decides which cascades render this frame and places their cameras
    const f = this.frame++, L = U.uSunDir.value, t = this.tmp, list = []; cam.getWorldDirection(t.f); const sunOn = U.uSunCol.value.lengthSq() > 1e-7;
    for (let i = 0; i < 4; i++) {
      if (i < 3 && (i >= this.q.casc || !sunOn)) continue; const every = (LITE ? [2, 4, 5, 30] : [1, 2, 5, 24])[i], due = force || f % every === (i === 3 ? 7 : i % every) || (i === 3 && this.dirtyTop); const R = this.radius[i]; t.v.copy(cam.position); if (i < 3) t.v.addScaledVector(t.f, R * [0.72, 0.78, 0.7][i]); const moved = t.v.distanceToSquared(this.center[i]) > (R * (i === 3 ? 0.3 : 0.12)) ** 2; if (!due && !(moved && i > 0)) continue; if (i === 3) this.dirtyTop = false;
      this.center[i].copy(t.v); const c = this.cams[i], n = LITE && i === 3 ? TOP : this.size / 2, texel = (2 * R) / n, dir = i < 3 ? L : t.up.set(0, 1, 0); const z = [dir.x, dir.y, dir.z], x = i < 3 ? norm3(-dir.z, 0, dir.x) : [1, 0, 0], y = [z[1] * x[2] - z[2] * x[1], z[2] * x[0] - z[0] * x[2], z[0] * x[1] - z[1] * x[0]]; const px = Math.round((t.v.x * x[0] + t.v.y * x[1] + t.v.z * x[2]) / texel) * texel, py = Math.round((t.v.x * y[0] + t.v.y * y[1] + t.v.z * y[2]) / texel) * texel, pz = t.v.x * z[0] + t.v.y * z[1] + t.v.z * z[2], back = i < 3 ? 160 : 70, far = back + (i < 3 ? 160 : 60);
      const ox = x[0] * px + y[0] * py + z[0] * (pz + back), oy = x[1] * px + y[1] * py + z[1] * (pz + back), oz = x[2] * px + y[2] * py + z[2] * (pz + back); c.left = -R; c.right = R; c.top = R; c.bottom = -R; c.near = 0; c.far = far; c.updateProjectionMatrix(); c.matrix.set(x[0], y[0], z[0], ox, x[1], y[1], z[1], oy, x[2], y[2], z[2], oz, 0, 0, 0, 1); c.matrixWorld.copy(c.matrix); c.matrixWorldInverse.copy(c.matrix).invert(); c.userData = { x, y, z, px, py, pz, R };
      U.uShMat.value[i].copy(t.b).multiply(c.projectionMatrix).multiply(c.matrixWorldInverse); U.uShPar.value[i].w = texel; list.push(i);
    }
    U.uShInf.value.x = sunOn ? this.q.casc : 0; return list;
  }
  render(list) { const r = this.g.r, o = this.size / 2; for (const i of list) { const k = LITE && i === 3 ? TOP : o; this.rt.viewport.set((i & 1) * o, (i >> 1) * o, k, k); this.rt.scissor.copy(this.rt.viewport); this.rt.scissorTest = true; r.setRenderTarget(this.rt); r.clear(true, true, false); r.render(this.scenes[i], this.cams[i]); } }
  sees(i, x, y, z, r) { const u = this.cams[i].userData, R = u.R + r; return Math.abs(x * u.x[0] + y * u.x[1] + z * u.x[2] - u.px) < R && Math.abs(x * u.y[0] + y * u.y[1] + z * u.y[2] - u.py) < R && (i < 3 || Math.abs(y - u.pz) < 60); }
}
const norm3 = (x, y, z) => { const l = Math.hypot(x, y, z) || 1; return l < 1e-3 ? [1, 0, 0] : [x / l, y / l, z / l]; };
