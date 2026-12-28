// long-lived browser with the game: POST js to /eval, GET /shot?f=..&hide=1, /size?w=&h=, /snap?n=name, /quit
import { createRequire } from 'module'; import http from 'http'; import fs from 'fs'; import path from 'path';
const pw = createRequire(import.meta.url)('/opt/node-tools/node_modules/playwright-core'); const [par = 'q=low&tex=0.25&new=1', W = 1920, H = 1080, PORT = 7801] = process.argv.slice(2), root = process.env.ROOT || '/tmp/claude-0/s/501060920150/scratchpad/dom/web', mt = { '.js': 'text/javascript', '.webp': 'image/webp', '.html': 'text/html', '.css': 'text/css' };
const srv = http.createServer((q, r) => { const f = path.join(root, decodeURIComponent(q.url.split('?')[0])); if (!f.startsWith(root) || !fs.existsSync(f) || fs.statSync(f).isDirectory()) { r.writeHead(404); return r.end(); } r.writeHead(200, { 'Content-Type': mt[path.extname(f)] || 'application/octet-stream' }); fs.createReadStream(f).pipe(r); }).listen(0, '127.0.0.1'); await new Promise((r) => srv.on('listening', r));
const b = await pw.chromium.launch({ executablePath: '/opt/pw-browsers/chromium', ignoreDefaultArgs: ['--hide-scrollbars'], args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const pg = await b.newPage({ viewport: { width: +W, height: +H } }); pg.on('pageerror', (e) => console.log('ERR', String(e.stack || e).slice(0, 700)));
if (process.env.INIT) await pg.addInitScript(fs.readFileSync(process.env.INIT, 'utf8'));
const T = Date.now(); await pg.goto(`http://127.0.0.1:${srv.address().port}/index.html?test=1&${par}`); if (process.env.LOADSNAP) { await pg.waitForTimeout(3000); }
await pg.waitForFunction('window.READY===true', null, { timeout: 100000, polling: 200 }); console.log('ready', ((Date.now() - T) / 1000).toFixed(1));
await pg.evaluate(fs.readFileSync(new URL('./inpage.js', import.meta.url), 'utf8'));
const S = http.createServer(async (q, r) => { const u = new URL(q.url, 'http://x'); let body = ''; for await (const c of q) body += c; const t = Date.now(); try { let o;
  if (u.pathname === '/eval') o = await pg.evaluate(async (c) => { try { return JSON.stringify(await new (Object.getPrototypeOf(async function () {}).constructor)(c)()); } catch (e) { return 'THROW ' + e.stack; } }, body);
  else if (u.pathname === '/size') { await pg.setViewportSize({ width: +u.searchParams.get('w'), height: +u.searchParams.get('h') }); await pg.waitForTimeout(200); o = 'ok'; }
  else if (u.pathname === '/mouse') { const p = u.searchParams; if (p.get('x')) await pg.mouse.move(+p.get('x'), +p.get('y')); if (p.get('down')) await pg.mouse.down({ button: p.get('down') }); if (p.get('up')) await pg.mouse.up({ button: p.get('up') }); if (p.get('wheel')) await pg.mouse.wheel(0, +p.get('wheel')); await pg.waitForTimeout(60); o = 'ok'; }
  else if (u.pathname === '/key') { await pg.keyboard.press(u.searchParams.get('k')); o = 'ok'; }
  else if (u.pathname === '/shot') { await pg.screenshot({ path: u.searchParams.get('f') }); o = 'ok'; }
  else if (u.pathname === '/snap') { const n = u.searchParams.get('n'); const s = await pg.evaluate('SNAP()'); if (s.sheet) { fs.writeFileSync('/tmp/claude-0/s/501060920150/scratchpad/dom/snap/sheet.png', Buffer.from(s.sheet.split(',')[1], 'base64')); delete s.sheet; } fs.writeFileSync(`/tmp/claude-0/s/501060920150/scratchpad/dom/snap/${n}.json`, JSON.stringify(s)); o = `${n} ${s.w}x${s.h} ${s.html.length}`; }
  else if (u.pathname === '/quit') { r.end('bye'); await b.close(); process.exit(0); }
  r.end(String(o) + ` (${Date.now() - t} ms)\n`); } catch (e) { r.end('FAIL ' + e + '\n'); } }).listen(+PORT, '127.0.0.1'); void S;
