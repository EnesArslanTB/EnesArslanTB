# Shared tools for painting the chest skins (korada/tex/k_a*.webp, k_n*.webp). Everything here is drawn by this program; the only pictures used are CC0 surfaces from Poly Haven.
import numpy as np, os
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
from scipy.spatial import cKDTree
W, SS, PM = 2048, int(os.environ.get('SS', 2)), 1024           # width of a sheet, how much finer it is painted, pixels per metre
S = os.environ.get('SCR', '/tmp/claude-0/s/501060920150/scratchpad/'); TX = S + 'src/ph/tex/'
# rows of a sheet: name: (first pixel, height). Eight pixels of the same picture lie above and below each
ROW = dict(A=(8, 820), B=(844, 442), C=(1302, 131), T=(1450, 96), G=(1562, 180), P=(1758, 282)); GUT = 8

def hexc(s): s = s.lstrip('#'); return np.array([int(s[i:i+2], 16) for i in (0, 2, 4)], np.float32) / 255
def ramp(t, stops):                 # stops: [(t, '#rrggbb'), ...]
    x = [s[0] for s in stops]; c = np.array([hexc(s[1]) for s in stops]); return np.stack([np.interp(t, x, c[:, i]) for i in range(3)], -1).astype(np.float32)
def sat(x): return np.clip(x, 0, 1)
def step(a, b, x): t = sat((x - a) / (b - a)); return t * t * (3 - 2 * t)
def mix(a, b, t): t = t[..., None] if getattr(a, 'ndim', 1) == 3 or getattr(b, 'ndim', 1) == 3 or (np.ndim(t) == 2 and np.ndim(b) == 1) else t; return a * (1 - t) + b * t
def blur(a, s): return nd.gaussian_filter(a, s, mode=('nearest', 'wrap') if a.ndim == 2 else ('nearest', 'wrap', 'nearest')) if np.ndim(s) else nd.gaussian_filter(a, (s, s) if a.ndim == 2 else (s, s, 0), mode=('nearest', 'wrap') if a.ndim == 2 else ('nearest', 'wrap', 'nearest'))

def noise(h, w, lo, hi, seed, beta=1.0, ax=1.0, ay=1.0):   # periodic noise, 0..1 with its middle at .5. lo, hi: smallest and largest wavelength in pixels; ax, ay stretch it
    r = np.random.default_rng(seed); f = np.fft.rfft2(r.standard_normal((h, w)).astype(np.float32)); fy = np.fft.fftfreq(h)[:, None] * ay; fx = np.fft.rfftfreq(w)[None] * ax; k = np.hypot(fx, fy)
    with np.errstate(divide='ignore'): a = np.where(k > 0, k ** -beta, 0) * np.exp(-(k * lo) ** 2 * .5) * (1 - np.exp(-(k * hi) ** 2 * 2))
    n = np.fft.irfft2(f * a, s=(h, w)); n = (n - n.mean()) / (n.std() + 1e-9); return sat(.5 + n * .2).astype(np.float32)
def line(w, cells, seed):           # periodic noise along a line, -1..1
    r = np.random.default_rng(seed); v = r.uniform(-1, 1, cells); x = np.arange(w) / w * cells; i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f); return v[i % cells] * (1 - f) + v[(i + 1) % cells] * f
def crag(w, cells, seed, oct=6, sharp=1.6):   # a ridge line with sharp tops, 0..1
    s = np.zeros(w); a = 1; t = 0
    for k in range(oct): s += a * (1 - np.abs(line(w, cells * 2 ** k, seed * 31 + k))) ** sharp; t += a; a *= .5
    return s / t
def peaks(w, cells, seed, oct=5, fall=.52):   # an angular ridge line, 0..1, its middle at .5
    s = np.zeros(w); a = 1; t = 0
    for k in range(oct): n = cells * 2 ** k; v = np.random.default_rng(seed * 31 + k).uniform(0, 1, n); x = np.arange(w) / w * n + (seed * .37 + k * .41) % 1; i = x.astype(int); f = x - i; s += a * (v[i % n] * (1 - f) + v[(i + 1) % n] * f); t += a; a *= fall
    return s / t
