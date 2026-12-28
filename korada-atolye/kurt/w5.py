# step 5: skin weights on the full level 0 mesh: bone heat, then own rules for jaw and ears
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from w3 import *; S='/tmp/claude-0/s/501060920150/scratchpad/free/'; import w2, rig
from rig import names, par, J, tail_of
def full(P,F):   # half -> whole, shared middle line
    m=np.where(np.abs(P[:,0])<1e-7,np.arange(len(P)),-1); mp=np.full(len(P),-1); k=m>=0; mp[k]=np.arange(len(P))[k]; r=np.where(~k)[0]; mp[r]=len(P)+np.arange(len(r)); return np.concatenate([P,P[r]*[-1,1,1]]),np.concatenate([F,mp[F][:,::-1]]),mp
import numba as nb, heapq as hq
@nb.njit(cache=True)
def _geo(ins,src,h):   # way through the inside from the source cells

    nx,ny,nz=ins.shape; d=np.full(ins.shape,1e9); H=[(0.0,0,0,0)]; H.pop()
    for q in range(len(src)):
        i,j,k=src[q]; d[i,j,k]=0.; H.append((0.0,i,j,k))
    hq.heapify(H)
    while H:
        c,i,j,k=hq.heappop(H)
        if c>d[i,j,k]: continue
        for a in range(-1,2):
            for b in range(-1,2):
                for e in range(-1,2):
                    if a==0 and b==0 and e==0: continue
                    x=i+a; y=j+b; z=k+e
                    if x<0 or y<0 or z<0 or x>=nx or y>=ny or z>=nz or not ins[x,y,z]: continue
                    n=c+h*np.sqrt(a*a+b*b+e*e)
                    if n<d[x,y,z]: d[x,y,z]=n; hq.heappush(H,(n,x,y,z))
    return d
def heat(P,F):   # weights from the ways through the body to every bone (bones of one side reach the other side only through the trunk)
    from scipy import ndimage as ni; z=np.load(S+'work/half.npz'); D=z['D']; o=z['o']; h=float(z['h']); st=3; D=D[::st,::st,::st]; h*=st; ins=np.concatenate([D[:0:-1],D],0)<h*.35; o=np.array([-(D.shape[0]-1)*h,o[1],o[2]]); W=np.zeros((len(P),len(names))); ci=np.clip(np.round((P-o)/h).astype(int),0,np.array(ins.shape)-1); near=ni.distance_transform_edt(~ins,return_distances=False,return_indices=True); ci=near[:,ci[:,0],ci[:,1],ci[:,2]].T; ds=[]
    for i,n in enumerate(names):
        if n in('root','mouth','ear_l','ear_r'): ds.append(np.full(len(P),1e9)); continue
        a,b=J[i],tail_of(i); q=a+(b-a)*np.linspace(0,1,40)[:,None]; c=np.unique(np.clip(np.round((q-o)/h).astype(int),0,np.array(ins.shape)-1),axis=0); c=np.unique(near[:,c[:,0],c[:,1],c[:,2]].T,axis=0); d=_geo(ins,c,h); g=d[ci[:,0],ci[:,1],ci[:,2]]
        # straight distance is finer close to the bone
        t=np.clip(((P-a)@(b-a))/((b-a)@(b-a)),0,1); e=np.linalg.norm(P-(a+(b-a)*t[:,None]),axis=1); ds.append(np.where(g<1e8,np.maximum(e,g*.93-h*.5),1e9))
    ds=np.array(ds).T; m=ds.min(1,keepdims=True); k=np.exp(-((ds-m)/(.36*m+.004))**2); k[k<.02]=0; return k/k.sum(1,keepdims=True)
def rules(P,W):
    W=W.copy(); ix=names.index; z0=W.sum(1)<1e-3; print('without weight',int(z0.sum()))
    if z0.any():
        from scipy.spatial import cKDTree; t=cKDTree(P[~z0]); W[z0]=W[~z0][t.query(P[z0])[1]]
    W/=W.sum(1,keepdims=True); x,y,z=np.abs(P[:,0]),P[:,1],P[:,2]; hd=sm(.455,.515,z+(y-.80)*.35)*sm(.60,.66,y); W=W*(1-hd)[:,None]; W[:,ix('head')]+=hd
    # jaw: everything below the line of the mouth, fading out behind the corner
    H=[x,y,z]; ul=w2.pch(np.minimum(z,.70),w2.UPL)[...,0]; mid=np.where(z>.5815,ul-(z-.548)*np.tan(w2.JO)*.5-.0006,.7120-.0014); w=np.where(z>.5815,(y<mid).astype(float),1-sm(-.034,.022,y-mid)); w=w*sm(.520,.5815,z)*sm(.640,.668,y+np.maximum(0,z-.56)); k=w*W[:,ix('head')]; W[:,ix('mouth')]+=k; W[:,ix('head')]-=k
    for s,q in((1,'ear_l'),(-1,'ear_r')): e=sm(.876,.908,y)*sm(.030,.050,P[:,0]*s)*sm(.47,.50,z); k=e*W[:,ix('head')]; W[:,ix(q)]+=k; W[:,ix('head')]-=k
    return W/W.sum(1,keepdims=True)
def smooth(W,F,it=2,a=.5):
    E=np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]); E=np.concatenate([E,E[:,::-1]]); 
    for _ in range(it): A=np.zeros_like(W); np.add.at(A,E[:,0],W[E[:,1]]); c=np.bincount(E[:,0],minlength=len(W)); W=W*(1-a)+a*A/np.maximum(c,1)[:,None]
    return W
def closest(P,F,Q):   # nearest point of a surface: face and barycentric coordinates
    from mathutils.bvhtree import BVHTree; t=BVHTree.FromPolygons(P.tolist(),F.tolist()); fi=np.zeros(len(Q),int); B=np.zeros((len(Q),3))
    for i,q in enumerate(Q): l,n,k,d=t.find_nearest(q.tolist()); fi[i]=k; B[i]=bary(P[F[k]],np.array(l))
    return fi,B
def bary(T,p): a,b,c=T; v0=b-a; v1=c-a; v2=p-a; d00=v0@v0; d01=v0@v1; d11=v1@v1; d20=v2@v0; d21=v2@v1; q=d00*d11-d01*d01; v=(d11*d20-d01*d21)/q; w=(d00*d21-d01*d20)/q; return np.array([1-v-w,v,w])
if __name__=='__main__':
    reset(); z=np.load(S+'work/h0uv.npz'); P,F,mp=full(z['P'],z['F']); W=heat(P,F); W=smooth(W,F,1,.4); W=rules(P,W); 
    # the two sides alike
    sw=[names.index(n[:-2]+('_r' if n.endswith('_l') else '_l')) if n[-2:] in('_l','_r') else i for i,n in enumerate(names)]; n=len(z['P']); A=W[:n]; B=W[mp][:,sw]; A=(A+B)/2; W[:n]=A; W[mp]=np.where((mp==np.arange(n))[:,None],A,A[:,sw]); W/=W.sum(1,keepdims=True); np.savez(S+'work/w0.npz',P=P,F=F,W=W,mp=mp); print('ok',len(P),len(F),'most bones',int((W>.02).sum(1).max()))
    from ortho import *; C=np.random.RandomState(4).rand(len(names),3)*.9+.1; col=W@C; sheet([view(P,F,'left',(-.62,.72,0,.98),900,col),view(P,F,'front',(-.22,.22,0,.98),900,col)],S+'prev/w.jpg',2)
