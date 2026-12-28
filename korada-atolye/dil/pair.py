import sys,json,glob
S='/tmp/claude-0/s/501060920150/scratchpad/dil/'
def sec(t):
    o=[];
    for l in t.split('\n'):
        if l.startswith('## '): continue
        if l.startswith('# '): o.append((l[2:].strip(),[]))
        elif l.strip() and o: o[-1][1].append(l)
    return o
tr=dict(sec(open(S+'L.txt',encoding='utf-8').read())); out={}; bad=0
for f in sorted(glob.glob(S+'en/[0-9]*.txt')):
    for name,en in sec(open(f,encoding='utf-8').read()):
        t=[x.split('   ## ')[0] for x in tr[name]]
        if len(t)!=len(en): bad+=1; print('COUNT',name,len(t),len(en))
        for a,b in zip(t,en):
            import re
            if sorted(set(re.findall(r'\{[^}]*\}',a)))!=sorted(set(re.findall(r'\{[^}]*\}',b))) : print('VALUES',name,a,'=>',b)
            if '-v' in sys.argv: print(a,'  =>  ',b)
            out[a]=b
print(len(out),'pairs, sections missing:',[k for k in tr if not any(k==n for f in glob.glob(S+'en/[0-9]*.txt') for n,_ in sec(open(f,encoding='utf-8').read()))])
json.dump(out,open(S+'pairs.json','w',encoding='utf-8'),ensure_ascii=False,indent=0)
