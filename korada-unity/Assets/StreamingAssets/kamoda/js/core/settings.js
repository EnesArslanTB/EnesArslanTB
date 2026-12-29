// Player settings with safe storage. Works even when storage is blocked.
const KEY = 'korada.settings.v1';
export const store = {
  get(k) { try { const s = localStorage.getItem(k); return s ? JSON.parse(s) : null; } catch { return null; } },
  set(k, v) { try { localStorage.setItem(k, JSON.stringify(v)); return true; } catch { return false; } },
  del(k) { try { localStorage.removeItem(k); } catch { /* storage may be blocked */ } },
};
export const PRESETS = { // atlas: shadow atlas size, grass: density, veg: view distance scale, clouds: cloud map size
  low: { name: 'Düşük', scale: 0.62, maxPix: 0.75e6, atlas: 2048, grass: 0.3, veg: 0.6, ao: 0, clouds: 256, ssr: 0, tex: 0.5, fur: 0, bloom: 1, casc: 2, parts: 0.5 },
  medium: { name: 'Orta', scale: 0.8, maxPix: 1.3e6, atlas: 3072, grass: 0.6, veg: 0.85, ao: 1, clouds: 384, ssr: 0, tex: 1, fur: 8, bloom: 1, casc: 3, parts: 0.8 },
  high: { name: 'Yüksek', scale: 1, maxPix: 2.2e6, atlas: 4096, grass: 1, veg: 1, ao: 1, clouds: 512, ssr: 1, tex: 1, fur: 14, bloom: 1, casc: 3, parts: 1 },
  ultra: { name: 'Çok yüksek', scale: 1, maxPix: 5e6, atlas: 4096, grass: 1.35, veg: 1.3, ao: 1, clouds: 768, ssr: 1, tex: 1, fur: 18, bloom: 1, casc: 3, parts: 1 },
};
const DEF = { preset: '', autoRes: true, fov: 75, sens: 1, invertY: false, master: 0.8, music: 0.55, sfx: 0.9, bob: 1, shake: 1, difficulty: 'normal', third: false, subtitles: false };
export const settings = Object.assign({}, DEF, store.get(KEY) || {});
export const saveSettings = () => store.set(KEY, settings);
