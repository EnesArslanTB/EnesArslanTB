# the castaway's closed body (only her measures, never shown): what the outfits are cut to
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin_kumas import *
d=np.load(S+'yk/out/hero.npz',allow_pickle=True); NM=[str(x) for x in d['names']]; s=kadin(); b=split(weld(s.skinpart()))[0]; T=tris(b.F).astype(np.int64); W=np.zeros((len(b.P),len(NM))); 
for i,n in enumerate(s.names): W[:,NM.index(n)]=b.W[:,i]
W/=np.maximum(W.sum(1,keepdims=True),1e-9); g=lambda *q: W[:,[i for i,x in enumerate(NM) if x.startswith(q)]].sum(1); R=np.array([2,8,16,32,64,4],np.uint8)[np.argmax(np.stack([g('head','neck'),g('upperarm','lowerarm'),g('hand','index','middle','ring','pinky','thumb'),g('thigh','calf'),g('foot','ball'),g('spine','clavicle','pelvis','Root')],1),1)]
np.savez_compressed(S+'out/char/govde.npz',P=b.P,T=T,W=W.astype(np.float32),R=R); print('closed body',len(b.P),len(T),b.P.min(0).round(3),b.P.max(0).round(3))
