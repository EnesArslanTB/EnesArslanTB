// Reads the packed JSON files in data/: delta coded, deflated, base64 encoded binary with a small directory.
const td = (bytes) => new Response(new Blob([bytes]).stream().pipeThrough(new DecompressionStream('deflate'))).arrayBuffer();
export async function fetchBytes(url, onBytes) {
  const r = await fetch(url); if (!r.ok) throw new Error(url + ' ' + r.status);
  if (!r.body || !onBytes) { const b = await r.arrayBuffer(); onBytes?.(b.byteLength); return new Uint8Array(b); }
  const rd = r.body.getReader(), parts = []; let n = 0;
  for (;;) { const { done, value } = await rd.read(); if (done) break; parts.push(value); n += value.length; onBytes(value.length); }
  const o = new Uint8Array(n); let p = 0; for (const c of parts) { o.set(c, p); p += c.length; } return o;
}
export async function loadPack(url, onBytes) {
  const j = JSON.parse(new TextDecoder().decode(await fetchBytes(url, onBytes))); let b;
  if (Uint8Array.fromBase64) b = Uint8Array.fromBase64(j.z); else { const s = atob(j.z); b = new Uint8Array(s.length); for (let i = 0; i < s.length; i++) b[i] = s.charCodeAt(i); }
  j.z = null; return new Pack(j, new Uint8Array(await td(b)));
}
class Pack {
  constructor(j, b) { this.head = j; this.m = j.m; this.b = b; }
  has(k) { return k in this.m; }
  get(k) {
    const e = this.m[k]; if (!e) throw new Error('missing ' + k); const b = this.b, o = e.o, n = e.n;
    if (e.t === 'q') { // quantised vectors
      const c = e.c, out = new Float32Array(n * c);
      for (let j = 0; j < c; j++) { const lo = o + j * 2 * n, hi = lo + n, a = e.lo[j], s = e.sc[j]; let v = 0; for (let i = 0; i < n; i++) { const u = b[lo + i] | (b[hi + i] << 8); v = (v + ((u >>> 1) ^ -(u & 1))) & 65535; out[i * c + j] = a + v * s; } }
      return out;
    }
    if (e.t === 'o') { // octahedral normals -> snorm8 xyz + spare
      const out = new Int8Array(n * 4); let u = 0, v = 0;
      for (let i = 0; i < n; i++) {
        u = (u + b[o + i]) & 255; v = (v + b[o + n + i]) & 255; let x = ((u << 24) >> 24) / 127, z = ((v << 24) >> 24) / 127; const y = 1 - Math.abs(x) - Math.abs(z);
        if (y < 0) { const t = (1 - Math.abs(z)) * (x >= 0 ? 1 : -1); z = (1 - Math.abs(x)) * (z >= 0 ? 1 : -1); x = t; }
        const l = 127 / Math.hypot(x, y, z); out[i * 4] = Math.round(x * l); out[i * 4 + 1] = Math.round(y * l); out[i * 4 + 2] = Math.round(z * l);
      } return out;
    }
    if (e.t === 'i') { const out = new Uint32Array(n); let hw = 0; for (let i = 0; i < n; i++) { const v = hw - (b[o + i] | (b[o + n + i] << 8)); out[i] = v; if (v + 1 > hw) hw = v + 1; } return out; }
    if (e.t === 'b') { const c = e.c, out = new Uint8Array(n * c); for (let j = 0; j < c; j++) { let v = 0; for (let i = 0; i < n; i++) { v = (v + b[o + j * n + i]) & 255; out[i * c + j] = v; } } return out; }
    if (e.t === 's') { const c = e.c, t = n * c, out = new Int16Array(t); for (let j = 0; j < c; j++) { let v = 0; for (let i = 0; i < n; i++) { const p = o + j * n + i, u = b[p] | (b[p + t] << 8); v = (v + ((u >>> 1) ^ -(u & 1))) & 65535; out[i * c + j] = (v << 16) >> 16; } } return out; }
    if (e.t === 'w') { const out = new Uint16Array(n); for (let i = 0; i < n; i++) out[i] = b[o + i] | (b[o + n + i] << 8); return out; }
    if (e.t === 'h') { // square height field with plane prediction
      const t = n * n, out = new Uint16Array(t);
      for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { const i = y * n + x, u = b[o + i] | (b[o + t + i] << 8), w = x ? out[i - 1] : 0, a = y ? out[i - n] : 0, d = x && y ? out[i - n - 1] : 0; out[i] = a + w - d + ((u >>> 1) ^ -(u & 1)); }
      return out;
    }
    if (e.t === 'f') return new Float32Array(b.slice(o, o + n * 4).buffer);
    throw new Error('type ' + e.t);
  }
}
