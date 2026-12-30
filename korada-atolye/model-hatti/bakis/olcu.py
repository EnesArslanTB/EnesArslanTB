import numpy as np
S='/tmp/claude-0/s/501060920150/scratchpad/'; O=np.load(S+'out/char/hero.npz',allow_pickle=True); N=np.load(S+'yk/out/hero.npz',allow_pickle=True)
def prof(d):
    n=[str(x) for x in d['names']]; P=d['pos0'].astype(float); ji=d['ji0'];jw=d['jw0']/255.; arm=np.array([x.startswith(('upperarm','lowerarm','hand','thumb','index','middle','ring','pinky')) for x in n]); a=(arm[ji]*jw).sum(1); return P,a<.35,d['lay0']
A=prof(O);B=prof(N); print('height   old x-/x+  z-/z+      new x-/x+  z-/z+')
for y in np.arange(1.62,.02,-.04):
    r=[]
    for P,m,l in(A,B): q=P[m&(np.abs(P[:,1]-y)<.012)&(l<2)]; r+=[q[:,0].min(),q[:,0].max(),q[:,2].min(),q[:,2].max()] if len(q) else [0]*4
    print(f'{y:.2f}  '+' '.join(f'{v:6.3f}' for v in r[:4])+'   |  '+' '.join(f'{v:6.3f}' for v in r[4:]))
# colour of the old picture by height at the front: where are belt, bare skin, cloth
from PIL import Image
for nm,d,D in(('old',O,S+'out/char/'),('new',N,S+'yk/out/')):
    im=[np.asarray(Image.open(D+f'hero{l}_a.png').convert('RGB')).astype(float)/255 for l in(0,1)]; P=d['pos0'];uv=d['uv0'];l=d['lay0']; m=(np.abs(P[:,0])<.03)&(P[:,2]>0)&(d['nrm0'][:,2]>.3); print(nm)
    for y in np.arange(1.46,.94,-.02):
        q=np.nonzero(m&(np.abs(P[:,1]-y)<.01)&(l<2))[0]
        if len(q): print(f'  {y:.2f}',[tuple((np.mean([im[l[i]][min(2047,int((1-uv[i][1])*2048)),min(2047,int(uv[i][0]*2048))] for i in q[l[q]==L]],0)*255).astype(int)) if (l[q]==L).any() else None for L in(0,1)],len(q))
