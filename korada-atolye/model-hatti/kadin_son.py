# the finished castaway: three levels of detail, folds baked into the relief pictures, arrays for the packer
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin_kumasboya import *
RS=[(FACE,FACER),(NECK,FACER),(SCALP,FACER),(EYE,FACER),(HAND,HANDS),(ARM,ARMS),(SHIN,LEGS)]
def rect_region(u):  # region of a skin vertex by the place in the picture
    x,y=u[0]*1024,(1-u[1])*1024
    for (x0,y0,x1,y1),g in RS:
        if x0-3<=x<=x1+3 and y0-3<=y<=y1+3: return g
    return FACER
def cnorm(P,F,ang=50.):  # corner normals; edges sharper than ang stay sharp
    ca=math.cos(math.radians(ang)); n=np.zeros((len(F),3))
    for i,f in enumerate(F): q=P[f]; n[i]=sum(np.cross(q[k]-q[0],q[k+1]-q[0]) for k in range(1,len(f)-1))
    ar=np.maximum(np.linalg.norm(n,axis=1),1e-14); un=n/ar[:,None]; at=[[] for _ in range(len(P))]; [at[v].append(i) for i,f in enumerate(F) for v in f]; at=[np.array(a) for a in at]; r=[]
    for i,f in enumerate(F):
        c=[]
        for v in f: a=at[v]; m=un[a]@un[i]>ca; w=n[a[m]].sum(0); c.append(w/max(np.linalg.norm(w),1e-14))
        r.append(np.array(c))
    return r
def given(p,N): p.C=[N[f] for f in p.F]; return p
def fnorm(p): return [nrm(np.cross(p.P[f[1]]-p.P[f[0]],p.P[f[2]]-p.P[f[0]])) for f in p.F]
def carried(p,sf,N):  # normals of the fine surface under a light one
    n=nrm(carry(sf,N,p.P)); p.C=[]
    for f,g in zip(p.F,fnorm(p)): c=n[f].copy(); bad=(c@g)<.15; c[bad]=g; p.C.append(c)
    return p
def cat(ps):  # several pieces as one mesh, seams still open
    q=ps[0]
    for p in ps[1:]: q=merge(q,p)
    q.L=ps[0].L; q.rg=ps[0].rg; return q
def level0(s,G,hair):
    n=s.names; b=weld(s.skinpart()); bs=Surf(b); bN=vnorm(b.P,b.F); out=[]; bakes=[]
    for name,ps,t in(('pantolon',G['kumaş'][:4],8600),('ust',G['kumaş'][4:],3000)):
        d=weld(cat(ps),1e-5); d.name=name; N=vnorm(d.P,d.F); q=weld(thin(d,t,n),1e-5); q.name=name; q.rg=ps[0].rg; q.L=1; sf=Surf(d); carried(q,sf,N); out.append(q); bakes.append((given(d,N),q)); print(f'  {name}: {d.nt()} -> {q.nt()}')
    sk={}; [sk.setdefault(p.name,p) for p in G['deri']]
    hd=weld(cat([sk['yüz'],sk['saç dibi'],sk['boyun']]),1e-5); hd.name='baş'; carried(hd,bs,bN); out.append(hd)
    ar=weld(cat([sk['kol'],sk['el']]),1e-5); ar.name='kol'; aN=nrm(carry(bs,bN,ar.P)); gd=lambda c: np.where(c[:,0]<.66,.75,.15); E=np.array(JT['lowerarm']); a1=nrm(E-np.array(JT['upperarm'])); a2=nrm(np.array(JT['hand'])-E); al=lambda P: np.where((P-E)@(a1+a2)<0,(P-E)@a1,(P-E)@a2); q=ar.copy().keep([not(np.abs(al(ar.P[f]))<.050).all() for f in ar.F]); q.name='kol'; given(q,nrm(carry(bs,bN,q.P))); out.append(q); m=mirror(q,n); m.C=[(c*[-1,1,1])[::-1] for c in q.C]; m.name='kol_r'; out.append(m); print('  arm and hand:',ar.nt(),'->',q.nt())
    sh=weld(sk['baldır'],1e-5); carried(sh,bs,bN); out.append(sh); m=mirror(sh,n); m.C=[(c*[-1,1,1])[::-1] for c in sh.C]; out.append(m)
    for p in G['göz']:
        if p.name=='göz': given(p,vnorm(p.P,p.F)); out.append(p)
        else: c=[q for q in G['göz'] if q.name=='göz']; cc=np.array([q.c for q in c]); given(p,nrm(p.P-cc[((p.P[:,None]-cc[None])**2).sum(2).argmin(1)]+[0,.002,.004])); out.append(p)
    for k in('takım','kulaklık','küçük','bot'):
        for p in G[k]: q=weld(p,1e-6); q.name=p.name; q.rg=p.rg; q.L=p.L; q.C=cnorm(q.P,q.F,80 if p.name in('çorap','balıkçı yaka','diz örgüsü','dirseklik') else 52); out.append(q)
    return out,bakes,bs
