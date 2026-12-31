# are the game files inside the three packages the same as the game: paketbak.py <game folder> <windows folder> <apk> <unity zip>
import hashlib, os, sys, zipfile
game, win, apk, unity = sys.argv[1:5]; H = lambda b: hashlib.sha256(b).hexdigest()
def folder(r):
    o = {}
    for d, _, fs in os.walk(r):
        for f in fs: p = os.path.join(d, f); o[os.path.relpath(p, r).replace(os.sep, '/')] = H(open(p, 'rb').read())
    return o
def packed(p, pre):
    with zipfile.ZipFile(p) as z:
        assert z.testzip() is None, 'damaged'
        return {n[len(pre):]: H(z.read(n)) for n in z.namelist() if n.startswith(pre) and not n.endswith('/')}
G = folder(game)
for name, X in (('Windows', folder(os.path.join(win, 'resources/app/oyun'))), ('Android', packed(apk, 'assets/oyun/')), ('Unity', packed(unity, 'Assets/StreamingAssets/kamoda/'))):
    same = [k for k in X if G.get(k) == X[k]]; other = [k for k in X if k in G and G[k] != X[k]]; more = [k for k in X if k not in G]; less = [k for k in G if k not in X]
    print(f'{name}: {len(same)} ayni, farkli {other[:9]}, fazla {more[:9]}, eksik {less[:9]}')
