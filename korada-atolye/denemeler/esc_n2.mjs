export default async ({ key, say, wait, xd }) => {
  xd('mousemove', '350', '300'); xd('click', '1'); await wait(11000); await say('click', 300);
  for (const [n, k] of [['E', 'e'], ['E again', 'e'], ['Tab', 'Tab'], ['Tab again', 'Tab'], ['Q', 'q'], ['Q again', 'q'], ['E', 'e'], ['Tab from the bag', 'Tab'], ['E from the map', 'e'], ['Esc', 'Escape']]) { await key(k); await say(n, 600); }
};
