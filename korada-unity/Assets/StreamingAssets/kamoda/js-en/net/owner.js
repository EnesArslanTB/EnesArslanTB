// What only the owner of the game may do (korada-sunucu/yonetim.js): send somebody off the island, keep an account out, tell everybody something.
// It is typed where one writes to the others, with a stroke in front: /yonetici and the code once (/yonetici bırak gives it up again), then /at name, /yasakla name, /af name, /duyuru text. In the team window the owner finds buttons for it.
import { kok } from './giris.js';

const WHAT = { yonetici: 'gir', owner: 'gir', at: 'at', kick: 'at', yasakla: 'yasak', yasak: 'yasak', ban: 'yasak', af: 'af', affet: 'af', unban: 'af', duyuru: 'duyuru', say: 'duyuru', yardim: 'yardim', help: 'yardim' };
export class Owner {
  constructor(N) { this.N = N; this.on = false; } // on: this account belongs to the owner, says the server
  tell(t, bad) { this.N.G.ui.team.say(t, bad); }
  hear(k, a, b) {
    const G = this.N.G; if (!this.N.ready) return; switch (k) {
      case 'duyuru': if (typeof a !== 'string') return; G.ui.title('Announcement', a); G.ui.chat.put('Announcement', a, 'news'); G.audio.play('gorev', null, 0.8); break;
      case 'tamam': if (a === 'birak') { this.on = false; this.tell('You are no longer the owner'); } else if (a === 'gir') { this.on = true; this.tell('You are the owner of the island now, type /help for the commands'); } else this.tell(a === 'at' ? `${b} has been sent off and cannot come back for 10 minutes` : a === 'yasak' ? `${b} has been banned` : `${b} may come in again`); break;
      case 'hayir': this.tell(a === 'kod' ? 'That is not the owner\'s code' : a === 'izin' ? 'Only the owner of the island can do that' : a === 'kendin' ? 'You cannot do that to yourself' : 'No such player was found', true); break; default:
    }
  }
  off(pid) { this.N.say('z', 'at', pid); }
  ban(pid) { this.N.say('z', 'yasak', pid, 0); }
  order(s) { // a line that begins with a stroke
    const m = /^\/\s*(\S*)\s*(.*)$/.exec(s), w = WHAT[kok(m[1])], r = m[2].trim(), N = this.N; if (!w || (w === 'yardim' && !this.on)) { this.tell('There is no such command', true); return; }
    if (w === 'yardim') { for (const [a, b] of [['/say text', 'tells everybody in big letters'], ['/kick name', 'sends somebody off for 10 minutes'], ['/ban name', 'that account cannot come back'], ['/unban name', 'lifts the ban']]) N.G.ui.chat.put(a, b, 'news'); return; }
    if (!r) { this.tell('Something has to follow the command', true); return; } if (w === 'gir' && kok(r) === 'birak') { N.say('z', 'birak'); return; } if (w === 'gir' || w === 'af' || w === 'duyuru') { N.say('z', w, r); return; }
    const l = N.team.find(r), O = l.find((q) => kok(q.name) === kok(r)) || (l.length === 1 ? l[0] : null); if (!O) { this.tell(l.length ? 'There are several people by that name, type all of it' : 'No such player was found', true); return; } if (w === 'at') this.off(O.pid); else this.ban(O.pid);
  }
}
