# looks at a floor: how often the place beside it (yer), the middle (orta) or something else, old against new; and how far the looked-at point is from an open edge
import json, sys, collections, math
A, B = [json.load(open(p)) for p in sys.argv[1:3]]; C = collections.Counter
cls = lambda c: 'yok' if not c else c[4] + ('!' if c[5] else '')
k = C(); tot = C(); ex = collections.defaultdict(list)
for a, b in zip(A, B):
    if b[4] != 'zemin' or not b[12]: continue
    side = 'ust' if b[2][1] > b[12][2] else 'alt'; tot[(b[0], side)] += 1; k[(b[0], side, cls(a[8]), cls(b[8]))] += 1; ex[(cls(a[8]), cls(b[8]))].append((a, b))
hs = []; [hs.append(q) for q in tot if q not in hs]
for h in hs: print(h, tot[h], ' | '.join(f'{x[2]}>{x[3]} {n}' for x, n in sorted(k.items(), key=lambda v: -v[1]) if x[:2] == h))
if len(sys.argv) > 3:
    for q in sys.argv[3:]:
        L = ex[tuple(q.split('>'))]; print('--', q, len(L))
        for a, b in L[:: max(1, len(L) // 14)][:14]: print('  ', b[0], b[1], 'goz', b[2], 'bakilan', b[11], b[12][:4], 'uzak', b[6], 'eski', a[8], 'yeni', b[8])
