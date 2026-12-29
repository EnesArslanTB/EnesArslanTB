// Who one is on the shared island: a name and a password, nothing else. The password never leaves this device and is not kept either: a long key is made out of name and password, and that is what is sent and remembered.
import { SUNUCU, SURUM } from './adres.js';
import { store } from '../core/settings.js';
import { host } from '../core/host.js';

const KEY = 'korada.hesap', P = new URLSearchParams(location.search), Q = P.get('sunucu') || '', near = /^ws:\/\/(127\.0\.0\.1|localhost)(:\d+)?$/.test(Q); // a server on this very computer may be named in the address, for tests
export const adres = near ? Q : SUNUCU, varMi = near || (!!SUNUCU && !!host); // varMi: is there a shared island for this game? A page in a browser has none, the application has
export const kok = (s) => s.toLocaleLowerCase('tr').normalize('NFKD').replace(/[\u0300-\u036f]/g, '').replace(/ı/g, 'i').replace(/[^\p{L}\p{N}]/gu, ''); // what a name is known by, the same line as in the server
export const hesap = () => { const h = store.get(KEY); return h && h.ad && h.key ? h : null; };
export const unut = () => store.del(KEY);
async function anahtar(ad, sifre) {
  const t = new TextEncoder(), k = await crypto.subtle.importKey('raw', t.encode(sifre.normalize('NFC')), 'PBKDF2', false, ['deriveBits']), b = await crypto.subtle.deriveBits({ name: 'PBKDF2', hash: 'SHA-256', salt: t.encode('kamoda:' + kok(ad)), iterations: 160000 }, k, 256);
  return btoa(String.fromCharCode(...new Uint8Array(b))).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}
export async function giris(ad, sifre) { // { ok: 1, ad, uid, yeni } or { ok: 0, neden, sn }; the first one who uses a name owns it
  ad = ad.trim().replace(/\s+/g, ' '); if ([...kok(ad)].length < 2) return { ok: 0, neden: 'ad' }; if ([...sifre].length < 4) return { ok: 0, neden: 'kisa' }; let r; try { const key = await anahtar(ad, sifre), c = new AbortController(), z = setTimeout(() => c.abort(), 15000), a = await fetch(adres.replace(/^ws/, 'http') + '/giris', { method: 'POST', body: JSON.stringify({ ad, key }), signal: c.signal }); r = await a.json(); clearTimeout(z); if (r.ok) store.set(KEY, { ad: r.ad, uid: r.uid, key }); } catch { return { ok: 0, neden: 'ulasma' }; } return r;
}
const parts = (v) => String(v).split('.').map((x) => +x || 0);
export const later = (a, b) => { const p = parts(a), q = parts(b); for (let i = 0; i < 3; i++) if ((p[i] || 0) !== (q[i] || 0)) return (p[i] || 0) > (q[i] || 0); return false; }; // is version a newer than b?
export async function durum() { // { kisi: how many are playing, yeni: a newer version than this one, or '', kendi: the program can fetch it by itself }, null when nobody answers
  if (!varMi) return null; try { const c = new AbortController(), z = setTimeout(() => c.abort(), 8000), r = await (await fetch(adres.replace(/^ws/, 'http') + '/durum', { signal: c.signal })).json(); clearTimeout(z); return { kisi: r.kisi | 0, yeni: r.son && later(r.son, SURUM) ? String(r.son).slice(0, 12) : '', kendi: !!host?.renews && !later(r.en || '0', host.version) }; } catch { return null; }
}
export const neden = (r) => { // what went wrong, in words
  switch (r.neden) { case 'ad': return 'Bu isim olmaz. 2 ile 16 harf arasında başka bir isim dene.'; case 'kisa': return 'Şifre en az 4 karakter olsun.'; case 'sifre': return 'Şifre yanlış. Bu ismi ilk kez kullanıyorsan başkası almış, başka bir isim dene.'; case 'bekle': return `Çok fazla denendi. ${r.sn || 60} saniye sonra yeniden dene.`; case 'dolu': return 'Bütün adalar dolu. Birazdan yeniden dene.'; case 'surum': case 'anahtar': return 'Bu sürüm eski kaldı. Online oynamak için oyunun yeni sürümünü indir.'; case 'cift': return 'Hesabına başka bir yerden girildi.'; case 'atildi': return `Adanın yöneticisi seni oyundan çıkardı. ${Math.max(1, Math.ceil((r.sn || 0) / 60))} dakika sonra yeniden girebilirsin.`; case 'yasak': return 'Bu hesap yasaklandı, adaya giremez.'; default: return 'Sunucuya ulaşılamadı. İnternetini denetleyip yeniden dene.'; }
};
