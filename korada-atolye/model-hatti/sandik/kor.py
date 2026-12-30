# Skin 2, "Kor": red enamel and black iron, and across it the trembling of the mountain as a line of light
from ortak import *
import sys, time
GL = [(0, '#8d0a0a'), (.35, '#ff2a1c'), (.7, '#ff8a78'), (1, '#fff1ea')]
def enamel(s, seed, lo='#2a0406', mid_='#6b0c0f', hi='#a81d1c'):
    big = s.noise(80, 500, 1 + seed, 1.3); mid = s.noise(8, 60, 2 + seed, 1.0); scr = s.noise(1.0, 60, 3 + seed, .75, 1, .05); s.big, s.mid = big, mid; k = sat(.46 + (big - .5) * .55 + (mid - .5) * .18 + (scr - .5) * .16); s.col[:] = ramp(k, [(0, lo), (.5, mid_), (1, hi)]); s.rgh[:] = sat(.30 + (mid - .5) * .25 + (big - .5) * .2); s.met[:] = .55; s.hgt = (scr - .5) * .35; return k
def hexes(s, n): # a mesh of six cornered holes: how far to the wall of the cell
    a = 2048 / n; r = a / 2; b = a * np.sqrt(3); X, Y = s.X, s.Y; x1, y1 = X % a - r, Y % b - b / 2; x2, y2 = (X - r) % a - r, (Y - b / 2) % b - b / 2; k = x1 * x1 + y1 * y1 < x2 * x2 + y2 * y2; x, y = np.abs(np.where(k, x1, x2)), np.abs(np.where(k, y1, y2)); return r - np.maximum(x, x * .5 + y * .8660254)
def glowing(s, m, wide=9, power=1.0, c='#ff2a1c'): # something that shines, and its light on what is round it
    h = blur(m, wide * SS); h2 = blur(m, wide * 3.2 * SS); g = sat(h * 1.5 + h2 * 1.1) * power; s.col = 1 - (1 - s.col) * (1 - (g * .75)[..., None] * hexc(c)); s.emi = np.maximum(s.emi, g * .55); core = sat(blur(m, 1.1 * SS)); s.lay(core, ramp(core, GL), .3, 0, 1)
def tremor(seed=12): # the line itself: calm, a warning, the great shock, and how it dies away
    r = np.random.default_rng(seed); x = np.concatenate([np.arange(0, 1024, 15.0), np.arange(1024, 2049, 20.0)]); env = 262 * np.exp(-((x - 430) / 74) ** 2) + 214 * np.exp(-((x - 590) / 66) ** 2) + 92 * np.exp(-((x - 740) / 90) ** 2) + 40 * np.exp(-((x - 270) / 70) ** 2) + 78 * np.exp(-((x - 1520) / 84) ** 2) + 36 * np.exp(-((x - 1640) / 70) ** 2) + 7; sg = np.where(np.arange(len(x)) % 2, 1, -1); y = sg * env * r.uniform(.55, 1.12, len(x)); y[0] = y[-1] = 0; x[1:-1] += r.uniform(-3, 3, len(x) - 2); return np.stack([x, y], 1)

