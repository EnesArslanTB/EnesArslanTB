// KAMODA as a program: one window that shows the packed game and nothing else.
//   --ikinci        a second game beside the first, with a kept game of its own
//   --sorgu="..."   parameters for the page, only for tests: --sorgu="q=low&tex=0.25"
//   --yenile=yok    does not look for a newer game; --yenile=http://127.0.0.1:8787 looks for it there, only for tests
'use strict';
const { app, BrowserWindow, Menu, dialog, ipcMain, net, protocol, screen, session, shell } = require('electron');
const fs = require('node:fs'), os = require('node:os'), path = require('node:path'), { createHash } = require('node:crypto'), { brotliDecompressSync } = require('node:zlib');

const SCHEME = 'app', HOME = 'app://kamoda/', GAME = path.join(__dirname, 'oyun'), DEEP = '#446a61'; // DEEP: the mean colour of the loading screen, so that nothing flashes white
const cl = app.commandLine, second = cl.hasSwitch('ikinci'), query = cl.getSwitchValue('sorgu');
const TYPES = { html: 'text/html; charset=utf-8', js: 'text/javascript; charset=utf-8', mjs: 'text/javascript; charset=utf-8', css: 'text/css; charset=utf-8', json: 'application/json; charset=utf-8', txt: 'text/plain; charset=utf-8', svg: 'image/svg+xml', png: 'image/png', webp: 'image/webp', jpg: 'image/jpeg', ico: 'image/x-icon', woff2: 'font/woff2', wasm: 'application/wasm', mp3: 'audio/mpeg', ogg: 'audio/ogg', opus: 'audio/ogg', m4a: 'audio/mp4', wav: 'audio/wav', avif: 'image/avif', webm: 'video/webm', mp4: 'video/mp4', bin: 'application/octet-stream', glb: 'model/gltf-binary', ktx2: 'image/ktx2', dat: 'application/octet-stream' }; // also what a later game may bring
let win = null, lang = '', asking = false, falls = [];

const DIR = path.join(app.getPath('appData'), second ? 'KAMODA-2' : 'KAMODA'); app.setName('KAMODA'); app.setPath('userData', DIR);
const only = app.requestSingleInstanceLock(); if (!only) app.exit(0); // the first one comes to the front instead
protocol.registerSchemesAsPrivileged([{ scheme: SCHEME, privileges: { standard: true, secure: true, supportFetchAPI: true, stream: true, codeCache: true } }]);

