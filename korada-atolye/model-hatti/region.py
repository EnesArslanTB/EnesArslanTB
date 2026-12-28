# region bit of every hero vertex on all three levels of detail
from wbase import *
from scipy.spatial import cKDTree
r={'r0':RG}; T=cKDTree(P0)
for l in(1,2):
    q=d[f'pos{l}']; lay=d[f'lay{l}']; o=np.zeros(len(q),np.uint8)
    for L in range(3):
        m=lay==L; s=np.nonzero(L0==L)[0]
        if m.any(): o[m]=RG[s[cKDTree(P0[s]).query(q[m])[1]]]
    r[f'r{l}']=o
np.savez(OUT+'region.npz',**r); print({k:np.unique(v,return_counts=True) for k,v in r.items()})