IN, OUT = (44, 980), (1172, 1900) # the fields between the ribs. What is drawn round 1536 comes to lie in the middle of the outer field, however long the chest is
def lid():
    s = Sheet('A', 31); X, Y, H = s.X, s.Y, s.h0; k = enamel(s, 0); r = np.random.default_rng(3); h = hexes(s, 82); mesh = sat((h - 1.6) / 1.4)
    for x0, x1 in (IN, OUT):
        P = cham(x0, 52, x1, H - 52, 66); o = groove(s, P, 4); Q = inset(P, 22); i = s.poly(Q); lip = s.poly(inset(P, 4)) - i; s.lay(lip * .9, ramp(k, [(0, '#4a080a'), (.5, '#8f1415'), (1, '#cf2f28')]), .28, .6); s.hgt += lip * 2.2; s.lay(i, ramp(sat(k * .9 + (s.mid - .5) * .3), [(0, '#1a0304'), (.5, '#430709'), (1, '#6d0d0f')]), .42, .7); s.lay(i * mesh, '#0c0203', .7, .3); s.hgt -= i * (2.5 + mesh * 2.6); s.lay(groove_line(s, Q, 2.6), '#0a0102', .7, .3)
        for a, b, c in ((x0 + 96, x0 + 300, 1), (x1 - 300, x1 - 96, 1)): # plates that lie over the mesh, above and below
            for up in (1, -1):
                y0 = 74 if up > 0 else H - 74; T = [(a, y0), (b, y0), (b - 26, y0 + up * 30), (a + 26, y0 + up * 30)]; t = s.poly(T); s.lay(t, ramp(k, [(0, '#3f0709'), (1, '#a51d1b')]), .3, .6); s.hgt += t * 3
    for y in range(1, 6): yy = 74 + (H - 148) * y / 6; m = sat(1.1 - np.abs(Y - yy)) * s.poly([inset(cham(x0, 52, x1, H - 52, 66), 24) for x0, x1 in (IN, OUT)]); s.lay(m * .35, '#ff5a48', e=.12)
    L = tremor(); y0 = H / 2; p = np.stack([L[:, 0], y0 + L[:, 1]], 1); glowing(s, s.poly(wire(p, 6.0)), 9, .95)
    for x in (0, 1024): # the black ribs between the fields, a slit of light in each
        m = s.poly([(x - 30, -20), (x + 30, -20), (x + 30, H + 20), (x - 30, H + 20)]); s.lay(m, ramp(sat(.4 + (s.mid - .5) * .6), [(0, '#0b0b0d'), (1, '#2b2a2e')]), .45, .6, 0); s.hgt = np.where(m > .5, 3 + (s.mid - .5) * .4, s.hgt)
        for a, b in ((60, 300), (H - 300, H - 60)): glowing(s, s.poly(cham(x - 5, a, x + 5, b, 4)), 7, .8)
        for yy in (30, 330, H - 330, H - 30): bolt(s, x, yy, 9)
    lab = np.zeros((s.h, s.w), np.float32)
    for x, y, tx, z in ((150, 144, 'KAMODA', 30), (874, H - 144, 'KOR', 30), (OUT[0] + 116, 144, 'KAMODA', 30), (OUT[1] - 116, H - 144, 'KOR', 30)): put(lab, text(tx, z * SS, gap=2 * SS), (x + 30 * (1 if x % 1024 < 512 else -1)) * SS, (y + GUT) * SS)
    s.lay(lab * .9, '#ffd6cc', .4, 0, .25); wear(s, 7); e = np.minimum(Y, H - Y); s.col *= (1 - .5 * np.exp(-np.maximum(e, 0) / 14))[..., None]; return s.done(.9)
def wear(s, seed): # scratches down to the bare metal
    n = s.noise(1.1, 110, seed, .85, 1, .04); big = s.noise(40, 240, seed + 1, 1.2); m = step(.86, .92, n + (big - .5) * .40) * (1 - sat(s.emi * 3)); s.lay(m * .40, '#a9958e', .35, .9)
    n = s.noise(3, 40, seed + 2, .9); m = step(.87, .885, n + (big - .5) * .25) * (1 - sat(s.emi * 3)); s.lay(m * .85, '#1b1113', .6, .6); s.hgt -= m * .8

def tower(x, y, z): # the lighthouse again, as a sign
    f = lambda p: [(x + u * z, y + v * z) for u, v in p]; return [f(p) for p in ([(-12, -22), (12, -22), (19, 50), (-19, 50)], [(-19, -30), (19, -30), (17, -24), (-17, -24)], [(-10, -48), (10, -48), (10, -32), (-10, -32)], [(-14, -50), (0, -64), (14, -50)], [(-24, 53), (24, 53), (24, 60), (-24, 60)], [(16, -44), (52, -56), (52, -30), (16, -37)], [(-16, -44), (-52, -56), (-52, -30), (-16, -37)])]
