# Skin 0, "Yanardağ": the mountain of the island at dawn, its lava between black crags, and the lighthouse before the sun
from ortak import *
import sys, time
HOT = [(0, '#050304'), (.22, '#0d0606'), (.42, '#2c0905'), (.6, '#6d0f05'), (.76, '#c42505'), (.9, '#ff5b08'), (1, '#ffb01e')]

def lid():
    s = Sheet('A', 1); X, Y, H = s.X, s.Y, s.h0; C = 512   # the middle of the picture lies at x = 512
    grain = s.noise(1.5, 14, 1, .6); big = s.noise(60, 420, 2, 1.3); mid = s.noise(14, 90, 3, 1.1); rock = lum(tiled(photo('dark_rock_02'), s.h, s.w, .5)); rock = sat((rock - rock.mean()) * 1.6 + .5); wp = [(s.noise(20, 80, 90 + i, 1) - .5) * 16 * SS for i in (0, 1)]; _, fac, _ = cells(s.h, s.w, 30 * SS, 46 * SS, 3, wp); fac = blur(fac, .7 * SS); flame = s.noise(5, 80, 91, 1.0, 1.5, .55); haze = s.noise(16, 170, 92, 1.3, .42, 1.25)
    # the sky: smouldering haze, darker above
    t = sat(.26 + (Y / 560) * .56 + (big - .5) * .42 + (haze - .5) * .55); s.col[:] = ramp(t * .93, HOT); s.emi[:] = step(.55, .95, t) * .35; s.hgt[:] = 0; s.rgh[:] = .5
    # the sun
    cx, cy, R = C - 128, 300, 212; d = np.hypot(X - cx, Y - cy); edge = (mid - .5) * 5; halo = np.exp(-np.maximum(d - R, 0) / 95); s.col = 1 - (1 - s.col) * (1 - halo[..., None] * hexc('#e03c05') * .85); s.emi = np.maximum(s.emi, halo * .45)
    sun = sat((R - d + edge * .3) * 1.4); k = (Y - (cy - R)) / (2 * R); sc = ramp(k + (big - .5) * .15, [(0, '#fff06a'), (.35, '#ffd91c'), (.68, '#ffa60c'), (1, '#ff6a06')]); s.lay(sun, sc, .4, 0, .62); s.hgt += sun * 1.2
    ring = np.exp(-((d - R + 13) / 2.2) ** 2); s.lay(ring * .55, '#ff8a08')
    # smoke of the mountain: billows with a red underside
    vx, vy = C + 268, 168; puffs = [(vx + 6, vy - 26, 44), (vx + 44, vy - 62, 58), (vx - 34, vy - 70, 50), (vx + 96, vy - 104, 70), (vx + 18, vy - 116, 66), (vx + 170, vy - 122, 76), (vx + 262, vy - 126, 66), (vx + 344, vy - 118, 46), (vx + 410, vy - 124, 34)]
    for i, (px, py, r) in enumerate(puffs):
        q = np.hypot((X - px + 1024) % 2048 - 1024, (Y - py) * 1.12) - r - (mid - .5) * 26 - (grain - .5) * 5; m = sat(-q * .9); under = step(-r * .2, r * 1.05, Y - py + ((px - X + 1024) % 2048 - 1024) * .35); s.lay(m, ramp(under * .72 + (mid - .5) * .16 + .08, HOT), .75, 0, step(.6, 1, under) * .3); s.hgt += m * .5
    # the mountain, facets of black rock
    dx = X - vx; far = step(8, 130, np.abs(dx)); prof = vy + 6 + np.maximum(np.abs(dx) - 30, 0) ** .84 * 1.72; jag = (peaks(s.w, 40, 5, 5)[None] - .5) * 52 + (peaks(s.w, 170, 6, 2)[None] - .5) * 10; q = Y - prof - jag * far; m = sat(q * 1.2) * step(560, 470, np.abs(dx)); light = sat(.34 - dx / 900 + (fac - .5) * .62 + (rock - .5) * .5); s.lay(m, ramp(light, [(0, '#040303'), (.4, '#110808'), (.7, '#2b0e0a'), (1, '#64180b')]), .7, 0, 0); s.hgt += m * (1.5 + rock * 1.6 + fac * 1.6)
    s.lay(m * np.exp(-(q / 2.6) ** 2) * .8, '#ff6a10', e=.7)
    r = np.random.default_rng(23); La, Lb = [], []
    def run(x, y, a, w, n, dep=0): # down the slope, away from the middle, splitting now and then
        p = [(x, y)]; side = np.sign(x - vx) or 1; bend = r.uniform(0, 6)
        for i in range(n):
            a += (side * (.30 if dep == 0 else .5) * min(1, abs(x - vx) / 60) - a) * .16 + .30 * np.sin(i * .9 + bend) * .5 + r.normal(0, .10); x += np.sin(a) * 15; y += np.cos(a) * 15; p.append((x, y))
            if dep < 2 and i in (4, 9, 13) and r.random() < .75: run(x, y, a + side * r.choice([-1, 1]) * .9, w * .5, int((n - i) * .75), dep + 1)
        if len(p) > 3: La.append(stroke(p, w, w * .25)); Lb.append(stroke(p, w * 2.7, w * .9))
    for x, a, w, n in [(vx - 15, -.35, 12, 21), (vx + 13, .25, 14, 23), (vx - 25, -1.0, 6, 9), (vx + 26, 1.05, 7, 12)]: run(x, vy + 7, a, w, n)
    lava, wide = s.poly(La, ss=1), s.poly(Lb, ss=1)
    crater = np.exp(-(((X - vx) / 38) ** 2 + ((Y - vy - 6) / 12) ** 2)); g = np.maximum(blur(wide, 8 * SS) * 1.25, crater * 1.2) * sat(m + crater); s.lay(sat(g) * .85, '#b82205', e=.75); s.lay(np.maximum(wide * m * .9, crater), '#ff5a08', .4, 0, 1); s.lay(np.maximum(blur(lava, .8 * SS) * m, step(.5, .95, crater)), '#ffd83e', .3, 0, 1); s.hgt -= wide * m * 1.6
    # the lighthouse stands in front of the sun
    lx, top, foot = cx - 6, cy - 168, cy + 196; body = [(lx - 21, top + 78), (lx + 21, top + 78), (lx + 39, foot), (lx - 39, foot)]; P = [body, [(lx - 36, top + 66), (lx + 36, top + 66), (lx + 32, top + 80), (lx - 32, top + 80)], [(lx - 31, top + 52), (lx + 31, top + 52), (lx + 31, top + 55), (lx - 31, top + 55)], [(lx - 21, top + 28), (lx + 21, top + 28), (lx + 21, top + 33), (lx - 21, top + 33)], curve([(lx - 24, top + 29), (lx - 17, top + 12), (lx, top + 1), (lx + 17, top + 12), (lx + 24, top + 29)], 8, False), [(lx - 2.4, top - 20), (lx + 2.4, top - 20), (lx + 2.4, top + 6), (lx - 2.4, top + 6)], [(lx - 5, top - 9), (lx, top - 14), (lx + 5, top - 9), (lx, top - 4)]]
    for x in (-31, -20, -10, 0, 10, 20, 31): P.append([(lx + x - 1.3, top + 53), (lx + x + 1.3, top + 53), (lx + x + 1.3, top + 67), (lx + x - 1.3, top + 67)])
    for x in (-20, -7, 7, 20): P.append([(lx + x - 1.5, top + 30), (lx + x + 1.5, top + 30), (lx + x + 1.5, top + 67), (lx + x - 1.5, top + 67)])
    m = np.maximum.reduce([s.poly(p) for p in P]); s.lay(m, '#080404', .55, 0, 0); s.hgt += m * 1.8; glass = s.poly([(lx - 17, top + 34), (lx + 17, top + 34), (lx + 17, top + 64), (lx - 17, top + 64)]) * (1 - m); s.lay(glass, '#fff7c0', .2, 0, 1)
    for a, b in ((.30, .40), (.60, .72)): # two bands round the tower
        y0, y1 = top + 78 + (foot - top - 78) * a, top + 78 + (foot - top - 78) * b; w0, w1 = 21 + 18 * a, 21 + 18 * b; s.lay(s.poly([(lx - w0 - .5, y0), (lx + w0 + .5, y0), (lx + w1 + .5, y1), (lx - w1 - .5, y1)]), '#c93607', e=.35)
    for y in (.2, .5, .82): yy = top + 78 + (foot - top - 78) * y; s.lay(s.poly([(lx - 3.4, yy - 7), (lx + 3.4, yy - 7), (lx + 3.4, yy + 7), (lx - 3.4, yy + 7)]), '#ffc936', e=.8)
    for sg, ln in ((-1, 560), (1, 210)): # its beam
        bx = lx + sg * 19; by = top + 49; q = (X - bx) * sg; hw = 4 + q * .115; b = sat((hw - np.abs(Y - by - q * -.03)) / (3 + hw * .55)) * step(-1, 6, q) * step(ln, ln * .15, q); s.col = 1 - (1 - s.col) * (1 - (b * .55)[..., None] * hexc('#ffd35a')); s.emi = np.maximum(s.emi, b * .5)
    # crags one before the other, the glow of the lava lying between them
    layers = [(492, 86, 15, 84, .84), (566, 104, 12, 96, .95), (652, 116, 10, 104, .98), (748, 116, 9, 96, .86)]
    for i, (base, amp, cl, ln, heat) in enumerate(layers):
        rg = base - amp * (peaks(s.w, cl, 40 + i, 5, .55) - .5) * 1.7; q = Y - rg[None] - (s.noise(9, 40, 20 + i, 1.0) - .5) * 9; m = sat(q * 1.1); rk = np.roll(rock, i * 517, 1); fc = np.roll(fac, i * 811 * SS, 1); warm = np.roll(big, i * 777, 1) + .5 * np.exp(-(((X - vx - (0, -30, -90, 0)[i]) / 150) ** 2)) * (1, .8, .5, 0)[i]; t = sat(q / ln) * (.66 + .62 * warm) * heat; fl = np.roll(flame, i * 401 * SS, 1); t = t + (fl - .5) * .34 * step(.35, .8, t); dark = step(.62, .30, sat(q / ln)); c = ramp(sat(t * .98), HOT); stone = ramp(sat(.30 + (fc - .5) * .75 + (rk - .5) * .5), [(0, '#040303'), (.5, '#120908'), (.8, '#27100c'), (1, '#4a1a10')]); c = mix(c, stone, dark * .92); s.col = mix(s.col, c, m); s.emi = mix(s.emi, step(.50, 1.0, t) * .9 * (1 - dark), m); s.rgh = mix(s.rgh, .5 + .25 * rk, m); s.hgt = s.hgt * (1 - m) + (s.hgt * .25 + 3.2 * (i + 1) + (rk + fc * 1.5) * 1.5 * dark) * m; s.lay(np.exp(-((q - .8) / 1.3) ** 2) * .5, '#ff7a1c', e=.4)
    s.col *= (1 - .55 * step(740, 822, Y))[..., None]
    # the airship of the ash people on the right, gulls on the left
    ax, ay = C + 684, 196; hull = curve([(ax - 108, ay + 2), (ax - 84, ay - 22), (ax - 30, ay - 34), (ax + 34, ay - 32), (ax + 84, ay - 17), (ax + 112, ay), (ax + 84, ay + 17), (ax + 30, ay + 30), (ax - 34, ay + 30), (ax - 86, ay + 20)], 10); P = [hull, [(ax - 112, ay - 30), (ax - 80, ay - 8), (ax - 80, ay + 8), (ax - 112, ay + 32), (ax - 100, ay)], [(ax - 26, ay + 36), (ax + 34, ay + 36), (ax + 26, ay + 52), (ax - 18, ay + 52)], [(ax - 22, ay + 26), (ax - 20, ay + 26), (ax - 16, ay + 40), (ax - 19, ay + 40)], [(ax + 26, ay + 26), (ax + 28, ay + 26), (ax + 25, ay + 40), (ax + 22, ay + 40)]]
    m = np.maximum.reduce([s.poly(p) for p in P]); sh = sat((Y - ay) / 34 * .5 + .5); s.lay(m, ramp(sh, [(0, '#0a0606'), (.6, '#1c0a08'), (.86, '#6d1a08'), (1, '#c9400a')]), .5, 0, step(.8, 1, sh) * .4); s.hgt += m * 1.6
    for u in range(5): s.lay(s.poly([(ax - 14 + u * 9, ay + 40), (ax - 9 + u * 9, ay + 40), (ax - 9 + u * 9, ay + 45), (ax - 14 + u * 9, ay + 45)]), '#ffd23c', e=1)
    for u in (-52, -4, 46): s.lay(s.poly(stroke([(ax + u, ay - 34), (ax + u + 5, ay), (ax + u, ay + 31)], 1.6)) * m, '#050303')
    # sparks
    r = np.random.default_rng(4); m = np.zeros((s.h, s.w), np.float32)
    for _ in range(150):
        x, y = r.uniform(0, 2048), r.uniform(10, 640); l, a, w = r.uniform(2, 9), r.normal(-.5, .5), r.uniform(1.2, 2.8); m = np.maximum(m, 0) if False else m; q = [(x - w / 2, y), (x + np.sin(a) * l, y - np.cos(a) * l), (x + w / 2, y), (x - np.sin(a) * l * .5, y + np.cos(a) * l * .5)]; m = m + 0; im = q; PTS.append(im)
    m = s.poly(PTS, ss=1); s.lay(blur(m, 3 * SS) * .8, '#d63a06', e=.6); s.lay(m, '#ffd04a', e=1)
    # worn where hands and boxes go over it, darker toward the frame
    scr = step(.70, .80, s.noise(1.2, 60, 70, .8, .06, 1.0)) * step(.52, .68, s.noise(40, 260, 71, 1.2)); s.lay(scr * .5 * (1 - s.emi), '#5a4a42', .6); e = np.minimum(Y, H - Y); s.col *= (1 - .55 * np.exp(-np.maximum(e, 0) / 16))[..., None]; s.emi *= step(-2, 14, e); s.rgh += (grain - .5) * .25
    return s.done(.9)
