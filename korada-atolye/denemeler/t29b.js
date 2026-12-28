//# first find
const I = K.inv; I.seen.clear(); I.give('lif', 12); I.give('konserve', 1); I.give('disli', 2); await run(0.3); const first = document.querySelector('#feed').innerText; return first;
//# in the hand
const I = K.inv; for (const [id, n] of [['balta_tas', 1], ['odun', 480], ['tas', 320], ['bez', 26], ['demir', 90], ['komur', 40], ['mizrak', 1], ['plan', 1], ['cekic', 1], ['yay', 1], ['ok', 24], ['sargi', 3], ['et_cig', 5], ['ates', 1], ['sayfa', 2], ['kor', 7], ['yag', 14], ['deri', 22]]) I.add(id, n, { quiet: true }); I.sel = I.belt.s.findIndex((s) => s?.id === 'balta_tas'); I.changed(); await run(0.2); return document.querySelector('#held').innerText;
//# bag with E, card on the wood
KEY('KeyE', true); await run(0.2); KEY('KeyE', false); const open = K.ui.panel === K.ui.roll; const c = [...document.querySelectorAll('.roll .pk')].find((x) => x.dataset.tip === 'odun'), b = c.getBoundingClientRect(); c.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, clientX: b.x + b.width / 2, clientY: b.y + b.height / 2 })); await run(0.2); return { open, tip: document.querySelector('#tip').innerText, w: document.querySelector('#tip').offsetWidth, stats: document.querySelector('.stats').innerText.replace(/\n/g, ' ') };
//# card on quick crafting
const c = [...document.querySelectorAll('.named > div')].find((x) => x.dataset.tip === 'ates') || document.querySelector('.named > div'), b = c.getBoundingClientRect(); c.dispatchEvent(new PointerEvent('pointermove', { bubbles: true, clientX: b.x + b.width / 2, clientY: b.y + b.height / 2 })); await run(0.2); return document.querySelector('#tip').innerText;
//# picked item
const c = [...document.querySelectorAll('.roll .pk')].find((x) => x.dataset.tip === 'balta_tas'), i = +c.dataset.i, k = c.dataset.b; K.ui.tip.hide(); K.ui.roll.pick = { k, i, B: K.ui.roll.boxOf(k) }; K.ui.roll.draw(); await run(0.2); return document.querySelector('.info').innerText;
//# guide
K.ui.roll.pick = null; document.querySelector('.tabs [data-a=rehber]').click(); await run(0.2); document.querySelector('[data-w=demir]').click(); await run(0.2); return { n: document.querySelectorAll('.recs button').length, text: document.querySelector('.recipe').innerText };
//# to the workshop from the guide
document.querySelector('[data-w=balta]').click(); document.querySelector('[data-a=tarif]').click(); await run(0.2); return { side: K.ui.roll.side, rec: K.ui.roll.rec, text: document.querySelector('.recipe').innerText.slice(0, 300) };
//# keys
const o = []; const press = async (c) => { KEY(c, true); await run(0.1); KEY(c, false); await run(0.05); const p = K.ui.panel; return !p ? '-' : p === K.ui.roll ? 'bag:' + K.ui.roll.side : p === K.ui.map ? 'map' : p === K.ui.menus ? 'menu' : p === K.ui.book ? 'book' : '?'; }; for (const c of ['Escape', 'KeyE', 'KeyE', 'Tab', 'Tab', 'KeyE', 'Tab', 'KeyE', 'Escape', 'KeyJ', 'Escape', 'KeyQ', 'KeyQ', 'KeyM', 'Escape', 'Escape', 'KeyE', 'Escape', 'KeyF', 'KeyT']) o.push(c + ' > ' + await press(c)); return o;
