# small reader for ASCII FBX 6.1 (Blender 2.6 exporter): meshes, skins, baked takes
import re, numpy as np
TOK=re.compile(r';[^\n]*|"[^"]*"|[{}]|[A-Za-z_]\w*:|[-+]?\d[\d.eE+-]*|[A-Za-z]\w*')
class N:
    __slots__=('k','v','c')
    def __init__(s,k): s.k=k; s.v=[]; s.c=[]
    def all(s,k): return [x for x in s.c if x.k==k]
    def one(s,k): return next((x for x in s.c if x.k==k),None)
def parse(p):
    root=N(''); st=[root]; cur=None
    for t in TOK.findall(open(p,errors='replace').read()):
        c=t[0]
        if c==';': continue
        if c=='{': st.append(cur if cur is not None else st[-1])
        elif c=='}': st.pop(); cur=None
        elif t[-1]==':' and c!='"': cur=N(t[:-1]); st[-1].c.append(cur)
        elif c=='"': cur.v.append(t[1:-1])
        else:
            try: cur.v.append(float(t))
            except ValueError: cur.v.append(t)
    return root
def eul(r):  # FBX XYZ order degrees -> matrix
    x,y,z=np.radians(r); cx,sx,cy,sy,cz,sz=np.cos(x),np.sin(x),np.cos(y),np.sin(y),np.cos(z),np.sin(z)
    return np.array([[cz,-sz,0],[sz,cz,0],[0,0,1.]])@np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[1,0,0],[0,cx,-sx],[0,sx,cx.item() if hasattr(cx,'item') else cx]])
def trs(t,r,s): m=np.eye(4); m[:3,:3]=eul(r)*np.array(s); m[:3,3]=t; return m
class Fbx:
    def __init__(s,p):
        s.r=parse(p); ob=s.r.one('Objects'); s.models={}; s.geo={}
        for m in ob.all('Model'):
            n=m.v[0].split('::')[1]; pr={q.v[0]:q.v[3:] for q in m.one('Properties60').all('Property')} if m.one('Properties60') else {}; s.models[n]=dict(kind=m.v[1] if len(m.v)>1 else '',T=pr.get('Lcl Translation',[0,0,0]),R=pr.get('Lcl Rotation',[0,0,0]),S=pr.get('Lcl Scaling',[1,1,1]),node=m)
        s.par={}; s.con=[c.v[1:3] for c in s.r.one('Connections').all('Connect')]
        for a,b in s.con:
            if a.startswith('Model::') and b.startswith('Model::'): s.par[a[7:]]=b[7:]
        s.mats={}
        for a,b in s.con:
            if a.startswith('Material::') and b.startswith('Model::'): s.mats.setdefault(b[7:],[]).append(a[10:])
        s.clus={}
        for d in ob.all('Deformer'):
            if d.v[1]=='Cluster':
                n=d.v[0].split('Cluster ',1)[1]; mesh,bone=n.split(' ',1); ix=d.one('Indexes'); g=lambda k: np.array(d.one(k).v).reshape(4,4).T; s.clus.setdefault(mesh,{})[bone]=(np.array(ix.v if ix else [],int),np.array(d.one('Weights').v if ix else []),g('Transform'),g('TransformLink'))
        s.takes={}
        tk=s.r.one('Takes')
        for t in tk.all('Take'):
            ch={}
            for m in t.all('Model'):
                tr=m.one('Channel'); q={}
                if tr is None: continue
                for a in tr.all('Channel'):
                    for b in a.all('Channel'):
                        k=b.one('Key'); d=b.one('Default')
                        if k is None: q[a.v[0]+b.v[0]]=(np.array([0.]),np.array([d.v[0] if d else 0.])); continue
                        T=[];V=[]; i=0
                        while i<len(k.v)-1:
                            if isinstance(k.v[i],float) and isinstance(k.v[i+1],float) and i+2<len(k.v) and isinstance(k.v[i+2],str): T.append(k.v[i]); V.append(k.v[i+1]); i+=3
                            else: i+=1
                        q[a.v[0]+b.v[0]]=(np.array(T)/46186158000.,np.array(V))
                ch[m.v[0].split('::')[1]]=q
            s.takes[t.v[0]]=ch
    def pose(s,take=None,t=0):
        L={}
        for n,m in s.models.items():
            T,R,S_=list(m['T']),list(m['R']),list(m['S'])
            if take and n in s.takes[take]:
                q=s.takes[take][n]
                for i,a in enumerate('XYZ'):
                    for k,arr in(('T',T),('R',R),('S',S_)):
                        if k+a in q: arr[i]=float(np.interp(t,*q[k+a]))
            L[n]=trs(T,R,S_)
        G={}
        def g(n):
            if n not in G: p=s.par.get(n); G[n]=(g(p) if p in s.models else np.eye(4))@L[n]
            return G[n]
        for n in s.models: g(n)
        return G
    def mesh(s,n):
        m=s.models[n]['node']; P=np.array(m.one('Vertices').v).reshape(-1,3); F=[];c=[]
        for i in m.one('PolygonVertexIndex').v:
            i=int(i)
            if i<0: c.append(-i-1); F.append(c); c=[]
            else: c.append(i)
        u=m.one('LayerElementUV'); uv=np.array(u.one('UV').v).reshape(-1,2); ui=np.array(u.one('UVIndex').v,int); mt=m.one('LayerElementMaterial'); mi=np.array(mt.one('Materials').v,int) if mt else np.zeros(1,int); mi=np.full(len(F),mi[0]) if len(mi)<len(F) else mi; return P,F,uv,ui,mi
if __name__=='__main__':
    import sys; f=Fbx(sys.argv[1]); print({k:len(v['node'].c) for k,v in f.models.items() if v['kind']=='Mesh'},f.mats)
    for n in('Wolf1','Wolf2','Wolf3'):
        P,F,uv,ui,mi=f.mesh(n); print(n,len(P),len(F),'tris',sum(len(q)-2 for q in F),P.min(0).round(2),P.max(0).round(2),'uv',uv.min(0).round(2),uv.max(0).round(2),np.unique(mi,return_counts=True))
    for k,v in f.takes.items(): T=[max(q['RX'][0]) for q in v.values() if 'RX' in q]; print(k,'dur',max(T),'keys',max(len(q['RX'][0]) for q in v.values() if 'RX' in q),'models',len(v))
    G=f.pose(); c=f.clus['Wolf1']; e=[np.abs(G[b]-c[b][3]).max() for b in c]; print('rest vs link',max(e)); G=f.pose('01_Run',0); print('mesh global',G['Wolf1'].round(3).tolist(),'Arm',G['Wolf'].round(3).tolist())
    for b in('Becken','Brust','Kopf','Vorderpfote_L','Pfote2_L','Schwanz_003','Ohr_L','Hals'): print(b,f.par[b],c[b][3][:3,3].round(3),'w',len(c[b][0]))
    b='Becken'; M=c[b][2]; print('Transform*? id',(c[b][3]@c[b][2]).round(3).tolist())
    q=f.takes['01_Run']; print('moving T',[ (n,round(float(np.ptp(v['T'+a][1])),4)) for n,v in q.items() for a in 'XYZ' if 'T'+a in v and np.ptp(v['T'+a][1])>1e-3][:30]); print('scale',[ (n,round(float(np.ptp(v['S'+a][1])),4)) for n,v in q.items() for a in 'XYZ' if 'S'+a in v and np.ptp(v['S'+a][1])>1e-3][:10])
