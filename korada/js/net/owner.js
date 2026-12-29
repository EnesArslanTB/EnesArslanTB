// What only the owner of the game may do (korada-sunucu/yonetim.js): send somebody off the island, keep an account out, tell everybody something.
// It is typed where one writes to the others, with a stroke in front: /yonetici and the code once (/yonetici bırak gives it up again), then /at name, /yasakla name, /af name, /duyuru text. In the team window the owner finds buttons for it.
import { kok } from './giris.js';

const WHAT = { yonetici: 'gir', owner: 'gir', at: 'at', kick: 'at', yasakla: 'yasak', yasak: 'yasak', ban: 'yasak', af: 'af', affet: 'af', unban: 'af', duyuru: 'duyuru', say: 'duyuru', yardim: 'yardim', help: 'yardim' };
export class Owner {
  constructor(N) { this.N = N; this.on = false; } // on: this account belongs to the owner, says the server
  tell(t, bad) { this.N.G.ui.team.say(t, bad); }
  hear(k, a, b) {
    const G = this.N.G; if (!this.N.ready) return; switch (k) {
      case 'duyuru': if (typeof a !== 'string') return; G.ui.title('Duyuru', a); G.ui.chat.put('Duyuru', a, 'news'); G.audio.play('gorev', null, 0.8); break;
      case 'tamam': if (a === 'birak') { this.on = false; this.tell('Artık yönetici değilsin'); } else if (a === 'gir') { this.on = true; this.tell('Artık adanın yöneticisisin, komutlar için /yardim yaz'); } else this.tell(a === 'at' ? `${b} oyundan çıkarıldı, 10 dakika giremez` : a === 'yasak' ? `${b} yasaklandı, artık giremez` : `${b} yeniden girebilir`); break;
      case 'hayir': this.tell(a === 'kod' ? 'Yönetici kodu yanlış' : a === 'izin' ? 'Bunu yalnız adanın yöneticisi yapabilir' : a === 'kendin' ? 'Bunu kendine yapamazsın' : 'Böyle bir oyuncu bulunamadı', true); break; default:
    }
  }
  off(pid) { this.N.say('z', 'at', pid); }
  ban(pid) { this.N.say('z', 'yasak', pid, 0); }
  order(s) { // a line that begins with a stroke
    const m = /^\/\s*(\S*)\s*(.*)$/.exec(s), w = WHAT[kok(m[1])], r = m[2].trim(), N = this.N; if (!w || (w === 'yardim' && !this.on)) { this.tell('Böyle bir komut yok', true); return; }
    if (w === 'yardim') { for (const [a, b] of [['/duyuru yazı', 'herkese büyük yazıyla duyurur'], ['/at isim', 'oyundan çıkarır, 10 dakika giremez'], ['/yasakla isim', 'bir daha giremez'], ['/af isim', 'yasağı kaldırır']]) N.G.ui.chat.put(a, b, 'news'); return; }
    if (!r) { this.tell('Komuttan sonra bir şey yazmalısın', true); return; } if (w === 'gir' && kok(r) === 'birak') { N.say('z', 'birak'); return; } if (w === 'gir' || w === 'af' || w === 'duyuru') { N.say('z', w, r); return; }
    const l = N.team.find(r), O = l.find((q) => kok(q.name) === kok(r)) || (l.length === 1 ? l[0] : null); if (!O) { this.tell(l.length ? 'Bu isimle birkaç kişi var, ismin tamamını yaz' : 'Böyle bir oyuncu bulunamadı', true); return; } if (w === 'at') this.off(O.pid); else this.ban(O.pid);
  }
}