PTS = []

def front():  # great plates of basalt drifting on lava: hottest along the middle, going out toward the frame
    s = Sheet('B', 2); X, Y, H = s.X, s.Y, s.h0; big = s.noise(80, 460, 1, 1.4); mid = s.noise(14, 90, 2, 1.1); grain = s.noise(1.5, 12, 3, .6); rock = lum(tiled(photo('dark_rock_02'), s.h, s.w, .5)); rock = sat((rock - rock.mean()) * 1.7 + .5); flame = s.noise(7, 90, 4, 1.1, .7, 1.2)
    wp = [(s.noise(26, 130, 10 + i, 1.2) - .5) * 34 * SS for i in (0, 1)]; _, v1, d1 = cells(s.h, s.w, 128 * SS, 104 * SS, 11, wp); wq = [(s.noise(18, 70, 20 + i, 1.1) - .5) * 11 * SS for i in (0, 1)]; _, v2, d2 = cells(s.h, s.w, 52 * SS, 42 * SS, 6, wq); d1 = d1 / SS + (mid - .5) * 3.4; d2 /= SS
    mid_y = H / 2 + 30 * np.sin(X / 2048 * 2 * np.pi * 2 + .6) + (big - .5) * 70; act = sat(.16 + np.exp(-((Y - mid_y) / 104) ** 2) * .84 + (np.roll(big, 800 * SS, 1) - .5) * .5); w = .6 + 13.5 * act ** 1.7; gap = sat((w - d1) / 1.4 + .5); deep = sat((w - d1) / np.maximum(w, 1.5))
    fine = sat(1.3 - d2) * sat((d1 - w - 3) / 3); plate = sat(.30 + (v1 - .5) * .30 + (v2 - .5) * .16 + (rock - .5) * .85 + (grain - .5) * .14); s.col[:] = ramp(plate, [(0, '#070606'), (.45, '#191415'), (.75, '#322827'), (1, '#57453e')]); s.rgh[:] = .70 - .22 * rock; bev = d1 - w; s.hgt = 5.0 * step(0, 13, bev) + rock * 2.6 + v2 * 1.3 + v1 * 1.6; s.lay(fine * .8, '#050404', .9); s.hgt -= fine * 1.5
    rimlight = np.exp(-np.maximum(bev, 0) / 6.5) * act; s.lay(rimlight * .95, '#8a1804', e=.5); wide = np.exp(-np.maximum(bev, 0) / 24) * act ** 1.5; s.lay(wide * .45, '#5a0f04', e=.28)
    hot = sat(deep * .72 + act * .50 - .16 + (flame - .5) * .55); s.lay(gap * step(.10, .34, act), ramp(hot, [(0, '#6d0f03'), (.28, '#cf2a05'), (.52, '#ff6207'), (.76, '#ffae18'), (1, '#ffe86c')]), .3, 0, 1); s.lay(gap * step(.34, .10, act), '#070404', .8, 0, 0); s.hgt -= gap * 4
    e = np.minimum(Y, H - Y); s.col *= (1 - .6 * np.exp(-np.maximum(e, 0) / 18))[..., None]; s.emi *= step(-2, 24, e); return s.done(.9)

