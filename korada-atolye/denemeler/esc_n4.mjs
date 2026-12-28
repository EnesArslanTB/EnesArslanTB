export default async ({ key, say, wait, xd, p, shot }) => {
  xd('mousemove', '350', '300'); xd('click', '1'); await wait(10000); await key('e'); await say('E', 700); await key('Escape', 120); await say('Esc', 700); await key('Tab'); await say('Tab', 700); await key('Tab'); await say('Tab again', 600);
  console.log(JSON.stringify(await p.evaluate(() => { const K = window.KORADA; return { pos: K.player.pos.map(Math.round), title: document.querySelector('#title,#place')?.innerText, items: K.inv.bar.filter(Boolean).map((s) => s.id) }; })));
};
