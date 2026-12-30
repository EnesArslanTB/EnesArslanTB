// Makes the programs people download: node yap.mjs <folder of the game> <work folder>
//   work/cikti/KAMODA.exe           everything in one file for Windows: a double click sets the game up and starts it, wherever the file lies
//   work/cikti/KAMODA.zip           what is handed on: that file and "NASIL ACILIR.png", how to open it when Windows does not know it (a bare .exe is held up by many mail and chat programs)
//   work/win/KAMODA/                what is in it; the KAMODA.exe of that folder does not work without its neighbours
//   work/linux/KAMODA/              the Linux build, only used to test the program here
// Before the first build of a new program: node paket.mjs taban <folder of the game>
// A third word "win" or "linux" makes only that one; "hizli" after it packs quickly and larger, for tests.
// Needs makensis and zip. Electron comes from npmmirror and is compared with the checksums in the npm package "electron".
import { cpSync, existsSync, mkdirSync, readFileSync, readdirSync, renameSync, rmSync, statSync, writeFileSync } from 'node:fs'; import { join, resolve, dirname } from 'node:path'; import { fileURLToPath, pathToFileURL } from 'node:url'; import { createHash } from 'node:crypto'; import { execFileSync, spawn } from 'node:child_process'; import { names, sha, TABAN } from './paket.mjs';
const HERE = dirname(fileURLToPath(import.meta.url)), GAME = resolve(process.argv[2] || join(HERE, '../korada')), W = resolve(process.argv[3] || 'is'), only = process.argv[4] || '', EL = '45.8.2', NAME = 'KAMODA', VER = JSON.parse(readFileSync(join(HERE, 'package.json'))).version;
const run = (c, a, o = {}) => execFileSync(c, a, { stdio: ['ignore', 'ignore', 'inherit'], ...o }), say = (...a) => console.log(...a), mb = (f) => (statSync(f).size / 1e6).toFixed(1) + ' MB'; mkdirSync(W, { recursive: true });

// ---- what the program is made of
function electron(kind, os) {
  const dir = join(W, 'elektron', kind); if (existsSync(join(dir, 'version'))) return dir; const z = `electron-v${EL}-${os}-x64.zip`, f = join(W, 'indir', z), sums = JSON.parse(readFileSync(join(W, 'indir/checksums.json'))); mkdirSync(join(W, 'indir'), { recursive: true }); if (!existsSync(f)) run('curl', ['-sSfL', '-A', 'help-reader/1.0', '-o', f, `https://registry.npmmirror.com/-/binary/electron/v${EL}/${z}`]);
  if (createHash('sha256').update(readFileSync(f)).digest('hex') !== sums[z]) throw new Error('checksum of ' + z); mkdirSync(dir, { recursive: true }); run('unzip', ['-q', f, '-d', dir]); return dir;
}
function fill(res, icon) { // the game and the small program round it
  rmSync(join(res, 'default_app.asar'), { force: true }); const app = join(res, 'app'); mkdirSync(app, { recursive: true }); for (const f of ['main.js', 'preload.js', 'package.json']) cpSync(join(HERE, f), join(app, f)); cpSync(join(HERE, 'simge', icon), join(app, icon));
  cpSync(GAME, join(app, 'oyun'), { recursive: true, filter: (f) => !/README\.md$|\/\.|\.map$/.test(f) }); for (const f of ['index.html', 'js/main.js', 'js-en/main.js', 'css/ui.css']) if (!existsSync(join(app, 'oyun', f))) throw new Error('not a game folder: ' + f);
  if (!readFileSync(join(GAME, 'js/net/adres.js'), 'utf8').includes(`SURUM = '${VER}'`)) throw new Error(`the game says it is another version than ${VER}: js/net/adres.js`);
  const T = JSON.parse(readFileSync(process.env.TABAN || TABAN)); if (T.v === VER) { const l = names(GAME); for (const u of new Set([...l, ...Object.keys(T.all)])) if (!l.includes(u) || T.all[u] !== sha(readFileSync(join(GAME, u)))) throw new Error(`${u} is not what taban.json says of ${VER}: either a new version number, or node paket.mjs taban <folder of the game> as long as nobody has this program yet`); } // the packs that renew the game are made for exactly these files
}
const fewer = (dir) => { for (const f of readdirSync(join(dir, 'locales'))) if (!/^(tr|en-US)\.pak$/.test(f)) rmSync(join(dir, 'locales', f)); };
function fuses(f) { // switches inside the program: it shall start as the game and as nothing else
  const b = readFileSync(f), mark = Buffer.from('dL7pKGdnNz796PbbjQWNKmHXBZaB9tsX'), at = b.indexOf(mark); if (at < 0 || b.indexOf(mark, at + 1) >= 0) throw new Error('fuses of ' + f); const w = at + mark.length + 2; if (b[w - 2] !== 1 || b[w - 1] < 4) throw new Error('fuses changed'); for (const i of [0, 2, 3]) b[w + i] = 48; writeFileSync(f, b); // run as node, NODE_OPTIONS, --inspect
}

