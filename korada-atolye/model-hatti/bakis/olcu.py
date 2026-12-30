import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin import *
d=np.load('/tmp/claude-0/s/501060920150/scratchpad/out/char/hero.npz',allow_pickle=True); e=np.load('/tmp/claude-0/s/501060920150/scratchpad/out/char/eski/hero.npz',allow_pickle=True); print([k for k in d.keys()][:40]); print([k for k in e.keys()][:40])
P=d['pos0']; L=d['lay0']; R=d['rg0']; f=(R==2)&(L==0); print('face pts',f.sum())
for y in np.arange(1.56,1.83,.015):
    m=f&(np.abs(P[:,1]-y)<.006); h=(R==1)&(np.abs(P[:,1]-y)<.006)
    s='%.3f'%y
    if m.any(): s+='  skin x %.3f..%.3f z %.3f..%.3f'%(P[m,0].min(),P[m,0].max(),P[m,2].min(),P[m,2].max())
    if h.any(): s+='  | hair x %.3f..%.3f z %.3f..%.3f'%(P[h,0].min(),P[h,0].max(),P[h,2].min(),P[h,2].max())
    print(s)