// ---- how the last start went. One that never got as far as the game makes the next one draw in another way, without a question. All of it can be read in rapor.txt
const WAYS = [ // 0: the strongest graphics card. 1: what a browser would take, without the parts that other programs disturb. 2: another road to the driver. 3: the processor draws, slow but sure
  ['force_high_performance_gpu', 'ignore-gpu-blocklist'], ['disable-gpu-sandbox', 'disable-direct-composition'], ['disable-gpu-sandbox', 'disable-direct-composition', 'ignore-gpu-blocklist', 'use-angle=gl'], ['disable-gpu-sandbox', 'disable-direct-composition', 'use-angle=swiftshader'],
], T0 = Date.now(), secs = () => Math.round((Date.now() - from) / 1000), NOTE = path.join(DIR, 'durum.json'), REPORT = path.join(DIR, 'rapor.txt'), VER = app.getVersion();
let note = {}, card = '', stage = '', from = T0, at = T0, ready = false, moving = false; // from: when the game itself began to open
try { fs.mkdirSync(DIR, { recursive: true }); } catch { /* the game goes on without notes */ } try { note = JSON.parse(fs.readFileSync(NOTE, 'utf8')) || {}; } catch { /* the first start */ } try { if (fs.statSync(REPORT).size > 60000) fs.rmSync(REPORT); } catch { /* none yet */ }
const tell = (...a) => { if (only) try { fs.appendFileSync(REPORT, `[${secs()} sn] ${a.join(' ').replace(/\s+/g, ' ')}\r\n`); } catch { /* no matter */ } }, keep = (o) => { Object.assign(note, { v: VER, s: secs(), t: Date.now() }, o); if (only) try { fs.writeFileSync(NOTE, JSON.stringify(note)); } catch { /* no matter */ } };
// ---- the game renews itself. What has changed since this program was made comes from the server as one small file, is checked piece by piece and then lies in the player's own folder, over the files of the program. See paket.mjs
const YENI = path.join(DIR, 'yeni'), SIMDI = path.join(YENI, 'simdi.json'), sha = (b) => createHash('sha256').update(b).digest('hex'), newer = (a, b) => { const p = String(a).split('.'), q = String(b).split('.'); for (let i = 0; i < 3; i++) { const d = (p[i] | 0) - (q[i] | 0); if (d) return d > 0; } return false; };
let over = null, game = VER, late = false, skip = null, busy = false; // over: the renewal in use { v, p: the program it was made for, h: its sum, ok: the game has come up with it, all: { name: sum }, was: the one before it, which has worked }; late: the newest game does not work with this program
const lie = (o = over) => path.join(YENI, o.h.slice(0, 16)), mark = () => fs.writeFileSync(SIMDI, JSON.stringify(over)), sweep = () => { try { const l = over ? ['simdi.json', path.basename(lie()), over.was ? path.basename(lie(over.was)) : ''] : []; for (const n of fs.readdirSync(YENI)) if (!l.includes(n)) fs.rmSync(path.join(YENI, n), { recursive: true, force: true }); } catch { /* another time */ } };
const drop = (all) => { over = all ? null : over?.was || null; game = VER; try { if (over) mark(); } catch { over = null; } sweep(); }; // back to the renewal before this one, or to the program as it was made
const bad = (h, sure) => { note.kez = sure ? 2 : (note.kotu === h ? note.kez | 0 : 0) + 1; note.kotu = h; }, never = (h) => note.kotu === h && note.kez > 1; // a renewal with which the game has twice not come up, or once with an error of its own, is not tried again
const stuck = note.v === VER && note.open && !(note.clean && note.s < 25); // the last start never got as far as the game
if (only) { try { over = JSON.parse(fs.readFileSync(SIMDI, 'utf8')); } catch { /* there has been none */ } if (over && (over.p !== VER || !newer(over.v, VER) || !/^[0-9a-f]{64}$/.test(over.h) || never(over.h))) drop(over.p !== VER); else if (over && stuck && !over.ok) { bad(over.h); note.open = false; drop(); tell('yenileme geri alındı: oyun onunla açılmadı'); } }
let way = note.v === VER ? note.way | 0 : 0; if (note.open && stuck) way = (way + 1) % WAYS.length; else if (way === 3 && Date.now() - note.t > 864e5) way = 0; if (cl.hasSwitch('yol')) way = Math.min(3, cl.getSwitchValue('yol') | 0);
if (only) try { fs.appendFileSync(REPORT, `\r\n=== KAMODA ${VER}, ${new Date().toISOString().slice(0, 16).replace('T', ' ')}, Windows ${os.release()}, ${os.cpus()[0]?.model || ''}, ${Math.round(os.totalmem() / 1e9)} GB, yol ${way}${over ? ', oyun ' + over.v : ''}\r\n`); } catch { /* no matter */ } keep({ way, open: true, clean: false });
for (const s of [...WAYS[way], 'enable-unsafe-swiftshader', 'disable-domain-blocking-for-3d-apis', 'disable-component-update', 'disable-background-networking', 'no-pings']) { const [k, v] = s.split('='); v ? cl.appendSwitch(k, v) : cl.appendSwitch(k); } // unsafe-swiftshader: a slow picture is better than none; domain-blocking: the game may open its picture again after the driver has failed
cl.appendSwitch('disable-features', 'CalculateNativeWinOcclusion'); // a covered window plays on (online)
Menu.setApplicationMenu(null); // without a menu there are no shortcuts for reload, close, zoom or tools: every key reaches the game

