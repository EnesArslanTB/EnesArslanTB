"""Draws the emblem of KORADA: the lighthouse with its beam on sea green canvas.
   python simge.py <out folder for simge.ico and simge.png> [<res folder of the Android app>]
   Every size is drawn on its own: the small ones have fewer and thicker parts that sit on whole pixels."""
import io, struct, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

CREAM, SHADE, AMBER, GLOW, DEEP, INK = (241, 244, 234), (196, 208, 196), (238, 184, 88), (255, 226, 154), (22, 48, 44), (16, 36, 33)
BAND, BAND2 = (196, 132, 52), (156, 100, 36)
TOP, LOW = (92, 143, 131), (43, 82, 74)  # the canvas, lit from above
SS = 8  # drawn this much larger, then made smaller


def canvas(n, weave):
    """The ground: a soft gradient, with threads where there is room for them."""
    y, x = np.mgrid[0:n, 0:n] / n
    k = np.clip(y * 0.85 + (x - 0.5) ** 2 * 0.5, 0, 1)[..., None]
    a = np.array(TOP) * (1 - k) + np.array(LOW) * k
    if weave:
        r, t = np.random.default_rng(7), max(1, round(n / 256 * 1.5))
        m = n // t + 2
        warp, weft = r.normal(0, 1, (1, m)), r.normal(0, 1, (m, 1))
        odd = np.indices((m, m)).sum(0) % 2
        g = np.kron(np.where(odd, warp * 1.6 + 1.2, weft * 1.6 - 1.2) + r.normal(0, 0.8, (m, m)), np.ones((t, t)))[:n, :n]
        spots = np.asarray(Image.fromarray(r.normal(0, 1, (6, 6)).astype('f4')).resize((n, n), Image.BICUBIC))
        a = a + (g * 2.1 + spots * 6)[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype('u1'), 'RGB')


