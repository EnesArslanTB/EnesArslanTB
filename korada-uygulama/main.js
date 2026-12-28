// KAMODA as a program: one window that shows the packed game and nothing else.
//   --ikinci        a second game beside the first, with a kept game of its own
//   --sorgu="..."   parameters for the page, only for tests: --sorgu="q=low&tex=0.25"
'use strict';
const { app, BrowserWindow, Menu, dialog, ipcMain, protocol, screen, session } = require('electron');
const fs = require('node:fs'), path = require('node:path'), { createHash } = require('node:crypto');

const SCHEME = 'app', HOME = 'app://kamoda/', GAME = path.join(__dirname, 'oyun'), DEEP = '#446a61'; // DEEP: the mean colour of the loading screen, so that nothing flashes white
const cl = app.commandLine, second = cl.hasSwitch('ikinci'), query = cl.getSwitchValue('sorgu');
const TYPES = { html: 'text/html; charset=utf-8', js: 'text/javascript; charset=utf-8', mjs: 'text/javascript; charset=utf-8', css: 'text/css; charset=utf-8', json: 'application/json; charset=utf-8', txt: 'text/plain; charset=utf-8', svg: 'image/svg+xml', png: 'image/png', webp: 'image/webp', jpg: 'image/jpeg', ico: 'image/x-icon', woff2: 'font/woff2', wasm: 'application/wasm', mp3: 'audio/mpeg', ogg: 'audio/ogg', wav: 'audio/wav' };
let win = null, lang = '', asking = false, falls = [];

app.setName('KAMODA'); app.setPath('userData', path.join(app.getPath('appData'), second ? 'KAMODA-2' : 'KAMODA'));
if (!app.requestSingleInstanceLock()) app.exit(0); // the first one comes to the front instead
protocol.registerSchemesAsPrivileged([{ scheme: SCHEME, privileges: { standard: true, secure: true, supportFetchAPI: true, stream: true, codeCache: true } }]);
for (const s of ['force_high_performance_gpu', 'ignore-gpu-blocklist', 'enable-unsafe-swiftshader', 'disable-domain-blocking-for-3d-apis', 'disable-component-update', 'disable-background-networking', 'no-pings']) cl.appendSwitch(s); // the third: a slow picture is better than none; the fourth: the game may open its picture again after the driver has failed
cl.appendSwitch('disable-features', 'CalculateNativeWinOcclusion'); // a covered window plays on (online)
Menu.setApplicationMenu(null); // without a menu there are no shortcuts for reload, close, zoom or tools: every key reaches the game

// ---- the game's files: a fixed list made at the start, so nothing outside the folder can be asked for
const files = new Map(), list = (d, u) => { for (const e of fs.readdirSync(d, { withFileTypes: true })) e.isDirectory() ? list(path.join(d, e.name), u + e.name + '/') : files.set(u + e.name, path.join(d, e.name)); };
try { list(GAME, '/'); } catch { /* told below */ }
function rules(html) { // what the page may load: the game itself and the online server, no script from anywhere else
  const own = [...html.matchAll(/<script(?![^>]*\ssrc=)[^>]*>([\s\S]*?)<\/script>/g)].map((m) => `'sha256-${createHash('sha256').update(m[1]).digest('base64')}'`).join(' '), near = query ? ' ws://127.0.0.1:* ws://localhost:* http://127.0.0.1:* http://localhost:*' : '';
  return `default-src 'self'; script-src 'self' 'wasm-unsafe-eval' ${own}; worker-src 'self' blob:; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; media-src 'self' data: blob:; connect-src 'self' data: blob: wss: https://*.workers.dev${near}; object-src 'none'; frame-src 'none'; base-uri 'none'; form-action 'none'`;
}
async function serve(req) {
  const no = (status) => new Response(null, { status }); let u, p; try { u = new URL(req.url); p = decodeURIComponent(u.pathname); } catch { return no(400); }
  if (u.host !== 'kamoda') return no(404); if (req.method !== 'GET' && req.method !== 'HEAD') return no(405); const f = files.get(p === '/' ? '/index.html' : p); if (!f) return no(404);
  let b; try { b = await fs.promises.readFile(f); } catch { return no(500); } const type = TYPES[path.extname(f).slice(1).toLowerCase()] || 'application/octet-stream', h = { 'Content-Type': type, 'Content-Length': String(b.length), 'X-Content-Type-Options': 'nosniff', 'Cache-Control': 'no-cache' };
  if (type.startsWith('text/html')) h['Content-Security-Policy'] = rules(b.toString('utf8')); return new Response(req.method === 'HEAD' ? null : b, { headers: h });
}

