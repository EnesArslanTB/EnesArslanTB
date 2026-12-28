// the reader of the first pack format (JSON with base64), for converting
import fs from 'fs'; import zlib from 'zlib'; const D = process.env.OLD || '/tmp/claude-0/s/501060920150/scratchpad/old/data/';
const src = fs.readFileSync('/tmp/claude-0/s/501060920150/scratchpad/old/pack.js', 'utf8'); const i = src.indexOf('class Pack'); const Pack = new Function(src.slice(i) + '\nreturn Pack;')();
export const loadOld = (n) => { const j = JSON.parse(fs.readFileSync(D + n + '.json', 'utf8')); const b = zlib.inflateSync(Buffer.from(j.z, 'base64')); j.z = null; return new Pack(j, new Uint8Array(b)); };