DROP1={'kirpik','vida','çekme halkası','fermuar kapağı','bot tokası','tel'}; DROP2=DROP1|{'mikrofon','mikrofon kolu','mandal','yastik','kol oyuğu','bot kayışı','bilek bandı'}
def light(parts,t,n,drop,guard=None):  # all pieces together, thinned by what is seen the least
    use=[p for p in parts if p.name not in drop]; P=np.concatenate([p.P for p in use]); W=np.concatenate([p.W for p in use]); F=[];U=[];M=[];L=[];k=0
    for i,p in enumerate(use): F+=[[a+k for a in f] for f in p.F]; U+=p.U; M+=[(i+.5)/256]*len(p.F); L+=[p.L]*len(p.F); k+=len(p.P)
    q=Part(P,F,U,W,name='hepsi'); o=toobj(q,n); me=o.data; me.polygons.foreach_set('material_index',np.array(L,np.int32)); u2=me.uv_layers.new(name='meta'); lens=np.array([len(f) for f in F]); m=np.repeat(np.array(M),lens); u2.data.foreach_set('uv',np.stack([m,m],1).astype(np.float32).ravel()); me.uv_layers.active=me.uv_layers['uv']; md=o.modifiers.new('d','DECIMATE'); md.ratio=t/ntris(o); md.use_collapse_triangulate=True
    if guard is not None: g=o.vertex_groups.new(name='guard'); k=guard(P); [g.add([i],float(np.clip(k[i],0,.98)),'REPLACE') for i in range(len(k))]; md.vertex_group='guard'; md.invert_vertex_group=True; md.vertex_group_factor=2e-4
    apply_mod(o,md); me=o.data; V=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',V); V=V.reshape(-1,3); V=np.stack([V[:,0],V[:,2],-V[:,1]],1).astype(float); Wn=np.zeros((len(V),len(n))); gi=[n.index(g.name) if g.name in n else -1 for g in o.vertex_groups]
    for v in me.vertices:
        for g in v.groups:
            if gi[g.group]>=0: Wn[v.index,gi[g.group]]+=g.weight
    Wn/=np.maximum(Wn.sum(1,keepdims=True),1e-9); a=me.uv_layers['uv'].data; b=me.uv_layers['meta'].data; fs=[[] for _ in use]
    for f in me.polygons: i=int(b[f.loop_start].uv[0]*256); fs[min(i,len(use)-1)].append(([int(v) for v in f.vertices],np.array([a[j].uv[:] for j in f.loop_indices])))
    out=[]
    for p,g in zip(use,fs):
        if not g: continue
        ix=np.unique([v for f,_ in g for v in f]); mp={v:i for i,v in enumerate(ix)}; r=Part(V[ix],[[mp[v] for v in f] for f,_ in g],[u for _,u in g],Wn[ix],name=p.name); r.L=p.L; r.rg=p.rg; out.append(r)
    bpy.data.objects.remove(o); return out
