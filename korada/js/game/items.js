// Every item, recipe, loot table and building price of the game. Names shown to the player are Turkish.
import { NOTES } from './notes.js';

const I = {}; let order = 0;
const def = (id, name, cat, o = {}) => { I[id] = { id, name, cat, stack: 1, order: order++, ...o }; };
// raw materials
def('odun', 'Odun', 'ham', { stack: 1000, fuel: 14 });
def('tas', 'Taş', 'ham', { stack: 1000 });
def('lif', 'Lif', 'ham', { stack: 500 });
def('demirc', 'Demir cevheri', 'ham', { stack: 500, smelt: ['demir', 5] });
def('kukurt', 'Kükürt', 'ham', { stack: 500 });
def('komur', 'Odun kömürü', 'ham', { stack: 500, fuel: 22 });
def('demir', 'Demir', 'ham', { stack: 500 });
def('celik', 'Çelik', 'ham', { stack: 200 });
def('barut', 'Barut', 'ham', { stack: 500 });
def('kor', 'Kor taşı', 'ham', { stack: 100 });
def('bez', 'Bez', 'ham', { stack: 200 });
def('halat', 'Halat', 'ham', { stack: 50 });
def('deri', 'Deri', 'ham', { stack: 200 });
def('yag', 'Yağ', 'ham', { stack: 200, fuel: 18 });
def('kemik', 'Kemik', 'ham', { stack: 200 });
def('disli', 'Dişli', 'parca', { stack: 40 });
def('boru', 'Boru', 'parca', { stack: 40 });
def('yaycelik', 'Çelik yay', 'parca', { stack: 40 });
def('gaz', 'Gaz yağı', 'parca', { stack: 20, fuel: 90 });
// tools: reach (m), wait (s between hits), dmg to creatures, and how well they work on wood, stone, flesh
def('kurek', 'Paslı kürek', 'alet', { held: 'tool', dur: 220, reach: 2.3, wait: 1.05, dmg: 18, wood: 0.5, stone: 0.5, flesh: 0.5, two: 0.34 });
def('balta_tas', 'Taş balta', 'alet', { held: 'tool', dur: 160, reach: 2.2, wait: 0.95, dmg: 22, wood: 1, stone: 0.2, flesh: 0.8 });
def('kazma_tas', 'Taş kazma', 'alet', { held: 'tool', dur: 160, reach: 2.3, wait: 1.1, dmg: 20, wood: 0.2, stone: 1, flesh: 0.3, two: 0.3 });
def('balta', 'Demir balta', 'alet', { held: 'tool', dur: 420, reach: 2.2, wait: 0.85, dmg: 32, wood: 1.9, stone: 0.3, flesh: 1.1 });
def('kazma', 'Demir kazma', 'alet', { held: 'tool', dur: 420, reach: 2.4, wait: 1, dmg: 28, wood: 0.3, stone: 1.9, flesh: 0.4, two: 0.36 });
def('caki', 'Denizci çakısı', 'alet', { held: 'tool', dur: 200, reach: 1.9, wait: 0.55, dmg: 16, wood: 0.15, stone: 0, flesh: 1.6 });
def('plan', 'Yapıcı', 'alet', { held: 'plan' });
def('kilit', 'Kilit', 'alet', { held: 'lock', stack: 5 });
def('cekic', 'Tamirci', 'alet', { held: 'tool', reach: 3.2, wait: 0.6, dmg: 12 });
def('mesale', 'Meşale', 'alet', { held: 'torch', dur: 600, reach: 2, wait: 0.9, dmg: 14, wood: 0.05, flesh: 0 });
def('fener', 'El feneri', 'alet', { held: 'torch', dur: 1500 });
def('durbun', 'Dürbün', 'alet', { held: 'scope', zoom: 6 });
// weapons
def('mizrak', 'Mızrak', 'silah', { held: 'tool', dur: 180, reach: 3.1, wait: 1, dmg: 38, flesh: 0.6, thrust: true, throwable: true, two: -0.42 });
def('pala', 'Pala', 'silah', { held: 'tool', dur: 320, reach: 2.2, wait: 0.7, dmg: 44, wood: 0.35, flesh: 1.3 });
def('yay', 'Yay', 'silah', { held: 'bow', dur: 260, ammo: ['ok', 'okkor'], dmg: 48, speed: 52, grav: 9.8, draw: 0.85, wait: 0.7, mag: 1 });
def('zipkin', 'Zıpkın tüfeği', 'silah', { held: 'gun', dur: 220, ammo: ['sis'], dmg: 72, speed: 44, grav: 7, wait: 0.5, mag: 1, reload: 2.2, kick: 1.1, spread: 0.003, butt: 0.24, two: [0, 0.03, 0.3], muzzle: 0.66, snd: 'zipkin' });
def('arbalet', 'Arbalet', 'silah', { held: 'gun', dur: 260, ammo: ['ok', 'okkor'], dmg: 66, speed: 76, grav: 9.8, wait: 0.4, mag: 1, reload: 2.6, kick: 1, spread: 0.002, butt: 0.33, two: [0, 0.0, 0.26], muzzle: 0.46, snd: 'yay' });
def('tabanca', 'Tabanca', 'silah', { held: 'gun', dur: 320, ammo: ['m9'], dmg: 32, speed: 340, wait: 0.17, mag: 8, reload: 1.7, kick: 1.5, spread: 0.008, muzzle: 0.2, snd: 'tabanca', small: true });
def('cifte', 'Çifte', 'silah', { held: 'gun', dur: 260, ammo: ['fisek'], dmg: 13, pellets: 11, speed: 300, wait: 0.28, mag: 2, reload: 2.6, kick: 4.2, spread: 0.042, butt: 0.37, two: [0, 0.012, 0.3], muzzle: 0.76, snd: 'cifte' });
def('zimba', 'Zımba', 'silah', { held: 'gun', dur: 300, ammo: ['m9'], dmg: 22, speed: 330, wait: 0.105, auto: true, mag: 26, reload: 2.3, kick: 1.05, spread: 0.014, butt: 0.37, two: [0, 0.028, 0.27], muzzle: 0.41, snd: 'zimba' });
def('tarama', 'Taramalı tüfek', 'silah', { held: 'gun', dur: 420, ammo: ['mtufek'], dmg: 37, speed: 560, wait: 0.13, auto: true, mag: 30, reload: 2.7, kick: 1.5, spread: 0.0075, butt: 0.41, two: [0, 0.0115, 0.29], muzzle: 0.69, snd: 'tarama' });
def('mavzer', 'Mavzer', 'silah', { held: 'gun', dur: 320, ammo: ['mtufek'], dmg: 96, speed: 620, wait: 1.35, bolt: true, mag: 5, reload: 3, kick: 4.6, spread: 0.0012, zoom: 1.9, butt: 0.35, two: [0, 0.0, 0.32], muzzle: 0.9, snd: 'mavzer' });
def('bomba', 'El bombası', 'silah', { held: 'throw', stack: 5, dmg: 130, radius: 5.5, fuse: 3.6 });
def('korbomba', 'Kor bombası', 'silah', { held: 'throw', stack: 5, dmg: 260, radius: 4.5, fuse: 7, sticky: true, wall: 480 });
def('barutf', 'Barut fıçısı', 'silah', { held: 'throw', stack: 3, dmg: 170, radius: 4.8, fuse: 9, toss: 4.2, heavy: true, wall: 235 });
def('isaret', 'İşaret fişeği', 'silah', { held: 'throw', stack: 3, fuse: 60, flare: true });
def('ok', 'Ok', 'cephane', { stack: 64 }); def('okkor', 'Kor ok', 'cephane', { stack: 64, dmgMul: 1.15, fire: true }); def('sis', 'Zıpkın şişi', 'cephane', { stack: 20 }); def('m9', 'Tabanca mermisi', 'cephane', { stack: 128 }); def('mtufek', 'Tüfek mermisi', 'cephane', { stack: 128 }); def('fisek', 'Av fişeği', 'cephane', { stack: 64 });
// food and medicine: eat = [food, water, health]
def('mersin', 'Yaban mersini', 'yemek', { stack: 40, eat: [5, 4, 1] }); def('mantar', 'Mantar', 'yemek', { stack: 40, eat: [7, 1, 2] }); def('kok', 'Yumru', 'yemek', { stack: 40, eat: [6, 1, 0], cook: ['kokpis', 14] }); def('kokpis', 'Közde yumru', 'yemek', { stack: 40, eat: [26, 0, 4] });
def('et_cig', 'Çiğ et', 'yemek', { stack: 20, eat: [8, 0, -8], cook: ['et', 18] }); def('et', 'Közde et', 'yemek', { stack: 20, eat: [42, -2, 8] }); def('balik_cig', 'Balık', 'yemek', { stack: 20, eat: [8, 2, -4], cook: ['balik', 14] }); def('balik', 'Közde balık', 'yemek', { stack: 20, eat: [30, 0, 6] }); def('konserve', 'Konserve', 'yemek', { stack: 10, eat: [46, 14, 4] });
def('matara', 'Matara', 'yemek', { water: 100 }); def('sargi', 'Sargı bezi', 'saglik', { stack: 10, heal: 18, regen: 12, stop: true, use: 2.4 }); def('ilkyardim', 'İlk yardım kutusu', 'saglik', { stack: 3, heal: 60, regen: 40, stop: true, use: 3.4 });
def('tohum', 'Tohum', 'yemek', { stack: 50 });
// clothes: armour and warmth
def('sapka', 'Balıkçı beresi', 'giysi', { wear: 'bas', armor: 0.03, warm: 3 }); def('maske', 'Gaz maskesi', 'giysi', { wear: 'yuz', armor: 0.05, warm: 1, filter: true }); def('zirh', 'Levha zırh', 'giysi', { wear: 'govde', armor: 0.34, warm: 3 });
def('posu', 'Poşu ve gözlük', 'giysi', { wear: 'bas', armor: 0.05, warm: 4 }); def('kepenek', 'Keçe kepenek', 'giysi', { wear: 'govde', armor: 0.15, warm: 11 }); def('dolak', 'Yün dolak', 'giysi', { wear: 'ayak', armor: 0.05, warm: 4 });
def('kbaslik', 'Bakır başlık', 'giysi', { wear: 'bas', armor: 0.14, warm: 2, filter: true, visor: true }); def('ktulum', 'Krater tulumu', 'giysi', { wear: 'govde', armor: 0.24, warm: 5, heat: true }); def('kcizme', 'Krater çizmesi', 'giysi', { wear: 'ayak', armor: 0.08, warm: 3, heat: true });
// journal pages and the three parts of the lighthouse
def('anahtar', 'Üs anahtarı', 'gorev');
def('sayfa', 'Kâşif sayfası', 'gorev', { stack: 20 }); def('mercek', 'Fener merceği', 'gorev'); def('cekirdek', 'Kor çekirdeği', 'gorev'); def('bobin', 'Jeneratör bobini', 'gorev');
// things to put down: hp and footprint, model comes from deploy.js
const put = (id, name, o) => def(id, name, 'yerlestir', { held: 'place', place: true, stack: 1, ...o });
put('ates', 'Kamp ateşi', { stack: 3, hp: 120 }); put('ocak', 'Kor Ocağı', { hp: 900 }); put('tezgah1', 'Tezgâh', { hp: 400, bench: 1 }); put('tezgah2', 'Demirci tezgâhı', { hp: 700, bench: 2 }); put('firin', 'Eritme ocağı', { hp: 500 });
put('sandik', 'Sandık', { hp: 300, slots: 30 }); put('sandikb', 'Büyük sandık', { hp: 500, slots: 54 }); put('uyku', 'Uyku tulumu', { hp: 120, bed: 1 }); put('yatak', 'Yatak', { hp: 250, bed: 2 }); put('fici', 'Su fıçısı', { hp: 250 }); put('ekim', 'Ekim kutusu', { hp: 200 }); put('kazik', 'Kazık engel', { stack: 5, hp: 260 }); put('nobetci', 'Otomatik zıpkın', { hp: 450 }); put('sokum', 'Söküm makinesi', { hp: 800 }); put('telsiz', 'Telsiz', { hp: 200 }); put('dukkan', 'Dükkân', { hp: 900, slots: 12 }); put('tabela', 'Tabela', { hp: 150 });
put('tabure', 'Tabure', { hp: 80 }); put('masa', 'Masa', { hp: 200, slots: 6 }); put('raf', 'Raf', { hp: 300, slots: 24 }); put('silahlik', 'Silahlık', { hp: 300, slots: 5 }); put('sedir', 'Sedir', { hp: 200 }); put('hali', 'Halı', { hp: 60 });