def front():
    s = Sheet('B', 32); X, Y, H = s.X, s.Y, s.h0; k = enamel(s, 0); r = np.random.default_rng(6); C = 512
    for x0, x1 in ((40, 984), OUT): P = cham(x0, 26, x1, H - 26, 40); groove(s, P, 4); o = s.poly(inset(P, 4)); s.hgt += o * 2.4; s.lay(groove_line(s, inset(P, 16), 2.4) * .8, '#1d0304', .6)
    # the plate with the name
    P = cham(C - 336, 112, C + 336, H - 112, 34); m = s.poly(P); h = hexes(s, 100); s.lay(m, ramp(sat(.35 + (s.mid - .5) * .5 + (1 - sat(h / 3)) * .4), [(0, '#0a0a0d'), (1, '#33323a')]), .38, .75, 0); s.hgt += m * 3 - m * sat((h - 1) / 2) * 1.0; s.lay(groove_line(s, P, 5), '#b9322b', .3, .8); s.lay(groove_line(s, inset(P, 14), 2), '#6b1a1a', .4, .6)
    for u, v in ((C - 312, 136), (C + 312, 136), (C - 312, H - 136), (C + 312, H - 136)): bolt(s, u, v, 7)
    w = np.zeros((s.h, s.w), np.float32); im = text('KAMODA', 118 * SS, gap=5 * SS); im = im.resize((int(im.width * .80), im.height), Image.LANCZOS); put(w, im, (C + 68) * SS, (H / 2 + GUT) * SS); g = blur(w, 8 * SS); s.lay(sat(g * 1.3) * (1 - w) * .5, '#ff3a26', e=.3); s.lay(w, '#fff0ea', .3, 0, .55); t = s.poly(tower(C - 250, H / 2 + 2, 1.05)); s.lay(sat(blur(t, 7 * SS) * 1.3) * (1 - t) * .5, '#ff3a26', e=.3); s.lay(t, '#fff0ea', .3, 0, .55)
    for sg in (-1, 1): # beside it: arrows pressed into the enamel and two small lights
        for i in range(3): x = C + sg * (372 + i * 24); A = [(x, H / 2 - 52), (x + sg * 24, H / 2), (x, H / 2 + 52), (x + sg * 11, H / 2 + 52), (x + sg * 35, H / 2), (x + sg * 11, H / 2 - 52)]; a = s.poly(A); s.lay(a, '#1a0304', .6, .3); s.hgt -= a * 2.5
        for y in (92, H - 92): glowing(s, s.poly(cham(C + sg * 392 - 15, y - 7, C + sg * 392 + 15, y + 7, 4)), 6, .8)
    for y in (68, H - 68): m = s.poly([[(C - 300 + i * 40, y + 9), (C - 280 + i * 40, y - 9), (C - 260 + i * 40, y + 9), (C - 267 + i * 40, y + 9), (C - 280 + i * 40, y - 1), (C - 293 + i * 40, y + 9)] for i in range(15)]); s.lay(m, '#1d0304', .6, .3); s.hgt -= m * 2
    # farther out: slits with the fire behind them, a light and an arrow at either side
    x0, w = 1286, 500; P = cham(x0, 74, x0 + w, H - 74, 30); m = s.poly(P); s.lay(m, ramp(sat(.4 + (s.mid - .5) * .6), [(0, '#0b0b0d'), (1, '#2b2a2e')]), .45, .6, 0); s.hgt -= m * 2; s.lay(groove_line(s, P, 4), '#a32a25', .3, .8)
    for i in range(6): y = 104 + i * 41; sl = s.poly([(x0 + 36, y), (x0 + w - 36, y), (x0 + w - 46, y + 21), (x0 + 26, y + 21)]); warm = sat((Y - y) / 21) * (.45 + 1.1 * np.exp(-((X - x0 - w / 2) / 160) ** 2)) * (.7 + (s.big - .5)); s.lay(sl, ramp(sat(warm), [(0, '#160203'), (.4, '#8d1208'), (.75, '#ff4a14'), (1, '#ffc27a')]), .5, 0, 0); s.emi = np.where(sl > .5, sat(warm) * .9, s.emi); s.hgt -= sl * 3; l = s.poly([(x0 + 26, y + 21), (x0 + w - 46, y + 21), (x0 + w - 48, y + 25), (x0 + 24, y + 25)]); s.lay(l * .8, '#6a6266', .35, .9, .1)
    for sg in (-1, 1):
        x = 1536 + sg * 292; glowing(s, s.poly(cham(x - 5, 132, x + 5, H - 132, 4)), 6, .8); a = s.poly([(x + sg * 26, H / 2 - 40), (x + sg * 44, H / 2), (x + sg * 26, H / 2 + 40), (x + sg * 34, H / 2 + 40), (x + sg * 52, H / 2), (x + sg * 34, H / 2 - 40)]); s.lay(a, '#1a0304', .6, .3); s.hgt -= a * 2.5
        for y in (66, H - 66): bolt(s, x, y, 7)
    for x in (0, 1024): m = s.poly([(x - 26, -20), (x + 26, -20), (x + 26, H + 20), (x - 26, H + 20)]); s.lay(m, ramp(sat(.4 + (s.mid - .5) * .6), [(0, '#0b0b0d'), (1, '#2b2a2e')]), .45, .6, 0); s.hgt = np.where(m > .5, 4 + (s.mid - .5) * .4, s.hgt); [bolt(s, x, y, 9) for y in (28, H - 28)]; glowing(s, s.poly(cham(x - 5, 80, x + 5, H - 80, 4)), 7, .8)
    wear(s, 7); e = np.minimum(Y, H - Y); s.col *= (1 - .5 * np.exp(-np.maximum(e, 0) / 14))[..., None]; return s.done(.9)
