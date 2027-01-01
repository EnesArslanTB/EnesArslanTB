// Creates the shared uniforms once and lists which ones the lit world materials need.
import * as THREE from 'three';
import { U, uni } from './gfx.js';
import { LITE } from '../core/settings.js';
import { noiseMap } from './hafif.js';
export function initUniforms() {
  const v3 = () => new THREE.Vector3(), v4 = () => new THREE.Vector4();
  uni({ uTime: 0, uFrame: 0, uWet: 0, uAshOn: 0, uSnow: 0, uStorm: 0, uMip: 1, uCam: v3(), uSunDir: new THREE.Vector3(0.4, 0.7, 0.5).normalize(), uSunCol: new THREE.Vector3(9, 8.4, 7.4), uWind: new THREE.Vector3(1, 0, 0.35), uFogA: new THREE.Vector4(0.0011, 0.012, 0.03, 0), uFogB: new THREE.Vector4(0.00022, 1, 0, 0), uFogCol: v3(), uLava: v3(),
    uShTex: null, uShMat: [0, 1, 2, 3].map(() => new THREE.Matrix4()), uShPar: [0, 1, 2, 3].map(() => v4()), uShInf: new THREE.Vector4(3, 0.0008, 1, 0.02), uTShadow: null, uCloudSh: null, uEnv: null, uIrr: null, uCloudPar: new THREE.Vector4(6144, 0, 0, 0.85), uNL: 0, uLp: Array.from({ length: 8 }, v4), uLc: Array.from({ length: 8 }, v4), uSpP: v4(), uSpD: v4(), uSpC: v4(), uWN: null, uM1: null, uM2: null, uInvVP: new THREE.Matrix4(), uHm: null, uGm: null, uGmP: new THREE.Vector4(0, 0, 1 / 64, 0) });
  if (LITE) { U.uNz.value = noiseMap(); uni({ uLk: new THREE.Vector4(0, 0, -99, 0) }); }
}
const LIT = ['uTime', 'uFrame', 'uWet', 'uAshOn', 'uSnow', 'uStorm', 'uMip', 'uCam', 'uSunDir', 'uSunCol', 'uWind', 'uFogA', 'uFogB', 'uFogCol', 'uLava', 'uShTex', 'uShMat', 'uShPar', 'uShInf', 'uTShadow', 'uCloudSh', 'uEnv', 'uIrr', 'uCloudPar', 'uNL', 'uLp', 'uLc', 'uSpP', 'uSpD', 'uSpC', 'uWN', 'uM1', 'uM2', 'uHm', ...(LITE ? ['uNz', 'uLk'] : [])];
export const lit = (extra = {}) => Object.assign(Object.fromEntries(LIT.map((k) => [k, U[k]])), extra);
