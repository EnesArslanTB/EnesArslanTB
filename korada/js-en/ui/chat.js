// What people write to each other while playing: the lines that come up at the side and go again, the field one writes into (Enter), and what stands over the head of whoever has written.
// The server passes it on and covers ugly words (korada-sunucu/soz.js). Nothing is kept: whoever was not on the island has not heard it.
import { el } from './hud.js';
import { store } from '../core/settings.js';

const STAY = 14, KEEP = 24, KEY = 'korada.sus'; // seconds a line is seen, lines that come back while one writes

export class Chat {
  constructor(ui) {
    this.ui = ui; this.G = ui.G; this.on = false; this.team = 0; this.l = []; this.last = ''; this.deaf = new Set(store.get(KEY) || []); // team: 1 writes to the own team only; deaf: the accounts one does not want to read
    this.log = el('<ol id="chat" role="log" aria-live="polite"></ol>'); ui.hud.root.append(this.log);
    this.form = el('<form id="say" hidden><button type="button" class="who"></button><input name="soz" maxlength="120" autocomplete="off" spellcheck="false" enterkeyhint="send" placeholder="Write a message" aria-label="Write a message"><button type="submit" class="pri">Send</button><p></p></form>'); ui.root.append(this.form); this.q = this.form.querySelector('input'); this.who = this.form.querySelector('.who');
    this.G.input.el.addEventListener('pointerdown', () => { if (this.ui.pad) this.stop(); }); this.form.addEventListener('submit', (e) => { e.preventDefault(); this.send(); }); this.who.addEventListener('click', () => { this.swap(); this.q.focus(); });
    this.q.addEventListener('keydown', (e) => { if (e.key === 'Enter' && e.repeat) e.preventDefault(); /* still the press that has opened it */ else if (e.code === 'Tab') { e.preventDefault(); this.swap(); } else if (e.code === 'Escape') { e.preventDefault(); this.G.input.k.Escape = true; /* the mouse comes back when the key comes up */ ui.escT = performance.now(); this.stop(); } });
  }
  // ---- writing
  start() {
    const G = this.G, N = G.net; if (this.on || !N.ready) return; if (!G.settings.chat) { this.ui.toast('Chat is off. You can turn it on in the settings.', 'no'); return; } this.on = true; if (!N.team.t) this.team = 0; this.mark(); this.form.hidden = false; this.ui.root.classList.add('saying'); this.q.value = this.last; this.last = ''; this.q.focus();
  }
  stop() { if (!this.on) return; this.on = false; this.form.hidden = true; this.ui.root.classList.remove('saying'); this.q.blur(); if (!this.ui.busy) this.ui.capture(); }
  send() { const s = this.q.value.trim(); this.q.value = ''; if (s[0] === '/') this.G.net.owner.order(s); else if (s) { this.sent = s; this.G.net.say('i', this.team, s); } this.stop(); } sent = '';
  swap() { this.team = !this.team && this.G.net.team.t ? 1 : 0; this.mark(); }
  mark() { const t = !!this.G.net.team.t; this.who.textContent = this.team ? 'Team' : 'Everyone'; this.who.classList.toggle('mate', !!this.team); this.form.querySelector('p').textContent = this.ui.pad ? 'Touch the game to cancel. Never write your password to anybody.' : t ? 'Tab switches between everyone and your team. Never write your password to anybody.' : 'Enter sends, Esc closes. Never write your password to anybody.'; }
  // ---- reading
  hear(pid, k, s) { // 0: ours was not passed on, and why
    const G = this.G, N = G.net; if (!pid) { this.last = this.sent; this.ui.toast(k === 'takim' ? 'Join a team first' : 'You are writing too fast, wait a moment', 'no'); return; } if (typeof s !== 'string' || !G.settings.chat) return; const me = pid === N.pid, O = N.others.l.get(pid); if (!me && (!O || this.deaf.has(O.uid))) return;
    this.put(me ? N.name : O.name, s, k ? 'mate' : me ? 'me' : ''); if (me) return; O.said = s; O.saidT = G.time + 4 + s.length * 0.07; G.audio.play('tik', null, 0.35);
  }
  put(name, s, c) { const e = el('<li><b></b></li>'); e.className = c; e.firstChild.textContent = name; e.append(s); this.log.append(e); this.l.push({ e, t: STAY }); if (this.l.length > KEEP) this.l.shift().e.remove(); }
  mute(uid) { if (!this.deaf.delete(uid)) this.deaf.add(uid); store.set(KEY, [...this.deaf].slice(-300)); }
  clear() { for (const m of this.l) m.e.remove(); this.l = []; this.last = ''; }
  update(dt) { const G = this.G; if (this.on && (!G.net.ready || this.ui.busy || G.player.dead || G.title)) this.stop(); for (const m of this.l) if (m.t > 0 && (m.t -= dt) <= 0) m.e.classList.add('old'); }
}
