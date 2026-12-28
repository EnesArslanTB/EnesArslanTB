# coarser halves for levels 1 and 2. run: w3b.py level nhead npaw k
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/free/pipe'); a=sys.argv[1:]; from w3 import *; S='/tmp/claude-0/s/501060920150/scratchpad/free/'
reset(); P,F,sf=half(int(a[1]),int(a[2]),float(a[3])); o=new(P,F); bm=bmesh.new(); bm.from_mesh(o.data); print('open',sum(e.is_boundary for e in bm.edges),'bad',sum(not e.is_manifold and not e.is_boundary for e in bm.edges),'x of open',max(abs(v.co.x) for e in bm.edges if e.is_boundary for v in e.verts)); np.savez(S+f'work/h{a[0]}.npz',P=P,F=F)
from ortho import *; sheet([view(P,F,'left',(-.62,.72,0,.98),700),view(P,F,'front',(-.05,.22,0,.98),700)],S+f'prev/h{a[0]}.jpg',2)
