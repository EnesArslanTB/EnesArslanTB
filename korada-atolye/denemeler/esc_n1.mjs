export default async ({ key, say, wait, xd }) => {
  xd('mousemove', '350', '300'); xd('click', '1'); await wait(11000); await say('click', 300);
  for (const [n, k] of [['Tab', 'Tab'], ['E', 'e'], ['J', 'j']]) { await key(k); await say(n, 700); await key('Escape', 120); await say('>> Esc', 700); }
  await key('Escape'); await say('>> Esc on the main screen', 800);
};