def arrays(parts,oc=None):  # one vertex per place, normal and picture point
    K={k:[] for k in('pos','nrm','uv','lay','W','rg','oc')}; idx=[]; n=0
    for j,p in enumerate(parts):
        T=[];C=[];U=[]
        for f,c,u in zip(p.F,p.C,p.U):
            for k in range(1,len(f)-1): T+=[f[0],f[k],f[k+1]]; C+=[c[0],c[k],c[k+1]]; U+=[u[0],u[k],u[k+1]]
        T=np.array(T); C=np.array(C); U=np.array(U); key=np.c_[T[:,None],np.round(C*60),np.round(U*8192)].astype(np.int64); _,fi,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); inv=inv.reshape(-1); rk=np.argsort(fi); nw=np.empty(len(fi),int); nw[rk]=np.arange(len(fi)); src=fi[rk]; m=len(src); K['pos'].append(p.P[T[src]]); K['nrm'].append(nrm(C[src])); K['uv'].append(U[src]); K['lay'].append(np.full(m,p.L)); K['W'].append(p.W[T[src]]); K['rg'].append(np.array([rect_region(u) for u in U[src]]) if p.name in('baş','kol','kol_r','baldır') else np.full(m,p.rg)); K['oc'].append(p.O_[T[src]] if hasattr(p,'O_') else np.zeros(m)); t=nw[inv].reshape(-1,3); a=np.linalg.norm(np.cross(K['pos'][-1][t[:,1]]-K['pos'][-1][t[:,0]],K['pos'][-1][t[:,2]]-K['pos'][-1][t[:,0]]),axis=1); idx.append(t[a>1e-11].ravel()+n); n+=m
    r={k:np.concatenate(v) for k,v in K.items()}; W=r.pop('W'); W=W/np.maximum(W.sum(1,keepdims=True),1e-9); top=np.argsort(-W,1)[:,:4]; w=np.take_along_axis(W,top,1); w/=w.sum(1,keepdims=True); q=np.round(w*255).astype(int); q[:,0]+=255-q.sum(1); r['ji']=top.astype(np.uint8); r['jw']=q.astype(np.uint8); r['idx']=np.concatenate(idx).astype(np.uint32); return r
def hairpart(s,lv):
    P,F,U,N,O=pickle.load(open(OUTP+f'sac{lv}.pkl','rb')); p=Part(np.asarray(P,float),[list(f) for f in F],[np.c_[np.asarray(q)[:,0],1-(1-np.asarray(q)[:,1])*HAIRV] for q in U],np.repeat(wt(s,head=1)[None],len(P),0),name='saç'); p.L=2; p.rg=HAIR; given(p,np.asarray(N,float)); p.O_=np.asarray(O,float); return p
def relief(l,bakes):  # folds of the fine cloth against the light one + painted relief
    z=np.load(OUTP+f'boya{l}.npz'); R=1024; sl=z['s'].astype(np.float32).reshape(R,2,R,2,2).mean((1,3)); rg=z['R'].astype(np.float32).reshape(R,2,R,2).mean((1,3)); me=z['M'].astype(np.float32).reshape(R,2,R,2).mean((1,3)); q=sl.copy(); cov=np.zeros((R,R),bool)
    for d,p in bakes:
        if p.L!=l: continue
        def ras(m,vals):
            uv=[];va=[]
            for f,u,v in zip(m.F,m.U,vals):
                for k in range(1,len(f)-1): uv.append(np.stack([u[0],u[k],u[k+1]])); va.append(np.stack([v[0],v[k],v[k+1]]))
            uv=np.array(uv); uv=np.stack([uv[...,0]*R,(1-uv[...,1])*R],-1); va=np.array(va); a=np.zeros((R,R,va.shape[2]),np.float32); c=np.zeros((R,R),np.uint8); raster((R,R),uv,va,a,c); return a,c>0
        def tb(f,u,c):
            e1,e2=p.P[f[1]]-p.P[f[0]],p.P[f[2]]-p.P[f[0]]; a,b=u[1]-u[0],u[2]-u[0]; dt=a[0]*b[1]-b[0]*a[1]; dt=dt if abs(dt)>1e-14 else 1e-14; T=nrm((b[1]*e1-a[1]*e2)/dt); B=nrm((-b[0]*e1+a[0]*e2)/dt); return np.concatenate([c,np.tile(T,(len(f),1)),np.tile(B,(len(f),1))],1)
        lo,c1=ras(p,[tb(f,u,c) for f,u,c in zip(p.F,p.U,p.C)]); hi,c2=ras(d,d.C); m=c1&c2; N=lo[m][:,:3]; N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-6); h=hi[m]; h/=np.maximum(np.linalg.norm(h,axis=1,keepdims=True),1e-6); k=np.maximum((h*N).sum(1),.25); x=np.stack([(h*lo[m][:,3:6]).sum(1)/k,(h*lo[m][:,6:9]).sum(1)/k],1); g=np.zeros((R,R,2),np.float32); g[m]=np.clip(x,-1.6,1.6); i=nd.distance_transform_edt(~m,return_distances=False,return_indices=True); near=nd.distance_transform_edt(~m)<7; g=np.where(near[...,None],g[i[0],i[1]],0); q+=g; print(f'  relief {p.name}: {m.sum()} points, mean turn {np.degrees(np.arctan(np.hypot(x[:,0],x[:,1]))).mean():.1f} deg')
    n=np.dstack([q,np.ones((R,R))]); n/=np.linalg.norm(n,axis=2,keepdims=True); return n[...,:2]*.5+.5,rg,me
