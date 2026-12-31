# places that could be built but are hidden from the eye; and what is red now but was fine in the first list
import json, sys, collections
A, O, B = [json.load(open(p)) for p in sys.argv[1:4]]; C = collections.Counter
hid = lambda X: [r for r in X if r[8] and r[9] == 0 and not r[8][5]]
print('konabilir ama gorunmeyen: 0.24.1', len(hid(A)), ' onceki', len(hid(O)), ' simdi', len(hid(B)))
for q, n in C((r[0], r[4], r[8][4], r[7]) for r in hid(B)).most_common(12): print('  ', n, q)
cls = lambda c: 'yok' if not c else '%s %.1f%s' % (c[4], c[1], ' (' + c[5] + ')' if c[5] else '')
d = [(a, o, b) for a, o, b in zip(A, O, B) if (o[8] or [0])[:6] != (b[8] or [0])[:6]]
print('son degisiklikle farkli', len(d))
for q, n in C((cls(o[8]), cls(b[8])) for a, o, b in d).most_common(20): print('  ', n, q)
for a, o, b in d[:: max(1, len(d) // 16)][:16]: print('    ', b[0], b[1], 'goz', b[2], 'bakilan', b[4], b[11], (b[12] or [])[:4], '0.24.1', a[8], a[9], 'once', o[8], o[9], 'simdi', b[8], b[9])
