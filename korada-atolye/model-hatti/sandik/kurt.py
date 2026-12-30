# Skin 1, "Kurt": black stained planks in a steel frame, a snarling wolf painted on in white, its fangs all along the front
from ortak import *
import sys, time
# the head, right half, x from its middle, y downwards; 1 = a pixel of the finished lid
WHITE = [
    [(60, -196), (186, -352), (226, -176), (238, -120), (206, -146), (176, -292), (96, -198), (84, -178)],                                                                   # ear
    [(118, -186), (163, -258), (160, -214), (184, -222), (188, -152), (152, -164)],                                                                                          # hair in it
    [(0, -262), (15, -208), (44, -240), (48, -194), (74, -172), (56, -150), (34, -164), (22, -136), (0, -166)],                                                              # tuft
    [(6, -132), (28, -128), (64, -146), (132, -148), (204, -124), (262, -66), (196, -98), (142, -98), (92, -74), (54, -36), (34, 6), (20, -50)],                             # brow
    [(50, -4), (88, -10), (138, -30), (178, -72), (232, -44), (212, -30), (266, 2), (220, 8), (262, 48), (212, 44), (240, 92), (192, 78), (208, 128), (168, 98), (120, 48), (76, 24)],   # cheek
    [(0, -92), (13, -40), (24, 14), (46, 50), (36, 58), (0, 54)],                                                                                                            # bridge of the nose
    [(66, 42), (108, 58), (148, 90), (180, 130), (160, 140), (124, 122), (92, 126), (62, 146), (30, 148), (8, 134), (16, 126), (46, 116), (64, 92), (70, 66)],               # lip
    [(180, 152), (194, 160), (174, 222), (136, 282), (84, 328), (40, 348), (0, 352), (0, 330), (36, 322), (86, 292), (132, 238), (160, 184)],                                 # jaw
    [(196, 176), (216, 214), (182, 224)], [(178, 238), (196, 282), (156, 270)], [(146, 288), (156, 334), (118, 314)], [(108, 322), (112, 370), (76, 344)], [(62, 350), (58, 392), (26, 358)],   # beard
    [(4, 158), (22, 158), (13, 184)], [(25, 158), (43, 160), (35, 190)],                                                                                                      # upper teeth
    [(50, 160), (68, 146), (90, 138), (90, 176), (80, 222), (66, 262), (56, 216)],
    [(96, 137), (119, 133), (110, 186)], [(123, 134), (143, 138), (134, 178)], [(147, 142), (162, 149), (153, 174)],
    [(3, 320), (18, 319), (11, 294)], [(20, 318), (33, 315), (28, 288)],                                                                                                      # lower teeth
    [(35, 314), (60, 303), (58, 272), (48, 226), (37, 268)], [(68, 298), (90, 283), (78, 250)], [(95, 278), (114, 258), (102, 228)], [(118, 252), (133, 232), (122, 206)], [(136, 226), (147, 206), (138, 186)],
    [(12, 72), (36, 69), (45, 78), (24, 82)],                                                                                                                                 # light on the nose
]
CUT = [[(26, 0), (70, 6), (60, 14)], [(30, 26), (78, 38), (66, 46)], [(84, 66), (112, 78), (90, 82)], [(96, 88), (128, 104), (100, 102)], [(150, -20), (196, -6), (150, -4)], [(150, 10), (200, 28), (156, 28)], [(60, -112), (120, -120), (150, -116), (100, -104), (70, -92)]]   # lines that stay dark
EYE = [(56, -26), (90, -56), (156, -80), (138, -46), (104, -26), (76, -16)]; PUPIL = [(104, -62), (112, -64), (112, -30), (104, -28)]; TONGUE = [(1.5, 250), (12, 240), (25, 244), (31, 262), (27, 290), (33, 300), (30, 314), (1.5, 317)]
SCAR = [[(-172, -156), (-164, -160), (-74, 40), (-84, 34)], [(-138, -160), (-131, -162), (-60, 6), (-68, 2)]]
def head(s, cx, cy, z, mir=(1, -1)): # masks: white, red, eye, dark
    f = lambda L: [[(cx + m * x * z, cy + y * z) for x, y in p] for p in L for m in mir]; r = lambda m: sat((blur(m, 1.5 * SS * z) - .5) * 5 / max(z, .4) + .5); return r(s.poly(f(WHITE), f(CUT))), r(s.poly(f([TONGUE]))), r(s.poly(f([EYE]))), np.maximum(s.poly(f([PUPIL])), s.poly([[(cx + x * z, cy + y * z) for x, y in p] for p in SCAR]))


