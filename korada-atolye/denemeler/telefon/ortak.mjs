// a phone and a computer on one island, in one picture each: node ortak.mjs
import { y, a, ok, end, wait, LOOP } from './duo.mjs'; const S = '/tmp/claude-0/s/501060920150/scratchpad/yk/h/';
await Promise.all([y(LOOP), a(LOOP)]); const both = (f) => Promise.all([y(f), a(f)]);
await both(`K.noWild = true; K.player.god = true; K.wx.hour = 10; return 1;`);
await y(`K.player.spawn(70, 352, 0); return 1;`); await a(`K.player.spawn(70, 346.5, Math.PI); return 1;`); await wait(2500);
console.log(JSON.stringify(await both(`const O = [...K.net.others.l.values()][0]; look(O.pos[0], O.pos[1] + 1.25, O.pos[2]); return { n: K.net.others.l.size, ad: O.name, d: +O.d.toFixed(2), saat: K.wx.hour, yer: (K.ter.there?.()??0), hata: (K.faults||[]) };`)));
await wait(11000); const snap = (n) => `window.REAL = false; await new Promise((f) => setTimeout(f, 80)); const O = [...K.net.others.l.values()][0]; K.skip = false; K.pipe.first = true; K.jump = true; for (let i = 0; i < 6; i++) { K.frame(1 / 60); await new Promise((f) => setTimeout(f)); } await PAGE('${S}${n}.png'); const t = document.querySelector('#names span'); window.REAL = true; window.LOOPS = false; return { ad: t?.textContent, gor: t?.style.opacity, hata: (K.faults||[]) };`;
console.log(JSON.stringify(await y(snap('son_pc'), 100))); console.log(JSON.stringify(await a(snap('son_tel'), 100))); end();
