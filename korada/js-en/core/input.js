// Keyboard, mouse and touch, reduced to a few numbers the game reads once per frame.
import { settings } from './settings.js';
const MAC = /mac|iphone|ipad/i.test(navigator.platform || '');

export class Input {
  constructor(el) {
    this.el = el; this.k = {}; this.b = [false, false, false]; this.hit = new Set(); this.dx = this.dy = 0; this.wheel = 0; this.locked = false; this.drag = false; this.free = false; this.active = false; this.touch = { on: false, x: 0, y: 0, run: false }; this.onLock = null; this.lastLock = 0; this.wanted = false; this.wait = false; this.byClick = false; // wanted: the game should have the mouse, whether the browser has given it yet or not
    const typing = (e) => /INPUT|TEXTAREA|SELECT/.test(e.target.tagName || '');
    addEventListener('keydown', (e) => { if (typing(e)) return; if (['Tab', 'Space', 'ArrowUp', 'ArrowDown', 'ControlLeft', 'KeyS', 'KeyD', 'KeyF'].includes(e.code) && !e.metaKey) e.preventDefault(); else if (e.ctrlKey && !e.shiftKey && (this.locked || this.free) && /^(Key|Digit)/.test(e.code)) e.preventDefault(); /* no reload, search or change of tab by a slip while playing */ if (e.repeat) return; this.k[e.code] = true; this.hit.add(e.code); if (this.wanted && !this.locked && !this.free && !e.altKey && !e.metaKey && !e.ctrlKey && /^(Key[WASDFRC]$|Digit|Arrow|Space|Shift)/.test(e.code)) this.capture(); });
    addEventListener('keyup', (e) => { this.k[e.code] = false; if (e.code === 'Escape' && this.wait) { this.wait = false; if (this.wanted) this.capture(); } }); addEventListener('blur', () => { this.k = {}; this.b = [false, false, false]; });
    el.addEventListener('mousedown', (e) => { if (!this.active) return; if (!this.locked && !this.free) { this.capture(true); return; } this.b[e.button] = true; this.hit.add('M' + e.button); if (this.free) this.drag = true; e.preventDefault(); });
    addEventListener('mouseup', (e) => { this.b[e.button] = false; this.drag = false; if (e.button > 2) e.preventDefault(); }); addEventListener('mousedown', (e) => { if (e.button > 2) e.preventDefault(); }); /* the side buttons must not leave the page */ el.addEventListener('contextmenu', (e) => e.preventDefault());
    addEventListener('mousemove', (e) => { if (!this.active || !(this.locked || (this.free ? this.drag : this.wanted))) return; const lim = 260; if (Math.abs(e.movementX) > lim || Math.abs(e.movementY) > lim) return; this.dx += e.movementX; this.dy += e.movementY; });
    addEventListener('wheel', (e) => { if (this.active) this.wheel += Math.sign(e.deltaY); }, { passive: true });
    document.addEventListener('pointerlockchange', () => { const was = this.locked; this.locked = document.pointerLockElement === el; if (this.locked) { this.ever = true; this.free = false; if (!this.wanted) document.exitPointerLock(); } /* it came late: a window is open by now */ this.lastLock = performance.now(); if (!this.locked) this.b = [false, false, false]; if (was !== this.locked) this.onLock?.(this.locked); });
    document.addEventListener('pointerlockerror', () => { this.refused(); });
  }
  refused(now) { if (this.ever || !(now || this.byClick)) return; this.byClick = false; if (now || ++this.fails > 1) { this.free = true; this.onLock?.(true); } } fails = 0; // no lock to be had here: the view turns while a button is held
  capture(click) { // While Esc is down the asking waits: the browser takes the mouse away again when Esc comes up, and the game would take that for a wish to pause
    if (this.locked || this.touch.on) return; this.wanted = true; if (this.k.Escape) { this.wait = true; return; } this.byClick = !!click; try { const p = this.el.requestPointerLock({ unadjustedMovement: false }); p?.catch?.((e) => { if (e.name === 'SecurityError' || e.name === 'NotSupportedError') this.refused(true); }); } catch { this.refused(true); }
  }
  release() { this.wanted = this.wait = false; if (this.locked) document.exitPointerLock(); this.drag = false; this.b = [false, false, false]; }
  get low() { return !!(this.k.KeyC || this.touch.crouch || (MAC && this.k.ControlLeft)); } // crouch or dive. Not with Ctrl: Ctrl and W together close the tab, and no page can stop that
  get slip() { return !MAC && (this.hit.has('ControlLeft') || this.hit.has('ControlRight')); }
  pressed(c) { return this.hit.has(c); }
  axis() { const k = this.k, t = this.touch; let x = (k.KeyD || k.ArrowRight ? 1 : 0) - (k.KeyA || k.ArrowLeft ? 1 : 0) + t.x, y = (k.KeyW || k.ArrowUp ? 1 : 0) - (k.KeyS || k.ArrowDown ? 1 : 0) + t.y; const l = Math.hypot(x, y); if (l > 1) { x /= l; y /= l; } return [x, y]; }
  look() { const s = 0.0021 * settings.sens, o = [this.dx * s, this.dy * s * (settings.invertY ? -1 : 1)]; this.dx = this.dy = 0; return o; }
  end() { this.hit.clear(); this.wheel = 0; }
}
