import numpy as np,sys
O='/tmp/claude-0/s/501060920150/scratchpad/out/cars/'
for n in sys.argv[1:]:
    d=np.load(O+n+'.npz'); m=np.load(O+n+'_maps.npz'); c=m['col']; H=c.shape[0]
    print(n,d['pos0'].min(0).round(2),d['pos0'].max(0).round(2),d.files)
    p=d['pos0'];u=d['uv0'];i=d['idx0'].reshape(-1,3); uc=u[i].mean(1); x=np.clip((uc[:,0]*H).astype(int),0,H-1); y=np.clip(((1-uc[:,1])*H).astype(int),0,H-1); lum=c[y,x].mean(1)
    e1=p[i[:,1]]-p[i[:,0]]; e2=p[i[:,2]]-p[i[:,0]]; nn=np.cross(e1,e2); ar=np.linalg.norm(nn,axis=1)/2; nn/=np.maximum(np.linalg.norm(nn,axis=1,keepdims=True),1e-9); k=lum<.02; print(' area',ar.sum().round(1),'black',ar[k].sum().round(2))
    q=np.where(k&(ar>.02))[0]; q=q[np.argsort(-ar[q])][:14]
    for t in q: print('   ',ar[t].round(2),p[i[t]].mean(0).round(2),nn[t].round(2),d['nrm0'][i[t]].mean(0).round(2))
