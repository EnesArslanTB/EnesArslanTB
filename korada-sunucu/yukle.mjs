// Puts the server onto Cloudflare, or a newer one in its place: node yukle.mjs
// The key comes from CLOUDFLARE_API_TOKEN and needs "Workers Scripts: Edit" and "Account Settings: Read". Nothing is touched but the one worker named below;
// islands and accounts stay where they are.
import { readFileSync } from 'node:fs';

const NAME = 'kamoda', FILES = ['isci.js', 'oda.js', 'takim.js', 'yonetim.js', 'soz.js', 'hesap.js', 'ad.js'], DATE = '2026-06-01', SURUM = JSON.parse(readFileSync(new URL('../korada-uygulama/package.json', import.meta.url))).version, /* the newest version of the game, older ones say so on their first page */ API = 'https://api.cloudflare.com/client/v4', KEY = process.env.CLOUDFLARE_API_TOKEN;
if (!KEY) { console.error('CLOUDFLARE_API_TOKEN is missing'); process.exit(1); }
async function ask(path, o = {}) {
  const r = await fetch(API + path, { ...o, headers: { authorization: 'Bearer ' + KEY, 'user-agent': 'kamoda-setup/1.0', ...o.headers }, signal: AbortSignal.timeout(60e3) }), t = await r.text(); let j; try { j = JSON.parse(t); } catch { throw new Error(`${path.replace(/[0-9a-f]{32}/, '…')}: HTTP ${r.status} ${t.slice(0, 200)}`); }
  if (!j.success) throw Object.assign(new Error(`${path.replace(/[0-9a-f]{32}/, '…')}: HTTP ${r.status} ${JSON.stringify(j.errors)}`), { status: r.status, errors: j.errors }); return j.result;
}
const list = await ask('/accounts'), acc = process.env.CLOUDFLARE_ACCOUNT_ID || (list.length === 1 ? list[0].id : ''); if (!acc) throw new Error(`${list.length} accounts, name one in CLOUDFLARE_ACCOUNT_ID`);
const W = `/accounts/${acc}/workers`, there = (await ask(W + '/scripts')).find((s) => s.id === NAME), sub = (await ask(W + '/subdomain'))?.subdomain; if (!sub) throw new Error('the account has no workers.dev name yet: open Workers in the dashboard once');
const f = new FormData(), meta = { main_module: FILES[0], compatibility_date: DATE, bindings: [{ type: 'durable_object_namespace', name: 'ADA', class_name: 'Ada' }, { type: 'durable_object_namespace', name: 'HESAP', class_name: 'Hesap' }, { type: 'plain_text', name: 'SURUM', text: SURUM }], keep_bindings: ['secret_text'] }; if (!there) meta.migrations = { new_tag: 'v1', new_sqlite_classes: ['Ada', 'Hesap'] }; // the two classes are made known once, with the first upload
f.append('metadata', new Blob([JSON.stringify(meta)], { type: 'application/json' })); for (const n of FILES) f.append(n, new Blob([readFileSync(new URL(n, import.meta.url))], { type: 'application/javascript+module' }), n);
const r = await ask(`${W}/scripts/${NAME}`, { method: 'PUT', body: f }); await ask(`${W}/scripts/${NAME}/subdomain`, { method: 'POST', body: JSON.stringify({ enabled: true, previews_enabled: false }), headers: { 'content-type': 'application/json' } }); if (process.env.YONETICI) await ask(`${W}/scripts/${NAME}/secrets`, { method: 'PUT', body: JSON.stringify({ name: 'YONETICI', text: process.env.YONETICI, type: 'secret_text' }), headers: { 'content-type': 'application/json' } }); // the owner's code is given only when it is set for the first time or changed, later uploads leave it as it is
console.log(`${there ? 'updated' : 'new'}, step ${r.migration_tag ?? '-'}, started in ${r.startup_time_ms ?? '?'} ms\nwss://${NAME}.${sub}.workers.dev`);
