# short comparison: poke per kind of movement. pelkars.py <garment.npz> ...
import sys; from pelerin import *; import collections
CS=[Cape(f) for f in sys.argv[1:]]; idle=D['out']['idle bos'][0]; cov=cover(CS[0],idle); T=collections.OrderedDict()
for n,rows in D['out'].items():
    for i in range(0,len(rows),2 if len(rows)>3 else 1):
        q=[]
        for c in CS: o=poke(c,rows[i],cov); q+=[((o>.004)&((BR&8)!=0)).sum(),((o>.004)&((BR&8)==0)).sum(),((o>.004)&(BP[:,2]<0)&((BR&8)==0)).sum()]
        c=n.split()[0]; c='crouch' if c.startswith('crouch') else 'side/back' if c.startswith(('strafe','walk-b')) else c; T.setdefault(c,[]).append(q)
A=np.zeros(3*len(CS)); print(' '*12+' | '.join(f'{f.split("/")[-1][-18:]:>22s}' for f in sys.argv[1:])); print(' '*12+' | '.join(['   arm   body  of: back']*len(CS)))
for c,v in T.items(): v=np.mean(v,0); A+=v; print(f'{c:12s}'+' | '.join(f'{v[3*k]:6.0f} {v[3*k+1]:6.0f} {v[3*k+2]:9.0f}' for k in range(len(CS))))
print('mean        '+' | '.join(f'{A[3*k]/len(T):6.0f} {A[3*k+1]/len(T):6.0f} {A[3*k+2]/len(T):9.0f}' for k in range(len(CS))))
