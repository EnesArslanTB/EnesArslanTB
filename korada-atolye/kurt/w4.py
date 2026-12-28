# step 4: islands and texture coordinates for the half mesh of level 0
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from w3 import *; S='/tmp/claude-0/s/501060920150/scratchpad/free/'; import w2
from PIL import Image, ImageDraw
PARTS=['trunk','head','fleg','hleg','tail','earin','earout','mouth','socket','sole']
def label(c,n):   # part of a face from centre and normal (game space, x>=0)
    x,y,z=c.T; H=[c[:,0],c[:,1],c[:,2]]; L=np.zeros(len(c),int); L[(z+(y-.75)*.35>.462)&(y>.60)]=1; L[(z>.18)&(y<.385)&(z<.45)]=2; L[(z<-.08)&(y<.335)&(z>-.60)]=3; L[(z<-.350)&(y>.255)]=4; e=(y>.892)&(x>.038)&(z>.47); f=n@np.array([.35,0,.94]); L[e&(f>.05)]=5; L[e&(f<=.05)]=6
    r=np.minimum.reduce(w2.cavity(H)); m=(r<.0012)&(z>.55)&(y<.74)&(y>.66); L[m]=7; s=np.linalg.norm(c-w2.EYE,axis=1); L[s<w2.ER+.0006]=8; L[(y<.016)&(n[:,1]<-.35)]=9; return L
def facenrm(P,F): a,b,c=P[F[:,0]],P[F[:,1]],P[F[:,2]]; n=np.cross(b-a,c-a); l=np.linalg.norm(n,axis=1,keepdims=True); return n/np.maximum(l,1e-12),l[:,0]/2
def tidy(L,F,it=6):   # majority of the neighbours, so that the borders are smooth and no crumbs remain
    E={}; 
    for i,f in enumerate(F):
        for k in range(3): E.setdefault(tuple(sorted((f[k],f[(k+1)%3]))),[]).append(i)
    nb=[[] for _ in F]; [ (nb[v[0]].append(v[1]),nb[v[1]].append(v[0])) for v in E.values() if len(v)==2 ]
    for _ in range(it):
        for i in range(len(F)):
            q=[L[j] for j in nb[i]]
            if len(q)>=2 and q.count(L[i])<=(0 if len(q)==2 else 1):
                m=max(set(q),key=q.count)
                if q.count(m)>=2: L[i]=m
    # crumbs: small connected pieces go to the neighbour part
    seen=np.full(len(F),-1); comp=[]
    for i in range(len(F)):
        if seen[i]>=0: continue
        st=[i]; seen[i]=len(comp); c=[i]
        while st:
            u=st.pop()
            for v in nb[u]:
                if seen[v]<0 and L[v]==L[i]: seen[v]=len(comp); st.append(v); c.append(v)
        comp.append(c)
    big={}
    for c in comp: big[L[c[0]]]=max(big.get(L[c[0]],0),len(c))
    for c in comp:
        if len(c)<big[L[c[0]]] and len(c)<40:
            o=[L[v] for u in c for v in nb[u] if L[v]!=L[c[0]]]
            if o: m=max(set(o),key=o.count); L[c]=m
    return L,nb
def path(P,F,ok,src,dst,cost):   # cheapest way along edges
    adj={}
    for f in F[ok]:
        for k in range(3): a,b=int(f[k]),int(f[(k+1)%3]); adj.setdefault(a,set()).add(b); adj.setdefault(b,set()).add(a)
    d={v:0. for v in src if v in adj}; pr={}; h=[(0.,v) for v in d]; heapq.heapify(h); dst=set(dst); 
    while h:
        q,u=heapq.heappop(h)
        if q>d.get(u,1e9): continue
        if u in dst: r=[u]; 
        if u in dst:
            while u in pr: u=pr[u]; r.append(u)
            return r
        for v in adj[u]:
            c=q+np.linalg.norm(P[u]-P[v])*(1+cost(P[(u,v),].mean(0) if False else (P[u]+P[v])/2))
            if c<d.get(v,1e9): d[v]=c; pr[v]=u; heapq.heappush(h,(c,v))
    return []