def hairsheet():  # the sheet of layer 2: hair and lashes, and the round of every single lock in its normals
    sv=lambda a,f: Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8),'RGBA').save(OUTP+f); a=Image.open(YK+'boya2.png'); a.save(OUTP+'hero2_a.png'); z=np.load(OUTP+'sac_z.npy').astype(np.float32); k=int(H*HAIRV); z=np.asarray(Image.fromarray(z).resize((H,k),Image.BILINEAR)); Z=np.zeros((H,H),np.float32); Z[:k]=z; Z=Z.reshape(1024,2,1024,2).mean((1,3)); g=lambda q: np.pad((q[:,2:]-q[:,:-2])/2,((0,0),(1,1))); gx=np.clip(-(g(Z)*.8+g(nd.gaussian_filter1d(Z,2.6,axis=1))*1.3),-1.1,1.1); print('normals',np.degrees(np.arctan(np.abs(gx))).mean().round(1)); sv(np.dstack([.5+gx*.5/np.sqrt(1+gx*gx),np.full_like(Z,.5),np.full_like(Z,.46),np.ones_like(Z)]),'hero2_n.png')
def pictures(bakes):
    sv=lambda a,f: Image.fromarray((np.clip(a,0,1)*255+.5).astype(np.uint8),'RGBA').save(OUTP+f)
    for l in(0,1):
        c=np.asarray(Image.open(YK+f'boya{l}.png').convert('RGB')).astype(np.float32)/255; sv(np.dstack([c,np.ones(c.shape[:2])]),f'hero{l}_a.png'); n,r,m=relief(l,bakes); sv(np.dstack([n,r,1-.5*m]),f'hero{l}_n.png')
    hairsheet()
def under(ps,d,k):  # no skin through the elbow pads of the light ones
    for p in ps:
        if k<.048 and p.name in('askı','göğüs kayışı'): p.P=p.P+vnorm(p.P,p.F)*.0035
        if p.name not in('kol','kol_r'): continue
        sg=np.array([1 if p.P[:,0].mean()>0 else -1,1,1]); E=np.array(JT['lowerarm'])*sg; a1=nrm(E-np.array(JT['upperarm'])*sg); a2=nrm(np.array(JT['hand'])*sg-E); up=(p.P-E)@(a1+a2)<0; t=np.where(up,(p.P-E)@a1,(p.P-E)@a2); ax=E+np.where(up[:,None],a1,a2)*t[:,None]; v=p.P-ax; r=np.linalg.norm(v,axis=1,keepdims=True); m=1-ss(.060,.074,np.abs(t)); p.P=ax+v*(1-d*m[:,None]/r); keep=[not(np.abs(t[f])<k).all() for f in p.F]; p.F=[f for f,b in zip(p.F,keep) if b]; p.U=[u for u,b in zip(p.U,keep) if b]
