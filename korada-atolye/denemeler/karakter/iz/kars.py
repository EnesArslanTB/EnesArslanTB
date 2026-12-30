import json,numpy as np; from scipy.spatial import cKDTree
S='/tmp/claude-0/s/501060920150/scratchpad/yk/iz/'; z=np.load(S+'ozgun.npz'); P=z['P']; T=z['T']; old=json.load(open(S+'eski.json')); new=json.load(open(S+'yeni.json')); pts=lambda m: np.array(m['p']).reshape(-1,3)
q=pts(old['hero.0']); best=None  # where the original stood in the old game: moved a little forward or back
for dz in np.arange(-.08,.0805,.001):
    for s in(1,-1):
        n=(cKDTree(P*[1,1,s]+[0,0,dz]).query(q,distance_upper_bound=.0006)[0]<.0006).mean()
        if best is None or n>best[0]: best=(n,dz,s)
for dz in np.arange(best[1]-.001,best[1]+.00101,.0001):
    n=(cKDTree(P*[1,1,best[2]]+[0,0,dz]).query(q,distance_upper_bound=.0002)[0]<.0002).mean()
    if dz==best[1]-.001 or n>b2[0]: b2=(n,dz,best[2])
print('how the original stood in the old game: shift',round(b2[1],4),'turned',b2[2],'| old game model on original points',round(b2[0]*100,1),'%'); K=P*[1,1,b2[2]]+[0,0,b2[1]]; t=cKDTree(K); tri=set(map(tuple,np.sort(T,1)))
def rep(name,m):
    p=pts(m); i=np.array(m['i']).reshape(-1,3); d,j=t.query(p); on=d<1e-4; near=d<2e-4; a=j[i]; ok=near[i].all(1); same=sum(tuple(sorted(x)) in tri for x in a[ok]); return len(p),on.mean()*100,near.mean()*100,same,len(i)
print('mesh'.ljust(18),'points   within 0.1 mm   0.2 mm   same triangles'); 
for lab,S_ in(('OLD GAME',old),('NEW GAME',new)):
    print('--',lab); tot=0
    for g in S_:
        n,a,b,s,k=rep(g,S_[g]); tot+=s
        if lab=='NEW GAME' or g in('hero.0','arm.0','yoruk_bas.0','krater_kol.0','bere.0','krater_govde.0'): print(g.ljust(18),str(n).rjust(6),f'{a:12.2f} % {b:9.2f} %',str(s).rjust(8),'of',k)
    print('   same triangles in all:',tot)
