# helper: edit(file, [(old, new), ...]) – every old text must occur exactly once
import sys
def edit(f, l):
    s = open(f, encoding='utf-8').read()
    for i, (a, b) in enumerate(l):
        n = s.count(a)
        if n != 1: print(f'!! {f} #{i}: found {n} times: {a[:90]!r}'); sys.exit(1)
        s = s.replace(a, b)
    open(f, 'w', encoding='utf-8').write(s); print('ok', f, len(l))
