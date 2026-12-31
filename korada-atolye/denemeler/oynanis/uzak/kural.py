# the rules of the new way, checked on every look: from inside a room, at a wall, up to 14 m
import json, sys, math, collections
B = json.load(open(sys.argv[1])); C = collections.Counter; bad = []; ok = C(); far = C()
for r in B:
    if r[4] not in ('duvar', 'kapi', 'kapig', 'pencere') or not r[7]: continue
    w = r[12]; c = r[8]; h = r[11][1]; t = r[1]; eye = r[2]
    if r[6] > 13.9: ok['cok uzak'] += 1; continue
    if not c: bad.append(('yok', r)); continue
    s, k = math.sin(w[4]), math.cos(w[4]); a = (c[2] - w[1]) * s + (c[3] - w[3]) * k; e = (eye[0] - w[1]) * s + (eye[2] - w[3]) * k; inr = 1.5 if t == 'temel' else math.sqrt(3) / 2
    lat = math.hypot(c[2] - w[1] - a * s, c[3] - w[3] - a * k); at = a * e > 0 and abs(abs(a) - inr) < .3 and lat < .3; lvl = c[1] - w[2]
    if at and not c[5] and c[4] in ('orta', 'ust', 'yer'):
        # is it the level nearest to the height looked at?
        near = min((abs(h - w[2] - L), L) for L in (0, 1.5, 3))[1]; ok[('at', near, round(lvl, 1))] += 1; far[('orta' if abs(lvl - 1.5) < .2 else 'ust' if lvl > 2 else 'yer', int(r[6]))] += 1
    else: bad.append((c[4] + ' ' + (c[5] or 'baska yer'), r))
print('dogru yerde', sum(v for k, v in ok.items()), dict(ok)); print('uzakliga gore', sorted(far.items(), key=lambda x: x[0]))
print('digerleri', len(bad)); K = C((b[0], b[1][0], b[1][1]) for b in bad)
for k, n in K.most_common(40): print('  ', n, k)
for nm in sys.argv[2:]:
    L = [b for b in bad if b[1][0] == nm]
    for b in L[::max(1, len(L) // 6)][:6]: print(nm, b[0], b[1])