def cells(h, w, dx, dy, seed, warp=None):    # a field of random cells dx by dy wide: which one, a random number of it, how far to its edge (pixels)
    r = np.random.default_rng(seed); nx, ny = max(3, round(w / dx)), max(2, round(h / dy)); gx, gy = np.meshgrid(np.arange(nx), np.arange(-1, ny + 1)); p = np.stack([(gx + .5 * (gy % 2) + r.uniform(-.42, .42, gx.shape) + .5) * w / nx, (gy + .5 + r.uniform(-.42, .42, gx.shape)) * h / ny], -1).reshape(-1, 2); v = r.uniform(0, 1, len(p)); q = np.concatenate([p - [w, 0], p, p + [w, 0]]); a = dx / dy; T = cKDTree(q * [1, a]); Y, X = np.mgrid[0:h, 0:w].astype(np.float32)
    if warp is not None: X = X + warp[0]; Y = Y + warp[1]
    d, i = T.query(np.stack([X.ravel(), Y.ravel() * a], -1), k=2, workers=3); d = d.astype(np.float32); return (i[:, 0] % len(p)).reshape(h, w), v[i[:, 0] % len(p)].reshape(h, w).astype(np.float32), ((d[:, 1] - d[:, 0]) * .5).reshape(h, w)
def poly(h, w, pts, ss=1, holes=()):   # filled outlines, 0..1. pts: one outline or a list of them, in pixels of this picture; what leaves it at the side comes in again on the other
    im = Image.new('L', (w * ss, h * ss), 0); d = ImageDraw.Draw(im); L = pts if isinstance(pts[0][0], (list, tuple, np.ndarray)) else [pts]
    for q, v in [(p, 255) for p in L] + [(p, 0) for p in holes]:
        q = np.asarray(q, float) * ss
        for o in (-w * ss, 0, w * ss):
            if q[:, 0].max() + o < 0 or q[:, 0].min() + o > w * ss: continue
            d.polygon([(x + o, y) for x, y in q], fill=v)
    if ss > 1: im = im.resize((w, h), Image.BOX)
    return np.asarray(im, np.float32) / 255
def curve(pts, n=12, closed=True):  # a smooth line through the points
    p = np.asarray(pts, float); m = len(p); o = []
    for i in range(m if closed else m - 1):
        a, b, c, d = (p[(i + k) % m] for k in (-1, 0, 1, 2)) if closed else (p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, m - 1)])
        for t in np.arange(n) / n: o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    if not closed: o.append(p[-1])
    return np.array(o)
def stroke(pts, w0, w1=None, n=12, smooth=True, taper=None):   # an outline round a line, its width going from w0 to w1; taper: a function of 0..1
    p = curve(pts, n, False) if smooth else np.asarray(pts, float); t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True) + 1e-9; nn = np.stack([-t[:, 1], t[:, 0]], 1); s = np.linspace(0, 1, len(p)); w = (np.array([taper(v) for v in s]) if taper else w0 + ((w0 if w1 is None else w1) - w0) * s)[:, None] / 2; return np.concatenate([p + nn * w, (p - nn * w)[::-1]])
def wire(pts, w):                    # a bent wire of even width: a piece for every stretch and a round joint at every corner
    p = np.asarray(pts, float); o = []
    for a, b in zip(p[:-1], p[1:]): u = b - a; u /= np.linalg.norm(u) + 1e-9; n = np.array([-u[1], u[0]]) * w / 2; o.append(np.array([a + n, b + n, b - n, a - n]))
    c = np.linspace(0, 2 * np.pi, 11)[:-1]; return o + [np.stack([q[0] + np.cos(c) * w / 2, q[1] + np.sin(c) * w / 2], 1) for q in p]
def text(s, size, font='/usr/share/fonts/opentype/inter/Inter-Black.otf', gap=0):   # letters as a picture, cut to size
    f = ImageFont.truetype(font, size); xs = 0; l = []
    for c in s: b = f.getbbox(c); l.append((c, xs)); xs += f.getlength(c) + gap
    im = Image.new('L', (int(xs) + 8, int(size * 1.4)), 0); d = ImageDraw.Draw(im)
    for c, x in l: d.text((x + 4, 0), c, fill=255, font=f)
    return im.crop(im.getbbox())
