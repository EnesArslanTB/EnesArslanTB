"""Draws the emblem of KAMODA: green and black side by side, K above A in the middle.
   python simge.py <out folder for simge.ico and simge.png> [<res folder of the Android app>]
   The letters are those of the game's own typeface, Jost (SIL Open Font License), kept in jost.ttf beside this file.
   Small sizes have larger and bolder letters that sit on whole pixels."""
import io, struct, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

GREEN, GREEN2 = (52, 178, 84), (27, 130, 57)  # above, below
BLACK, BLACK2 = (31, 34, 32), (8, 10, 9)
CREAM = (248, 250, 243)
SS = 16  # drawn this much larger, then made smaller
FONT = str(Path(__file__).with_name('jost.ttf'))


def glyph(ch, weight, cap):
    """One letter as a mask, its flat height being exactly cap."""
    def font(size):
        f = ImageFont.truetype(FONT, size)
        f.set_variation_by_axes([weight])
        return f
    h = font(2000).getbbox('H', anchor='ls')
    f = font(max(1, round(2000 * cap / (h[3] - h[1]))))
    b = f.getbbox(ch, anchor='ls')
    im = Image.new('L', (b[2] - b[0], b[3] - b[1]), 0)
    ImageDraw.Draw(im).text((-b[0], -b[1]), ch, font=f, fill=255, anchor='ls')
    return im.crop(im.getbbox())


#        weight, height of a letter, top of K, top of A, K a little to the right; in pixels of the finished picture
SMALL = {16: (800, 6, 1.5, 8.5, 0.5), 20: (780, 7, 2, 11, 0.5), 24: (760, 9, 2, 13, 0.5), 32: (740, 11, 4, 17, 0.5), 40: (720, 14, 5, 21, 0.5), 48: (710, 17, 6, 25, 0.5)}


def letters(n, k=1.0):
    """K above A in the middle of a picture of n pixels; k: how large the emblem is in it."""
    s = n * SS
    im = Image.new('L', (s, s), 0)
    if n in SMALL and k == 1:
        w, cap, yk, ya, dx = SMALL[n]
        cap, yk, ya, dx = cap * SS, yk * SS, ya * SS, dx * SS
    else:
        w, cap, gap, dx = 700, 0.345 * k * s, 0.06 * k * s, 0.012 * k * s
        yk = (s - 2 * cap - gap) / 2
        ya = yk + cap + gap
    for ch, y, d in (('K', yk, dx), ('A', ya, 0)):
        g = glyph(ch, w, cap)
        x = (s - g.width) / 2 + d
        if n in SMALL and k == 1 and ch == 'K':
            x = round(x / SS) * SS  # the upright of the K on a whole pixel
        im.paste(g, (round(x), round(y)))
    return im


def halves(s):
    """The ground: green on the left, black on the right, both a little lighter above."""
    y = np.linspace(0, 1, s)[:, None, None]
    shade = lambda a, b: np.array(a) * (1 - y) + np.array(b) * y
    left = np.arange(s)[None, :, None] < s // 2
    return Image.fromarray(np.clip(np.where(left, shade(GREEN, GREEN2), shade(BLACK, BLACK2)), 0, 255).astype('u1'), 'RGB')


def tile(n):
    """The whole emblem on a square with round corners."""
    s = n * SS
    im = halves(s)
    im.paste(Image.new('RGB', (s, s), CREAM), (0, 0), letters(n))
    im = im.resize((n, n), Image.BOX).convert('RGBA')
    m = Image.new('L', (s, s), 0)
    ImageDraw.Draw(m).rounded_rectangle((0, 0, s - 1, s - 1), radius=s * (0.16 if n < 32 else 0.2), fill=255)
    im.putalpha(m.resize((n, n), Image.BOX))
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


def ico(path, sizes=(16, 20, 24, 32, 40, 48, 64, 128, 256)):
    data = [png(tile(n)) if n > 127 else bmp(tile(n)) for n in sizes]
    head, at = struct.pack('<HHH', 0, 1, len(sizes)), 6 + 16 * len(sizes)
    for n, b in zip(sizes, data):
        head += struct.pack('<BBBBHHII', n % 256, n % 256, 0, 0, 1, 32, len(b), at)
        at += len(b)
    path.write_bytes(head + b''.join(data))


def android(res):
    """Adaptive icon: ground and letters of 108 units each, of which the middle 72 are seen and the middle 66 are safe."""
    for name, k in dict(mdpi=1, hdpi=1.5, xhdpi=2, xxhdpi=3, xxxhdpi=4).items():
        d = res / f'mipmap-{name}'
        d.mkdir(parents=True, exist_ok=True)
        n = round(108 * k)
        tile(round(48 * k)).save(d / 'simge.png', optimize=True)
        halves(n).save(d / 'simge_zemin.png', optimize=True)
        m = letters(n, 0.62).resize((n, n), Image.BOX)
        for f in ('simge_on', 'simge_tek'):
            im = Image.new('RGBA', (n, n), CREAM + (0,))
            im.putalpha(m)
            im.save(d / f'{f}.png', optimize=True)


if __name__ == '__main__':
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    ico(out / 'simge.ico')
    tile(256).save(out / 'simge.png', optimize=True)
    tile(512).save(out / 'simge-512.png', optimize=True)
    if len(sys.argv) > 2:
        android(Path(sys.argv[2]))
