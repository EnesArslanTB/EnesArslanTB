import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin_son import *
G=pickle.load(open(OUTP+'parca.pkl','rb')); G=G if isinstance(G,dict) else G[0]
cl=G['kumaş']; al=Surf(*cl); st=[p for p in G['takım'] if p.name=='askı']; print(len(st),[len(p.P) for p in st])
from kadin import *
s=pickle.load(open(OUTP+'s.pkl','rb')) if os.path.exists(OUTP+'s.pkl') else None
top=weld(cat(cl[4:]),1e-5); n=[f'{i}' for i in range(top.W.shape[1])]; th=thin(top,3000,n); sf2=Surf(th)
for p in st[:1]:
    r=[]
    for i,q in enumerate(p.P):
        if q[1]>1.44: l,m,_,e=al.near(q); a=(q-l)@m; l,m2,_,e2=sf2.near(q); r.append((i,*q.round(4),round(a*1000,1),round((q-l)@m2*1000,1),*m.round(2)))
    for x in r: print(*x)
