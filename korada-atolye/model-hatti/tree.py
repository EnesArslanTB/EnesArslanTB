import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from skel import *
from scipy.spatial.transform import Rotation as R
for p in sys.argv[1:]:
    j,b=load(p); N=j['nodes']; par={c:i for i,n in enumerate(N) for c in n.get('children',[])}
    W={}
    def w(i):
        if i in W: return W[i]
        n=N[i]; m=np.eye(4)
        if 'matrix' in n: m=np.array(n['matrix']).reshape(4,4).T
        else: m[:3,:3]=R.from_quat(n.get('rotation',[0,0,0,1])).as_matrix()*np.array(n.get('scale',[1,1,1])); m[:3,3]=n.get('translation',[0,0,0])
        W[i]=(w(par[i])@m) if i in par else m; return W[i]
    print('##',p.split('/')[-1])
    def rec(i,d):
        if 'mesh' in N[i]: return
        print('  '*d+N[i].get('name','?'),np.round(w(i)[:3,3],3).tolist())
        for c in N[i].get('children',[]): rec(c,d+1)
    for r in [i for i in range(len(N)) if i not in par]: rec(r,1)
