# looks of somebody who stands on an upper floor or on a floor halfway up: before and now
import json, sys, collections
A, B = [json.load(open(p)) for p in sys.argv[1:3]]
C = collections.Counter
lo, hi = float(sys.argv[3]), float(sys.argv[4])
cls = lambda c: 'yok' if not c else '%s %.1f%s' % (c[4], c[1], ' (' + c[5] + ')' if c[5] else '')
k = C(); ex = collections.defaultdict(list); red = [0, 0]; n = 0
for a, b in zip(A, B):
    if not lo < b[2][1] < hi: continue
    n += 1; red[0] += bool(a[8] and a[8][5]) or not a[8]; red[1] += bool(b[8] and b[8][5]) or not b[8]
    q = (b[4], cls(a[8]), cls(b[8])); k[q] += 1; ex[q].append((a, b))
print('bakis', n, 'kirmizi ya da yok', red)
for q, m in k.most_common(int(sys.argv[5]) if len(sys.argv) > 5 else 40): print(m, q)
want = sys.argv[6:]
for q in ex:
    if want and any(w in '|'.join(q) for w in want):
        for a, b in ex[q][:3]: print('  ', b[0], b[1], 'goz', b[2], 'bakilan', b[4], b[11], (b[12] or [])[:4], 'uzak', b[6], 'eski', a[8], 'yeni', b[8])