def figure(n, G, mono=False):
    """Beam, rock and tower on nothing. G: the measures in units of the picture's width."""
    s = n * SS
    im = Image.new('RGBA', (s, s), (0, 0, 0, 0))
    P = lambda *q: [(x * s, y * s) for x, y in q]
    c, ly = 0.5 + G.get('dx', 0), G['lamp']
    lay = Image.new('L', (s, s), 0)
    d = ImageDraw.Draw(lay)
    for e in (-1, 1):  # both arms of the beam: narrow at the lamp, wide at the edge
        d.polygon(P((c, ly - G['b0']), (c + e * G['reach'], ly - G['b1']), (c + e * G['reach'], ly + G['b1']), (c, ly + G['b0'])), fill=255)
    x = np.abs(np.arange(s) / s - c) / G['reach']
    fade = np.clip(1 - np.clip(x, 0, 1) ** 1.5 * G['fade'], 0, 1)
    beam = Image.fromarray((np.asarray(lay) * fade[None, :]).astype('u1'), 'L')
    im.paste(Image.new('RGBA', (s, s), CREAM if mono else AMBER), (0, 0), beam)
    if G.get('halo') and not mono:
        h = Image.new('L', (s, s), 0)
        ImageDraw.Draw(h).ellipse(P((c - G['halo'], ly - G['halo']), (c + G['halo'], ly + G['halo'])), fill=170)
        g = Image.new('RGBA', (s, s), GLOW)
        g.putalpha(h.filter(ImageFilter.GaussianBlur(G['halo'] * s * 0.42)))
        im = Image.alpha_composite(im, g)
    d = ImageDraw.Draw(im)
    dark = (0, 0, 0, 0) if mono else INK + (255,)
    if G.get('rock'):  # the cape it stands on
        r, b = G['rock'], G['foot']
        q = [(0, 1.02), (0, b + r * 1.0), (0.12, b + r * 0.86), (0.2, b + r * 0.42), (0.31, b + r * 0.3), (0.38, b), (0.62, b), (0.7, b + r * 0.24), (0.8, b + r * 0.34), (0.87, b + r * 0.74), (1, b + r * 0.9), (1, 1.02)]
        d.polygon(P(*q), fill=CREAM + (255,) if mono else DEEP + (255,))
    t, f, w0, w1 = G['top'], G['foot'], G['w0'] / 2, G['w1'] / 2
    W = lambda y: w0 + (w1 - w0) * (y - t) / (f - t)
    d.polygon(P((c - w0, t), (c + w0, t), (c + w1, f), (c - w1, f)), fill=CREAM + (255,))
    if G.get('side') and not mono:  # the side away from the light
        d.polygon(P((c + w0 * 0.42, t), (c + w0, t), (c + w1, f), (c + w1 * 0.42, f)), fill=SHADE + (255,))
    for a, b in G.get('bands', []):
        d.polygon(P((c - W(a), a), (c + W(a), a), (c + W(b), b), (c - W(b), b)), fill=dark if mono else BAND + (255,))
        if G.get('side') and not mono:
            d.polygon(P((c + W(a) * 0.42, a), (c + W(a), a), (c + W(b), b), (c + W(b) * 0.42, b)), fill=BAND2 + (255,))
    if G.get('door') and not mono:
        x0, h = G['door']
        d.rounded_rectangle(P((c - x0, f - h), (c + x0, f + 0.01)), radius=x0 * s, fill=INK + (255,), corners=(True, True, False, False))
    g, e = G['gal'], G['edge'] / 2  # gallery, lantern, roof
    d.rectangle(P((c - e, t - g), (c + e, t)), fill=dark if not mono else CREAM + (255,))
    l0, lw = t - g - G['glass'], G['gw'] / 2
    d.rectangle(P((c - lw, l0), (c + lw, t - g)), fill=(CREAM if mono else GLOW) + (255,))
    if G.get('bars') and not mono:
        for k in (-0.5, 0.5):
            d.rectangle(P((c + lw * k - G['bars'] / 2, l0), (c + lw * k + G['bars'] / 2, t - g)), fill=(196, 128, 44, 255))
        d.rectangle(P((c - lw - G['bars'] / 2, l0), (c - lw + G['bars'] / 2, t - g)), fill=INK + (255,))
        d.rectangle(P((c + lw - G['bars'] / 2, l0), (c + lw + G['bars'] / 2, t - g)), fill=INK + (255,))
    rw, rh = G['rw'] / 2, G['roof']
    if G.get('dome'):
        d.pieslice(P((c - rw, l0 - rh), (c + rw, l0 + rh)), 180, 360, fill=CREAM + (255,) if mono else INK + (255,))
        d.rectangle(P((c - rw * 0.16, l0 - rh * 1.42), (c + rw * 0.16, l0 - rh * 0.8)), fill=CREAM + (255,) if mono else INK + (255,))
    else:
        d.polygon(P((c - rw, l0), (c, l0 - rh), (c + rw, l0)), fill=CREAM + (255,) if mono else INK + (255,))
    return im.resize((n, n), Image.BOX)


BIG = dict(lamp=0.292, b0=0.014, b1=0.105, reach=0.5, fade=0.42, halo=0.17, rock=0.155, foot=0.838, top=0.382, w0=0.176, w1=0.29, side=True, bands=[(0.472, 0.57), (0.668, 0.766)], door=(0.029, 0.082), gal=0.03, edge=0.268, glass=0.118, gw=0.138, bars=0.012, rw=0.196, roof=0.088, dome=True)
MID = {**BIG, 'bars': 0, 'door': None, 'halo': 0.13, 'b1': 0.11, 'b0': 0.02, 'w0': 0.19, 'w1': 0.3, 'gw': 0.155, 'rw': 0.215, 'edge': 0.29, 'gal': 0.036}
u = lambda n, **k: {a: ([(p / n, q / n) for p, q in b] if a == 'bands' else b / n if a not in ('fade', 'side', 'dome') else b) for a, b in k.items()}  # measures in pixels
SMALL = {
    16: u(16, lamp=5, b0=0.5, b1=2, reach=8, fade=0.35, rock=2, foot=14, top=7, w0=4, w1=6, bands=[(9, 11)], gal=1, edge=6, glass=2, gw=4, rw=4, roof=2),
    24: u(24, lamp=7.5, b0=0.5, b1=2.5, reach=12, fade=0.4, rock=3, foot=20, top=10, w0=4, w1=6, bands=[(12, 14), (16, 18)], gal=1, edge=6, glass=3, gw=4, rw=6, roof=3),
    32: u(32, lamp=10, b0=1, b1=3.5, reach=16, fade=0.42, rock=5, foot=27, top=13, w0=6, w1=8, bands=[(16, 19), (22, 25)], gal=1, edge=8, glass=4, gw=4, rw=6, roof=3, dome=True),
}


