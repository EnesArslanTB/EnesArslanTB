# even triangles of a wished size on the zero surface of a volume (split, collapse, flip, relax); the open edge at x=0 stays there
import numpy as np
try: import bpy, bmesh
except ImportError: pass
from scipy import ndimage as ni
class Surf:
    def __init__(s,D,o,h): s.D=D.astype(np.float32); s.o=np.array(o); s.h=h; s.G=np.stack([ni.gaussian_filter(g,.8) for g in np.gradient(s.D,h)],-1).astype(np.float32)
    def d(s,P): return ni.map_coordinates(s.D,((P-s.o)/s.h).T,order=1,mode='nearest')
    def g(s,P): c=((P-s.o)/s.h).T; q=np.stack([ni.map_coordinates(s.G[...,k],c,order=1,mode='nearest') for k in range(3)],1); return q
    def n(s,P): q=s.g(P); return q/np.maximum(np.linalg.norm(q,axis=1,keepdims=True),1e-9)
    def proj(s,P,k=4,lock=None):
        P=P.copy()
        for _ in range(k):
            g=s.g(P); 
            if lock is not None: g[lock,0]=0
            q=(g*g).sum(1,keepdims=True); st=-s.d(P)[:,None]*g/np.maximum(q,.05); l=np.linalg.norm(st,axis=1,keepdims=True); P+=st*np.minimum(1,.006/np.maximum(l,1e-9))
            if lock is not None: P[lock,0]=0
        return P
def tris(bm): return np.array([[v.index for v in f.verts] for f in bm.faces])
def remesh(P,F,surf,L,it=8,log=1,fix=lambda P: np.zeros(len(P),bool)):
    bm=bmesh.new(); vs=[bm.verts.new(p) for p in P]; 
    for f in F:
        try: bm.faces.new([vs[i] for i in f])
        except ValueError: pass
    bm.verts.index_update(); C=lambda: np.array([v.co[:] for v in bm.verts])
    for k in range(it):
        # split
        for _ in range(3):
            bm.verts.index_update(); P=C(); l=L(P); E=[e for e in bm.edges]; ij=np.array([[e.verts[0].index,e.verts[1].index] for e in E]); ln=np.linalg.norm(P[ij[:,0]]-P[ij[:,1]],axis=1); t=np.minimum(l[ij[:,0]],l[ij[:,1]]); X=fix(P); S=[E[i] for i in np.where((ln>1.40*t)&~(X[ij[:,0]]&X[ij[:,1]]))[0]]
            if not S: break
            bmesh.ops.subdivide_edges(bm,edges=S,cuts=1); q=[f for f in bm.faces if len(f.verts)>3]; bmesh.ops.triangulate(bm,faces=q,quad_method='SHORT_EDGE',ngon_method='BEAUTY')
        # collapse
        for _ in range(6):
            bm.verts.index_update(); P=C(); l=L(P); E=[e for e in bm.edges]; ij=np.array([[e.verts[0].index,e.verts[1].index] for e in E]); ln=np.linalg.norm(P[ij[:,0]]-P[ij[:,1]],axis=1); t=(l[ij[:,0]]+l[ij[:,1]])/2; X=fix(P); c=np.where((ln<.70*t)&~(X[ij[:,0]]&X[ij[:,1]]))[0]; c=c[np.argsort((ln/t)[c])]; used=set(); S=[]
            for i in c:
                e=E[i]; a,b=e.verts
                if a.index in used or b.index in used: continue
                na={x.other_vert(a).index for x in a.link_edges}; nb={x.other_vert(b).index for x in b.link_edges}; cm=na&nb; ab,bb=a.is_boundary,b.is_boundary
                if ab and bb and not e.is_boundary: continue
                if len(cm)!=(1 if e.is_boundary else 2): continue
                if len(na|nb)-len(cm)-2+len(cm)>9: continue
                xa,xb=X[a.index],X[b.index]
                if (ab and xb and not bb) or (bb and xa and not ab): continue
                p=(a.co+b.co)/2 if ab==bb else (a.co if ab else b.co).copy()
                if xa: p=a.co.copy()
                if xb: p=b.co.copy()
                # no flipped faces
                ok=True
                for v in(a,b):
                    for f in v.link_faces:
                        if e in f.edges: continue
                        q=[(p if x is v else x.co) for x in f.verts]; m=(q[1]-q[0]).cross(q[2]-q[0]); 
                        if m.length<1e-12 or m.normalized().dot(f.normal if f.normal.length>.1 else m.normalized())<.2: ok=False; break
                    if not ok: break
                if not ok: continue
                a.co=p; b.co=p; S.append(e); used|=na|nb|{a.index,b.index}
            if not S: break
            bmesh.ops.collapse(bm,edges=S); bm.normal_update()
        # flip and relax
        for _ in range(3):
            bm.verts.index_update(); bm.verts.ensure_lookup_table(); bm.normal_update(); X=fix(C())
            for e in list(bm.edges):
                if not e.is_valid or len(e.link_faces)!=2: continue
                f,g=e.link_faces; a,b=e.verts
                if X[a.index] and X[b.index]: continue
                c=next(v for v in f.verts if v is not a and v is not b); d=next(v for v in g.verts if v is not a and v is not b)
                if bm.edges.get((c,d)) is not None: continue
                want=lambda v: 4 if v.is_boundary else 6
                D0=[len(v.link_edges)-want(v) for v in(a,b,c,d)]; e0=sum(x*x for x in D0); e1=(D0[0]-1)**2+(D0[1]-1)**2+(D0[2]+1)**2+(D0[3]+1)**2
                if e1<e0 and f.normal.dot(g.normal)>.75:
                    n1=(c.co-a.co).cross(d.co-a.co); n2=(d.co-b.co).cross(c.co-b.co); m=f.normal+g.normal
                    if n1.dot(m)*n2.dot(m)>0 and min(n1.length,n2.length)>1e-9 and n1.normalized().dot(n2.normalized())>.6: bmesh.utils.edge_rotate(e,True)
            bm.verts.index_update(); P=C(); E=np.array([[e.verts[0].index,e.verts[1].index] for e in bm.edges]); l=L(P); lock=np.array([v.is_boundary for v in bm.verts]); be=np.array([e.is_boundary for e in bm.edges]); w=1/np.maximum((l[E[:,0]]+l[E[:,1]])/2,1e-6)
            A=np.zeros_like(P); W=np.zeros(len(P)); u=~(lock[E[:,0]]&~be); np.add.at(A,E[u,0],P[E[u,1]]*w[u,None]); np.add.at(W,E[u,0],w[u]); u=~(lock[E[:,1]]&~be); np.add.at(A,E[u,1],P[E[u,0]]*w[u,None]); np.add.at(W,E[u,1],w[u]); Q=np.where(W[:,None]>0,A/np.maximum(W,1e-9)[:,None],P); d=Q-P; n=surf.n(P); n[lock,0]=0; d-=n*(d*n).sum(1,keepdims=True); d[lock,0]=0; Q=surf.proj(P+.55*d,3,lock); X=fix(P); Q[X]=P[X]; P=Q
            for v,p in zip(bm.verts,P): v.co=p
        if log: print('round',k,len(bm.faces))
    bm.normal_update(); bm.verts.index_update(); return C(),tris(bm)