// ---- the game's files: a fixed list made at the start, so nothing outside the folder can be asked for
const files = new Map(), list = (d, u) => { for (const e of fs.readdirSync(d, { withFileTypes: true })) e.isDirectory() ? list(path.join(d, e.name), u + e.name + '/') : files.set(u + e.name, path.join(d, e.name)); };
try { list(GAME, '/'); } catch { /* told below */ }
function lay() { // puts the renewal over the files of the program
  if (!over) return; try { const was = new Map(files); list(lie(), '/'); for (const [u, f] of files) { const h = over.all[u.slice(1)]; if (!h) files.delete(u); else if (f !== was.get(u) && sha(fs.readFileSync(f)) !== h) throw new Error('bozuk dosya ' + u); } for (const u in over.all) if (!files.has('/' + u)) throw new Error('eksik dosya ' + u); game = over.v; } catch (e) { tell('yenileme kullanılamadı:', e.message); drop(); files.clear(); list(GAME, '/'); lay(); }
}
lay();
const FROM = (() => { const o = cl.getSwitchValue('yenile'); if (o === 'yok') return ''; if (/^http:\/\/127\.0\.0\.1:\d+$/.test(o)) return o; try { return 'https://' + /SUNUCU = 'wss:\/\/([\w.-]+)'/.exec(fs.readFileSync(files.get('/js/net/adres.js'), 'utf8'))[1]; } catch { return ''; } })(); // the server everybody plays on
function unpack(b) { // every name and every sum has to be right, also those of the files that lie in the program
  const z = brotliDecompressSync(b, { maxOutputLength: 96e6 }), n = z.readUInt32LE(0), o = JSON.parse(z.toString('utf8', 4, 4 + n)), got = new Map(), fit = (u) => { const m = /^(?:[\w-]+\/)*[\w-]+(?:\.[\w-]+)*\.(\w+)$/.exec(u); if (!m || !TYPES[m[1]]) throw new Error('dosya adı ' + u); }; let at = 4 + n; for (const [u, k] of o.l) { fit(u); if (!(k >= 0) || at + k > z.length) throw new Error('boy ' + u); got.set(u, z.subarray(at, at + k)); at += k; }
  if (at !== z.length || !o.all['index.html'] || !o.all['js/main.js']) throw new Error('paket eksik'); for (const u in o.all) { fit(u); if (sha(got.get(u) || fs.readFileSync(path.join(GAME, u))) !== o.all[u]) throw new Error('dosya ' + u); } return { v: o.v, all: o.all, got };
}
async function renew() { // before the game opens: is there a newer one? Nothing that goes wrong here may keep the game from opening
  if (!FROM) return; const T = Date.now(), ask = async (u, s) => { const r = await net.fetch(FROM + u, { signal: s }); if (!r.ok) throw new Error('HTTP ' + r.status); return r; };
  const i = JSON.parse((await (await ask('/yenile', AbortSignal.timeout(2500))).text()).slice(0, 2000)); if (!i || typeof i.v !== 'string' || !newer(i.v, game)) return; if (newer(i.en, VER) || never(i.h) || !/^[0-9a-f]{64}$/.test(i.h) || !(i.b > 0 && i.b < 60e6)) { late = true; tell('yeni sürüm', i.v, 'bu programla alınamıyor'); return; }
  busy = true; keep({ open: false }); skip = new AbortController(); const c = win?.webContents, show = (k) => { c?.executeJavaScript(`window.pay&&pay(${k.toFixed(3)})`).catch(() => {}); }; await c?.loadURL(HOME + 'yenile.html').catch(() => {}); if (!win) return; show(0);
  const l = []; let n = 0, t = 0; for await (const x of (await ask('/yenile/' + i.h.slice(0, 16), AbortSignal.any([AbortSignal.timeout(600000), skip.signal]))).body) { l.push(x); if ((n += x.length) > i.b) break; if (Date.now() - t > 60) { t = Date.now(); show(n / i.b); } } show(1);
  const b = Buffer.concat(l); if (b.length !== i.b || sha(b) !== i.h) throw new Error('paket yarım geldi'); let o; try { o = unpack(b); } catch (e) { bad(i.h, true); late = true; throw e; }
  const was = over; over = { v: o.v, p: VER, h: i.h, ok: false, all: o.all, was: was ? (was.ok ? { ...was, was: undefined } : was.was) : undefined }; try { for (const [u, x] of o.got) { const f = path.join(lie(), u); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, x); } mark(); } catch (e) { over = was; throw e; } files.clear(); list(GAME, '/'); lay(); sweep(); /* simdi.json is written last: without it the folder counts for nothing */ tell('yenilendi:', game, `(${Math.round(i.b / 1024)} KB, ${((Date.now() - T) / 1000).toFixed(1)} sn)`);
}
const WAIT = () => `<!DOCTYPE html><html lang="${tr() ? 'tr' : 'en'}"><head><meta charset="utf-8"><title>KAMODA</title><link rel="stylesheet" href="css/font.css"><link rel="stylesheet" href="css/ui.css"></head><body><div id="load"><h1>Kamoda</h1><p>${say('Yeni sürüm geldi. Oyun kendini yeniliyor, birazdan açılacak.', 'There is a new version. The game is renewing itself and will open in a moment.')}</p><div class="go"><div class="track"><div id="bar"></div></div><span id="loadtext"></span></div></div><script>const b=document.getElementById('bar'),t=document.getElementById('loadtext');window.pay=(k)=>{b.style.transform='scaleX('+k+')';t.textContent='% '+Math.round(k*100);};setTimeout(()=>{const g=document.createElement('button');g.textContent=${JSON.stringify(say('Şimdilik geç', 'Not now'))};g.style.marginLeft='18px';g.style.textDecoration='underline';g.onclick=()=>window.KORADA_APP.tell('gec','');t.after(g);},8000);</script></body></html>`; // looks like the first page of the game
function rules(html) { // what the page may load: the game itself and the online server, no script from anywhere else
  const own = [...html.matchAll(/<script(?![^>]*\ssrc=)[^>]*>([\s\S]*?)<\/script>/g)].map((m) => `'sha256-${createHash('sha256').update(m[1]).digest('base64')}'`).join(' '), near = query ? ' ws://127.0.0.1:* ws://localhost:* http://127.0.0.1:* http://localhost:*' : '';
  return `default-src 'self'; script-src 'self' 'wasm-unsafe-eval' ${own}; worker-src 'self' blob:; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; media-src 'self' data: blob:; connect-src 'self' data: blob: wss: https:${near}; object-src 'none'; frame-src 'none'; base-uri 'none'; form-action 'none'`;
}
async function serve(req) {
  const no = (status) => new Response(null, { status }); let u, p; try { u = new URL(req.url); p = decodeURIComponent(u.pathname); } catch { return no(400); }
  if (u.host !== 'kamoda') return no(404); if (req.method !== 'GET' && req.method !== 'HEAD') return no(405); const wait = p === '/yenile.html', f = wait ? p : files.get(p === '/' ? '/index.html' : p); if (!f) return no(404);
  let b; try { b = wait ? Buffer.from(WAIT()) : await fs.promises.readFile(f); } catch { return no(500); } const type = TYPES[path.extname(f).slice(1).toLowerCase()] || 'application/octet-stream', h = { 'Content-Type': type, 'Content-Length': String(b.length), 'X-Content-Type-Options': 'nosniff', 'Cache-Control': 'no-cache' };
  if (type.startsWith('text/html')) h['Content-Security-Policy'] = rules(b.toString('utf8')); return new Response(req.method === 'HEAD' ? null : b, { headers: h });
}