def rim():    # along the lid: dark iron, and tongues of fire cut into it
    s = Sheet('C', 3); X, Y, H = s.X, s.Y, s.h0; mid = s.noise(10, 80, 1, 1.1); scr = s.noise(1.0, 30, 2, .7, .05, 1); base = sat(.42 + (mid - .5) * .4 + (scr - .5) * .35); s.col[:] = ramp(base, [(0, '#0a090a'), (.6, '#1d1a1b'), (1, '#3b3535')]); s.rgh[:] = .42 + (mid - .5) * .3; s.met[:] = .85; P = []; r = np.random.default_rng(8); n = 32
    for i in range(n): # each tongue leans over to the next
        x = (i + .5) * 2048 / n; w = 2048 / n * .62; h = 62 + 34 * (i % 2) + r.uniform(-8, 8); y = 116; P.append(curve([(x - w, y), (x - w * .62, y - h * .34), (x - w * .15, y - h * .66), (x + w * .52, y - h), (x + w * .36, y - h * .62), (x + w * .60, y - h * .38), (x + w * 1.02, y)], 9))
    f = s.poly(P); f = np.maximum(f, sat((Y - 108) * .8) * sat((120 - Y) * .8)); k = sat((118 - Y) / 98); s.lay(blur(f, 3 * SS) * .55, '#7c1503', e=.35); s.lay(f, ramp(k + (mid - .5) * .3, [(0, '#ffd23a'), (.28, '#ff8a10'), (.6, '#e23a06'), (1, '#8d1204')]), .35, 0, .8); s.hgt = -f * 2.4 + (scr - .5) * .8; l = sat(1.6 - np.abs(Y - 9)) + sat(1.6 - np.abs(Y - 122)); s.lay(sat(l) * .8, '#c78a2c', .3, 1, 0); return s.done()