def rim():
    s = Sheet('C', 33); X, Y, H = s.X, s.Y, s.h0; k = enamel(s, 0); n = 32; w = 2048 / n
    for up in (0, 1): T = [[(i * w + 6 + up * w / 2, 100 if up else 30), ((i + 1) * w - 6 + up * w / 2, 100 if up else 30), ((i + .5) * w + up * w / 2, 48 if up else 82)] for i in range(n)]; m = s.poly(T); s.lay(m, '#1c0304' if up else '#c3302a', .5 if up else .3, .4); s.hgt += m * (-2.4 if up else 1.8)
    for y in (13, 118): m = sat(2.2 - np.abs(Y - y)); s.lay(m, '#0d0203', .7, .3); s.hgt -= m * 2
    m = s.poly([cham(i * 256 + 128 - 34, 60, i * 256 + 128 + 34, 71, 5) for i in range(8)]); b = s.poly([cham(i * 256 + 128 - 48, 48, i * 256 + 128 + 48, 83, 12) for i in range(8)]); s.lay(b, '#141316', .4, .7); s.hgt = np.where(b > .5, 2.5, s.hgt); glowing(s, m, 5, .8); wear(s, 7); return s.done()

IRON = [(0, '#08080a'), (.45, '#1b1b1f'), (.8, '#3a393f'), (1, '#6b6a72')]
def iron(s, tone=.42): mid = s.noise(9, 90, 41, 1.1); scr = s.noise(1.0, 70, 42, .75, 1, .05); pit = s.noise(1.4, 7, 43, .4); s.k = sat(tone + (mid - .5) * .42 + (scr - .5) * .35 + (pit - .5) * .2); s.col[:] = ramp(s.k, IRON); s.met[:] = .8; s.rgh[:] = sat(.46 + (mid - .5) * .3); s.hgt = (scr - .5) * .6 + (pit - .5) * 1.1
def cut(s, m, d=3.0, c='#020202'): s.lay(m, c, .8, .3, 0); s.hgt -= m * d
def trim():
    s = Sheet('T', 35); iron(s); X, Y = s.X, s.Y; n = 16; w = 2048 / n
    for y in (6, 53): cut(s, sat(1.7 - np.abs(Y - y)), 2.4)
    g = s.poly([cham(i * w + 40, 20, i * w + w - 24, 40, 7) for i in range(n)]); cut(s, g, 2.6, '#0a0203'); l = s.poly([cham(i * w + 47, 27, i * w + w - 31, 33, 3) for i in range(n)]); s.lay(l, '#c2241c', .35, 0, .35)
    for i in range(n): bolt(s, i * w + 20, 30, 8, '#7a7982', '#141416')
    cut(s, sat(1.6 - np.abs(Y - 60)), 2); return s.done()
