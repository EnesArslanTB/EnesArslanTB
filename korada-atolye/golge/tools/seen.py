#!/usr/bin/env python3
"""seen.py out.json file.json ..   gathers programs and the vertex formats they are drawn with from recorded frames and other program lists."""
import json, re, sys
KIND = {0x1406: 'FLOAT', 0x1401: 'UNSIGNED_BYTE', 0x1400: 'BYTE', 0x1403: 'UNSIGNED_SHORT', 0x1402: 'SHORT', 0x1405: 'UNSIGNED_INT', 0x1404: 'INT'}
def strip(s): return re.sub(r'^\s*#version 300 es[ \t]*\r?\n', '', s)
all_ = {}
for f in sys.argv[2:]:
    j = json.load(open(f, encoding='utf-8')); l = j.get('programs') or j.get('progs') if isinstance(j, dict) else j
    e = [all_.setdefault((strip(p['vs']), strip(p['fs'])), {'vs': strip(p['vs']), 'fs': strip(p['fs']), 'seen': []}) for p in l]
    for p, q in zip(l, e):
        for s in p.get('seen') or []:
            if s not in q['seen']: q['seen'].append(s)
    by = {p.get('id', i): q for i, (p, q) in enumerate(zip(l, e))}
    for o in (j.get('ops') or []) if isinstance(j, dict) else []:
        if o['op'] != 'draw': continue
        s = {'inputs': {a[0]: [a[2], KIND[a[3]], bool(a[4]), a[5], a[6], a[7]] for a in o['at'] if a[1]}}
        if s['inputs'] and s not in by[o['p']]['seen']: by[o['p']]['seen'].append(s)
json.dump({'progs': list(all_.values())}, open(sys.argv[1], 'w', encoding='utf-8'))
print(len(all_), 'programs,', sum(1 for p in all_.values() if p['seen']), 'with known vertex formats')
