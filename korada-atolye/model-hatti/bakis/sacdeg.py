# only the hair of the finished castaway exchanged (quick way while working on it): hero.npz, the sheet of layer 2, the pack -> yk/oyun
import sys,subprocess,time; t0=time.time(); sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin_son import *; from kadin_boya import lashes
import kadin_son
S='/tmp/claude-0/s/501060920150/scratchpad/'; H=2048; s=kadin(); n=s.names; o=[n.index(q) for q in ORDER]; back=np.empty(len(n),int); back[o]=np.arange(len(n)); d=dict(np.load(S+'out/char/hero.npz'))
for k in range(3):
    a=arrays([hairpart(s,k)]); m=~((d[f'rg{k}']==HAIR)&(d[f'lay{k}']==2)); nw=np.cumsum(m)-1; i=d[f'idx{k}'].reshape(-1,3); i=nw[i[m[i].all(1)]]; base=m.sum()
    for q in('pos','nrm','uv','lay','rg','oc','jw'): d[q+str(k)]=np.concatenate([d[q+str(k)][m],np.asarray(a[q]).astype(d[q+str(k)].dtype)])
    d[f'ji{k}']=np.concatenate([d[f'ji{k}'][m],back[a['ji']].astype(np.uint8)]); d[f'idx{k}']=np.concatenate([i.reshape(-1),np.asarray(a['idx']).reshape(-1)+base]).astype(d[f'idx{k}'].dtype); print('level',k,'points',len(d[f'pos{k}']),'hair',len(a['pos']))
np.savez_compressed(S+'out/char/hero.npz',**d); np.savez_compressed(OUTP+'hero.npz',**d); lashes(); hairsheet(); [__import__('shutil').copy(OUTP+f'hero2_{c}.png',S+f'out/char/hero2_{c}.png') for c in 'an']; print('swapped',round(time.time()-t0,1))
