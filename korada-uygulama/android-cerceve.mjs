// The table of Android's own resources (names and numbers of attributes, themes …) rewritten so that the aapt2 of Ubuntu can read it: node android-cerceve.mjs <android-all-17.jar> <out.apk>
// Newer Androids write it shorter: places as two bytes instead of four (flag 2), lists of only the entries that exist (flag 1), and a simple entry in eight bytes instead of sixteen (flag 8). Here everything is written out again in the long form.
import { execFileSync } from 'node:child_process'; import { mkdtempSync, rmSync, writeFileSync } from 'node:fs'; import { dirname, join } from 'node:path'; import { pathToFileURL } from 'node:url';
export function frame(jar, out) {
  const get = (n) => execFileSync('unzip', ['-p', jar, n], { maxBuffer: 1 << 28 }), d = get('resources.arsc'), parts = [];
  const type = (c, total) => { // one kind of resource in one configuration
    const h = c.readUInt16LE(2), flags = c[9], n = c.readUInt32LE(12), start = c.readUInt32LE(16), at = new Array(total).fill(-1);
    for (let i = 0; i < n; i++) if (flags & 1) at[c.readUInt16LE(h + 4 * i)] = c.readUInt16LE(h + 4 * i + 2) * 4; else if (flags & 2) { const v = c.readUInt16LE(h + 2 * i); if (v !== 0xffff) at[i] = v * 4; } else { const v = c.readUInt32LE(h + 4 * i); if (v !== 0xffffffff) at[i] = v; }
    const list = Buffer.alloc(4 * total, 0xff), body = []; let size = 0;
    at.forEach((v, i) => { if (v < 0) return; const p = start + v, f = c.readUInt16LE(p + 2); let e; if (f & 8) { e = Buffer.alloc(16); e.writeUInt16LE(8, 0); e.writeUInt16LE(f & 0xf7, 2); e.writeUInt32LE(c.readUInt16LE(p), 4); e.writeUInt16LE(8, 8); e[11] = f >> 8; e.writeUInt32LE(c.readUInt32LE(p + 4), 12); } else { const s = c.readUInt16LE(p); e = c.subarray(p, p + (f & 1 ? s + 12 * c.readUInt32LE(p + 12) : s + 8)); } list.writeUInt32LE(size, 4 * i); body.push(e); size += e.length; });
    const head = Buffer.from(c.subarray(0, h)); head[9] = flags & ~3; head.writeUInt32LE(total, 12); head.writeUInt32LE(h + list.length, 16); head.writeUInt32LE(h + list.length + size, 4); return Buffer.concat([head, list, ...body]);
  };
  for (let o = 12; o < d.length; o += d.readUInt32LE(o + 4)) { const c = d.subarray(o, o + d.readUInt32LE(o + 4)); if (c.readUInt16LE(0) !== 0x200) { parts.push(c); continue; }
    const h = c.readUInt16LE(2), in_ = [], count = {}; for (let p = h; p < c.length; p += c.readUInt32LE(p + 4)) { const x = c.subarray(p, p + c.readUInt32LE(p + 4)), t = x.readUInt16LE(0); if (t === 0x202) count[x[8]] = x.readUInt32LE(12); in_.push(t === 0x201 ? type(x, count[x[8]]) : x); }
    const head = Buffer.from(c.subarray(0, h)); head.writeUInt32LE(h + in_.reduce((a, x) => a + x.length, 0), 4); parts.push(head, ...in_); }
  const head = Buffer.from(d.subarray(0, 12)); head.writeUInt32LE(12 + parts.reduce((a, x) => a + x.length, 0), 4);
  const t = mkdtempSync(join(dirname(out), 'cerceve-')); writeFileSync(join(t, 'resources.arsc'), Buffer.concat([head, ...parts])); writeFileSync(join(t, 'AndroidManifest.xml'), get('AndroidManifest.xml')); rmSync(out, { force: true }); execFileSync('zip', ['-q', '-0', '-j', out, join(t, 'resources.arsc'), join(t, 'AndroidManifest.xml')]); rmSync(t, { recursive: true }); return out;
}
if (import.meta.url === pathToFileURL(process.argv[1]).href) console.log(frame(process.argv[2], process.argv[3]));
