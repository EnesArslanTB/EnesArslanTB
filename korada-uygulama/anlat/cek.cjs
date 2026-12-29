// node cek.cjs : draws nasil-acilir.html, the page a player forwards to friends, into "NASIL ACILIR.png"
const { chromium } = require('playwright'), path = require('path');
(async () => {
  const b = await chromium.launch(), p = await b.newPage({ viewport: { width: 720, height: 1200 }, deviceScaleFactor: 2 });
  await p.goto('file://' + path.join(__dirname, 'nasil-acilir.html')); await p.waitForTimeout(400);
  await p.screenshot({ path: path.join(__dirname, 'NASIL ACILIR.png'), fullPage: true });
  console.log(await p.evaluate(() => [document.body.scrollWidth, document.body.scrollHeight, document.fonts.check('500 20px Jost')])); await b.close();
})();