def paint(s, m, c, worn=.5, e=0.):   # brushed on, gone where the wood is rough or rubbed
    k = s.grain; hole = step(.66, .80, k + (s.noise(1.2, 26, 63, .7, .12, 1.0) - .5) * .5 + (s.worn - .5) * worn * 1.1); m = m * (1 - hole * .85) * (1 - s.seam); tone = sat(.90 + (k - .5) * -.35 + (s.noise(8, 120, 64, 1.1, .3, 1) - .5) * .28); s.lay(m, hexc(c) * tone[..., None], .48, 0, e); s.hgt += m * .9
def slash(x, y, l, w, a, seed, n=22): # the mark of a claw: a long wedge with torn edges
    r = np.random.default_rng(seed); t = np.linspace(0, 1, n); mid = np.stack([x + np.cos(a) * l * (t - .5) - np.sin(a) * np.sin(t * np.pi) * l * .05, y + np.sin(a) * l * (t - .5) + np.cos(a) * np.sin(t * np.pi) * l * .05], 1); q = np.array([-np.sin(a), np.cos(a)]); f = np.sin(np.pi * t ** .72) ** .8 * w; return np.concatenate([mid + q * (f * (1 + r.normal(0, .16, n)))[:, None], (mid - q * (f * (1 + r.normal(0, .16, n)))[:, None])[::-1]])
def word(s, txt, cx, cy, size, down=False, gap=0, cut=1, squeeze=.86): # stencilled letters
    m = np.zeros((s.h, s.w), np.float32); L = [text(c, int(size * SS)) for c in txt]
    L = [im.resize((max(1, int(im.width * squeeze)), im.height), Image.LANCZOS) for im in L]; W2 = [im.width / SS for im in L]
    if down: tot = len(L) * (size * .73) + (len(L) - 1) * gap; y = cy - tot / 2 + size * .365; P = [(cx, y + i * (size * .73 + gap)) for i in range(len(L))]
    else: tot = sum(W2) + gap * (len(L) - 1); x = cx - tot / 2; P = []; 
    if not down:
        for w in W2: P.append((x + w / 2, cy)); x += w + gap
    for im, (x, y) in zip(L, P): put(m, im, x * SS, (y + GUT) * SS)
    if cut:
        c = [[(x - size * .5, y + size * .12), (x + size * .5, y - size * .20), (x + size * .5, y - size * .145), (x - size * .5, y + size * .165)] for x, y in P]; m *= 1 - s.poly(c)
    return m
def paw(x, y, z, a=0):
    c, q = np.cos(a), np.sin(a); f = lambda p: [(x + (u * c - v * q) * z, y + (u * q + v * c) * z) for u, v in p]; o = [f(curve([(0, -14), (22, -2), (34, 20), (24, 36), (0, 28), (-24, 36), (-34, 20), (-22, -2)], 6))]
    for u, v, t in ((-37, -18, -.35), (-15, -42, -.1), (15, -42, .1), (37, -18, .35)): o += [f([(u + (i * np.cos(t) - j * np.sin(t)), v + (i * np.sin(t) + j * np.cos(t))) for i, j in curve([(0, -15), (9, -4), (8, 12), (0, 16), (-8, 12), (-9, -4)], 5)]), f([(u + np.sin(t) * 18 - 4, v - 19), (u + np.sin(t) * 30, v - 40), (u + np.sin(t) * 18 + 4, v - 19)])]
    return o

