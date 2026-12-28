# every tile of the new sheets against the same tile of the old ones: mean colour, colour error, normal error, roughness and metal error
import sys, json, numpy as np
from PIL import Image
S='/tmp/claude-0/s/501060920150/scratchpad/'; new=S+sys.argv[1]+'/tex/'; L0=json.load(open(S+'new/layers0.json')); L=json.load(open(S+'new/layers.json'))
cache={}
def im(p):
    if p not in cache: cache[p]=np.asarray(Image.open(p).convert('RGBA') if '_a' in p else Image.open(p)).astype(np.float32)
    return cache[p]
def rgb(p): 
    a=im(p); return a if a.ndim==3 else np.stack([a]*3,-1)
def box(i,t,per): return (i//per)*t,(i%per)*t
def tileA(p,i,t): y,x=box(i,t,2048//t); return im(p)[y:y+t,x:x+t]
def planes(p,i,t):
    a=im(p); a=a if a.ndim==2 else a[...,0]; W=2048; H=a.shape[0]*2//3; y,x=box(i,t,W//t); h=t//2
    n=np.stack([a[y:y+t,x:x+t],a[y:y+t,W+x:W+x+t]],-1); y2,x2=y//2,x//2; r=a[H+y2:H+y2+h,x2:x2+h]; m=a[H+y2:H+y2+h,W//2+x2:W//2+x2+h]; return n,r,m
def cmp(name,oa,on,oi,na,nn,ni,t,met=True):
    A=tileA(oa,oi,t); B=tileA(na,ni,t); N=rgb(on); y,x=box(oi,t,2048//t); N=N[y:y+t,x:x+t]; n,r,m=planes(nn,ni,t)
    ps=lambda e: 10*np.log10(65025/max(1e-6,(e**2).mean())); mu=lambda q: q.reshape(-1,q.shape[-1]).mean(0)
    da=mu(B[...,:3])-mu(A[...,:3]); half=lambda q: q.reshape(t//2,2,t//2,2).mean((1,3)); er=half(N[...,2])-r
    met0=(255-half(N[...,3]))*2 if met else None
    return dict(name=name,mean=[round(float(v),1) for v in da],col=round(float(ps(B[...,:3]-A[...,:3])),1),nrm=round(float(ps(n-N[...,:2])),1),rough=round(float(np.abs(er).mean()),1),roughbias=round(float(er.mean()),1),metal=round(float(np.abs(met0-m).mean()),1) if met else None)
R=[]
for j,nm in enumerate(L):
    i=L0.index(nm); R.append(cmp('p '+nm,S+f'old/tex/p_a{i//16}.webp',S+f'old/tex/p_n{i//16}.webp',i%16,new+f'p_a{j//16}.webp',new+f'p_n{j//16}.webp',j%16,512))
for r in sorted(R,key=lambda r:-max(map(abs,r['mean'])))[:14]: print(r)
print('worst colour',[(r['name'],r['col']) for r in sorted(R,key=lambda r:r['col'])[:12]]); print('worst normal',[(r['name'],r['nrm']) for r in sorted(R,key=lambda r:r['nrm'])[:12]]); print('worst rough',[(r['name'],r['rough'],r['roughbias']) for r in sorted(R,key=lambda r:-r['rough'])[:12]]); print('worst metal',[(r['name'],r['metal']) for r in sorted(R,key=lambda r:-r['metal'])[:12]])
