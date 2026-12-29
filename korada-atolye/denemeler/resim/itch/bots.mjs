// players made of nothing but messages, for pictures and films: const b = await new Bot('Mert', ['posu', '%1a']).in(); b.put(x, y, z, yaw, { held: 'tarama', bits: 33 }); b.act(160, 'E', 'otur')
import { createRequire } from 'node:module'; const WS = createRequire('/home/user/EnesArslanTB/korada-sunucu/dene.mjs')('ws'); let made = 0; /* every one from an address of its own: the server lets only ten new accounts an hour come from one */
const ROUND = 1e7, key = (n) => Buffer.from(new Uint8Array(32).map((_, i) => (n.charCodeAt(i % n.length) * 31 + i * 7) & 255)).toString('base64url');
export const GROUND = 1, LOW = 2, RUN = 8, ADS = 32, TORCH = 64;
export class Bot {
  constructor(name, look = [], url = 'ws://127.0.0.1:8787/ada/1') { this.name = name; this.look = look; this.url = url; this.s = null; this.off = 0; this.did = 0; }
  in() { return new Promise((done, no) => { const ws = this.ws = new WS(this.url, { localAddress: '127.0.1.' + (1 + made++ % 250) }); ws.onopen = () => this.say('m', 2, this.name, key(this.name), this.look); ws.onerror = no; ws.onmessage = (e) => { const m = JSON.parse(e.data); if (m[0] === 'w') { this.off = m[1].now - Date.now(); this.pid = m[1].pid; this.uid = m[1].uid; } if (m[0] === 'x') no(new Error(this.name + ' ' + m[1])); if (m[0] === 'W') { this.z = setInterval(() => this.tell(), 100); done(this); } if (m[0] === 'g' && m[1] === 'davet') this.say('g', 'evet', m[2]); }; ws.onclose = () => clearInterval(this.z); }); }
  say(...m) { if (this.ws.readyState === 1) this.ws.send(JSON.stringify(m)); }
  put(x, y, z, yaw, o = {}) { this.s = { x, y, z, yaw, pitch: 0, bits: GROUND, held: 0, vx: 0, vz: 0, ...o }; this.tell(); }
  tell() { const s = this.s; if (!s) return; const q = this.move ? this.move(Date.now()) : s; this.say('s', q.x, q.y, q.z, Math.round(Date.now() + this.off) % ROUND, q.yaw, q.pitch, q.bits, q.vx, q.vz, q.held, this.did * 16 + (this.what || 0)); }
  act(...m) { this.say('a', ...m); }
  blow(what = 0) { this.did++; this.what = what; this.tell(); }
  wears(l) { this.look = l; this.say('o', l); }
  out() { clearInterval(this.z); this.ws.close(); }
}