def lid():
    s = Sheet('A', 21); planks(s, 5, 4); w, t, e, d = head(s, 512, 400, 1.0); mid = s.noise(10, 80, 5, 1.1)
    glow = blur(e, 16 * SS); s.lay(sat(glow * 1.6) * .5, '#5a0d04', e=.25); paint(s, w, '#ece6d8', .45); paint(s, t, '#b81f16', .3); yy = sat((s.Y - 318) / 62); s.lay(e, ramp(yy + (mid - .5) * .2, [(0, '#ffcb3a'), (.45, '#ff7a14'), (1, '#e02606')]), .35, 0, .85); s.lay(d, '#080606', .7, 0, 0)
    L = [slash(1024 + u, v, l, wd, -1.02, 30 + i) for i, (u, v, l, wd) in enumerate([(300, 300, 560, 13), (410, 380, 740, 18), (520, 440, 740, 19), (636, 520, 560, 14)])]; paint(s, s.poly(L), '#ece6d8', .7)
    paint(s, s.poly(paw(1118, 640, 1.15, -.25) + paw(1906, 170, 1.15, .35)), '#ece6d8', .8)
    for x in (512 - 432, 512 + 432): paint(s, word(s, 'KAMODA', x, 404, 104, True, 20), '#ece6d8', .75)
    spots = s.noise(2.5, 22, 66, .6); drip = step(.86, .89, spots + (s.worn - .5) * .30); s.lay(drip * .9, '#8c1610', .5); e = np.minimum(s.Y, s.h0 - s.Y); s.col *= (1 - .5 * np.exp(-np.maximum(e, 0) / 16))[..., None]; return s.done(.9)

def tooth(x, y, w, h, lean=0, up=1):  # up = 1 hangs down, -1 stands
    t = np.linspace(0, 1, 9); l = np.stack([x - w / 2 + (w / 2 + lean) * t ** 1.55, y + up * h * t], 1); r = np.stack([x + w / 2 + (lean - w / 2) * t ** 1.9, y + up * h * t], 1); return np.concatenate([[(x - w / 2, y - up * 30)], l, r[::-1], [(x + w / 2, y - up * 30)]])
def front():   # the whole front is its mouth
    s = Sheet('B', 22); k = planks(s, 3, 9); X, Y, H = s.X, s.Y, s.h0; big = s.noise(60, 420, 2, 1.3); r = np.random.default_rng(5); U, D = [], []
    for sg in (-1, 1): # the middle: small ones, the great fangs, then the cheek teeth
        for x, w, h, q in [(24, 44, 78, 0), (68, 44, 88, 4), (136, 88, 268, -10), (214, 62, 150, -6), (278, 62, 172, -6), (342, 60, 140, -5), (404, 58, 158, -4), (464, 58, 120, -3)]: U.append(tooth(512 + sg * x, 0, w, h, sg * q, 1))
        for x, w, h, q in [(22, 42, 62, 0), (76, 62, 206, 8), (180, 58, 108, 5), (246, 60, 134, 5), (310, 60, 116, 4), (373, 58, 128, 4), (434, 58, 104, 3)]: D.append(tooth(512 + sg * x, H, w, h, sg * q, -1))
    x = 1024 + 30
    for i, (w, h) in enumerate([(58, 138), (60, 160), (62, 128), (64, 176), (74, 214), (58, 130), (58, 150), (62, 120), (72, 206), (62, 166), (60, 132), (60, 156), (58, 124), (60, 146), (58, 118), (57, 134)]): U.append(tooth(x, 0, w, h, r.uniform(-5, 5), 1)); D.append(tooth(x + 31, H, w * .95, 92 + (h - 118) * .55 + r.uniform(-10, 14), r.uniform(-5, 5), -1)); x += 62.2
    throat = np.exp(-((Y - H * .52) / 80) ** 2) * sat(.78 + (big - .5) * .5); s.lay(throat * .85, ramp(sat(throat * .62 + (k - .5) * .8), [(0, '#080303'), (.45, '#260806'), (.8, '#6d160b'), (1, '#b3300f')]), e=0); s.emi = throat * .30
    u, d = s.poly(U), s.poly(D); gum = np.maximum(sat((17 + 7 * np.sin(X / 2048 * 2 * np.pi * 33) - Y) / 1.6), sat((Y - (H - 15 - 6 * np.sin(X / 2048 * 2 * np.pi * 33 + 2))) / 1.6)); al = np.maximum(u, d); sh = np.roll(blur(al, 5 * SS), 6 * SS, 0); s.lay(sh * (1 - al) * .75, '#020101', e=0); s.emi *= 1 - al
    root = np.where(Y < H / 2, sat(1 - Y / 74), sat(1 - (H - Y) / 66)); paint(s, al, '#ece6d8', .45, 0); s.lay(al * root * .5, '#8d7d5c'); edge = al * sat(1.0 - blur(al, 2.4 * SS)) * 1.4; s.lay(sat(edge) * .35, '#9d9076'); s.hgt += blur(al, 1.2 * SS) * 3.0; paint(s, gum, '#8f1a13', .5); s.hgt += gum * 1.6; s.emi *= 1 - gum; e = np.minimum(Y, H - Y); s.col *= (1 - .4 * np.exp(-np.maximum(e, 0) / 12))[..., None]; return s.done(.9)

