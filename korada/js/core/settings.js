// Player settings with safe storage. Works even when storage is blocked.
const KEY = 'korada.settings.v1';
export const store = {
  get(k) { try { const s = localStorage.getItem(k); return s ? JSON.parse(s) : null; } catch { return null; } },
  set(k, v) { try { localStorage.setItem(k, JSON.stringify(v)); return true; } catch { return false; } },
  del(k) { try { localStorage.removeItem(k); } catch { /* storage may be blocked */ } },
};
export const PRESETS = { // maxPix: most points of the finished picture, scale: how many of them (per side) are really drawn, least: fewer than that only with the lightest setting, atlas: shadow atlas size, grass: density, veg: view distance scale, clouds: cloud map size
  low: { name: 'Düşük', scale: 0.7, least: 0.5, maxPix: 2.2e6, atlas: 2048, grass: 0.3, veg: 0.6, ao: 0, clouds: 256, ssr: 0, tex: 1, fur: 0, bloom: 1, casc: 2, parts: 0.5 },
  medium: { name: 'Orta', scale: 0.85, least: 0.7, maxPix: 2.2e6, atlas: 3072, grass: 0.6, veg: 0.85, ao: 1, clouds: 384, ssr: 0, tex: 1, fur: 8, bloom: 1, casc: 3, parts: 0.8 },
  high: { name: 'Yüksek', scale: 1, least: 0.78, maxPix: 3.7e6, atlas: 4096, grass: 1, veg: 1, ao: 1, clouds: 512, ssr: 1, tex: 1, fur: 14, bloom: 1, casc: 3, parts: 1 },
  ultra: { name: 'Çok yüksek', scale: 1, least: 0.85, maxPix: 8.3e6, atlas: 4096, grass: 1.35, veg: 1.3, ao: 1, clouds: 768, ssr: 1, tex: 1, fur: 18, bloom: 1, casc: 3, parts: 1 },
};
export const TOUCH = matchMedia('(pointer: coarse)').matches; // phones and tablets: many points on a small screen, and little strength to draw them
export const LITE = (() => { const v = new URLSearchParams(location.search).get('hafif'); return v === null ? TOUCH || /android/i.test(navigator.userAgent) : v !== '0'; })(); // the light drawing of gfx/hafif.js, on a phone with a mouse too; ?hafif=1 or 0 in the address chooses it by hand
const HAND = { scale: 0.8, least: 0.55, maxPix: 1.45e6, atlas: 1536, grass: 0.3, veg: 0.6, ao: 0, clouds: 192, ssr: 0, tex: 1, fur: 0, bloom: 1, casc: 2, parts: 0.5 }; // what every setting has in common there
export function quality(name, soft) { const q = { ...PRESETS[name] }; if (LITE) return Object.assign(q, HAND, name === 'low' ? {} : name === 'medium' ? { scale: 0.9, maxPix: 2e6, grass: 0.45, veg: 0.75, parts: 0.7 } : { scale: 1, maxPix: 2.6e6, grass: 0.6, veg: 0.9, atlas: 2048, parts: 0.8 }); if (TOUCH || soft) { q.maxPix = Math.min(q.maxPix, soft ? 0.75e6 : name === 'low' ? 1e6 : 1.6e6); if (name === 'low') { q.tex = 0.5; q.least = 0.45; } } return q; }
const DEF = { v: 2, preset: '', found: '', foundT: 0, res: 'oto', fov: 75, sens: 1, invertY: false, master: 0.8, music: 0.55, sfx: 0.9, bob: 1, shake: 1, difficulty: 'normal', third: false, subtitles: false, chat: true, bright: 1, gor: 0, gorT: 0, gorK: '' };
const kept = store.get(KEY) || {}; if (kept.v !== 2) { if (kept.autoRes === false) kept.res = '1'; delete kept.autoRes; delete kept.preset; kept.v = 2; } // earlier versions saved a lighter setting when they should have saved nothing
if (LITE && !kept.lite) { for (const k of ['res', 'preset', 'found']) delete kept[k]; kept.lite = 1; } // what was chosen on a phone for the heavy drawing of before 0.24.3 does not suit the light one
export const settings = Object.assign({}, DEF, kept);
export const saveSettings = () => store.set(KEY, settings);