// ---- messages
const info = () => `KAMODA ${game === VER ? VER : `${game} (${VER})`} · Windows ${os.release()} · ${card || say('ekran kartı bilinmiyor', 'graphics card unknown')} · ${stage || '-'} · ${secs()} s · yol ${way}`;
// 77 at the end tells KAMODA.exe, which has started the game, that the player has been told already
function other(why, sure) { // the game has not come up like this: once more, drawing in the next way
  if (ready || moving) return; moving = true; tell('Olmadı:', why); if (over && !over.ok) { bad(over.h, sure); keep({ open: false }); drop(); tell('yenileme geri alındı'); app.relaunch({ args: process.argv.slice(1) }); app.exit(0); return; } /* first of all without the renewal */ if (way + 1 < WAYS.length) { keep({ way: way + 1, open: false }); app.relaunch({ args: process.argv.slice(1) }); app.exit(0); return; }
  keep({ way: 0, open: false }); dialog.showMessageBoxSync({ type: 'warning', title: 'KAMODA', message: say('Oyun bu bilgisayarda açılamadı.', 'The game could not be opened on this computer.'), detail: say('Ekran kartı sürücüsünü güncelleyip yeniden dene. Olmazsa bu pencerenin ekran görüntüsünü gönder:', 'Update the graphics driver and try again. If that does not help, send a screenshot of this window:') + '\n\n' + info() + '\n' + why, buttons: [say('Kapat', 'Close')], noLink: true }); app.exit(77);
}
ipcMain.on('haber', (e, k, t) => { // how far the page has got
  tell(k + ':', t); at = Date.now(); if (k === 'adim') stage = t; else if (k === 'kart') card = t; else if (k === 'gec') skip?.abort(); else if (k === 'ekran') setTimeout(other, 1500, t); else if (k === 'hata') { if (over && !over.ok) setTimeout(other, 1500, t, true); } else if (k === 'hazir') { ready = true; if (over && note.kotu === over.h) note.kez = 0; keep({ open: false }); if (over && !over.ok) { over.ok = true; try { mark(); } catch { /* next time */ } } }
});
setInterval(async () => { // no step for a long time: the player is told that the game still works on it, and may have it try another way
  if (ready || moving || asking || busy || !win || Date.now() - at < 100000) return; asking = true; tell('uzun sürüyor'); const r = await dialog.showMessageBox(win, { type: 'info', title: 'KAMODA', message: say('Oyun hâlâ açılıyor.', 'The game is still starting.'), detail: say('İlk açılış bazı ekran kartlarında birkaç dakika sürer. Bekleyebilir ya da oyunun başka bir yolla açılmasını isteyebilirsin.', 'With some graphics cards the first start takes a few minutes. You can wait or let the game try another way.') + '\n\n' + info(), buttons: [say('Bekle', 'Wait'), say('Başka yolla dene', 'Try another way')], defaultId: 0, cancelId: 0, noLink: true }); asking = false; at = Date.now(); if (r.response === 1) other('oyuncu istedi');
}, 5000).unref();
const tr = () => (lang || app.getPreferredSystemLanguages()[0] || app.getLocale()).toLowerCase().startsWith('tr'), say = (t, e) => (tr() ? t : e);
async function fallen(t, e) { // the page or the graphics process has died: one question at a time
  if (asking || !win) return; asking = true; const r = await dialog.showMessageBox(win, { type: 'warning', title: 'KAMODA', message: say(t, e), detail: say('Oyun en son kaydettiği yerden devam eder.', 'The game goes on from where it was last saved.'), buttons: [say('Yeniden başlat', 'Start again'), say('Çık', 'Quit')], defaultId: 0, cancelId: 1, noLink: true }); asking = false;
  if (r.response === 0) app.relaunch({ args: process.argv.slice(1) }); app.exit(0);
}

