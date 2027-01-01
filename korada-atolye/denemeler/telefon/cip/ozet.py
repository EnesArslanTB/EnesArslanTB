# one line per program from the driver's messages: cycles of vertex and fragment shader, registers, spills
import re,sys
rows={}
for l in sys.stdin:
    m=re.match(r'\s*\[(\S+)\]\s+(.*)',l)
    if not m: continue
    n,t=m.groups(); r=rows.setdefault(n,{})
    k=re.search(r'MESA_SHADER_(\w+) shader: (\d+) instrs.*?([\d.]+) cycles, ([\d.]+) arith, ([\d.]+) t, ([\d.]+) ldst, ([\d.]+) v, \d+ preloads, (\d) threads, (\d+) code size, (\d+) loops, (\d+):(\d+)',t)
    if k: r[k[1]]=dict(i=int(k[2]),c=float(k[3]),a=float(k[4]),t=float(k[5]),l=float(k[6]),v=float(k[7]),th=int(k[8]),sp=k[11]+':'+k[12]); continue
    k=re.search(r'(VERT|VS|FS|FRAG\w*|BVERT|MESA_SHADER_\w+|COMPUTE) shader: (.*)',t) or re.search(r'(VERT|FRAG|BVERT)\w* *(?:shader)?:? *(.*)',t)
    if k: r[k[1]]=k[2]; continue
    r['son']=t[:300]
for n in sorted(rows,key=lambda n:-(rows[n].get('FRAGMENT',{}) or {}).get('c',0) if isinstance(rows[n].get('FRAGMENT'),dict) else 0):
    r=rows[n]; f=r.get('FRAGMENT'); p=r.get('POSITION'); v=r.get('VERTEX') or r.get('VARYING')
    if isinstance(f,dict): print(f"{n:38s} FS {f['c']:7.1f} (alu {f['a']:6.1f} tex {f['t']:5.1f} ls {f['l']:6.1f} v {f['v']:4.1f}) {f['i']:5d} komut thr{f['th']} dokulme {f['sp']:>8s} | VS {p['c'] if p else 0:6.1f} + {v['c'] if v else 0:6.1f} | {r.get('son','')[:60]}")
    else: print(n,r)
