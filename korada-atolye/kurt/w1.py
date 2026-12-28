# step 1: the sculpt "Wolf" by Tari Buttaccio (CC BY 4.0) -> clean closed symmetric volume in game space (Y up, nose +Z, metres)
import json, struct, numpy as np, sys
S='/tmp/claude-0/s/501060920150/scratchpad/free/'
def glb(p):
    b=open(p,'rb').read(); n=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+n]); B=b[28+n:]
    def acc(i):
        a=j['accessors'][i]; v=j['bufferViews'][a['bufferView']]; t={5126:'f4',5125:'u4',5123:'u2',5121:'u1'}[a['componentType']]; c={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]; o=v.get('byteOffset',0)+a.get('byteOffset',0); st=v.get('byteStride',0)
        if st and st!=c*np.dtype(t).itemsize: return np.stack([np.frombuffer(B,t,c,o+k*st) for k in range(a['count'])])
        return np.frombuffer(B,t,a['count']*c,o).reshape(-1,c)
    return j,acc
def load():
    j,acc=glb(S+'src/w/6e3e38b6/m.glb'); print([ (n.get('name'),n.get('matrix'),n.get('rotation'),n.get('scale')) for n in j['nodes']]); p=j['meshes'][0]['primitives'][0]; P=acc(p['attributes']['POSITION']).astype(float); F=acc(p['indices']).reshape(-1,3).astype(int)
    k=np.round(P*1e4).astype(np.int64); _,f,inv=np.unique(k,axis=0,return_index=True,return_inverse=True); return P[f],inv.reshape(-1)[F]
if __name__=='__main__':
    P,F=load(); print(P.shape,F.shape,P.min(0),P.max(0)); E=np.sort(np.concatenate([F[:,[0,1]],F[:,[1,2]],F[:,[2,0]]]),1); u,c=np.unique(E,axis=0,return_counts=True); print('edges',len(u),'use',np.bincount(c)); L=np.linalg.norm(P[u[:,0]]-P[u[:,1]],axis=1); print('edge len',np.percentile(L,[1,10,50,90,99]))
    from pathlib import Path; sys.path.insert(0,S+'pipe'); from sdf import *
    P,F=fill(P,F); Q=np.stack([P[:,0],P[:,2],-P[:,1]],1); s=.80/4.86; Q[:,1]-=Q[:,1].min(); Q*=s; np.savez(S+'work/raw.npz',P=Q,F=F); print('box',Q.min(0),Q.max(0))
