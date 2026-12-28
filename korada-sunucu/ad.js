// Names people may use. Letters of any language, digits and a few signs, 2 to 16 of them, and none of the ugly words.
const WHOLE = ['am', 'amk', 'aq', 'amq', 'oc', 'pic', 'sik', 'got', 'sikko', 'yarak', 'tasak', 'dalyarak', 'cum', 'ass', 'tit', 'tits', 'fag', 'slut', 'sex', 'seks', 'admin', 'moderator', 'sunucu', 'korada'], PART = ['orospu', 'orusbu', 'siktir', 'sikerim', 'sikey', 'sikis', 'sikici', 'amcik', 'aminako', 'amina', 'yarrak', 'yarrag', 'gavat', 'ibne', 'pezevenk', 'kahpe', 'kaltak', 'gotveren', 'gotune', 'puşt', 'pust', 'surtuk', 'fahise', 'tecavuz', 'fuck', 'nigger', 'nigga', 'cunt', 'whore', 'bitch', 'faggot', 'pussy', 'penis', 'vajina', 'vagina', 'porno', 'porn', 'hitler', 'nazi', 'rapist', 'pedo'];
const plain = (s) => s.toLocaleLowerCase('tr').normalize('NFKD').replace(/[\u0300-\u036f]/g, '').replace(/ı/g, 'i').replace(/[01345789@$!]/g, (c) => ({ 0: 'o', 1: 'i', 3: 'e', 4: 'a', 5: 's', 7: 't', 8: 'b', 9: 'g', '@': 'a', $: 's', '!': 'i' })[c]);
export const adTemizle = (s) => s.normalize('NFC').replace(/[^\p{L}\p{N} _.\-]/gu, '').replace(/\s+/g, ' ').trim().slice(0, 16).trim();
export function adOlur(name) {
  if ([...name].length < 2 || !/\p{L}|\p{N}/u.test(name)) return false; const p = plain(name), one = p.replace(/[^a-z]/g, ''), thin = one.replace(/(.)\1+/g, '$1');
  if (PART.some((w) => one.includes(w) || thin.includes(w.replace(/(.)\1+/g, '$1')))) return false; return ![...p.split(/[^a-z]+/), one, thin].some((w) => WHOLE.includes(w));
}
