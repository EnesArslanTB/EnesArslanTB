#!/bin/bash
# evd.sh name [lines]: runs my side and shows the difference step by step
cd /tmp/claude-0/s/501060920150/scratchpad/dom; dotnet T/bin/Release/net8.0/T.dll ev $1
python3 - $1 ${2:-80} <<'P'
import sys,json,difflib
n,m=sys.argv[1],int(sys.argv[2]); D='/tmp/claude-0/s/501060920150/scratchpad/dom/out/ev/'
def rd(f):
    o=[]
    for l in open(f):
        l=l.rstrip('\n')
        if l.startswith('['): o.append([json.dumps(json.loads(l)),[]])
        elif ' document ' not in l: o[-1][1].append(l)
    return o
a=rd(D+n+'.ref.txt'); b=rd(D+n+'.txt'); k=0; bad=0
for i,(x,y) in enumerate(zip(a,b)):
    if x[1]==y[1]: continue
    bad+=1
    if k>m: continue
    print(f'#{i} {x[0]}'); k+=1
    for l in difflib.unified_diff(x[1],y[1],lineterm='',n=0):
        if l[:2] in ('--','++','@@'): continue
        print('  '+l); k+=1
print(bad,'of',len(a),'steps differ')
P
