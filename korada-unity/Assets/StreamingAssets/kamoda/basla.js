// Chooses the language and starts the game: ?dil=tr or ?dil=en, then the choice made on the first page, then the languages of the browser. js/ is the game in Turkish, js-en/ the English edition made from it by korada-dil/dil.mjs.
(() => {
  let d = new URLSearchParams(location.search).get('dil');
  try { d = d || JSON.parse(localStorage.getItem('korada.dil')); } catch { /* no storage here */ }
  if (d !== 'tr' && d !== 'en') d = ((navigator.languages || [navigator.language]).map((l) => String(l).slice(0, 2).toLowerCase()).find((l) => l === 'tr' || l === 'en')) || 'en';
  document.documentElement.lang = d;
  document.querySelector('#load p').textContent = d === 'tr' ? 'Volkanik bir adada hayatta kal, üssünü kur, sönmüş feneri yeniden yak.' : 'Survive a volcanic island, build your base, relight the dead lighthouse.';
  document.getElementById('loadtext').textContent = d === 'tr' ? 'Ada yükleniyor' : 'Loading the island';
  import(d === 'tr' ? './js/main.js' : './js-en/main.js').catch((e) => { // a file is missing or this browser is too old
    const t = (d === 'tr' ? 'Oyun yüklenemedi: ' : 'The game could not be loaded: ') + (e?.message || e); console.error(e);
    document.getElementById('load').classList.add('bad'); document.getElementById('loadtext').textContent = t; window.KORADA_APP?.tell?.('hata', t);
  });
})();
