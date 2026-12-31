# looks at the underside of a ceiling: what was chosen before, and what now
import json, sys, collections
A = json.load(open(sys.argv[1])); B = json.load(open(sys.argv[2])); C = collections.Counter; k = C(); ex = []
cls = lambda c: 'yok' if not c else c[4] + (' ' + c[5] if c[5] else '')
for a, b in zip(A, B):
    if b[4] != 'zemin' or b[12] is None or b[2][1] > b[12][2]: continue
    k[(b[0], b[1], cls(a[8]), cls(b[8]))] += 1; ex.append((a, b))
for q, n in k.most_common(40): print(n, q)
for a, b in ex[:: max(1, len(ex) // 14)][:14]: print(b[0], b[1], 'goz', b[2], 'bakilan', b[11], b[12], 'eski', a[8], 'yeni', b[8], 'gorunur', b[9])
