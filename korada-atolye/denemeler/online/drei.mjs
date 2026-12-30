// lets node load the game's own modules: 'three' is the trimmed library of the game
import { registerHooks } from 'node:module';
registerHooks({ resolve(s, c, next) { return s === 'three' ? { url: 'file:///home/user/EnesArslanTB/korada/lib/three.min.js', shortCircuit: true, format: 'module' } : next(s, c); } });
