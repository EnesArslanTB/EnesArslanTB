// What people write to each other. oda.js passes it on (letter i); nothing of it is kept anywhere.
//
// A game says:  ['i', 0 | 1, text]  to everybody on the island | to the own team
// It hears:     ['i', pid, 0 | 1, text]  somebody has written; whoever wrote it hears it too, the way the others see it      ['i', 0, why]  not passed on: 'hizli' too much at once, 'takim' there is no team
// Ugly words and addresses of web pages are covered with stars. It looks at how Turkish is really typed: "sıkıntı yok", "götür", "amin" and "sikinti" (without the Turkish letters) stay as they are.
export const UZUN = 120; // letters
const ILK = 4, SAN = 1500; // so many at once, then one every so many ms

const WEB = /(?:https?:\/\/|www\.)\S+|[^\s.]+(?:\.[^\s.]+)*\.(?:com|net|org|info|gg|io|me|tv|xyz|ru|tk|biz)(?:\.tr)?(?:\/\S*)?(?=$|[\s,;:!?)])/giu;
const HARF = { 0: 'o', 1: 'i', 3: 'e', 4: 'a', 5: 's', 7: 't', 8: 'b', 9: 'g', '@': 'a', $: 's', '!': 'i' }; // written instead of letters
const BAS = ['orospu', 'orosbu', 'orusbu', 'orispu', 'amcik', 'amcık', 'amina', 'amına', 'yarrak', 'yarrag', 'gavat', 'ibne', 'pezeven', 'kahpe', 'kaltak', 'gotver', 'gotlek', 'surtuk', 'fahise', 'tecavuz', 'kerhane', 'dalyarak', 'sıktır', 'fuck', 'fck', 'nigger', 'nigga', 'cunt', 'whore', 'bitch', 'faggot', 'pussy', 'blowjob', 'vajina', 'vagina', 'porn', 'hitler', 'rapist', 'pedofil', 'pedophil', 'motherf', 'asshole']; // words that begin like this
const TAM = new Set(['amk', 'amq', 'aq', 'mk', 'yarak', 'tasak', 'tasaklar', 'cum', 'ass', 'tit', 'tits', 'fag', 'slut', 'dick', 'sex', 'seks', 'penis', 'rape', 'nazi', 'naziler', 'kys']); // only these words themselves
const TURKCE = new Set(['göt', 'götü', 'götün', 'götüm', 'götüne', 'götünü', 'götler', 'oç']); // told apart from other words by their Turkish letters: got, pic, oc
const SIK = /^sik(?:t(?=i)|er|ey|em|ec|is$|im|iyi|ik|in(?!ti)|s[ei]|ko|me|le|$)/;
const tek = (s) => s.replace(/(.)\1+/g, '$1');

export function kotu(w) { const l = w.split(/[^\p{L}\p{N}@$!]+/u).filter((s) => s.length > 1); return biri(w) || l.some(biri); } // whether this is a word nobody needs, or has one in it behind a dash or the like
function biri(w) {
  const s = w.replace(/^[^\p{L}\p{N}@$]+|[^\p{L}\p{N}@$]+$/gu, ''); if (!/\p{L}/u.test(s)) return false;
  const low = s.toLocaleLowerCase('tr').normalize('NFC').replace(/[01345789@$!]/g, (c) => HARF[c]).replace(/[^\p{L}]/gu, ''), p = low.normalize('NFD').replace(/[\u0300-\u036f]/g, ''), t = tek(p); // p: without the marks on the letters, but ı stays ı
  return TURKCE.has(low) || low.startsWith('piç') || low.startsWith('puşt') || TAM.has(p) || TAM.has(t) || SIK.test(p) || SIK.test(t) || BAS.some((b) => p.startsWith(b) || t.startsWith(b));
}
const yildiz = (w) => '*'.repeat([...w].length);
export function soz(text) { // what the others get to read
  const s = text.normalize('NFC').replace(/[\p{C}\p{Zl}\p{Zp}]/gu, ' ').replace(/\p{M}{3,}/gu, '').replace(/\s+/g, ' ').trim(), l = [...s].slice(0, UZUN).join('').trim().replace(WEB, '***').split(' ');
  for (let i = 0; i < l.length; i++) { let n = i; while (n < l.length && [...l[n]].length === 1) n++; if (n - i > 2 && kotu(l.slice(i, n).join(''))) for (let k = i; k < n; k++) l[k] = '*'; if (n > i + 1) { i = n - 1; continue; } if (kotu(l[i])) l[i] = yildiz(l[i]); } // letters with spaces between them are read as one word
  return l.join(' ');
}
export function yazabilir(c, now) { c.soz = Math.min(ILK, (c.soz ?? ILK) + (now - (c.sozT ?? now)) / SAN); c.sozT = now; if (c.soz < 1) return false; c.soz--; return true; } // not more than one can read
