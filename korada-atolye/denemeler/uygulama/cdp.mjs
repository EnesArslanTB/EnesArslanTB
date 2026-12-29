// Small helper for the tests: starts the packed app, talks to its page over the debugging port, presses real keys on the virtual screen.
import { spawn, execFileSync } from 'node:child_process'; import { openSync, writeFileSync } from 'node:fs';
export const wait = (ms) => new Promise((r) => setTimeout(r, ms));
export const W = '/tmp/claude-0/s/501060920150/scratchpad/app';
export function start(bin, { port = 9371, display = ':71', home = W + '/dene/ev', args = [], log = W + '/log/app.log', gpu = ['--use-gl=angle', '--use-angle=swiftshader'] } = {}) {
  const f = openSync(log, 'w'); const env = { ...process.env, DISPLAY: display, XDG_CONFIG_HOME: home, HOME: home, LANG: 'tr_TR.UTF-8', LANGUAGE: 'tr', ELECTRON_ENABLE_LOGGING: '1' }; delete env.NODE_OPTIONS;
  const p = spawn(bin, ['--no-sandbox', ...gpu, `--remote-debugging-port=${port}`, '--enable-logging=stderr', ...args], { env, stdio: ['ignore', f, f] }); p.port = port; p.over = new Promise((r) => p.on('exit', (c, s) => { p.code = c ?? s; r(p.code); })); return p;
}
export async function page(p, t = 40000) {
  const t0 = Date.now(); let ws; for (;;) { try { const l = await (await fetch(`http://127.0.0.1:${p.port}/json`)).json(); ws = l.find((x) => x.type === 'page')?.webSocketDebuggerUrl; if (ws) break; } catch { /* not yet */ } if (Date.now() - t0 > t) throw new Error('no page'); if (p.code !== undefined) throw new Error('program over ' + p.code); await wait(200); }
  const s = new WebSocket(ws); await new Promise((r, j) => { s.onopen = r; s.onerror = j; }); let n = 0; const open = new Map(), said = [];
  s.onmessage = (m) => { const d = JSON.parse(m.data); if (d.id) { const o = open.get(d.id); open.delete(d.id); d.error ? o[1](new Error(JSON.stringify(d.error))) : o[0](d.result); } else if (d.method === 'Runtime.consoleAPICalled') said.push(d.params.type + ': ' + d.params.args.map((a) => a.value ?? a.description).join(' ')); else if (d.method === 'Runtime.exceptionThrown') said.push('EXC: ' + (d.params.exceptionDetails.exception?.description || d.params.exceptionDetails.text)); else if (d.method === 'Log.entryAdded') said.push('LOG ' + d.params.entry.level + ': ' + d.params.entry.text + ' ' + (d.params.entry.url || '')); };
  s.onclose = () => { for (const o of open.values()) o[1](new Error('closed')); open.clear(); };
  const send = (method, params = {}) => new Promise((r, j) => { const id = ++n; open.set(id, [r, j]); s.send(JSON.stringify({ id, method, params })); });
  await send('Runtime.enable'); await send('Log.enable'); await send('Page.enable');
  const ev = async (e, gesture = false) => { const r = await send('Runtime.evaluate', { expression: e, awaitPromise: true, returnByValue: true, userGesture: gesture }); if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text); return r.result.value; };
  const until = async (e, ms = 60000) => { const t1 = Date.now(); for (;;) { let v; try { v = await ev(e); } catch (x) { v = null; if (/closed/.test(x.message)) throw x; } if (v) return v; if (Date.now() - t1 > ms) throw new Error('waited in vain for ' + e); await wait(250); } };
  return { send, ev, until, said, close: () => s.close(), shot: async (f) => writeFileSync(f, Buffer.from((await send('Page.captureScreenshot', { format: 'png' })).data, 'base64')) };
}
export const x = (display, ...a) => execFileSync('xdotool', a, { env: { ...process.env, DISPLAY: display } }).toString().trim();
export const screen = (display, f) => execFileSync('import', ['-window', 'root', f], { env: { ...process.env, DISPLAY: display } });
