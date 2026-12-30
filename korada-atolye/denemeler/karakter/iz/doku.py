# pieces of the old character's pictures looked for on the new sheets (same size, also mirrored). usage: doku.py <old sheet> <new sheet> <name>
import sys,numpy as np; from PIL import Image; from scipy.ndimage import gaussian_filter as gf; import scipy.fft as sf
S='/tmp/claude-0/s/501060920150/scratchpad/yk/iz/'; o=lambda p: np.asarray(Image.open(p).convert('RGB').resize((1024,1024),Image.LANCZOS)).astype(np.float32).mean(2)
def hp(a): h=a-gf(a,4); return np.clip(h,-3*h.std(),3*h.std())
A,B=o(sys.argv[1]),o(sys.argv[2]); a,b=hp(A),hp(B); F=sf.rfft2(b,workers=1); w=np.zeros_like(a); N=96; w[:N,:N]=1; e=sf.irfft2(sf.rfft2(b*b)*np.conj(sf.rfft2(w)),s=b.shape); e=np.maximum(e,(N*N)*.6**2); r=np.random.default_rng(5); hits=[]
def look(q):
    q0=(q-q.mean()).astype(np.float32); z=np.zeros_like(a); z[:N,:N]=q0; c=sf.irfft2(F*np.conj(sf.rfft2(z)),s=b.shape)/np.sqrt(e*(q0*q0).sum()); k=np.unravel_index(c.argmax(),c.shape); return float(c[k]),k
n=0
for _ in range(400):
    y,x=r.integers(0,1024-N,2); q=a[y:y+N,x:x+N]; 
    if q.std()<1.6 or n>=45: continue
    n+=1
    for m,qq in(('',q),('mirrored',q[:,::-1])): v,k=look(qq); hits.append((v,(int(y),int(x)),tuple(int(t) for t in k),m))
base=[look(r.permutation(a[y:y+N,x:x+N].ravel()).reshape(N,N))[0] for y,x in r.integers(0,1024-N,(4,2))]; y,x=np.unravel_index(0,(1,1)); self_=max(v for v,*_ in [ (float(((a[300:300+N,300:300+N]-a[300:300+N,300:300+N].mean())**2).sum()>0),0)])
hits.sort(reverse=True); print(sys.argv[3].ljust(26),'pieces',n,'| strongest hits',[round(h[0],2) for h in hits[:4]],'| pure chance',round(max(base),2)); v,p,k,m=hits[0]; c=lambda M,p: np.clip(M[p[0]:p[0]+N,p[1]:p[1]+N],0,255).astype(np.uint8); u=np.hstack([c(A,p) if not m else c(A,p)[:,::-1],c(B,(min(k[0],1024-N),min(k[1],1024-N)))]); Image.fromarray(u).resize((384,192)).save(S+f'd_{sys.argv[3]}.png')
