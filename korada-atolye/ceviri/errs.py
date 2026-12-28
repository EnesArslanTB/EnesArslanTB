import re,sys
most=int(sys.argv[1]) if len(sys.argv)>1 else 2
seen={}
for l in open('/tmp/claude-0/s/501060920150/scratchpad/port/out/errors.txt'):
    m=re.match(r'.*?([\w/]+\.cs)\((\d+),(\d+)\): error (CS\d+): (.*)',l)
    if not m:
        if 'error' in l: print(l[:200])
        continue
    f,ln,c,code,msg=m.groups()
    k=code+re.sub(r'\d+','',msg)[:60]
    seen[k]=seen.get(k,0)+1
    if seen[k]>most: continue
    try: src=open('/tmp/claude-0/s/501060920150/scratchpad/port/out/Game/'+f.split('/')[-1]).read().split('\n')[int(ln)-1]; c=int(c)-1
    except Exception: print(f, ln, code, msg[:200]); continue
    print(f'{f.split("/")[-1]}:{ln} {code} {msg[:150]}\n     {src[max(0,c-110):c].strip()}»{src[c:c+130]}')
