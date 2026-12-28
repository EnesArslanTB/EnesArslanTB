export default async ({ key, say, wait, xd, p }) => {
  xd('mousemove', '350', '300'); xd('click', '1'); await wait(11000); await key('Escape'); await say('Esc on the main screen', 900); await p.evaluate(() => document.querySelector('.menu [data-p=rehber]').click()); await say('guide from the pause menu', 900); await wait(700); await key('Escape', 100); await say('Esc in the guide', 900);
};