GOLD = [(0, '#120a04'), (.3, '#4d3010'), (.55, '#a06d1c'), (.8, '#dda63a'), (1, '#ffe394')]
def gold(s, tone=.56): # old gold, dark where no hand comes
    mid = s.noise(9, 90, 41, 1.1); scr = s.noise(1.0, 70, 42, .75, 1, .05); pit = s.noise(1.6, 9, 43, .5); s.k = sat(tone + (mid - .5) * .42 + (scr - .5) * .35 + (pit - .5) * .1); s.col[:] = ramp(s.k, GOLD); s.met[:] = .92; s.rgh[:] = sat(.36 + (mid - .5) * .35 - (scr - .5) * .2); s.hgt = (scr - .5) * .8 + (pit - .5) * .7
def dirt(s, m, k=.8): s.lay(m * k, '#0f0803', .8, .2)
def tongues(s, x, y, z, n=9): # a small sun: a disc with crooked flames round it
    L = [curve([(x - 13 * z, y - 9 * z), (x - 5 * z, y - 24 * z), (x + 3 * z, y - 40 * z), (x + 3 * z, y - 24 * z), (x + 12 * z, y - 9 * z)], 7)]; o = []
    for i in range(n): a = i / n * 2 * np.pi; c, q = np.cos(a), np.sin(a); p = np.asarray(L[0]) - (x, y); o.append(np.stack([x + p[:, 0] * c - p[:, 1] * q, y + p[:, 0] * q + p[:, 1] * c], 1))
    return o + [np.stack([x + np.cos(t) * 13 * z, y + np.sin(t) * 13 * z], 1) for t in [np.linspace(0, 6.2832, 25)[:-1]]]