// ---- messages
const tr = () => (lang || app.getPreferredSystemLanguages()[0] || app.getLocale()).toLowerCase().startsWith('tr'), say = (t, e) => (tr() ? t : e);
async function fallen(t, e) { // the page or the graphics process has died: one question at a time
  if (asking || !win) return; asking = true; const r = await dialog.showMessageBox(win, { type: 'warning', title: 'KAMODA', message: say(t, e), detail: say('Oyun en son kaydettiği yerden devam eder.', 'The game goes on from where it was last saved.'), buttons: [say('Yeniden başlat', 'Start again'), say('Çık', 'Quit')], defaultId: 0, cancelId: 1, noLink: true }); asking = false;
  if (r.response === 0) app.relaunch({ args: process.argv.slice(1) }); app.exit(0);
}

function open() {
  const a = screen.getPrimaryDisplay().workAreaSize, w = win = new BrowserWindow({ title: 'KAMODA', width: Math.round(a.width * 0.8), height: Math.round(a.height * 0.8), minWidth: 640, minHeight: 360, center: true, fullscreen: true, backgroundColor: DEEP, icon: path.join(__dirname, process.platform === 'win32' ? 'simge.ico' : 'simge.png'), webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false, webviewTag: false, devTools: false, spellcheck: false, backgroundThrottling: false, autoplayPolicy: 'no-user-gesture-required', additionalArguments: ['--korada-surum=' + app.getVersion()] } }), c = w.webContents;
  w.on('page-title-updated', (e) => e.preventDefault()); w.on('app-command', (e) => e.preventDefault()); w.on('closed', () => { win = null; });
  c.on('before-input-event', (e, i) => { // the two keys that belong to the window
    if (i.type !== 'keyDown') return; if (i.code === 'F11') { e.preventDefault(); if (!i.isAutoRepeat) w.setFullScreen(!w.isFullScreen()); } else if (i.code === 'F4' && i.alt) { e.preventDefault(); w.close(); }
  });
  c.on('did-finish-load', () => c.executeJavaScript('document.documentElement.lang').then((l) => { lang = l; }, () => {}));
  c.on('render-process-gone', (e, d) => { if (d.reason !== 'clean-exit') fallen('Oyun beklenmedik şekilde durdu.', 'The game has stopped unexpectedly.'); });
  c.loadURL(HOME + 'index.html' + (query ? '?' + query : ''));
}

// ---- nothing but the game: no other page, no second window, no downloads, no permissions but the mouse and the full screen
app.on('web-contents-created', (e, c) => {
  const stay = (ev) => { let ok = false; try { const u = new URL(ev.url); ok = u.protocol === SCHEME + ':' && u.host === 'kamoda' && (u.pathname === '/' || u.pathname === '/index.html'); } catch { /* no address at all */ } if (!ok) ev.preventDefault(); };
  c.on('will-frame-navigate', stay); c.on('will-redirect', stay); c.on('will-attach-webview', (ev) => ev.preventDefault()); c.setWindowOpenHandler(() => ({ action: 'deny' }));
});
app.on('child-process-gone', (e, d) => { // the game notices by itself that the picture is gone, saves and opens again; the message is for the case that this does not help
  if (d.type !== 'GPU' || d.reason === 'clean-exit') return; const now = Date.now(); falls = falls.filter((t) => now - t < 300000); falls.push(now); if (falls.length > 2) fallen('Ekran kartı görüntüyü birkaç kez bıraktı. Ekran kartı sürücüsünü güncellemek yardımcı olabilir.', 'The graphics card has dropped the picture several times. A newer graphics driver may help.');
});
app.on('second-instance', () => { if (!win) return; if (win.isMinimized()) win.restore(); win.show(); win.focus(); });
ipcMain.on('cik', () => win?.close()); // closing runs pagehide in the page, where the game saves
app.on('window-all-closed', () => { session.defaultSession.flushStorageData(); setTimeout(() => app.quit(), 250); }); // the kept game goes to the disk first

app.whenReady().then(() => {
  const s = session.defaultSession, may = (p) => p === 'pointerLock' || p === 'fullscreen';
  s.setPermissionRequestHandler((c, p, done) => done(may(p))); s.setPermissionCheckHandler((c, p) => may(p)); s.setDevicePermissionHandler(() => false); s.setSpellCheckerEnabled(false); s.setSpellCheckerLanguages([]); s.on('will-download', (e) => e.preventDefault());
  if (!files.has('/index.html')) { dialog.showErrorBox('KAMODA', say('Oyunun dosyaları eksik. Zip dosyasını yeniden ayıkla.', 'Files of the game are missing. Unpack the zip file again.')); app.exit(1); return; }
  s.protocol.handle(SCHEME, serve); open();
});