function open() {
  const a = screen.getPrimaryDisplay().workAreaSize, w = win = new BrowserWindow({ title: 'KAMODA', width: Math.round(a.width * 0.8), height: Math.round(a.height * 0.8), minWidth: 640, minHeight: 360, center: true, fullscreen: way === 0, backgroundColor: DEEP, icon: path.join(__dirname, process.platform === 'win32' ? 'simge.ico' : 'simge.png'), webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false, webviewTag: false, devTools: false, spellcheck: false, backgroundThrottling: false, autoplayPolicy: 'no-user-gesture-required', additionalArguments: ['--korada-surum=' + VER] } }), c = w.webContents;
  if (way) w.maximize(); w.on('close', () => { if (!ready && !moving && !busy) keep({ clean: true }); tell('kapandı'); }); w.on('page-title-updated', (e) => e.preventDefault()); w.on('app-command', (e) => e.preventDefault()); w.on('closed', () => { win = null; }); w.on('focus', () => w.flashFrame(false));
  c.on('before-input-event', (e, i) => { // the two keys that belong to the window
    if (i.type !== 'keyDown') return; if (i.code === 'F11') { e.preventDefault(); if (!i.isAutoRepeat) w.setFullScreen(!w.isFullScreen()); } else if (i.code === 'F4' && i.alt) { e.preventDefault(); w.close(); }
  });
  c.on('did-finish-load', () => c.executeJavaScript('document.documentElement.lang').then((l) => { lang = l; }, () => {}));
  c.on('console-message', (e) => { if (e.level !== 'error') return; tell('sayfa:', String(e.message).slice(0, 300)); if (!ready && over && !over.ok && /^Uncaught/.test(e.message)) setTimeout(other, 1500, 'yenilenen oyunda hata', true); }); c.on('did-fail-load', (e, n, t) => { if (n !== -3) tell('sayfa açılmadı:', n, t); }); c.on('unresponsive', () => tell('sayfa meşgul')); c.on('responsive', () => tell('sayfa yanıt verdi'));
  c.on('render-process-gone', (e, d) => { if (d.reason === 'clean-exit') return; tell('sayfa durdu:', d.reason, d.exitCode); if (!ready) other('sayfa durdu, ' + d.reason); else fallen('Oyun beklenmedik şekilde durdu.', 'The game has stopped unexpectedly.'); });
}
const play = () => { if (busy) { busy = false; from = Date.now(); if (win) keep({ open: true, clean: false }); } skip = null; at = Date.now(); win?.webContents.loadURL(HOME + 'index.html' + (query ? '?' + query : '')).catch(() => {}); };