def steel(s, seed=0, tone=.5): # bluish grey, brushed, scratched
    mid = s.noise(10, 90, 40 + seed, 1.1); scr = s.noise(1.0, 60, 41 + seed, .75, .04, 1); pit = s.noise(1.6, 10, 42 + seed, .5); b = sat(tone + (mid - .5) * .34 + (scr - .5) * .45); s.col[:] = ramp(b, [(0, '#2b3036'), (.4, '#5a636c'), (.7, '#8d97a1'), (1, '#c6cdd3')]); s.met[:] = .55; s.rgh[:] = sat(.42 + (mid - .5) * .3 - (scr - .5) * .2); s.hgt = (scr - .5) * 1.0 + (pit - .5) * .6; return mid
def chips(s, c, amount, seed, where=0): # what is left of an old coat of paint
    n = s.noise(9, 90, seed, 1.2) + (s.noise(1.5, 9, seed + 1, .6) - .5) * .25 + where; m = step(1 - amount, 1 - amount + .03, n); s.lay(m, hexc(c) * (.85 + .3 * s.noise(2, 20, seed + 2, .7))[..., None], .5, .1, 0); s.hgt += m * .9; return m
def rim():     # another row of teeth: bright steel from above, red ones from below
    s = Sheet('C', 23); X, Y, H = s.X, s.Y, s.h0; steel(s, 0, .60); col, rg, me, hg = s.col.copy(), s.rgh.copy(), s.met.copy(), s.hgt.copy(); mid = s.noise(6, 60, 7, 1.0); s.col[:] = ramp(sat(.4 + (mid - .5) * .8), [(0, '#050506'), (1, '#17171a')]); s.met[:] = 0; s.rgh[:] = .45; s.hgt[:] = 0; n = 32; w = 2048 / n
    U = s.poly([[(i * w + 4, 17), ((i + 1) * w - 4, 17), ((i + .5) * w, 90)] for i in range(n)]); D = s.poly([[((i + .5) * w + 5, 116), ((i + 1.5) * w - 5, 116), ((i + 1) * w, 44)] for i in range(n)]); s.col = mix(s.col, col, U); s.met = mix(s.met, me, U); s.rgh = mix(s.rgh, rg, U); s.hgt = s.hgt + U * (3 + hg)
    s.lay(D, ramp(sat(.5 + (mid - .5) * 1.0 + (Y - 80) / 160), [(0, '#5e0d0a'), (.5, '#96170f'), (1, '#c42a1a')]), .38, 0, 0); s.hgt += D * 3; worn = step(.70, .76, s.noise(1.5, 18, 8, .7)) * D; s.lay(worn * .8, '#2b2a2c', .6, .4)
    band = sat((11 - Y) * 1) + sat((Y - 121) * 1); s.col = mix(s.col, col, band); s.met = mix(s.met, me, band); s.hgt += band * 3; return s.done()

