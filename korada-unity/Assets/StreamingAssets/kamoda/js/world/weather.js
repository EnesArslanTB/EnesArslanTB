// Day, evening and night: moves the sun, moon, clouds and wind, and sets all the light that follows from them.
import { U } from '../gfx/gfx.js';
import { sunDir, transmittance } from '../gfx/sky.js';
import { clamp, damp, lerp, smooth, hash2, TAU } from '../core/util.js';
import { VOLCANO } from './island.js';

export const DAY_START = 5.4, DAY_END = 19.2;
const RATE_DAY = (DAY_END - DAY_START) / (27 * 60), RATE_NIGHT = (24 - DAY_END + DAY_START) / (11 * 60); // hours per second: 27 minutes of light, 11 of dark

export class Weather {
  constructor(sky, water, isl) { this.sky = sky; this.water = water; this.isl = isl; this.day = 0; this.hour = 8.2; this.cover = 0.4; this.wind = 0.45; this.windDir = 0.6; this.clock = 100; this.cl = [0, 0]; this.night = 0; this.breath = 0; } // breath: how restless the volcano is, 0..1
  get time() { return this.day * 24 + this.hour; }
  get isNight() { return this.hour < DAY_START || this.hour > DAY_END; }
  get phase() { return this.isNight ? 'Gece' : this.hour > 17 ? 'Akşam' : 'Gündüz'; }
  clockText() { const h = Math.floor(this.hour), m = Math.floor((this.hour - h) * 60); return String(h).padStart(2, '0') + ':' + String(Math.floor(m / 5) * 5).padStart(2, '0'); }
  skip(hours) { this.hour += hours; while (this.hour >= 24) { this.hour -= 24; this.day++; } }
  update(dt, cam, jump = false) {
    if (this.given) this.given(this); else this.skip(dt * (this.isNight ? RATE_NIGHT : RATE_DAY)); /* given: the hour comes from elsewhere, the same for everybody */ this.clock += dt; const want = 0.26 + 0.26 * hash2(Math.floor(this.time / 5), 11); this.cover = jump ? want : damp(this.cover, want, 0.02, dt); const cov = this.cover; this.wind = 0.42 + 0.22 * Math.sin(this.clock * 0.017) + 0.08 * Math.sin(this.clock * 0.21); this.windDir += dt * 0.004 * Math.sin(this.clock * 0.013); const wx = Math.cos(this.windDir), wz = Math.sin(this.windDir);
    const s1 = sunDir(this.hour, U.uS1.value), s2 = sunDir(this.hour, U.uS2.value, true); this.night = clamp(-s1.y * 7 + 0.1); const tr = transmittance(60, s1.y, 1.4), day = s1.y > -0.045, e = day ? 11.5 : 0.17 * smooth(-0.06, -0.16, s1.y), up = day ? s1.y : s2.y, vis = clamp((up + 0.03) * 15), M = [0.72, 0.85, 1];
    U.uTime.value = this.clock; U.uSunDir.value.copy(day ? s1 : s2); if (U.uSunDir.value.y < 0.035) { U.uSunDir.value.y = 0.035; U.uSunDir.value.normalize(); } U.uSunCol.value.set((day ? tr[0] : M[0]) * e * vis, (day ? tr[1] : M[1]) * e * vis, (day ? tr[2] : M[2]) * e * vis);
    U.uE1.value.set(20, 20, 20); const mo = smooth(-0.05, 0.12, s2.y) * smooth(0.05, -0.12, s1.y); U.uE2.value.set(0.075 * mo, 0.09 * mo, 0.115 * mo); U.uNight.value = smooth(0.02, -0.16, s1.y); const late = this.hour < 12 ? this.hour + 24 : this.hour; U.uAurora.value = (0.35 + 0.65 * hash2(this.day, 77)) * smooth(20.6, 22, late) * smooth(28, 26.6, late); const gl = smooth(0.0, -0.11, s1.y) * (1 - 0.75 * smooth(21, 23.2, late) * smooth(28.4, 27, late)); U.uGlow.value.set(0.0135 * gl, 0.0185 * gl, 0.026 * gl); /* what is left of the light once the sun is down: without it the ground is black until moon and northern lights come up */
    U.uCloudLit.value.copy(U.uSunCol.value).multiplyScalar(day ? 0.42 : 0.025); const am = 0.35 * Math.max(0.006, Math.min(1, s1.y * 3 + 0.3)); U.uCloudAmb.value.set(am * 0.82, am * 0.95, am * 1.12); U.uCl.value.set(cov, 1, 0, this.clock); const cw = 8; this.cl[0] += wx * cw * dt; this.cl[1] += wz * cw * dt; U.uClOff.value.set(-this.cl[0], 0, -this.cl[1]); U.uCloudPar.value.y = 0.5 + this.cl[0] / 6144; U.uCloudPar.value.z = 0.5 + this.cl[1] / 6144; const a = (this.hour / 24) * TAU; U.uStarRot.value.set(Math.cos(a), Math.sin(a));
    U.uWind.value.set(wx, wz, this.wind); const dawn = smooth(0.0, 0.16, s1.y) * smooth(0.42, 0.12, s1.y); U.uFogA.value.set((0.00085 + 0.0009 * dawn) * 0.95, 0.022, 0.05, 0); U.uFogB.value.set(0.00012, 1, 0, 0);
    const c = cam.position, dx = VOLCANO.x - c.x, dy = 232 - c.y, dz = VOLCANO.z - c.z, l = Math.hypot(dx, dy, dz); U.uVol.value.set(dx / l, dy / l, dz / l, (0.04 + this.night * 0.08 + this.breath * 0.3) * smooth(20, 240, l)); const lv = 1.6 + this.breath * 3 + 0.2 * Math.sin(this.clock * 1.3); U.uLava.value.set(9 * lv, 2.1 * lv, 0.32 * lv); if (this.water) this.water.amp.value = 0.36 + this.wind * 0.4;
  }
  expo(pipe) { const dusk = smooth(0.34, 0.05, U.uS1.value.y) * (1 - this.night); pipe.pExp.uniforms.uKey.value = lerp(lerp(0.182, 0.102, dusk), 0.039, this.night); pipe.fx.uDark.value = this.night; pipe.fx.uSat.value = 1 + dusk * 0.14; pipe.fx.uTint.value.set(1 + dusk * 0.05, 1 - dusk * 0.01, 1 - dusk * 0.06); pipe.pExp.uniforms.uHi.value = lerp(7, 9, this.night); }
  temp(x, y, z) { return 18 - this.night * 12 - Math.max(0, y) * 0.05 + 22 * smooth(120, 40, Math.hypot(x - VOLCANO.x, z - VOLCANO.z)); } // degrees at a place, before clothes and fires
  save() { return { day: this.day, hour: this.hour }; }
  load(s) { this.day = s.day; this.hour = s.hour; }
}
