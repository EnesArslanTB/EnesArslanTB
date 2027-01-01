// does the part that keeps phones smooth find the right place? main.js' own text runs against made-up phones
import fs from 'fs';
const src = fs.readFileSync('/home/user/EnesArslanTB/korada/js/main.js', 'utf8'), L = src.split('\n');
const ev = L.find((l) => l.startsWith('const even =')), a = src.indexOf('function steady('), b = src.indexOf('function pace('), body = src.slice(a, b), be = L.find((l) => l.startsWith('function beat('));
const clamp = (v, lo = 0, hi = 1) => Math.min(hi, Math.max(lo, v));
function phone({ name, V, cpu, g0, g1, hic = 0, start = 'dusuk', secs = 420, load = () => 1 }) {
  let clock = 0, seed = 7; const R = () => { seed = (seed * 16807) % 2147483647; return seed / 2147483647; };
  const PRESETS = { dusuk: { name: 'Düşük' }, orta: { name: 'Orta' } }, Q = { dusuk: { scale: 0.8, least: 0.55 }, orta: { scale: 0.9, least: 0.6 } }, settings = { res: 'oto' }, G = { q: { ...Q[start] }, preset: start, fps: 0, ui: {} };
  const log = []; const pipe = { scale: G.q.scale, setScale(v) { if (Math.abs(v - pipe.scale) > 1e-4) log.push([Math.round(clock / 1000), 'netlik ' + v.toFixed(2)]); pipe.scale = v; } }; G.pipe = pipe;
  G.ui.preset = (n) => { log.push([Math.round(clock / 1000), 'ayar ' + n]); G.preset = n; G.q = { ...Q[n] }; pipe.setScale(G.q.scale); };
  const performance = { now: () => clock }, E = new Function('performance', 'G', 'settings', 'clamp', 'PRESETS', 'saveSettings', `${ev}\n${be}\n${body}\nreturn { even, beat, steady };`)(performance, G, settings, clamp, PRESETS, () => {});
  let gpuFree = 0, last = 0, busy = 0, cap0 = 0; const q = [], iv = []; 
  for (let k = 1; clock < secs * 1000; k++) {
    const t = k * V; clock = Math.max(clock, t); if (busy > t) continue; while (q.length && q[0] <= t) q.shift(); if (q.length >= 2) continue; // the browser waits for the graphics chip
    E.beat(t); const cap = E.even.cap; let ms = t - last; if (cap && ms < 1000 / cap - 1) continue; last = t; ms = Math.min(ms, 250);
    const c = cpu * load(t / 1000) * (0.85 + 0.3 * R()) + (hic && R() < hic ? 90 : 0), g = (g0 + g1 * pipe.scale ** 2 * (Q.dusuk === Q[G.preset] ? 1 : 1)) * (G.preset === 'orta' ? 1.35 : 1) * load(t / 1000) * (0.92 + 0.16 * R()); busy = t + c; clock = t + c; gpuFree = Math.max(gpuFree, t + c * 0.6) + g; q.push(gpuFree); E.steady(ms, c); if (cap !== E.even.cap) log.push([Math.round(t / 1000), 'sınır ' + E.even.cap]); if (t > (secs - 60) * 1000) iv.push(ms);
  }
  const m = iv.reduce((s, x) => s + x, 0) / iv.length, sd = Math.sqrt(iv.reduce((s, x) => s + (x - m) ** 2, 0) / iv.length); console.log(`${name}: son dakikada saniyede ${(1000 / m).toFixed(1)} kare, oynama ${sd.toFixed(1)} ms, netlik ${pipe.scale.toFixed(2)}, ayar ${G.preset}\n    ${log.slice(0, 22).map((x) => x[0] + 's ' + x[1]).join(' | ')}${log.length > 22 ? ' … ' + log.length : ''}`);
}
phone({ name: 'hızlı telefon, 60 Hz', V: 16.67, cpu: 5, g0: 3, g1: 7 });
phone({ name: 'hızlı telefon, 120 Hz', V: 8.33, cpu: 5, g0: 3, g1: 7, start: 'orta' });
phone({ name: 'orta telefon, 60 Hz', V: 16.67, cpu: 10, g0: 7, g1: 24 });
phone({ name: 'orta telefon, 90 Hz', V: 11.11, cpu: 10, g0: 7, g1: 24 });
phone({ name: 'sıradan telefon (G52), 60 Hz', V: 16.67, cpu: 17, g0: 8, g1: 32 });
phone({ name: 'zayıf telefon, 60 Hz', V: 16.67, cpu: 22, g0: 12, g1: 52 });
phone({ name: 'çok zayıf telefon, orta ayarla başlar', V: 16.67, cpu: 24, g0: 20, g1: 75, start: 'orta' });
phone({ name: 'işlemcisi yavaş telefon', V: 16.67, cpu: 46, g0: 6, g1: 14 });
phone({ name: 'takılmalı orta telefon', V: 16.67, cpu: 12, g0: 7, g1: 24, hic: 0.006 });
phone({ name: 'ısınıp yavaşlayan telefon', V: 16.67, cpu: 9, g0: 5, g1: 20, load: (t) => (t > 120 ? 1.7 : 1) });