def main():
    t=time.time(); s=kadin(); G=pickle.load(open(OUTP+'parca.pkl','rb')); n=s.names; r={}
    p0,bakes,bs=level0(s,G,None); print('level 0',round(time.time()-t,1),sum(p.nt() for p in p0)); pictures(bakes); print('pictures',round(time.time()-t,1))
    gd=lambda P: np.maximum(.88*ss(1.580,1.600,P[:,1])*ss(.0,.03,P[:,2])*(np.abs(P[:,0])<.056),.55*(P[:,1]>1.522)*(P[:,1]<1.60)*(np.abs(P[:,0])<.09))
    L=[p0,light(p0,7300,n,DROP1,gd),light(p0,2150,n,DROP2,gd)]; [under(q,d,k) for q,d,k in((L[1],.0030,.050),(L[2],.0050,.046))]; print('light ones',[sum(p.nt() for p in q) for q in L],round(time.time()-t,1))
    fine={p.name+str(p.P[:,0].mean()>0):p for p in p0}
    for q in L[1:]:
        for p in q:
            f=fine.get(p.name+str(p.P[:,0].mean()>0))
            if f is not None and p.name in('pantolon','ust','baş','kol','kol_r','baldır','bot'): carried(p,Surf(f),nrm(np.stack([np.sum([c[list(fc).index(i)] for fc,c in ((f.F[k],f.C[k]) for k in ks)],0) for i,ks in enumerate(_at(f))])))
            else: p.C=cnorm(p.P,p.F,62)
    for k in range(3):
        h=hairpart(s,k); ps=L[k]+[h]; bv=[Surf(*[p for p in L[1] if p.name not in('tel','vida')],hairpart(s,1)).bv] if k==0 else bv
        a=arrays(ps); 
        if k<2: ix=np.nonzero(a['lay']<2)[0]; o=occl(a['pos'][ix],a['nrm'][ix],bv,rays=18 if k==0 else 22,far=.22); a['oc'][ix]=np.clip(o*1.05-.04,0,.85); kt=(cKDTree(a['pos'][ix]),a['oc'][ix]) if k==0 else kt
        else: ix=np.nonzero(a['lay']<2)[0]; a['oc'][ix]=kt[1][kt[0].query(a['pos'][ix])[1]]
        m_=(a['rg']==ARMS)&(np.abs(a['pos'][:,0])<.24); a['oc'][m_]=np.minimum(a['oc'][m_],.35)  # the skin in the armhole: seen when the arm hangs down
        r.update({q+str(k):v for q,v in a.items()}); print('level',k,'triangles',len(a['idx'])//3,'points',len(a['pos']),'dark',a['oc'].mean().round(3),round(time.time()-t,1))
    o=[n.index(q) for q in ORDER]; back=np.empty(len(n),int); back[o]=np.arange(len(n)); [r.__setitem__(f'ji{k}',back[r[f'ji{k}']].astype(np.uint8)) for k in range(3)]; par=[-1 if s.par[i]<0 else int(back[s.par[i]]) for i in o]; assert all(p<i for i,p in enumerate(par)) and len(set(o))==len(n)
    np.savez_compressed(OUTP+'hero.npz',**r,names=np.array(ORDER),par=np.array(par),J=s.J[o],T=s.T[o]); print('low',r['pos0'].min(0).round(3),'high',r['pos0'].max(0).round(3))
ORDER=['Root','pelvis','spine_01','spine_02','spine_03','neck_01','head']+[q for d in 'lr' for q in ['clavicle_'+d,'upperarm_'+d,'lowerarm_'+d,'hand_'+d]+[f'{f}_0{k}_{d}' for f in('thumb','index','middle','ring','pinky') for k in(1,2,3)]]+[q+d for d in 'lr' for q in('thigh_','calf_','foot_','ball_')]  # the order the game has always used
def _at(f):
    a=[[] for _ in range(len(f.P))]; [a[v].append(k) for k,g in enumerate(f.F) for v in g]; return a
if __name__=='__main__': main()