def('eyer', 'Eyer takımı', 'alet');

for (const id in I) { const n = NOTES[id]; I[id].d = n[0]; I[id].u = n[1]; I[id].w = n[2] || ''; } // purpose, use, where found
export const ITEMS = I;
export const CATS = { ham: 'Hammadde', parca: 'Parça', alet: 'Alet', silah: 'Silah', cephane: 'Cephane', yemek: 'Yiyecek', saglik: 'Sağlık', giysi: 'Giysi', gorev: 'Görev', yerlestir: 'Kurulum' };

// recipes: what comes out, cost, seconds, bench level, whether a journal page has to be spent on it first, and net: only of use on the shared island
const R = (out, cost, t, bench = 0, o = {}) => ({ id: out, n: 1, cost, t, bench, ...o });
export const LOCK_STONE = 60;
export const RECIPES = [
  R('balta_tas', { odun: 50, tas: 30, lif: 10 }, 6), R('kazma_tas', { odun: 50, tas: 40, lif: 10 }, 6), R('mizrak', { odun: 60, tas: 20, lif: 10 }, 6), R('mesale', { odun: 30, lif: 10, bez: 1 }, 3), R('plan', { odun: 40 }, 3), R('kilit', { tas: LOCK_STONE }, 4), R('cekic', { tas: 40, demir: 20 }, 5), R('yay', { odun: 120, lif: 30, kemik: 4 }, 12), R('ok', { odun: 10, tas: 5 }, 3, 0, { n: 4 }), R('bez', { lif: 20 }, 3), R('halat', { lif: 30 }, 4), R('sargi', { bez: 3 }, 4),
  R('ates', { odun: 80, tas: 10 }, 5), R('uyku', { bez: 12 }, 12), R('sandik', { odun: 150 }, 10), R('ocak', { odun: 300, tas: 200, deri: 5 }, 20), R('tezgah1', { odun: 250, tas: 120 }, 20), R('fici', { odun: 180, bez: 4 }, 12), R('ekim', { odun: 120, lif: 20 }, 8), R('matara', { deri: 6, demir: 5 }, 8), R('sapka', { bez: 5 }, 6), R('tabela', { odun: 60 }, 6), R('tabure', { odun: 40 }, 5), R('masa', { odun: 120 }, 8), R('hali', { bez: 6, lif: 20 }, 8),
  R('firin', { tas: 350, odun: 100, yag: 15 }, 20, 1), R('kazik', { odun: 120, halat: 1 }, 8, 1), R('eyer', { deri: 20, bez: 8, demir: 10, halat: 2 }, 22, 1), R('barutf', { odun: 60, barut: 50, halat: 1 }, 14, 1), R('balta', { odun: 80, demir: 60, deri: 4 }, 16, 1), R('kazma', { odun: 80, demir: 75, deri: 4 }, 16, 1), R('pala', { odun: 30, demir: 50, deri: 3 }, 14, 1), R('caki', { odun: 10, demir: 20 }, 6, 1), R('posu', { bez: 8, deri: 3, demir: 4 }, 10, 1), R('kepenek', { bez: 18, deri: 8, lif: 60 }, 20, 1), R('dolak', { bez: 6, deri: 4 }, 8, 1), R('sandikb', { odun: 300, demir: 40 }, 16, 1), R('dukkan', { odun: 250, bez: 6, demir: 20 }, 16, 1, { net: true }), R('yatak', { odun: 150, bez: 25, demir: 30 }, 18, 1), R('raf', { odun: 180, demir: 10 }, 12, 1), R('silahlik', { odun: 120, demir: 15 }, 10, 1), R('sedir', { odun: 120, bez: 12 }, 14, 1), R('barut', { komur: 20, kukurt: 15 }, 4, 1, { n: 15 }), R('gaz', { yag: 20, bez: 1 }, 6, 1), R('fener', { demir: 30, disli: 2, yaycelik: 1 }, 14, 1), R('zipkin', { odun: 60, demir: 60, yaycelik: 1 }, 20, 1), R('sis', { demir: 12 }, 4, 1), R('arbalet', { odun: 150, demir: 60, halat: 2, yaycelik: 1 }, 22, 1), R('okkor', { ok: 4, barut: 8, bez: 1 }, 4, 1, { n: 4 }), R('tezgah2', { odun: 400, demir: 250, disli: 6 }, 40, 1), R('ilkyardim', { bez: 8, mantar: 6, yag: 5 }, 14, 1), R('nobetci', { odun: 100, demir: 150, disli: 4, yaycelik: 2 }, 30, 1, { page: 1 }),
  R('celik', { demir: 30, komur: 20 }, 8, 2, { n: 10 }), R('sokum', { demir: 220, celik: 20, disli: 6, boru: 2 }, 40, 2, { page: 1 }), R('tabanca', { demir: 120, boru: 1, yaycelik: 1 }, 30, 2, { page: 1 }), R('m9', { demir: 10, barut: 10 }, 4, 2, { n: 8 }), R('cifte', { odun: 100, demir: 120, boru: 2, yaycelik: 1 }, 34, 2, { page: 1 }), R('fisek', { demir: 8, barut: 14, bez: 1 }, 4, 2, { n: 4 }), R('zimba', { demir: 200, boru: 2, disli: 3, yaycelik: 2 }, 45, 2, { page: 2 }), R('mavzer', { odun: 150, celik: 60, boru: 2, yaycelik: 2 }, 50, 2, { page: 2 }), R('tarama', { odun: 120, celik: 140, boru: 3, disli: 4, yaycelik: 4 }, 60, 2, { page: 3 }), R('mtufek', { demir: 12, barut: 16 }, 4, 2, { n: 6 }), R('zirh', { demir: 160, deri: 12, halat: 2 }, 30, 2, { page: 1 }), R('kbaslik', { demir: 90, disli: 2, boru: 1 }, 30, 2, { page: 1 }), R('ktulum', { bez: 30, deri: 16, yag: 25, boru: 1 }, 34, 2, { page: 1 }), R('kcizme', { deri: 14, yag: 10, demir: 20 }, 18, 2, { page: 1 }), R('bomba', { demir: 30, barut: 40, yaycelik: 1 }, 14, 2, { page: 1 }), R('korbomba', { barut: 120, kor: 6, deri: 5, halat: 1 }, 26, 2, { page: 2 }), R('isaret', { barut: 30, kor: 3, demir: 10 }, 14, 2, { page: 1 }), R('telsiz', { demir: 150, disli: 5, yaycelik: 3, boru: 2 }, 40, 2, { page: 2 }),
];
export const recipeOf = Object.fromEntries(RECIPES.map((r) => [r.id, r]));
// the breaking machine: half of what a thing cost, per piece; found parts and finds without a recipe have a price of their own
const SCRAP = { disli: { demir: 14 }, boru: { demir: 12 }, yaycelik: { demir: 10 }, kurek: { demir: 16, odun: 10 }, maske: { bez: 4, deri: 3, demir: 5 }, durbun: { demir: 12, disli: 1 } }, BREAKS = ['alet', 'silah', 'cephane', 'giysi', 'yerlestir'];
export function scrapOf(id) { if (SCRAP[id]) return SCRAP[id]; const r = recipeOf[id]; if (!r || !(BREAKS.includes(I[id].cat) || id === 'sargi' || id === 'ilkyardim' || id === 'matara')) return null; const o = {}; for (const c in r.cost) if (I[c].cat !== 'yemek') o[c] = (r.cost[c] * 0.5) / r.n; return o; }