def unwrap(P,F,pic=None):
    n,ar=facenrm(P,F); c=P[F].mean(1); L,nb=tidy(label(c,n),F); L,nb=tidy(L,F)
    o=new(P,F); me=o.data; 
    seams=set(); E={}
    for i,f in enumerate(F):
        for k in range(3): E.setdefault(tuple(sorted((int(f[k]),int(f[(k+1)%3])))),[]).append(i)
    for e,v in E.items():
        if len(v)==2 and L[v[0]]!=L[v[1]]: seams.add(e)
    bv=lambda A,B: [q for e,v in E.items() if len(v)==2 and {L[v[0]],L[v[1]]}=={A,B} for q in e]
    def cut(p,A,B,cost):
        r=path(P,F,L==p,A,B,cost); [seams.add(tuple(sorted(e))) for e in zip(r[:-1],r[1:])]; print('cut',PARTS[p],len(r))
    cut(2,bv(2,0),bv(2,9),lambda q: 6*max(0,q[0]-.062)/.05); cut(3,bv(3,0),bv(3,9),lambda q: 6*max(0,q[0]-.060)/.05)
    P2=P.tolist(); open_=set(q for e,v in E.items() if len(v)==1 for q in e)
    bm=bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    for e in bm.edges: e.seam=tuple(sorted((e.verts[0].index,e.verts[1].index))) in seams
    bm.to_mesh(me); bm.free(); me.uv_layers.new(name='uv'); bpy.context.view_layer.objects.active=o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.unwrap(method='ANGLE_BASED',margin=.004); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.minimize_stretch(iterations=60); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
    u=np.empty(len(me.loops)*2,np.float32); me.uv_layers[0].data.foreach_get('uv',u); u=u.reshape(-1,3,2).astype(float)
    K={1:1.45,5:1.25,6:1.1,7:.62,8:.9,9:.5,4:.85,0:.92}
    for p,k in K.items(): m=L==p; u[m]=u[m]*k
    me.uv_layers[0].data.foreach_set('uv',u.astype(np.float32).ravel()); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True,rotate_method='ANY',scale=True,margin_method='FRACTION',margin=.012,shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT'); u=np.empty(len(me.loops)*2,np.float32); me.uv_layers[0].data.foreach_get('uv',u); u=u.reshape(-1,3,2).astype(float)
    a=u[:,1]-u[:,0]; b=u[:,2]-u[:,0]; ua=(a[:,0]*b[:,1]-a[:,1]*b[:,0])/2; print('uv area',round(np.abs(ua).sum(),3),'flipped',int((ua<0).sum()),'of',len(ua)); d=np.sqrt(np.abs(ua)/np.maximum(ar,1e-12))*1024
    for i,q in enumerate(PARTS): m=L==i; print(q,int(m.sum()),'faces, texels per cm',np.round(np.percentile(d[m],[5,50,95])/100,1) if m.any() else '')
    if pic:
        I=Image.new('RGB',(1024,1024),(20,20,24)); D=ImageDraw.Draw(I); col=[(150,150,150),(220,160,80),(90,170,90),(90,130,220),(200,90,160),(240,220,90),(160,120,60),(220,60,60),(255,255,255),(90,220,220)]
        for t,l in zip(u,L): D.polygon([(p[0]*1024,1024-p[1]*1024) for p in t],fill=col[l],outline=(30,30,30))
        I.save(pic)
    return u,L
if __name__=='__main__':
    reset(); z=np.load(S+'work/h0.npz'); u,L=unwrap(z['P'],z['F'],S+'prev/uv.png'); np.savez(S+'work/h0uv.npz',P=z['P'],F=z['F'],uv=u,L=L)
