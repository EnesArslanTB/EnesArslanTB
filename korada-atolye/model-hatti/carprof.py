import numpy as np
O='/tmp/claude-0/s/501060920150/scratchpad/out/cars/'
for n in ('kamyon','pikap','asker','ambulans','burnt','rusty','old','wreck'):
    d=np.load(O+n+'.npz'); p=d['pos1']; i=d['idx1'].reshape(-1,3); a,b,c=p[i[:,0]],p[i[:,1]],p[i[:,2]]; ar=np.linalg.norm(np.cross(b-a,c-a),axis=1); R=np.random.default_rng(1); t=R.choice(len(i),400000,p=ar/ar.sum()); u=R.random((400000,2)); m=u.sum(1)>1; u[m]=1-u[m]; q=a[t]+(b-a)[t]*u[:,:1]+(c-a)[t]*u[:,1:]
    lo,hi=p.min(0),p.max(0); print(n,lo.round(2),hi.round(2)); zz=np.arange(lo[2],hi[2],.25); w=hi[0]
    rows={'orta':(0,.25),'yan':(.45*w,.7*w),'kenar':(.82*w,1.01*w)}
    print('  z     '+' '.join(f'{z+.12:5.2f}' for z in zz))
    for k,(x0,x1) in rows.items(): print('  '+k.ljust(6)+' '.join('%5.2f'%(q[(np.abs(q[:,0])>=x0)&(np.abs(q[:,0])<=x1)&(q[:,2]>=z)&(q[:,2]<z+.25),1].max(initial=0)) for z in zz))
