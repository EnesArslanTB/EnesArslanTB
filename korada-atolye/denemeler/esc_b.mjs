export default async ({ key, say, wait, xd, p }) => {
  xd('mousemove', '350', '300'); xd('click', '1'); await say('click', 900);
  for (const k of ['m', 'j', 'q', 'h']) { await key(k); await say('key ' + k, 400); await key('Escape'); await say('>> Esc', 700); }
  await key('Escape'); await say('pause', 600); await p.evaluate(() => document.querySelector('[data-p=ayar]').click()); await say('settings page', 200); await key('Escape'); await say('>> Esc on the settings page', 600); await key('Escape'); await say('>> Esc on the first page', 700);
  await wait(700); await key('Tab'); await wait(300); xd('key', 'Escape'); await wait(60); await key('w', 300); await say('>> Esc then W at once', 600); await key('Tab'); await wait(60); await key('Escape', 60); await say('>> Tab and Esc very quickly', 900); await key('i'); await say('I', 400); await key('Tab'); await say('>> Tab closes', 600);
};
