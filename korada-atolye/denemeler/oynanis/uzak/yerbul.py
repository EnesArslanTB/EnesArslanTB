import json, sys, collections
A = json.load(open(sys.argv[1])); B = json.load(open(sys.argv[2])); C = collections.Counter
# fields: house, type, eye, [yaw,pitch], kind looked at, height on it, distance, inside, choice, seen, ms, hit
def cls(r):
    c = r[8]
    return 'yok' if not c else c[4] + ('' if not c[5] else '!')
def look(r):
    k = r[4]
    if k in ('duvar','kapi','pencere','kapig','yarim'): return ('icten ' if r[7] else 'distan ') + ('yarim' if k == 'yarim' else 'duvar')
    return k
print('bakis -> secilen (eski | yeni)')
for key in sorted(set(look(r) for r in A)):
    a = C(cls(r) for r in A if look(r) == key); b = C(cls(r) for r in B if look(r) == key); n = sum(a.values())
    print(f'{key:14s} {n:5d}  eski', dict(a.most_common()), '\n' + ' ' * 21 + ' yeni', dict(b.most_common()))
print('gorunmeyen yer:', sum(r[9] == 0 for r in A), '->', sum(r[9] == 0 for r in B))
print('sure ms ort/en cok:', round(sum(r[10] for r in A) / len(A), 3), max(r[10] for r in A), '->', round(sum(r[10] for r in B) / len(B), 3), max(r[10] for r in B))
same = sum((a[8] or [None])[:4] == (b[8] or [None])[:4] for a, b in zip(A, B)); print('ayni secim', same, '/', len(A))
