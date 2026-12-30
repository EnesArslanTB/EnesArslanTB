# the strands drawn as lines from the side, the front, behind and above, to judge the fall without the game: sacciz.py [level]
import sys,pickle; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/yk')
import numpy as np; from PIL import Image,ImageDraw
S='/tmp/claude-0/s/501060920150/scratchpad/yk/'; lv=int(sys.argv[1]) if len(sys.argv)>1 else 0
P,F,U,N,O=pickle.load(open(S+f'out/sac{lv}.pkl','rb'))[:5]; P=np.asarray(P); K=2600
V={'side':(lambda p:(-(p[:,2]+.03),p[:,1]),lambda p:p[:,0]),'front':(lambda p:(p[:,0],p[:,1]),lambda p:p[:,2]),'back':(lambda p:(-p[:,0],p[:,1]),lambda p:-p[:,2]),'other':(lambda p:(p[:,2]+.03,p[:,1]),lambda p:-p[:,0])}
W=Image.new('RGB',(4*620,860),(60,64,70)); d=ImageDraw.Draw(W)
Q=np.array([[*[P[i] for i in f[:3]]] for f in F]); c=Q.mean(1); 
for k,(n,(f,z)) in enumerate(V.items()):
    o=np.argsort(z(c)); nn=np.asarray(N)
    for i in o:
        t=F[i]; q=P[t]; m=nn[t].mean(0); oc=np.asarray(O)[t].mean(); x,y=f(q); l=max(0,float(m@np.array([.3,.6,.55]) if n!='back' else m@np.array([.3,.6,-.55]))); v=int(np.clip((.25+.75*l)*(1-oc)*235,0,255)); pts=[(k*620+310+a*K,(1.84-b)*K+20) for a,b in zip(x,y)]; d.polygon(pts,fill=(v,int(v*.8),int(v*.6)))
W.save(S+'sacciz.jpg',quality=88); print(len(F),'faces')