def tile(n):
    """The whole emblem on a square with round corners."""
    G = SMALL.get(n) or (MID if n < 96 else BIG)
    s = n * 4
    m = Image.new('L', (s, s), 0)
    e = 0 if n < 48 else round(s * 0.02)
    ImageDraw.Draw(m).rounded_rectangle((e, e, s - 1 - e, s - 1 - e), radius=s * (0.16 if n < 32 else 0.2), fill=255)
    m = m.resize((n, n), Image.LANCZOS)
    im = canvas(n, n >= 64).convert('RGBA')
    im.alpha_composite(figure(n, G))
    if n >= 48:  # a fine light edge above, a dark one below
        i = ImageChops.subtract(m, ImageChops.offset(m, 0, max(1, n // 128)))
        im.paste(Image.new('RGBA', (n, n), (255, 255, 255, 255)), (0, 0), i.point(lambda v: v * 60 // 255))
    im.putalpha(m)
    return im


def bmp(im):
    """A picture the way icons keep it: upside down, blue first, and an old mask of one bit."""
    n, a = im.width, np.asarray(im)
    row = (n + 31) // 32 * 4
    bits = np.packbits(a[::-1, :, 3] < 128, axis=1)
    mask = np.zeros((n, row), 'u1')
    mask[:, :bits.shape[1]] = bits
    px = a[::-1][..., [2, 1, 0, 3]].tobytes()
    return struct.pack('<IiiHHIIiiII', 40, n, n * 2, 1, 32, 0, len(px) + mask.size, 0, 0, 0, 0) + px + mask.tobytes()


def png(im):
    b = io.BytesIO()
    im.save(b, 'PNG', optimize=True)
    return b.getvalue()


def ico(path, sizes=(16, 24, 32, 48, 64, 128, 256)):
    data = [png(tile(n)) if n > 127 else bmp(tile(n)) for n in sizes]
    head, at = struct.pack('<HHH', 0, 1, len(sizes)), 6 + 16 * len(sizes)
    for n, b in zip(sizes, data):
        head += struct.pack('<BBBBHHII', n % 256, n % 256, 0, 0, 1, 32, len(b), at)
        at += len(b)
    path.write_bytes(head + b''.join(data))


def android(res):
    """Adaptive icon: ground and figure of 108 units each, of which the middle 72 are seen and the middle 66 are safe."""
    for name, k in dict(mdpi=1, hdpi=1.5, xhdpi=2, xxhdpi=3, xxxhdpi=4).items():
        d = res / f'mipmap-{name}'
        d.mkdir(parents=True, exist_ok=True)
        n, v = round(108 * k), round(76 * k)
        tile(round(48 * k)).save(d / 'simge.png', optimize=True)
        canvas(n, True).save(d / 'simge_zemin.png', optimize=True)
        for f, mono in (('simge_on', False), ('simge_tek', True)):
            G = {**(BIG if k >= 2 else MID), 'reach': 0.72, 'fade': 0.55, 'rock': 0}
            im = Image.new('RGBA', (n, n), (0, 0, 0, 0))
            im.alpha_composite(figure(n, wide(G, v / n), mono))
            im.save(d / f'{f}.png', optimize=True)


def wide(G, k):
    """The same measures in a larger picture: everything shrinks towards the middle, the beam still runs to the edge."""
    o = dict(G)
    mid = lambda y: 0.5 + (y - 0.5) * k
    for a in ('lamp', 'foot', 'top'):
        o[a] = mid(G[a])
    for a in ('b0', 'b1', 'halo', 'w0', 'w1', 'gal', 'edge', 'glass', 'gw', 'bars', 'rw', 'roof'):
        o[a] = G.get(a, 0) * k
    o['bands'] = [(mid(a), mid(b)) for a, b in G['bands']]
    o['door'] = G.get('door') and tuple(v * k for v in G['door'])
    return o


if __name__ == '__main__':
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    ico(out / 'simge.ico')
    tile(256).save(out / 'simge.png', optimize=True)
    if len(sys.argv) > 2:
        android(Path(sys.argv[2]))