const WORDS = [ // the words inside NSIS a player can meet, none longer than the old one: a download that is not complete, a disk that takes nothing
  ['NSIS Error', 'KAMODA'], ['verifying installer: %d%%', 'KAMODA açılıyor: %%%d'], ['Error launching installer', 'KAMODA açılamadı, yine aç', 2], ['Error writing temporary file. Make sure your temp folder is valid.', 'Dosya yazılamadı, diskte yer aç. Cannot write: disk full?'],
  ["Installer integrity check has failed. Common causes include\nincomplete download and damaged media. Contact the\ninstaller's author to obtain a new copy.\n\nMore information at:\nhttp://nsis.sf.net/NSIS_Error", "Dosya eksik inmiş ya da bozulmuş. KAMODA'yı yeniden indir, indirme bitince aç.\n\nThis file is incomplete or damaged. Download KAMODA again and open it when the download has finished."],
];
function nsis() { // a copy of NSIS that says them
  const dir = join(W, 'nsis'); rmSync(dir, { recursive: true, force: true }); cpSync('/usr/share/nsis', dir, { recursive: true });
  for (const n of ['lzma-x86-unicode', 'zlib-x86-unicode']) { const f = join(dir, 'Stubs', n), b = readFileSync(f); for (const [a, t, k = 1] of WORDS) { const o = Buffer.from(a + '\0', 'utf16le'), x = Buffer.alloc(o.length); if (t.length > a.length) throw new Error('too long: ' + t); x.write(t, 'utf16le'); let c = 0; for (let i = b.indexOf(o); i >= 0; i = b.indexOf(o, i + 1)) { x.copy(b, i); c++; } if (c !== k) throw new Error(`NSIS has changed: "${a.slice(0, 40)}" ${c} times in ${n}`); } writeFileSync(f, b); }
  return dir;
}

async function windows() {
  const from = electron('win', 'win32'), dir = join(W, 'win', NAME); rmSync(join(W, 'win'), { recursive: true, force: true }); mkdirSync(join(W, 'win'), { recursive: true }); cpSync(from, dir, { recursive: true, filter: (f) => !/debug\.log$/.test(f) }); fewer(dir); fill(join(dir, 'resources'), 'simge.ico'); renameSync(join(dir, 'LICENSE'), join(dir, 'LICENSE.electron.txt'));
  // name, icon and version of the exe
  const lib = (n) => import(pathToFileURL(join(W, 'npm/node_modules', n, 'dist/index.js')).href).then((m) => m.default || m), P = await lib('pe-library'), R = await lib('resedit'), exe = P.NtExecutable.from(readFileSync(join(dir, 'electron.exe')), { ignoreCert: true }), res = P.NtExecutableResource.from(exe);
  const ico = R.Data.IconFile.from(readFileSync(join(HERE, 'simge/simge.ico'))); for (const g of R.Resource.IconGroupEntry.fromEntries(res.entries)) R.Resource.IconGroupEntry.replaceIconsForResource(res.entries, g.id, g.lang, ico.icons.map((i) => i.data));
  const v = R.Resource.VersionInfo.fromEntries(res.entries)[0], [a, b, c] = VER.split('.').map(Number); v.setFileVersion(a, b, c, 0, 1033); v.setProductVersion(a, b, c, 0, 1033); for (const l of v.getAllLanguagesForStringValues()) v.setStringValues(l, { ProductName: NAME, FileDescription: NAME, CompanyName: NAME, LegalCopyright: NAME, OriginalFilename: NAME + '.exe', InternalName: NAME, FileVersion: VER, ProductVersion: VER }); v.outputToResourceEntries(res.entries); res.outputResource(exe);
  writeFileSync(join(dir, NAME + '.exe'), Buffer.from(exe.generate())); fuses(join(dir, NAME + '.exe')); rmSync(join(dir, 'electron.exe')); cpSync(join(HERE, 'OKU.txt'), join(dir, 'OKU.txt'));
  for (const m of readFileSync(join(HERE, 'kurulum.nsi'), 'utf8').matchAll(/insertmacro there "([^"]+)"/g)) if (!existsSync(join(dir, m[1].replace(/\\/g, '/')))) throw new Error('kurulum.nsi asks for a file that is not there: ' + m[1]);
  const out = join(W, 'cikti'); mkdirSync(out, { recursive: true }); const setup = join(out, NAME + '.exe'); rmSync(setup, { force: true });
  const quick = process.argv.includes('hizli'), go = (c, a, o) => new Promise((r, j) => spawn(c, a, { stdio: ['ignore', 'ignore', 'inherit'], ...o }).on('error', j).on('exit', (n) => (n ? j(new Error(c + ' ' + n)) : r())));
  await go('makensis', ['-V2', ...(quick ? ['-DHIZLI'] : []), `-DDIR=${dir}`, `-DOUT=${setup}`, `-DVER=${VER}`, `-DSTAMP=${Math.floor(Date.now() / 60000)}`, `-DICON=${join(HERE, 'simge/simge.ico')}`, `-DKB=${Math.round(size(dir) / 1024)}`, `-DNEED=${Math.ceil(size(dir) / 1048576 / 50) * 50 + 100}`, join(HERE, 'kurulum.nsi')], { env: { ...process.env, NSISDIR: nsis() } }).then(() => say(setup, mb(setup)));
  const zip = join(out, NAME + '.zip'); rmSync(zip, { force: true }); run('zip', ['-q', '-j', '-1', zip, setup, join(HERE, 'anlat', 'NASIL ACILIR.png')]); say(zip, mb(zip));
}
const size = (d) => readdirSync(d, { withFileTypes: true }).reduce((s, e) => s + (e.isDirectory() ? size(join(d, e.name)) : statSync(join(d, e.name)).size), 0);
function linux() { const from = electron('linux', 'linux'), dir = join(W, 'linux', NAME); rmSync(join(W, 'linux'), { recursive: true, force: true }); mkdirSync(join(W, 'linux'), { recursive: true }); cpSync(from, dir, { recursive: true, filter: (f) => !/debug\.log$/.test(f) }); fewer(dir); fill(join(dir, 'resources'), 'simge.png'); renameSync(join(dir, 'electron'), join(dir, 'kamoda')); fuses(join(dir, 'kamoda')); say(dir); }
if (only !== 'win') linux(); if (only !== 'linux') await windows();
