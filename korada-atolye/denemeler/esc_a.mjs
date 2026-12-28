export default async ({ key, say, wait, xd }) => {
  xd('mousemove', '350', '300'); xd('click', '1'); await say('click', 900);
  for (const hold of [40, 100, 300]) { await key('Tab'); await say('Tab', 400); await key('Escape', hold); await say('>> Esc in the bag, held ' + hold, 700); await wait(600); }
  await key('Escape'); await say('>> Esc on the main screen', 700); await key('Escape'); await say('>> Esc in the pause menu', 700); await wait(500); await key('Escape'); await say('>> Esc on the main screen again', 700); await key('Escape', 300); await say('>> and back', 700);
};
