// The journal: small tasks that teach the island, then the story of the lighthouse. Each task counts one kind of event.
import { ITEMS } from './items.js';

export const PLACES = { wreck: 'Batık', lighthouse: 'Fener Adacığı', village: 'Sessiz Liman', salt: 'Tuzla', observatory: 'Rasathane', geo: 'Buhar Santrali', mine: 'Bazalt Ocağı', airship: 'Düşen Zeplin', camp1: 'Dere Kampı', camp2: 'Yamaç Kampı', camp3: 'Yarık Kampı', chapel: 'Yıkık Şapel', radio: 'Telsiz İstasyonu', spring: 'Kükürt Kaynağı', cove: 'Kuzey Burnu', crater: 'Kor Krateri', kervan: 'Takas Kampı', marti: 'Martı Kayası' };
const got = (id) => ({ got: (e) => (e.id === id ? e.n : 0) }), made = (id) => ({ made: (x) => +(x === id) }), placed = (id) => ({ placed: (D) => +(D.id === id) });
// k: id, t: title, d: how to do it, p: the same on a phone, which has buttons instead of keys, n: how many, on: {event: fn → progress}
export const how = (x, pad) => (pad && x.p) || x.d;
export const CHAPTERS = [
  { t: 'Kıyıya vuran', d: 'Gemin battı, dalgalar seni kara kumsala attı. Önce geceyi çıkarman gerek.', q: [
    { k: 'ara', t: 'Kumsaldaki sandıkları ara', d: 'Sandığa bak ve F tuşuna bas. En yakın sandığın yönü ekranın üstündeki pusulada yazar.', p: 'Sandığa bak ve El düğmesine bas. En yakın sandığın yönü ekranın üstündeki pusulada yazar.', n: 2, on: { searched: () => 1 } },
    { k: 'arac', t: 'Eski yoldaki araçları ara', d: 'Eski yol bütün adayı dolaşır. Terk edilmiş araçların bagajına, kabinine ve kasasına F ile bak. En yakını pusulada yazar.', p: 'Eski yol bütün adayı dolaşır. Terk edilmiş araçların bagajına, kabinine ve kasasına El düğmesiyle bak. En yakını pusulada yazar.', n: 2, on: { searched: (C) => +!!C?.car } },
    { k: 'odun', t: 'Odun topla', d: 'Ağaca, kütüğe ya da sahildeki tomruğa kürekle vur. Aynı çentiğe vurdukça daha çok odun çıkar.', n: 120, on: got('odun') },
    { k: 'lif', t: 'Lif otu topla', d: 'Uzun, açık yeşil bitkiye bak ve F tuşuna bas.', p: 'Uzun, açık yeşil bitkiye bak ve El düğmesine bas.', n: 30, on: got('lif') },
    { k: 'tas', t: 'Taş kır', d: 'Yerdeki kayalara kürekle vur.', n: 80, on: got('tas') },
    { k: 'balta', t: 'Taş balta yap', d: 'E tuşuyla envanteri aç, sağdaki hızlı üretimden Taş baltaya tıkla.', p: 'Çantayı aç, sağdaki hızlı üretimden Taş baltaya dokun.', n: 1, on: made('balta_tas') },
    { k: 'kazma', t: 'Taş kazma yap', d: 'Kazma kayayı kürekten iki kat hızlı kırar.', n: 1, on: made('kazma_tas') },
    { k: 'ates', t: 'Kamp ateşi yak', d: 'Envanterde Kamp ateşini üret. Kemerdeki numarasına bas, sol tıkla yere koy. F ile aç, içine odun koy, T ile yak.', p: 'Çantada Kamp ateşini üret. Kemerde ona dokun, Vur düğmesiyle yere koy. El düğmesiyle aç, içine odun koy, İkinci düğmeyle yak.', n: 1, on: { lit: (D) => +(D.id === 'ates') } },
    { k: 'pisir', t: 'Ateşte yemek pişir', d: 'Yumru, balık ya da çiğ eti ateşin tavasına koy. Otlar bazen yumru verir.', n: 1, on: { cooked: (x) => +!!ITEMS[x].eat } } ] },
  { t: 'Dört duvar', d: 'Geceleri kurtlar ve Külcüler dolaşır. Kendine bir üs kur.', q: [
    { k: 'plan', t: 'Yapıcı yap', d: 'Envanterde üret, kemerdeki numarasına basıp eline al. Sağ tık parça menüsünü açar, sol tık yerleştirir, R döndürür.', p: 'Çantada üret, kemerde ona dokunup eline al. Nişan düğmesi parça menüsünü açar, Vur düğmesi yerleştirir, Doldur düğmesi döndürür.', n: 1, on: made('plan') },
    { k: 'temel', t: 'Zemin koy', d: 'Kare ve üçgen zeminler birbirine kenarından yapışır.', n: 1, on: { built: (p) => +(p.type === 'temel' || p.type === 'ucgen') } },
    { k: 'duvar', t: 'Duvarları dik', d: 'Bir kenara kapı koymayı unutma.', n: 4, on: { built: (p) => +(p.type === 'duvar' || p.type === 'kapi' || p.type === 'kapig' || p.type === 'pencere') } },
    { k: 'tavan', t: 'Tavanı ört ve kapıyı tak', d: 'Tavan ya da çatı yağmur yerine kurdu dışarıda tutar.', n: 2, on: { built: (p) => +(p.type === 'tavan' || p.type === 'tavanu' || p.type === 'cati' || p.type === 'kapik' || p.type === 'kapic') } },
    { k: 'cekic', t: 'Tamirciyle bir parçayı geliştir', d: 'Tamirciyi taş ve demirle yap, duvara bak ve sağ tıkla. Demir, yoldaki hurda araçlardan sökülür.', p: 'Tamirciyi taş ve demirle yap, duvara bak ve Nişan düğmesine bas. Demir, yoldaki hurda araçlardan sökülür.', n: 1, on: { upgraded: () => 1 } },
    { k: 'uyku', t: 'Uyku tulumu ser', d: 'Ölürsen burada uyanırsın. Gece uyuyup sabahı getirebilirsin.', n: 1, on: { placed: (D) => +(D.id === 'uyku' || D.id === 'yatak') } },
    { k: 'takas', opt: true, t: 'Takas Kampına uğra ve bir takas yap', d: 'Adanın güney kıyısında, yolun kenarındaki bayraklı kapının ardında gezginler var. Orada silah çekilmez, malzeme verip eşya alırsın.', n: 1, on: { traded: () => 1 } },
    { k: 'deniz', opt: true, t: 'Martı Kayasına kürek çek', d: 'Adanın güneyinde, denizin ortasında bir kaya var. Kıyıda duran bir kayığa bakıp F ile suya it, sonra bin ve W ile kürek çek.', p: 'Adanın güneyinde, denizin ortasında bir kaya var. Kıyıda duran bir kayığa bakıp El düğmesiyle suya it, sonra bin ve çubukla kürek çek.', n: 1, on: { found: (z) => +(z === 'marti') } },
    { k: 'yilki', opt: true, t: 'Bir yılkı atını kendine alıştır', d: 'Adanın güneyindeki düzlükte atlar otlar, yanına gidince kaçmazlar. F ile kök, mantar ya da mersin ver. Üç dört lokmada alışır.', p: 'Adanın güneyindeki düzlükte atlar otlar, yanına gidince kaçmazlar. El düğmesiyle kök, mantar ya da mersin ver. Üç dört lokmada alışır.', n: 1, on: { tamed: () => 1 } },
    { k: 'ocak', t: 'Kor Ocağı kur ve yak', d: 'Temelin üstüne kurulur. İçinde yakıt oldukça üssün çürümez.', n: 1, on: { lit: (D) => +(D.id === 'ocak') } } ] },
  { t: 'Demir ve duman', d: 'Taş aletle bu ada geçilmez. Eski keşif heyetinin bıraktıklarını bul.', q: [
    { k: 'tezgah', t: 'Tezgâh kur', d: 'Yanındayken yeni tarifler açılır.', n: 1, on: placed('tezgah1') },
    { k: 'firin', t: 'Eritme ocağında demir erit', d: 'Pas renkli kayalardan cevher çıkar, ocağa yakıtla birlikte koy.', n: 40, on: { cooked: (x) => +(x === 'demir') } },
    { k: 'alet', t: 'Demir balta ya da demir kazma yap', d: 'Demir alet iki kat hızlı çalışır.', n: 1, on: { made: (x) => +(x === 'balta' || x === 'kazma') } },
    { k: 'yer', t: 'Üç harabe keşfet', d: 'Pusulada uzaktaki yapıları izle. Haritayı Tab ile aç.', p: 'Pusulada uzaktaki yapıları izle. Harita düğmesi bütün adayı gösterir.', n: 3, on: { found: () => 1 } },
    { k: 'us', opt: true, t: 'Bir Külcü üssünü ele geçir', d: 'Bayraklı yapılar. Dışarıda dolaşan reisin üstünde kapıların anahtarı var. Nöbetçileri yen, ocaklarını söndür, üs senin olsun.', n: 1, on: { claimed: () => 1 } },
    { k: 'kamyon', opt: true, t: 'Bozuk bir kamyonu tamir et', d: 'Yol kenarında, yanında alet çantası duran kamyonlar vardır. Demir, dişli, boru ve yağla yeniden çalışırlar, depoya gaz yağı konur.', n: 1, on: { fixed: () => 1 } },
    { k: 'kanat', opt: true, t: 'Keşif heyetinin otojirini havalandır', d: 'Biri Tuzlada, biri Funda Düzlüğünde, çizgili rüzgâr tulumunun yanında durur. Çelik, dişli, halat, bez ve yağla onarılır. Düz yerde hızlan, sonra Boşluk ile kalk.', p: 'Biri Tuzlada, biri Funda Düzlüğünde, çizgili rüzgâr tulumunun yanında durur. Çelik, dişli, halat, bez ve yağla onarılır. Düz yerde hızlan, sonra yukarı ok düğmesiyle kalk.', n: 1, on: { flew: () => 1 } },
    { k: 'sokum', opt: true, t: 'Söküm makinesinde eşya parçala', d: 'Köyde, madende, telsiz istasyonunda ve buhar santralinde birer tane durur. Fazla alet ve silahlardan demir ve parça çıkarır, gürültüsü etraftakileri çeker.', n: 1, on: { scrapped: () => 1 } },
    { k: 'sayfa', t: 'Kâşif sayfası bul', d: 'Harabelerdeki masalarda ve sandıklarda. Sayfalar usta tariflerini açar.', n: 2, on: got('sayfa') },
    { k: 'kor', t: 'Dağın Nefesi sırasında kor taşı topla', d: 'Dağ homurdandığında gökten kor taşları düşer. Kazmayla kır, sönmeden yetiş.', n: 3, on: got('kor') },
    { k: 'demirci', t: 'Demirci tezgâhı kur', d: 'Tüfek, zırh ve çelik burada yapılır.', n: 1, on: placed('tezgah2') } ] },
  { t: 'Sönen fener', d: 'Fener yanarsa açıktan geçen gemiler adayı görür.', q: [
    { k: 'fener', t: 'Fenerin tepesine çık ve düzeneğe bak', d: 'Fener Adacığı güneybatı kıyısında. Merdiven içeriden yukarı çıkar.', n: 1, on: { lampseen: () => 1 }, at: 'lighthouse' },
    { k: 'mercek', t: 'Rasathaneden fener merceğini al', d: 'Kuzeydoğudaki kubbeli yapı. Külcüler nöbet tutuyor.', n: 1, on: { part: (x) => +(x === 'mercek') }, at: 'observatory' },
    { k: 'bobin', t: 'Buhar Santralinden bobini al', d: 'Santralin nöbetçileri zırhlı ve silahlı.', n: 1, on: { part: (x) => +(x === 'bobin') }, at: 'geo' },
    { k: 'kulgemi', opt: true, t: 'Kül Gemisini düşür', d: 'Külcülerin uçan gemisi iki üç günde bir adanın üstünde dolaşır. Silahın elindeyse seni avlar. İki yandaki motorlarını vur ya da otojirle üstüne bomba bırak, enkazındaki sandıklar senin olsun.', n: 1, on: { shipdown: () => 1 } },
    { k: 'cekirdek', t: 'Kraterin tabanından kor çekirdeğini al', d: 'Kraterin içi zehirli gaz dolu, gaz maskesi olmadan inme.', n: 1, on: { part: (x) => +(x === 'cekirdek') }, at: 'crater' },
    { k: 'tak', t: 'Üç parçayı fenere yerleştir', d: 'Parçalar çantandayken fener düzeneğine F ile bas.', p: 'Parçalar çantandayken fener düzeneğine bakıp El düğmesine bas.', n: 3, on: { lampset: () => 1 }, at: 'lighthouse' },
    { k: 'yak', t: 'Akşam feneri yak ve jeneratörü koru', d: 'Işığı gören bütün Külcüler gelecek. Cephane ve sargı hazırla.', n: 1, on: { lamplit: () => 1 }, at: 'lighthouse' } ] },
];
export const word = (e, x) => (e === 'built' ? x.type : e === 'placed' || e === 'lit' ? x.id : e === 'searched' ? (x?.car ? 'arac' : '') : typeof x === 'string' ? x : ''); // an event as one word, to tell another game of it
export const thing = (e, w) => (e === 'built' ? { type: w } : e === 'placed' || e === 'lit' ? { id: w } : e === 'searched' ? { car: w === 'arac' } : w); // and back, as much of it as the tasks look at
export class Quests {
  constructor(G) { this.G = G; this.p = {}; const E = new Set(); for (const c of CHAPTERS) for (const q of c.q) for (const e in q.on) E.add(e); for (const e of E) G.on(e, (...a) => this.feed(e, a)); this.ch = 0; }
  done(q) { return (this.p[q.k] || 0) >= q.n; }
  chapterDone(i) { return CHAPTERS[i].q.every((q) => q.opt || this.done(q)); } // side tasks never hold the story up
  get chapter() { for (let i = 0; i < CHAPTERS.length; i++) if (!this.chapterDone(i)) return i; return CHAPTERS.length; }
  feed(e, a) {
    const G = this.G; for (let c = 0; c < CHAPTERS.length; c++) for (const q of CHAPTERS[c].q) { const f = q.on[e]; if (!f || this.done(q)) continue; const k = f(...a) || 0; if (!k) continue; const was = this.chapterDone(c); this.p[q.k] = Math.min(q.n, (this.p[q.k] || 0) + k); if (this.done(q)) { G.emit('task', q); if (c <= this.ch) { G.ui.toast(q.t, 'task'); G.audio.play('gorev', null, 0.5); } if (!was && this.chapterDone(c) && c === this.ch) { this.ch = this.chapter; const n = CHAPTERS[this.ch]; if (n) G.later(2.6, () => G.ui.title(n.t, n.d)); } } G.ui.questDirty = true; }
  }
  current(n = 2) { const c = CHAPTERS[this.ch = this.chapter]; if (!c) return []; return c.q.filter((q) => !this.done(q)).sort((a, b) => !!a.opt - !!b.opt).slice(0, n); }
  near(car) { // the closest place that has not been searched yet
    const G = this.G, p = G.player.pos; let b = null, bd = 1e9; for (const C of G.sites.crates) { if (!!C.car !== car || C.box || C.lock || (C.site !== 'yol' && C.site !== 'spawn')) continue; const d = (C.x - p[0]) ** 2 + (C.z - p[2]) ** 2; if (d < bd) { bd = d; b = C; } } return b;
  }
  goals() { const o = [], P = this.G.isl.pos; if (this.chapter === 0) for (const [k, car, t] of [['ara', false, 'Sandık'], ['arac', true, 'Terk edilmiş araç']]) if (!this.done(CHAPTERS[0].q.find((q) => q.k === k))) { const C = this.near(car); if (C) o.push({ x: C.x, z: C.z, t }); } if (this.chapter < 3 && !this.p.fener) return o; for (const q of CHAPTERS[3].q) if (q.at && !this.done(q)) { if (q.k === 'tak' && !(this.done(CHAPTERS[3].q[1]) || this.done(CHAPTERS[3].q[2]) || this.done(CHAPTERS[3].q[3]))) continue; if (q.k === 'yak' && !this.p.tak) continue; const p = q.at === 'crater' ? [-70, 0, -300] : P[q.at]; if (!o.some((g) => g.x === p[0])) o.push({ x: p[0], z: p[2], t: PLACES[q.at] }); if (q.k === 'fener') break; } return o; }
  save() { return this.p; } load(p) { this.p = { ...(p || {}) }; this.ch = this.chapter; }
}
