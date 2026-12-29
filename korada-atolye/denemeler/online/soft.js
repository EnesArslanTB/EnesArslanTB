// one part of the game fails with every frame: the rest must go on, and the notes must stay few
const L = [], W = console.error, H = K.horses.update, D = K.fx.update; console.error = (...x) => { L.push(x.map((v) => String(v?.stack || v).slice(0, 160)).join(' ')); }; let n = 0, m = 0; K.soft = true;
K.horses.update = () => { n++; throw new Error('deneme at'); }; K.fx.update = () => { m++; null.x; }; let out = '';
try { const p = [...K.player.pos]; KEY('KeyW', true); for (let i = 0; i < 90; i++) K.frame(1 / 30); KEY('KeyW', false); out = `walked ${Math.hypot(K.player.pos[0] - p[0], K.player.pos[2] - p[2]).toFixed(1)} m, horses failed ${n}, effects failed ${m}, notes ${L.length}: ${JSON.stringify(L.slice(0, 4))}`; } catch (e) { out = 'STOPPED ' + e.stack; }
K.horses.update = H; K.fx.update = D; console.error = W; K.soft = false; delete K.horses.update; delete K.fx.update; K.frame(1 / 30); return out;