def put(dst, im, cx, cy, rot=0):    # a small picture onto a mask, its middle at (cx, cy)
    a = np.asarray(im.rotate(rot, expand=True, resample=Image.BICUBIC) if rot else im, np.float32) / 255; h, w = a.shape; x0, y0 = int(round(cx - w / 2)), int(round(cy - h / 2)); H, WW = dst.shape; ys = np.arange(y0, y0 + h); k = (ys >= 0) & (ys < H); xs = np.arange(x0, x0 + w) % WW; dst[np.ix_(ys[k], xs)] = np.maximum(dst[np.ix_(ys[k], xs)], a[k]); return dst
def photo(name, kind='Diffuse', turn=False):   # a CC0 surface as grey values or colours
    for e in ('jpg', 'png'):
        if os.path.exists(f'{TX}{name}/{kind}.{e}'): a = np.asarray(Image.open(f'{TX}{name}/{kind}.{e}').convert('RGB'), np.float32) / 255; return np.rot90(a, 1).copy() if turn else a
def tiled(a, h, w, scale=1.0, dx=0, dy=0):     # fills h x w with it; across w it repeats a whole number of times
    n = max(1, round(w / (a.shape[1] * scale))); tw = w // n; th = max(1, round(a.shape[0] * tw / a.shape[1])); im = Image.fromarray((sat(a) * 255).astype(np.uint8)).resize((tw, th), Image.LANCZOS); t = np.asarray(im, np.float32) / 255; ys = (np.arange(h) + dy) % th; xs = (np.arange(w) + dx) % tw; return t[ys][:, xs]
def lum(a): return a @ np.array([.3, .59, .11], np.float32)