def boards(): # ribbed iron
    s = Sheet('G', 36); iron(s, .36); f = (s.Y % 30) / 30; r = step(.0, .18, f) * step(1, .82, f); s.hgt += r * 4.5; s.lay((1 - r) * .8, '#050506', .8); return s.done()
def parts():
    s = Sheet('P', 37); iron(s, .46); X, Y = s.X, s.Y
    for q, sh in (('cap', CAP), ('side', SIDE), ('lock', LOCK)): P = moved(sh, q); m = s.poly(P); bevelled(s, m); cut(s, groove_line(s, inset(P, 10), 3.0)); s.lay(groove_line(s, inset(P, 14), 2.2), '#a3231d', .35, .4, .12)
    for i in range(3): u = 40 + i * 25; A = [(8 + u, 8 + 118 - u * .5 + 20 - i * 3), (8 + u, 8 + u), (8 + 118 - u * .5 + 20 - i * 3, 8 + u), (8 + 118 - u * .5 + 20 - i * 3, 8 + u + 9), (8 + u + 9, 8 + u + 9), (8 + u + 9, 8 + 118 - u * .5 + 20 - i * 3)]; cut(s, s.poly(A), 3)
    x0, y0, _, _ = PART['side']; cut(s, s.poly([[(x0 + 34 + i * 22, y0 + 34), (x0 + 46 + i * 22, y0 + 34), (x0 + 30 + i * 22, y0 + 92), (x0 + 18 + i * 22, y0 + 92)] for i in range(5)]), 3)
    x, y, w, h = PART['lock']; cx = x + w / 2; scr = cham(cx - 78, y + 26, cx + 78, y + 128, 18); m = s.poly(scr); hx = hexes(s, 120); s.lay(m, ramp(1 - sat(hx / 3), [(0, '#0c0204'), (1, '#4a0b0c')]), .4, .3); s.hgt -= m * 3; t = s.poly(tower(cx, y + 78, .72)); s.lay(sat(blur(t, 7 * SS) * 1.4) * (1 - t) * .6, '#ff3a26', e=.4); s.lay(t, '#fff0ea', .3, 0, .8); d = np.hypot(X - cx, (Y - (y + 178)) * .82); s.hgt += sat((34 - d) / 5) * 4.5; cut(s, sat(2 - np.abs(d - 35)), 1); glowing(s, sat(2.6 - np.abs(d - 27)), 4, .7); keyhole(s, cx, y + 166, .92)
    for a, b in [(8 + 24, 8 + 24), (8 + 150, 8 + 22), (8 + 22, 8 + 150), (x0 + 152, y0 + 22), (x0 + 22, y0 + 104), (x + 20, y + 152), (x + w - 20, y + 152)]: bolt(s, a, b, 8, '#7a7982', '#141416')
    twist(s, ((0, '#060607'), (.5, '#1d1d20'), (1, '#4b4a50'))); lx, ly, lw, lh = PART['light']; m = s.poly([(lx, ly), (lx + lw, ly), (lx + lw, ly + lh), (lx, ly + lh)]); t = 1 - np.abs((Y - ly) / lh * 2 - 1); s.lay(m, ramp(sat(t * 1.5 + .12), GL), .3, 0, 1); s.hgt = np.where(m > .5, 0, s.hgt); return s.done()

ROWS = dict(A=lid, B=front, C=rim, T=trim, G=boards, P=parts)
if __name__ == '__main__': run_rows('n', ROWS)