def trim(): # upper three fifths: a band with teeth between two raised lines; below it plain
    s = Sheet('T', 5); gold(s); X, Y = s.X, s.Y; n = 64; w = 2048 / n; band = sat((60 - Y) * 1.0); T = s.poly([[(i * w + 4, 46), ((i + 1) * w - 4, 46), ((i + .5) * w, 17)] for i in range(n)]); f = sat((Y - 11) * 1) * sat((50 - Y) * 1); dirt(s, f * (1 - T), .82); s.hgt += T * 2.6 - f * (1 - T) * 1.5
    for y in (7, 54): l = np.exp(-((Y - y) / 2.6) ** 2); s.hgt += l * 2.6
    for y in (11.5, 49.5, 60): dirt(s, sat(1.7 - np.abs(Y - y)), .9); s.hgt -= sat(1.7 - np.abs(Y - y)) * 1.5
    return s.done()
def boards(): # charred, still glowing in the deepest cracks
    s = Sheet('G', 6); k = planks(s, 2, 14); wp = [(s.noise(9, 50, 20 + i, 1) - .5) * 18 * SS for i in (0, 1)]; _, v, d = cells(s.h, s.w, 58 * SS, 26 * SS, 8, wp); d /= SS; big = s.noise(30, 260, 3, 1.2); c = sat(1.5 - d); s.col *= .75; s.lay(c, '#020101', .9); s.hgt -= c * 2.4; hot = c * step(.62, .85, big + (k - .5) * -.3); s.lay(hot, '#ff5a10', .5, 0, .8); s.lay(sat(blur(hot, 3 * SS) * 1.6) * (1 - c) * .5, '#7a1a04', e=.35); return s.done(.9)