// ---- nothing but the game: no other page, no second window, no downloads, no permissions but the mouse and the full screen
app.on('web-contents-created', (e, c) => {
  const stay = (ev) => { let ok = false; try { const u = new URL(ev.url); ok = u.protocol === SCHEME + ':' && u.host === 'kamoda' && (u.pathname === '/' || u.pathname === '/index.html'); } catch { /* no address at all */ } if (!ok) ev.preventDefault(); };
  c.on('will-frame-navigate', stay); c.on('will-redirect', stay); c.on('will-attach-webview', (ev) => ev.preventDefault()); c.setWindowOpenHandler(() => ({ action: 'deny' }));
});
app.on('child-process-gone', (e, d) => { // the game notices by itself that the picture is gone, saves and opens again; the message is for the case that this does not help
  if (d.type !== 'GPU' || d.reason === 'clean-exit') return; tell('ekran süreci durdu:', d.reason, d.exitCode); if (!ready) { other('ekran süreci durdu, ' + d.reason); return; } const now = Date.now(); falls = falls.filter((t) => now - t < 300000); falls.push(now); if (falls.length > 2) fallen('Ekran kartı görüntüyü birkaç kez bıraktı. Ekran kartı sürücüsünü güncellemek yardımcı olabilir.', 'The graphics card has dropped the picture several times. A newer graphics driver may help.');
});
app.on('second-instance', () => { if (!win) return; if (win.isMinimized()) win.restore(); win.show(); win.focus(); });
ipcMain.on('cik', () => win?.close()); // closing runs pagehide in the page, where the game saves
ipcMain.on('yeniden', () => { app.relaunch({ args: process.argv.slice(1) }); win?.close(); }); // there is a newer game: it is fetched when the program starts
ipcMain.on('yeni', (e) => { e.returnValue = !!FROM && !late; }); // does the program renew the game by itself?
ipcMain.on('bilgi', (e) => { e.returnValue = info(); }); // for the settings page
ipcMain.on('dikkat', () => { if (win && !win.isFocused()) win.flashFrame(true); }); // something has happened on the island while the player looks at another window
ipcMain.on('sayfa', (e, u) => { try { const a = new URL(String(u)); if (a.protocol === 'https:' && /(^|\.)itch\.io$|\.workers\.dev$/.test(a.hostname)) shell.openExternal(a.href); } catch { /* no address */ } }); // where a new program can be fetched, in the player's own browser
ipcMain.handle('resim', async () => { // what the player sees, into their own folder of pictures
  try { const t = new Date(), z = (n) => String(n).padStart(2, '0'), d = path.join(app.getPath('pictures'), 'KAMODA'), i = await win.webContents.capturePage(); if (i.isEmpty()) return ''; await fs.promises.mkdir(d, { recursive: true }); const f = path.join(d, `KAMODA ${t.getFullYear()}-${z(t.getMonth() + 1)}-${z(t.getDate())} ${z(t.getHours())}.${z(t.getMinutes())}.${z(t.getSeconds())}.png`); await fs.promises.writeFile(f, i.toPNG()); return f; } catch (e) { tell('resim olmadı:', e.message); return ''; }
});
app.on('window-all-closed', () => { session.defaultSession.flushStorageData(); setTimeout(() => app.quit(), 250); }); // the kept game goes to the disk first

app.whenReady().then(() => {
  if (!only) return;
  const s = session.defaultSession, may = (p) => p === 'pointerLock' || p === 'fullscreen';
  s.setPermissionRequestHandler((c, p, done) => done(may(p))); s.setPermissionCheckHandler((c, p) => may(p)); s.setDevicePermissionHandler(() => false); s.setSpellCheckerEnabled(false); s.setSpellCheckerLanguages([]); s.on('will-download', (e) => e.preventDefault());
  if (!files.has('/index.html')) { dialog.showErrorBox('KAMODA', say('Oyunun dosyaları eksik. Zip dosyasını yeniden ayıkla.', 'Files of the game are missing. Unpack the zip file again.')); app.exit(77); return; }
  s.protocol.handle(SCHEME, serve); open(); renew().catch((e) => tell('yenileme olmadı:', e.message)).then(play);
});