class Sheet:                        # one painted row, twice as fine as it ends up
    def __init__(s, row, seed=0):
        s.y0, s.h0 = ROW[row]; s.h, s.w = (s.h0 + 2 * GUT) * SS, W * SS; s.seed = seed; s.col = np.zeros((s.h, s.w, 3), np.float32); s.hgt = np.zeros((s.h, s.w), np.float32); s.rgh = np.full((s.h, s.w), .6, np.float32); s.met = np.zeros((s.h, s.w), np.float32); s.emi = np.zeros((s.h, s.w), np.float32); s.Y, s.X = np.mgrid[0:s.h, 0:s.w].astype(np.float32); s.Y = s.Y / SS - GUT; s.X = s.X / SS   # Y, X: pixels of the finished row
    def pts(s, p): q = np.asarray(p, float); return np.stack([q[:, 0], q[:, 1] + GUT], 1) * SS
    def poly(s, p, holes=(), ss=2): L = p if np.ndim(p[0][0]) else [p]; return poly(s.h, s.w, [s.pts(q) for q in L], ss, [s.pts(q) for q in holes])
    def lay(s, m, c=None, r=None, met=None, e=None):   # paint something on, m: where
        if c is not None: s.col = mix(s.col, hexc(c) if isinstance(c, str) else c, m)
        if r is not None: s.rgh = mix(s.rgh, r, m)
        if met is not None: s.met = mix(s.met, met, m)
        if e is not None: s.emi = mix(s.emi, e, m)
    def noise(s, lo, hi, seed, beta=1.0, ax=1.0, ay=1.0): return noise(s.h, s.w, lo * SS, hi * SS, s.seed * 97 + seed, beta, ax, ay)
    def done(s, bump=1.0):          # colour, normal (y up), roughness, metal, glow at the final size
        dn = lambda a: np.asarray(a.reshape(s.h // SS, SS, s.w // SS, SS, *a.shape[2:]).mean((1, 3)), np.float32); h = s.hgt * bump; nx = -(np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5; ny = np.gradient(h, axis=0); q = 1 / np.sqrt(1 + nx * nx + ny * ny); return dict(col=dn(sat(s.col)), nx=dn(nx * q), ny=dn(ny * q), rgh=dn(sat(s.rgh)), met=dn(sat(s.met)), emi=dn(sat(s.emi)))

def planks(s, n, seed, dark=1.0):   # black stained boards lying lengthwise; returns how the grain runs
    w = lum(photo('rough_wood', turn=True)); w = (w - w.mean()) / (w.std() * 5) + .5; h = s.h / n; r = np.random.default_rng(seed); g = np.zeros((s.h, s.w), np.float32); tone = np.zeros_like(g); edge = np.zeros_like(g); top, bot = 0, s.h0
    for i in range(n):
        y0, y1 = int(round((top + (bot - top) * i / n + GUT) * SS)) if i else 0, int(round((top + (bot - top) * (i + 1) / n + GUT) * SS)) if i < n - 1 else s.h; g[y0:y1] = tiled(w, y1 - y0, s.w, SS, r.integers(0, 2048), r.integers(0, 900)); tone[y0:y1] = r.uniform(-.10, .10); d = np.minimum(np.arange(y1 - y0) + (99 if not i else 0), np.arange(y1 - y0)[::-1] + (99 if i == n - 1 else 0)) / SS; edge[y0:y1] = d[:, None]
    fine = s.noise(1.0, 40, 61, .8, .05, 1.0); worn = sat(.5 + (s.noise(30, 300, 62, 1.2) - .5) * 1.2); k = sat(.5 + (g - .5) * 1.5 + (fine - .5) * .45 + tone); s.col[:] = ramp(k, [(0, '#070606'), (.35, '#110f0e'), (.62, '#1f1b19'), (.85, '#342d29'), (1, '#54483f')]); seam = sat((2.6 - edge) / 1.4); s.lay(seam, '#020202', .9); s.lay(np.exp(-((edge - 5) / 2.2) ** 2) * worn * .5, '#5b4e44', .5); s.rgh = mix(.62 - .18 * k, .9, seam); s.hgt = (g - .5) * 3.4 + (fine - .5) * 1.4 - seam * 4 - np.exp(-edge / 3.0) * 1.4; s.grain = k; s.worn = worn; s.seam = seam; return k
def cham(x0, y0, x1, y1, c): return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]
def inset(p, w): # the same outline, w pixels further in
    p = np.asarray(p, float); m = p.mean(0); q = []; n = len(p)
    for i in range(n):
        a, b, c = p[i - 1], p[i], p[(i + 1) % n]; u, v = b - a, c - b; u /= np.linalg.norm(u); v /= np.linalg.norm(v); n1, n2 = np.array([-u[1], u[0]]), np.array([-v[1], v[0]]); n1 = n1 if n1 @ (m - b) > 0 else -n1; n2 = n2 if n2 @ (m - b) > 0 else -n2; h = n1 + n2; h /= h @ n1; q.append(b + h * w)
    return np.array(q)
def groove_line(s, p, w): return sat(s.poly(p) - s.poly(inset(p, w)))
def groove(s, p, w=3.2, c='#120203', d=3.0, light=True): # a line pressed into the metal along an outline, with a bright lower lip
    o = s.poly(p); m = sat((o - s.poly(inset(p, w))) * 1); s.lay(m, c, .6, .4, 0); s.hgt -= m * d; return o
def bolt(s, x, y, z, c='#55565b', hole='#0b0b0c'): d = np.hypot((s.X - x + 1024) % 2048 - 1024, s.Y - y); m = sat(z - d); s.lay(m, c, .35, .9, 0); s.hgt += sat((z - d) / 3) * 2.6; s.lay(sat(z * .45 - d), hole, .7, .4); s.hgt -= sat(z * .45 - d) * 3; s.lay(np.exp(-((d - z - 1) / 2) ** 2) * .6, '#080506')

# the small parts in row P: (x, y, width, height) in pixels, the same places in every skin
PART = dict(cap=(8, 8, 176, 176), side=(200, 8, 176, 123), lock=(400, 8, 220, 266), light=(640, 8, 380, 40), rope=(640, 64, 1024, 56), knob=(1700, 8, 120, 120)); CAP = [(0, 0), (176, 0), (176, 58), (58, 176), (0, 176)]; SIDE = [(0, 0), (176, 0), (176, 52), (120, 123), (0, 123)]; LOCK = [(16, 0), (204, 0), (220, 16), (220, 186), (110, 266), (0, 186), (0, 16)]
def moved(p, part): x, y, _, _ = PART[part]; return [(x + a, y + b) for a, b in p]
def bevelled(s, m, w=5, d=4.0): q = blur(m, w * SS); s.hgt += sat((q - .5) * 2.2) * d   # a plate whose edges are rounded off
def keyhole(s, x, y, z=1.0, c='#040303'): m = np.maximum(sat(11 * z - np.hypot(s.X - x, s.Y - y)), s.poly([(x - 5 * z, y + 4 * z), (x + 5 * z, y + 4 * z), (x + 10 * z, y + 36 * z), (x - 10 * z, y + 36 * z)])); s.lay(m, c, .8, 0, 0); s.hgt -= m * 5; return m
def twist(s, c=((0, '#2b2013'), (.5, '#8a6c42'), (1, '#d8bb86'))):   # the rope: strands lying aslant
    x, y, w, h = PART['rope']; m = s.poly([(x, y), (x + w, y), (x + w, y + h), (x, y + h)]); f = ((s.X - x) / 32 + (s.Y - y) / h * 2.0) % 1; r = np.sin(f * np.pi); fib = s.noise(1.0, 14, 71, .7, 1, .4); s.lay(m, ramp(sat(r * .75 + (fib - .5) * .7 + .05), c), .9, 0, 0); s.hgt = np.where(m > .5, r * 7 + (fib - .5) * 1.6, s.hgt)

def assemble(rows, out, n, qa=84, qn=82):   # rows: {name: done()}: writes k_a<n>.webp and k_n<n>.webp
    A = np.zeros((W, W, 3), np.float32); N = {k: np.zeros((W, W), np.float32) for k in ('nx', 'ny', 'rgh', 'met', 'emi')}; N['rgh'][:] = .6
    for r, d in rows.items():
        y0, h = ROW[r]; a, b = y0 - GUT, y0 + h + GUT; b = min(b, W); A[a:b] = d['col'][:b - a]
        for k in N: N[k][a:b] = d[k][:b - a]
    im = Image.fromarray((A * 255 + .5).astype(np.uint8)); im.save(f'{out}k_a{n}.webp', quality=qa, method=6); half = lambda a, s: np.asarray(a.reshape(s, W // s, s, W // s).mean((1, 3)), np.float32)
    B = np.full((1536, 2048), .5, np.float32); B[:1024, :1024] = half(N['nx'], 1024) * .5 + .5; B[:1024, 1024:] = half(N['ny'], 1024) * .5 + .5; B[1024:, :512] = half(N['rgh'], 512); B[1024:, 512:1024] = half(N['met'], 512); B[1024:, 1024:1536] = half(N['emi'], 512); B[1024:, 1536:] = 0
    Image.fromarray((sat(B) * 255 + .5).astype(np.uint8)).save(f'{out}k_n{n}.webp', quality=qn, method=6); print(n, os.path.getsize(f'{out}k_a{n}.webp') // 1024, os.path.getsize(f'{out}k_n{n}.webp') // 1024, 'KB'); return im
def look(d, path, sun=(-.45, .55, .7), box=None, scale=1.0):   # a quick look at a painted row under a lamp
    n = np.stack([d['nx'], d['ny'], np.sqrt(sat(1 - d['nx'] ** 2 - d['ny'] ** 2))], -1); l = np.array(sun); l = l / np.linalg.norm(l); k = sat(n @ l) / l[2]; hv = l + np.array([0, 0, 1]); hv /= np.linalg.norm(hv); sp = sat(n @ hv) ** (2 / np.maximum(d['rgh'], .08) ** 4 * .5 + 1) * (1 - d['rgh']) * .5; lin = d['col'] ** 2.2; o = lin * (.25 + .85 * k[..., None]) + sp[..., None] * mix(np.full(3, .3, np.float32), lin * 2.2, d['met']) + lin * d['emi'][..., None] * .9; im = Image.fromarray((sat(o) ** (1 / 2.2) * 255).astype(np.uint8)); im = im.crop(box) if box else im; (im.resize((int(im.width * scale), int(im.height * scale)), Image.LANCZOS) if scale != 1 else im).save(path, quality=92)

def run_rows(l, rows): # paints the rows named on the command line (all without one) and leaves each as a preview and as numbers
    import sys, time
    for n, f in rows.items():
        if len(sys.argv) < 2 or n in sys.argv[1]: t0 = time.time(); d = f(); look(d, f'{l}_{n}.jpg'); np.savez(f'{l}_{n}.npz', **{k: np.round(v * (127 if k in ('nx', 'ny') else 255)).astype(np.int16) for k, v in d.items()}); print(l, n, round(time.time() - t0, 1), 's')