def parts():
    s = Sheet('P', 7); gold(s, .60); X, Y = s.X, s.Y
    for q, sh in (('cap', CAP), ('side', SIDE), ('lock', LOCK)):
        P = moved(sh, q); m = s.poly(P); bevelled(s, m); a = groove_line(s, inset(P, 9), 3.0); dirt(s, a, .95); s.hgt -= a * 2.6; i = s.poly(inset(P, 17)); r = i - s.poly(inset(P, 21)); s.hgt += r * 2.0; fld = s.poly(inset(P, 21)); s.fld = fld
        if q == 'cap': e = s.poly(tongues(s, 8 + 66, 8 + 66, 1.08)); dirt(s, fld * (1 - e), .80); s.hgt += e * 3.2
        if q == 'side': e = s.poly([curve([(PART['side'][0] + x0 + 0, 8 + 96), (PART['side'][0] + x0 + 4, 8 + 66), (PART['side'][0] + x0 + 20, 8 + 30), (PART['side'][0] + x0 + 22, 8 + 58), (PART['side'][0] + x0 + 32, 8 + 72), (PART['side'][0] + x0 + 28, 8 + 96)], 9) for x0 in (30, 66, 102)]) * fld; dirt(s, fld * (1 - e), .80); s.hgt += e * 3.0
    x, y, w, h = PART['lock']; cx = x + w / 2; e = s.poly(tongues(s, cx, y + 70, 1.45, 11)); bar = s.poly([(x + 22, y + 134), (x + w - 22, y + 134), (x + w - 22, y + 140), (x + 22, y + 140)]); dirt(s, s.fld * (1 - np.maximum(e, bar)), .78); s.hgt += np.maximum(e, bar) * 3.4; d = np.hypot(X - cx, Y - (y + 70)); s.lay(sat(11 - d), '#ff6a12', .3, 0, 1); s.lay(sat(6 - d), '#ffe25a', .3, 0, 1); d = np.hypot(X - cx, (Y - (y + 178)) * .82); ring = sat(34 - d); s.lay(ring, ramp(sat(s.k + .1), GOLD), .3, .92, 0); s.hgt += sat((34 - d) / 5) * 4.5; dirt(s, sat(2 - np.abs(d - 35)), .9); keyhole(s, cx, y + 166, 1.0)
    for a, b in [(8 + 24, 8 + 24), (8 + 150, 8 + 24), (8 + 24, 8 + 150), (200 + 24, 8 + 22), (200 + 152, 8 + 22), (x + 22, y + 22), (x + w - 22, y + 22), (x + 22, y + 176), (x + w - 22, y + 176)]: bolt(s, a, b, 8, '#e8b648', '#4a2f0e')
    twist(s); lx, ly, lw, lh = PART['light']; m = s.poly([(lx, ly), (lx + lw, ly), (lx + lw, ly + lh), (lx, ly + lh)]); t = 1 - np.abs((Y - ly) / lh * 2 - 1); s.lay(m, ramp(sat(t * 1.2 + (s.noise(3, 60, 9, 1, .5, 1) - .5) * .5), HOT), .35, 0, 1); s.hgt = np.where(m > .5, 0, s.hgt); return s.done()

ROWS = dict(A=lid, B=front, C=rim, T=trim, G=boards, P=parts)
if __name__ == '__main__': run_rows('y', ROWS)