def trim():
    s = Sheet('T', 25); steel(s, 0, .58); X, Y = s.X, s.Y; e = np.minimum(np.abs(Y - 0), np.abs(Y - 96)); chips(s, '#a01c15', .20, 60, .10 * np.exp(-e / 10))
    for y in (6, 53): l = sat(1.7 - np.abs(Y - y)); s.lay(l, '#0b0c0e', .8, .3); s.hgt -= l * 2.4
    n = 32; w = 2048 / n; g = s.poly([[(i * w + 8, 18), (i * w + 30, 30), (i * w + 8, 42), (i * w + 14, 30)] for i in range(n)]); s.lay(g, '#0d0f11', .8, .3); s.hgt -= g * 2.4
    for i in range(n): bolt(s, (i + .76) * w, 30, 7, '#c3cad0', '#30353a')
    l = sat(1.6 - np.abs(Y - 60)); s.lay(l, '#0b0c0e', .8, .3); s.hgt -= l * 2; return s.done()
def boards(): s = Sheet('G', 26); planks(s, 2, 14); return s.done(.9)
def parts():
    s = Sheet('P', 27); steel(s, 0, .60); X, Y = s.X, s.Y; chips(s, '#a01c15', .17, 60)
    for q, sh in (('cap', CAP), ('side', SIDE), ('lock', LOCK)):
        P = moved(sh, q); m = s.poly(P); bevelled(s, m); a = groove_line(s, inset(P, 10), 3.2); s.lay(a, '#0a0b0d', .8, .3); s.hgt -= a * 2.8
    ink = lambda m, d=3.0: (s.lay(m, '#0a0b0d', .8, .3), setattr(s, 'hgt', s.hgt - m * d))
    ink(s.poly(paw(8 + 70, 8 + 74, .82, -.78))); ink(s.poly([slash(200 + 46 + i * 34, 8 + 62, 84 - i * 9, 9, -1.15, 80 + i, 12) for i in range(3)]))
    x, y, w, h = PART['lock']; cx = x + w / 2; W1, T1, E1, D1 = head(s, cx, y + 104, .255); s.lay(s.poly([curve([(cx - 70, y + 14), (cx - 24, y + 40), (cx + 24, y + 40), (cx + 70, y + 14), (cx + 84, y + 100), (cx + 44, y + 186), (cx, y + 208), (cx - 44, y + 186), (cx - 84, y + 100)], 10)]), '#0b0b0c', .7, .3); s.lay(W1, '#ece6d8', .5, 0); s.lay(T1, '#b81f16', .4, 0); s.lay(E1, '#ff7a14', .4, 0, 1); s.hgt += W1 * 1.4; keyhole(s, cx, y + 222, .62)
    for a, b in [(8 + 26, 8 + 26), (8 + 150, 8 + 24), (8 + 24, 8 + 150), (200 + 152, 8 + 24), (200 + 24, 8 + 100), (x + 22, y + 176), (x + w - 22, y + 176)]: bolt(s, a, b, 8, '#a6aeb5', '#30353a')
    twist(s); lx, ly, lw, lh = PART['light']; m = s.poly([(lx, ly), (lx + lw, ly), (lx + lw, ly + lh), (lx, ly + lh)]); s.lay(m, '#0c0b0b', .7, 0); return s.done()

ROWS = dict(A=lid, B=front, C=rim, T=trim, G=boards, P=parts)
if __name__ == '__main__' and sys.argv[1:] != ['bak']: run_rows('k', ROWS)
