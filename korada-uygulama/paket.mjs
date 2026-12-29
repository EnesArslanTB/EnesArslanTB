// The small file with which a program that is already on somebody's computer renews its game.
//   node paket.mjs taban <folder of the game>              writes taban.json: the files (name: sha256) in the oldest program that can use the packs.
//                                                          Needed again only when the program itself changes (main.js, preload.js, MainActivity.java)
//   node paket.mjs yap <folder of the game> <file>         makes a pack, only to look at or for tests; korada-sunucu/yukle.mjs makes the real one and puts it on the server
// A pack is brotli(n: 4 bytes, the head: n bytes of JSON, then the files one after the other).
//   head: { v: version of the game, en: the oldest program that can use it, all: { name: sha256 } of the whole game, l: [[name, bytes], ...] what lies in the pack }
import { readFileSync, readdirSync, writeFileSync } from 'node:fs'; import { join } from 'node:path'; import { createHash } from 'node:crypto'; import { brotliCompressSync, constants as Z } from 'node:zlib'; import { fileURLToPath } from 'node:url';

export const sha = (b) => createHash('sha256').update(b).digest('hex'), kept = (n) => !/^\.|README\.md$|\.map$/.test(n); // kept: what of the game goes into the programs, the same rule as in yap.mjs and yap-android.mjs
export function names(dir, u = '') { const l = []; for (const e of readdirSync(join(dir, u), { withFileTypes: true })) if (kept(e.name)) e.isDirectory() ? l.push(...names(dir, u + e.name + '/')) : l.push(u + e.name); return l.sort(); }
export const version = (dir) => /SURUM = '([\d.]+)'/.exec(readFileSync(join(dir, 'js/net/adres.js'), 'utf8'))[1];
export function pack(dir, base) { // base: taban.json. {v, en, bytes, b, h, n}
  const all = {}, l = [], body = []; for (const u of names(dir)) { if (!/^(?:[\w-]+\/)*[\w-]+(?:\.[\w-]+)+$/.test(u)) throw new Error('a name the program would refuse: ' + u); const b = readFileSync(join(dir, u)); all[u] = sha(b); if (base.all[u] !== all[u]) { l.push([u, b.length]); body.push(b); } }
  const v = version(dir), head = Buffer.from(JSON.stringify({ v, en: base.v, all, l })), n = Buffer.alloc(4); n.writeUInt32LE(head.length); const raw = Buffer.concat([n, head, ...body]), bytes = brotliCompressSync(raw, { params: { [Z.BROTLI_PARAM_QUALITY]: 11, [Z.BROTLI_PARAM_LGWIN]: 24, [Z.BROTLI_PARAM_SIZE_HINT]: raw.length } }); return { v, en: base.v, bytes, b: bytes.length, h: sha(bytes), n: l.length, raw: raw.length };
}
export const TABAN = join(fileURLToPath(new URL('.', import.meta.url)), 'taban.json');
if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const [, , what, dir, out] = process.argv; if (what === 'taban') { const all = {}; for (const u of names(dir)) all[u] = sha(readFileSync(join(dir, u))); const o = { v: version(dir), all }; writeFileSync(out || TABAN, JSON.stringify(o, null, 0).replace(/","/g, '",\n"') + '\n'); console.log('taban', o.v, Object.keys(all).length, 'files'); }
  else if (what === 'yap') { const p = pack(dir, JSON.parse(readFileSync(process.env.TABAN || TABAN))); writeFileSync(out, p.bytes); writeFileSync(out + '.json', JSON.stringify({ v: p.v, en: p.en, b: p.b, h: p.h })); console.log(`${p.v} for programs from ${p.en}: ${p.n} files, ${(p.raw / 1e6).toFixed(2)} MB, packed ${(p.b / 1e6).toFixed(2)} MB`); } else { console.error('node paket.mjs taban|yap <folder of the game> [file]'); process.exit(1); }
}
