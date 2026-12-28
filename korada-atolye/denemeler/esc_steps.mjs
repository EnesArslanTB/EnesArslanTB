export default async ({ key, say, wait, xd }) => {
  xd('mousemove', '350', '300'); xd('click', '1'); await say('after the first click', 900);
  for (const hold of [40, 90, 200]) { console.log('--- Esc held for', hold); await key('Tab'); await say('Tab opens the bag', 400); await key('Escape', hold); await say('Esc in the bag', 900); await wait(1500); await say('a moment later', 100); xd('click', '1'); await say('click', 700); const s = await key('x'); void s; await wait(200); }
};
