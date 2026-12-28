# the travellers: old woman trader (a), smith (b), road guard (c). MakeHuman CC0 body, own clothes
from folkbase import *
Q=dict(a=(0,0),b=(512,0),c=(0,512))  # quadrants of the head and suit pictures
VESTA=(0,0,512,256); YAZ=(512,0,1024,256); VESTC=(0,256,512,512); HAIR0=(512,256,768,512); HAIR1=(768,256,1024,512); SKIRT=(0,512,256,768); APRON=(256,512,512,768); SCARFC=(512,512,768,768); LAPR=(768,512,1024,768)
SOCKA=(0,768,128,1024); SOCKC=(128,768,256,1024); FLEECE=(256,768,384,1024); TWEED=(384,768,512,1024); KBAND=(512,768,1024,816); SASHA=(512,816,1024,880); SASHB=(512,880,1024,944); FRINGE=(512,944,768,1024); STRAND=(768,944,896,1024); PLAIN=(896,944,1024,1024)
EARS=dict(b=(896,896,960,1024),c=(960,896,1024,1024)); BOOTA=(512,512,768,768); BOOTB=(768,512,1024,768); STRAP=(512,768,768,832); COINS=(768,768,1024,832); CARTR=(512,832,768,896); BRASS=(512,896,576,960); CUFF=(576,896,768,960)
EYE=(512,896,640,1024); FORE=(640,896,896,1024)
class Folk(Man):
    def __init__(s,k,targets,tall):
        super().__init__(targets); s.key=k; s.nm='gezgin_'+k; s.parts=[]; s.raw=s.skinpart(); b=s.raw; s.KS=tall/b.P[:,1].max(); s.eyes=split(s.fit('eyes','low-poly')); s.HC=s.j('head').copy(); hv=b.P[(b.P[:,1]>s.j('head')[1]+.03)]; s.HC=np.array([0,s.j('head')[1]+.075,(hv[:,2].min()+hv[:,2].max())/2]); s.ncz=(s.HC[2]+s.j('neck_01')[2])/2; e=np.array([q.P.mean(0) for q in s.eyes[:2]]); s.EY=e[:,1].mean(); s.EX=abs(e[:,0]).mean(); s.top=b.P[:,1].max(); print(s.nm,'height',s.top.round(3),'scale',round(s.KS,4),'eye',round(s.EY,3),'head',s.HC.round(3))
    def b(s,n): return s.names.index(n)
    def w1(s,**k): w=np.zeros(len(s.names)); [w.__setitem__(s.b(n),v) for n,v in k.items()]; return w/w.sum()
    def arm(s,W): return W[:,[s.b(n+'_'+d) for n in('upperarm','lowerarm','hand') for d in 'lr']].sum(1)
    def add(s,p,L,t,g=None,name=None): p.L=L; p.tri=t; p.guard=g; p.name=name or p.name; s.parts.append(p); return p
    def new(s,PFU,W,L,t,name=''): P,F,U=PFU; W=np.repeat(np.asarray(W)[None],len(P),0) if np.ndim(W)==1 else W; return s.add(Part(P,F,U,W,name=name),L,t)
    def head(s,cut,push=None,tri=(1500,700,170)):
        b=s.raw; y=b.P[:,1]; yn=s.j('neck_01')[1]; ok=(y>yn-.17)&(abs(b.P[:,0])<.135)&(s.arm(b.W)<.5); p=b.copy().keep([ok[f].all() for f in b.F]); sf=Surf(b,*s.eyes); p=clip(p,cut(p.P)); p.keep(visible(p,sf)); p=split(p)[0]; N=vnorm(p.P,p.F); s.headP=p.P.copy(); s.headN=N
        if push is not None: p.P=p.P+push(p.P,N)
        # new picture layout: the face gets most of the room
        y0,y1=p.P[:,1].min(),s.top; ch=s.EY-.115*s.top/1.7; fh=s.EY+.045; ya=np.array([y0-.01,yn-.012,ch,fh,y1+.004]); va=np.array([.99,.93,.80,.20,.015]); old=[u.copy() for u in p.U]; qx,qy=Q[s.key]; Un=[]
        def um(t): a=np.abs(t)/np.pi; h=np.where(a<.39,.76*a/.39,.76+(a-.39)*.24/.68); return .5+.5*np.sign(t)*h
        em=s.earmask() if s.key in EARS else None; em=None if em is None else np.array([em[np.argmin(((b.P-q)**2).sum(1))] if abs(q[0])>.05 else False for q in s.headP])
        for f in p.F:
            q=p.P[f]; th=np.arctan2(q[:,0],q[:,2]-s.ncz)
            if em is not None and em[f].all():
                r=EARS[s.key]; c=s.earc; Un.append(np.stack([(r[0]+32-(q[:,2]-c[2])*1550)/1024,1-(r[1]+64-(q[:,1]-c[1])*1550)/1024],1)); continue
            if th.max()-th.min()>np.pi: th=np.where(th<0,th+2*np.pi,th) if (th>0).sum()>=(th<0).sum() else np.where(th>0,th-2*np.pi,th)
            Un.append(np.stack([(qx+um(th)*512)/1024,1-(qy+np.interp(q[:,1],ya,va)*512)/1024],1))
        p.U=Un; s.bakes=[('head',p.copy(),old,vnorm(p.P,p.F))]
        fr=lambda P: np.clip(.18+.95*ss(.02,.075,P[:,2]-s.ncz)*ss(ch-.03,ch+.01,P[:,1])*(1-ss(fh-.005,fh+.03,P[:,1])),0,1)
        s.add(p,0,tri,fr,'head')
        c=[]
        for q in s.eyes[:2]:
            n=vnorm(q.P,q.F); m=q.P.mean(0); q=q.copy(); f0=int(np.argmax(q.P[:,2])); uc=np.concatenate([u for f,u in zip(q.F,q.U)]); pc=np.concatenate([q.P[f] for f in q.F]); i=np.argmax(pc[:,2]); c0=uc[pc[:,2]>pc[:,2].max()-.0012].mean(0); k=.5/.30; q.U=[np.clip((u-c0)*k+.5,.02,.98) for u in q.U]; q.keep([q.P[f].mean(0)[2]>m[2]-.001 for f in q.F]); q.U=[np.stack([(EYE[0]+u[:,0]*128)/1024,1-(EYE[1]+(1-u[:,1])*128)/1024],1) for u in q.U]; c.append(q); s.add(q,0,(46,18,6),None,'eye')
    def earmask(s):  # vertices of the two ears
        m=np.zeros(len(s.v))
        for d in 'lr':
            for l in gzip.open(D+'targets/ears/'+d+'-ear-trans-backward.target.gz','rt'):
                a=l.split()
                if len(a)==4 and a[0][0]!='#': m[int(a[0])]=np.linalg.norm([float(x) for x in a[1:]])
        k=m>.93*m.max(); ids=np.unique(np.concatenate([[i for i,_ in f] for f,g in zip(s.f,s.fg) if g=='body'])); e=k[ids]; q=s.raw.P[e]; q=q[q[:,0]>0]; s.earc=(q.min(0)+q.max(0))/2; print('ear',e.sum(),q.min(0).round(3),q.max(0).round(3)); return e
    def hands(s,fore=.045,tri=(210,96,26)):
        b=s.raw; row=dict(a=512,b=640,c=768)[s.key]
        for d in 'lr':
            w=s.j('hand_'+d); el=s.j('lowerarm_'+d); ax=nrm(w-el); mid=s.j('middle_01_'+d); fx=nrm(mid-w+nrm(s.j('middle_02_'+d)-mid)*.03); ac=s.j('index_01_'+d)-s.j('pinky_01_'+d); ac=nrm(ac-fx*(ac@fx)); nz=np.cross(fx,ac); nz=nz if nz@np.array([1 if d=='l' else -1,.6,0])>0 else -nz
            t=(b.P-w)@ax; near=(np.linalg.norm(b.P-w,axis=1)<.27)|((s.arm(b.W)>.8)&(t>-fore-.02)); sd=np.sign(b.P[:,0])==np.sign(w[0]); p=b.copy().keep([(near&sd&(t>-fore-.02))[f].all() for f in b.F]); p=split(clip(p,(p.P-w)@ax+fore))[0]; old=[u.copy() for u in p.U]; Un=[]; L=.215; el0=np.cross(ax,nz); el0=nrm(el0)
            for f in p.F:
                q=p.P[f]; n=np.cross(q[1]-q[0],q[2]-q[0]); m=((q.mean(0)-w)@ax)
                if fore>.1 and m<-.022:
                    r=q-w-((q-w)@ax)[:,None]*ax; a=np.arctan2(r@el0,r@nz)
                    if a.max()-a.min()>np.pi: a=np.where(a<0,a+2*np.pi,a)
                    Un.append(np.stack([(FORE[0]+4+248*np.clip(-((q-w)@ax)/fore,0,1))/1024,1-(FORE[1]+4+112*(np.clip((a+np.pi)/(2*np.pi),0,1.07)))/1024],1))
                else:
                    u=((q-w)@fx+.045)/(L+.045); v=.5-((q-w)@ac)/.125; bk=n@nz>0; Un.append(np.stack([(512+(0 if bk else 256)+4+248*np.clip(u,0,1))/1024,1-(row+2+124*np.clip(v,0,1))/1024],1))
            p.U=Un
            if d=='l': s.bakes.append(('hand',p.copy(),old,vnorm(p.P,p.F)))
            g=lambda P: np.clip(.45+.5*(((P-w)@ax)>.03),0,1)
            s.add(p,0,tri if fore<.1 else tuple(int(x*1.35) for x in tri),g,'hand_'+d)
    def suit(s):
        p=split(s.fit('clothes','male_casualsuit03')); s.sf0=Surf(s.raw,*p[:2]); qx,qy=Q[s.key]
        for q in p[:2]: q.U=[np.stack([(qx+u[:,0]*512)/1024,1-(qy+(1-u[:,1])*512)/1024],1) for u in q.U]
        return p[0],p[1]
    def torso(s,*ps): return Surf(*[p.copy().keep([(s.arm(p.W)[f]<.35).all() for f in p.F]) for p in ps])
    def vest(s,sh,off,gap,hem,neck,rect,arm=.40,it=8,puff=0):
        p=sh.copy(); A=adj(p.F,len(p.P)); a=smooth(s.arm(p.W)[:,None],p.F,3,.6,A=A)[:,0]; p.a=a; q=p.copy(); q.W=np.c_[p.W,a]; q=clip(q,arm-a); q=clip(q,q.P[:,1]-hem(q.P)); q=clip(q,np.where(q.P[:,2]>s.ncz,np.abs(q.P[:,0])-gap(q.P[:,1]),1.)); n=s.j('neck_01'); q=clip(q,neck(q.P)); q.W=q.W[:,:-1]; q=split(weld(q))[0]; q.keep(closing(q,visible(q,Surf(q),rays=16,far=.12))); q=split(q)[0]
        N=vnorm(q.P,q.F); N=smooth(N,q.F,6); N=nrm(N); bd=np.ones(len(q.P)); bd[np.unique(np.concatenate(loops(q.F)))]=.25; P=q.P+N*off; P=smooth(P,q.F,it,.5,bd); sf=Surf(sh)
        for i in range(len(P)):
            l,m,_,_=sf.near(P[i]); v=P[i]-l; dd=v@N[i]
            if dd<off*.8: P[i]+=N[i]*(off*.8-dd)
        if puff: P+=N*puff*ss(0,.12,P[:,1]-hem(P))[:,None]*0
        q.P=P; cz=s.ncz-.02; yt=q.P[:,1].max(); yb=q.P[:,1].min(); x0,y0,x1,y1=rect; v=lambda P: np.clip(((yt-P[:,1])*1.+.45*np.clip(np.abs(P[:,0])-.06,0,.1)*ss(yt-.12,yt-.02,P[:,1]))/(yt-yb),0,1)
        U=[]
        for f in q.F: c=q.P[f]; th=np.mod(np.arctan2(c[:,0],c[:,2]-cz),2*np.pi); th=np.where((th.max()-th.min()>np.pi)&(th<np.pi),th+2*np.pi,th); U.append(np.stack([(x0+3+(x1-x0-6)*np.clip(th/(2*np.pi),0,1))/1024,1-(y0+2+(y1-y0-4)*v(c))/1024],1))
        q.U=U; q.N=vnorm(q.P,q.F); return q
    def trim(s,q,w,h,rect,L,tl,step=.022,rep=.12,lift=0.,only=None,pick=None):  # border along the edges of a garment
        for l in [l for l in loops(q.F)[:3 if only is None else only] if pick is None or pick(q.P[l])]:
            cl=l[0]==l[-1]; l=l[:-1] if cl else l; 
            if len(l)<8: continue
            p=q.P[l]; n=q.N[l]; ln=np.linalg.norm(np.diff(p,axis=0),axis=1).sum(); m=max(8,int(ln/step)); P=resample(p,m,cl); 
            for _ in range(2): P=P*.5+(np.roll(P,1,0)+np.roll(P,-1,0))*.25 if cl else np.r_[P[:1],P[1:-1]*.5+(P[:-2]+P[2:])*.25,P[-1:]]
            from scipy.spatial import cKDTree
            N=nrm(smoothn(n[cKDTree(p).query(P)[1]],cl)); r=ribbon(P,N,w,h,rect,max(1,round(ln/rep)),cl,lift); W=q.W[np.array(l)][cKDTree(p).query(r[0])[1]]; s.new(r,W,L,tuple(int(x*ln/1.0) for x in tl),'trim')
    def ring(s,sf,y,n,off,cz=None,a0=-np.pi,a1=np.pi,closed=True):
        cz=s.ncz-.02 if cz is None else cz; o=[]
        for i in range(n+(0 if closed else 1)):
            a=a0+(a1-a0)*i/n; d=np.array([np.sin(a),0,np.cos(a)]); yy=y(a) if callable(y) else y; c=np.array([0,yy,cz]); h=sf.cast(c,d,.6); o.append(h+d*off if h is not None else [np.nan]*3)
        o=np.array(o)
        for k in range(3): b=np.isnan(o[:,k]); o[b,k]=np.interp(np.nonzero(b)[0],np.nonzero(~b)[0],o[~b,k]) if b.any() and not b.all() else o[b,k]
        return o
    def belt(s,sf,ys,offs,rect,L,t,rep=4,n=30,fold=.0025,name='sash'):  # cloth wound round the waist
        R=[s.ring(sf,y,n,o) for y,o in zip(ys,offs)]; R=[np.r_[r,r[:1]] for r in R]
        for j,r in enumerate(R):
            for _ in range(2): q=r[:-1]; q=q*.4+(np.roll(q,1,0)+np.roll(q,-1,0))*.3; r=np.r_[q,q[:1]]
            a=np.linspace(-np.pi,np.pi,n+1); r[:,1]+=fold*np.sin(a*3+j*1.7)+fold*.6*np.sin(a*7+j); R[j]=r
        n2=len(R)-1; G=grid(n,n2,lambda u,v: R[int(round(v*n2))][int(round(u*n))],rect,(rep,1)); G=outward(*G,lambda m: np.array([0,m[1],s.ncz-.02])); p=Part(*G,carry(sf_all(sf),sf.W,G[0]) if hasattr(sf,'W') else np.repeat(s.w1(pelvis=.4,spine_01=.6)[None],len(G[0]),0),name=name); return s.add(p,L,t)
    def leg(s,sf,d,y0,y1,off,rect,L,t,n=12,m=6,rep=1,bulge=0.,name='sock',tuck=True):  # sock or boot shaft round the lower leg
        a,b=s.j('calf_'+d),s.j('foot_'+d); W=[]
        def fn(u,v):
            y=y1+(y0-y1)*v; t=np.clip((a[1]-y)/(a[1]-b[1]),0,1.15); c=a+(b-a)*t; an=u*2*np.pi+np.pi; di=np.array([np.sin(an),0,np.cos(an)]); h=sf.cast(np.array([c[0],y,c[2]]),di,.16); r=np.linalg.norm(h-[c[0],y,c[2]]) if h is not None else .05; r=min(r,s.lr(sf,c,di,b)); of=off*(1-.75*ss(.62,1.,v)) if tuck else off; return np.array([c[0],y,c[2]])+di*(r+of+bulge*np.sin(np.pi*min(1,v*1.0)))
        G=grid(n,m,fn,rect,(rep,1)); P=G[0]; 
        for i in range(n+1): pass
        c=(a+b)/2; G=outward(P,G[1],G[2],lambda q: np.array([c[0],q[1],c[2]])); w=np.zeros((len(P),len(s.names))); k=ss(b[1]+.10,b[1]-.02,P[:,1]); w[:,s.b('foot_'+d)]=k*.85; w[:,s.b('calf_'+d)]=1-k*.85; return s.new(G,w,L,t,name)
    def lr(s,sf,c,di,b): h=sf.cast(np.array([b[0],b[1]+.045,b[2]]),di,.16); return (np.linalg.norm(h-[b[0],b[1]+.045,b[2]]) if h is not None else .05)*1.0 if c[1]<b[1]+.045 else .105
    def shoes(s,rect,tri=(190,84,22),sock=True):
        p=split(s.fit('clothes','shoes01')); x0,y0,x1,y1=rect
        for q in p[:2]+(p[2:4] if sock else []): q.U=[np.stack([(x0+u[:,0]*(x1-x0))/1024,1-(y0+(1-u[:,1])*(y1-y0))/1024],1) for u in q.U]; big=len(q.F)>300; q.keep(closing(q,visible(q,Surf(q),rays=14,far=.3),6)) if big else None; s.add(q,1,tri if big else (40,16,0),None,'shoe')
    def tube(s,pts,r,seg,rect,W,L,t,rep=1,name='tube',flat=None):
        p=np.array(pts,float); n=len(p); r=np.broadcast_to(np.asarray(r,float),(n,)); T=nrm(np.gradient(p,axis=0)); x=nrm(np.cross(T[0],(0,1,.2))); R=[]
        for i in range(n):
            x=nrm(x-T[i]*(x@T[i])); y=np.cross(T[i],x); a=np.arange(seg+1)/seg*2*np.pi; f=1 if flat is None else flat[i]; R.append(p[i]+(np.outer(np.cos(a),x)+np.outer(np.sin(a),y)*f)*r[i])
        G=grid(seg,n-1,lambda u,v: R[int(round(v*(n-1)))][int(round(u*seg))],rect,(1,rep)); pm=p; G=outward(*G,lambda m: pm[np.argmin(((pm-m)**2).sum(1))]); return s.new(G,W,L,t,name)
    def build(s):
        r={}; base=s.parts; names=s.names; NB=len(names); prev={}
        for k in range(3):
            obs=[]
            for i,p in enumerate(base):
                t=p.tri[k]
                if t<=0: continue
                q=thin(p,t,names,p.guard,False)
                if k and q.F and p.name in('bib','apron'): q.P=q.P+vnorm(q.P,q.F)*(.004,.014)[k-1]  # coarse levels: more room over the shirt
                q.F and obs.append(toobj(q,names))
            join(obs); o=bpy.context.view_layer.objects.active; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o; bpy.ops.object.shade_smooth_by_angle(angle=math.radians(84)); me=o.data; w=np.zeros((len(me.vertices),NB),np.float32); gi=[names.index(g.name) if g.name in names else -1 for g in o.vertex_groups]
            for v in me.vertices:
                for g in v.groups:
                    if gi[g.group]>=0: w[v.index,gi[g.group]]+=g.weight
            a=arrays_id(o); w=w[a['vid']]; top=np.argsort(-w,1)[:,:4]; ww=np.take_along_axis(w,top,1); ww/=np.maximum(ww.sum(1,keepdims=True),1e-6); q=np.round(ww*255).astype(int); q[:,0]+=255-q.sum(1); lay=np.zeros(len(a['pos']),np.uint8); lay[a['idx'].reshape(-1,3).ravel()]=np.repeat(a['mat'],3); I=a['idx'].reshape(-1,3); bv=BVHTree.FromPolygons([tuple(p) for p in a['pos'].astype(float)],[tuple(map(int,f)) for f in I]); col=np.zeros((len(lay),4),np.uint8); oc=occl(a['pos'].astype(float),a['nrm'].astype(float),[bv],rays=(34,22,16)[k],far=.25); arms=s.arm(w); col[:,0]=np.round(np.clip(oc*1.02-.06,0,.80)*(1-.35*np.clip(arms,0,1))*255)
            r.update({f'pos{k}':a['pos']*s.KS,f'nrm{k}':a['nrm'],f'uv{k}':a['uv'],f'idx{k}':a['idx'],f'lay{k}':lay,f'ji{k}':top.astype(np.uint8),f'jw{k}':q.astype(np.uint8),f'col{k}':col}); bpy.data.objects.remove(o)
        np.savez_compressed(OUT+s.nm+'.npz',**r,names=np.array(names),par=np.array(s.par),J=s.J*s.KS,T=s.T*s.KS); print(s.nm,[len(r[f'idx{k}'])//3 for k in range(3)],[len(r[f'pos{k}']) for k in range(3)],'head joint',(s.j('head')*s.KS).round(3),'top',round(s.top*s.KS,3))
        import pickle; pickle.dump(dict(key=s.key,bakes=[(n,p.P,p.F,p.U,old,N) for n,p,old,N in s.bakes],EY=s.EY,EX=s.EX,MY=s.MY,CY=s.CY,NB=s.NB,HC=s.HC,ncz=s.ncz,top=s.top,brow=[(q.P,q.F,q.U) for q in split(s.fit('eyebrows','eyebrow009'))],lash=[(q.P,q.F,q.U) for q in split(s.fit('eyelashes','eyelashes01'))]),open(OUT+s.nm+'_bake.pkl','wb'))
def smoothn(n,cl,it=3):
    for _ in range(it): n=n*.5+(np.roll(n,1,0)+np.roll(n,-1,0))*.25 if cl else np.r_[n[:1],n[1:-1]*.5+(n[:-2]+n[2:])*.25,n[-1:]]
    return n
def sf_all(sf): return sf
def withw(sf,*ps): sf.W=np.concatenate([p.W for p in ps]); return sf
EX='expression/units/caucasian/'
if __name__=='__main__':
    import folk_people as fp, time
    for k in (sys.argv[1] if len(sys.argv)>1 else 'abc'): t=time.time(); reset(); getattr(fp,'man_'+k)().build(); print(k,round(time.time()-t,1),'s')
