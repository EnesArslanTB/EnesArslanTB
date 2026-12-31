import json, sys, collections
A = json.load(open(sys.argv[1])); B = json.load(open(sys.argv[2])); C = collections.Counter; n = C(); d = C(); ex = {}
for a, b in zip(A, B):
    n[a[1]] += 1; x, y = (a[8] or [0])[:6], (b[8] or [0])[:6]
    if x != y: d[a[1]] += 1; ex.setdefault(a[1], []).append((a, b))
for t in n: print(t, 'bakis', n[t], 'farkli', d[t])
for t in ex:
    print(t, C(((a[8][5] or 'OK') if a[8] else 'yok', (b[8][5] or 'OK') if b[8] else 'yok') for a, b in ex[t]).most_common(6))
    for a, b in ex[t][:: max(1, len(ex[t]) // 5)][:5]: print('   ', a[0], 'goz', a[2], a[4], a[5], 'uzak', a[6], 'bakilan', a[11], 'eski', a[8], a[9], 'yeni', b[8], b[9])