// building: four materials, each piece costs its share
export const TIERS = [{ id: 0, name: 'Dal örgü', mat: 'odun', mul: 1, hp: 40, d: 'Hızlı kurulur, tekmeyle yıkılır.' }, { id: 1, name: 'Kütük', mat: 'odun', mul: 4, hp: 260, d: 'Hayvanlara dayanır, kurşun ve balta kırar.' }, { id: 2, name: 'Taş', mat: 'tas', mul: 5, hp: 620, d: 'Bazalt örgü. Çok kurşun yer.' }, { id: 3, name: 'Demir', mat: 'demir', mul: 3, hp: 1300, d: 'Perçinli demir levha. En dayanıklısı.' }];
export const PIECE_COST = { temel: 50, ucgen: 28, duvar: 40, kapi: 34, kapig: 30, pencere: 36, yarim: 22, tavan: 36, tavanu: 20, merdiven: 44, cati: 38 };
export const DOOR_COST = { kapik: { 1: { odun: 60 }, 2: { odun: 90 }, 3: { demir: 75 } }, kapic: { 3: { demir: 140 } } }; // by material: boards or iron; the wide door is made of iron only

// loot: [item, chance, min, max]
export const LOOT = {
  sahil: [['odun', 0.9, 30, 80], ['bez', 0.5, 2, 5], ['konserve', 0.45, 1, 2], ['halat', 0.35, 1, 2], ['sargi', 0.35, 1, 2], ['disli', 0.18, 1, 1]],
  sandik: [['demir', 0.45, 10, 40], ['disli', 0.4, 1, 2], ['boru', 0.3, 1, 1], ['yaycelik', 0.3, 1, 1], ['konserve', 0.4, 1, 2], ['sargi', 0.3, 1, 3], ['bez', 0.4, 3, 8], ['gaz', 0.25, 1, 2], ['m9', 0.12, 6, 14], ['ok', 0.2, 6, 14], ['sayfa', 0.1, 1, 1], ['tohum', 0.15, 2, 5], ['posu', 0.04, 1, 1], ['dolak', 0.04, 1, 1]],
  asker: [['m9', 0.6, 12, 30], ['fisek', 0.45, 6, 14], ['mtufek', 0.35, 5, 15], ['boru', 0.4, 1, 2], ['yaycelik', 0.45, 1, 2], ['disli', 0.35, 1, 3], ['barut', 0.4, 20, 60], ['ilkyardim', 0.25, 1, 1], ['bomba', 0.15, 1, 2], ['sayfa', 0.3, 1, 1], ['tabanca', 0.07, 1, 1], ['cifte', 0.05, 1, 1], ['kbaslik', 0.05, 1, 1], ['ktulum', 0.05, 1, 1], ['kcizme', 0.07, 1, 1]],
  alet: [['demir', 0.6, 20, 60], ['disli', 0.55, 1, 3], ['boru', 0.4, 1, 2], ['yaycelik', 0.35, 1, 2], ['balta', 0.1, 1, 1], ['kazma', 0.1, 1, 1], ['gaz', 0.3, 1, 3], ['celik', 0.15, 10, 25], ['fener', 0.12, 1, 1]],
  yol: [['demir', 0.6, 12, 40], ['disli', 0.42, 1, 2], ['boru', 0.32, 1, 1], ['yaycelik', 0.32, 1, 2], ['konserve', 0.4, 1, 2], ['sargi', 0.35, 1, 3], ['gaz', 0.35, 1, 2], ['halat', 0.25, 1, 1], ['m9', 0.2, 6, 14], ['fisek', 0.14, 3, 8], ['barut', 0.2, 10, 30], ['sayfa', 0.1, 1, 1], ['tohum', 0.12, 2, 4]],
  bavul: [['bez', 0.85, 3, 9], ['sargi', 0.4, 1, 2], ['konserve', 0.35, 1, 1], ['halat', 0.2, 1, 1], ['posu', 0.1, 1, 1], ['dolak', 0.1, 1, 1], ['m9', 0.12, 4, 10], ['sayfa', 0.07, 1, 1]],
  bagaj: [['demir', 0.55, 8, 30], ['disli', 0.42, 1, 2], ['yaycelik', 0.4, 1, 1], ['gaz', 0.4, 1, 2], ['bez', 0.35, 2, 6], ['halat', 0.3, 1, 1], ['konserve', 0.3, 1, 2], ['boru', 0.22, 1, 1], ['balta', 0.05, 1, 1], ['kazma', 0.05, 1, 1]],
  torpido: [['bez', 0.5, 1, 4], ['konserve', 0.35, 1, 1], ['sargi', 0.32, 1, 1], ['m9', 0.2, 4, 10], ['gaz', 0.16, 1, 1], ['yaycelik', 0.2, 1, 1], ['fener', 0.05, 1, 1], ['sayfa', 0.06, 1, 1]],
  kabin: [['bez', 0.4, 2, 5], ['gaz', 0.4, 1, 2], ['konserve', 0.4, 1, 2], ['sargi', 0.35, 1, 2], ['m9', 0.28, 5, 14], ['fisek', 0.18, 3, 7], ['disli', 0.3, 1, 2], ['fener', 0.08, 1, 1], ['sayfa', 0.1, 1, 1]],
  deniz: [['halat', 0.6, 1, 2], ['bez', 0.6, 4, 10], ['konserve', 0.55, 1, 3], ['gaz', 0.45, 1, 2], ['demir', 0.5, 20, 60], ['barut', 0.35, 20, 50], ['fisek', 0.3, 5, 12], ['m9', 0.35, 10, 24], ['disli', 0.4, 1, 3], ['boru', 0.35, 1, 2], ['yaycelik', 0.35, 1, 2], ['celik', 0.25, 15, 40], ['kor', 0.4, 2, 5], ['sayfa', 0.3, 1, 1], ['ilkyardim', 0.25, 1, 1], ['isaret', 0.12, 1, 1], ['korbomba', 0.06, 1, 1], ['cifte', 0.05, 1, 1]],
  kasa: [['tarama', 0.16, 1, 1], ['celik', 1, 60, 140], ['kor', 0.9, 6, 14], ['mtufek', 0.8, 15, 35], ['korbomba', 0.5, 1, 2], ['sayfa', 0.9, 1, 3], ['zimba', 0.4, 1, 1], ['mavzer', 0.35, 1, 1], ['zirh', 0.35, 1, 1], ['ilkyardim', 0.8, 1, 2], ['barut', 0.6, 60, 120], ['disli', 0.7, 3, 6], ['yaycelik', 0.6, 2, 4]],
  saglik: [['sargi', 0.95, 2, 4], ['ilkyardim', 0.45, 1, 1], ['konserve', 0.3, 1, 1]],
  zeplin: [['tarama', 0.3, 1, 1], ['mavzer', 0.35, 1, 1], ['zimba', 0.4, 1, 1], ['zirh', 0.4, 1, 1], ['kbaslik', 0.2, 1, 1], ['ktulum', 0.2, 1, 1], ['mtufek', 0.9, 20, 45], ['m9', 0.9, 30, 70], ['celik', 0.8, 40, 100], ['korbomba', 0.4, 1, 2], ['ilkyardim', 0.8, 1, 2], ['sayfa', 0.9, 1, 3], ['kor', 0.6, 4, 10]],
  kulgemi: [['tarama', 0.35, 1, 1], ['celik', 1, 60, 130], ['mtufek', 0.9, 20, 45], ['m9', 0.8, 30, 70], ['kor', 0.8, 5, 12], ['korbomba', 0.55, 1, 2], ['barut', 0.6, 50, 120], ['mavzer', 0.35, 1, 1], ['zimba', 0.4, 1, 1], ['zirh', 0.35, 1, 1], ['ilkyardim', 0.6, 1, 2], ['disli', 0.6, 3, 6], ['yaycelik', 0.55, 2, 4], ['sayfa', 0.7, 1, 2], ['gaz', 0.6, 2, 4], ['kbaslik', 0.15, 1, 1], ['ktulum', 0.15, 1, 1]],
  us0: [['m9', 0.5, 6, 16], ['demir', 0.6, 20, 50], ['sargi', 0.5, 1, 3], ['konserve', 0.6, 1, 2], ['disli', 0.4, 1, 2], ['yag', 0.4, 3, 8], ['bez', 0.4, 3, 8], ['ok', 0.35, 8, 18], ['fisek', 0.25, 3, 8], ['gaz', 0.25, 1, 2]],
  us1: [['demir', 0.95, 50, 120], ['barut', 0.7, 20, 60], ['m9', 0.7, 16, 36], ['fisek', 0.45, 6, 14], ['disli', 0.7, 2, 4], ['boru', 0.55, 1, 2], ['yaycelik', 0.55, 1, 2], ['sayfa', 0.45, 1, 1], ['ilkyardim', 0.4, 1, 1], ['celik', 0.3, 10, 25], ['kor', 0.4, 2, 5], ['bomba', 0.3, 1, 2], ['tabanca', 0.15, 1, 1], ['pala', 0.15, 1, 1]],
  us2: [['tarama', 0.14, 1, 1], ['demir', 0.9, 90, 190], ['celik', 0.75, 20, 60], ['barut', 0.7, 40, 100], ['m9', 0.75, 24, 50], ['mtufek', 0.5, 8, 20], ['fisek', 0.5, 8, 18], ['disli', 0.7, 2, 5], ['boru', 0.6, 1, 3], ['yaycelik', 0.6, 1, 3], ['sayfa', 0.8, 1, 2], ['kor', 0.6, 4, 9], ['ilkyardim', 0.6, 1, 2], ['cifte', 0.22, 1, 1], ['tabanca', 0.25, 1, 1], ['zirh', 0.14, 1, 1], ['barutf', 0.3, 1, 2]],
  us3: [['celik', 1, 60, 140], ['demir', 0.8, 120, 260], ['mtufek', 0.85, 16, 40], ['m9', 0.8, 40, 80], ['sayfa', 0.95, 1, 3], ['kor', 0.8, 6, 14], ['korbomba', 0.45, 1, 2], ['zimba', 0.4, 1, 1], ['mavzer', 0.32, 1, 1], ['zirh', 0.35, 1, 1], ['ilkyardim', 0.7, 1, 2], ['barut', 0.6, 60, 140], ['yaycelik', 0.6, 2, 4], ['boru', 0.6, 2, 4], ['kbaslik', 0.12, 1, 1], ['ktulum', 0.12, 1, 1]],
  kulcu: [['m9', 0.35, 4, 12], ['fisek', 0.2, 2, 6], ['bez', 0.4, 2, 5], ['konserve', 0.3, 1, 1], ['sargi', 0.3, 1, 1], ['kor', 0.25, 1, 2], ['sayfa', 0.08, 1, 1], ['maske', 0.1, 1, 1], ['posu', 0.06, 1, 1], ['disli', 0.25, 1, 2]],
};
export function rollLoot(table, luck = 1, rnd = Math.random) { const o = []; for (const [id, p, a, b] of LOOT[table] || []) if (rnd() < p * luck) o.push({ id, n: a + Math.floor(rnd() * (b - a + 1)) }); if (!o.length) { const e = LOOT[table][0]; o.push({ id: e[0], n: e[2] }); } return o; }
