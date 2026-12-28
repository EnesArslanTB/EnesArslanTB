//# phone bag
K.ui.touch(); const I = K.inv; for (const [id, n] of [['balta_tas', 1], ['odun', 480], ['tas', 320], ['bez', 26], ['demir', 90], ['komur', 40], ['mizrak', 1], ['plan', 1], ['cekic', 1], ['yay', 1], ['ok', 24], ['sargi', 3], ['et_cig', 5], ['ates', 1], ['sayfa', 2], ['kor', 7], ['yag', 14], ['deri', 22]]) I.add(id, n, { quiet: true }); K.ui.show(K.ui.roll); await run(0.3); return innerWidth + 'x' + innerHeight;
//# phone picked
K.ui.roll.pick = { k: 'bag', i: 1, B: K.inv.bag }; K.ui.roll.draw(); await run(0.2); return document.querySelector('.info').innerText.slice(0, 120);
//# phone guide
K.ui.roll.pick = null; document.querySelector('.tabs [data-a=rehber]').click(); await run(0.2); document.querySelector('[data-w=demir]').click(); await run(0.2); return document.querySelectorAll('.recs button').length;
//# phone play
K.ui.close(); K.inv.seen.clear(); K.inv.give('lif', 12); K.inv.give('konserve', 1); K.inv.sel = 1; K.inv.changed(); await run(0.4); return document.querySelector('#held').innerText;
