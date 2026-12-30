# quick pictures of the parts in plain colours: python bak.py <name> <view set>
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from kadin_beden import *
from kadin_sac import objN
G=pickle.load(open(YK+'out/parca.pkl','rb')); reset(); parts=[p for v in G.values() for p in v]; what=sys.argv[2]
V=dict(boy=([(0,.92,2.95,50),(48,.92,2.95,50),(90,.92,2.95,50),(180,.92,2.95,50)],440,900,10),bas=([(0,1.67,.95,70),(45,1.67,.95,70),(90,1.67,.95,70),(150,1.67,.95,70)],440,480,12),yuz=([(0,1.67,.62,75),(40,1.67,.62,75),(-75,1.67,.62,75)],560,600,20),gov=([(0,1.25,1.45,50),(40,1.25,1.45,50),(180,1.25,1.45,50),(-70,1.25,1.45,50)],440,560,10),bel=([(0,.95,1.15,50),(-75,.95,1.15,50),(180,.95,1.15,50),(75,.95,1.15,50)],440,520,10),diz=([(0,.46,.95,50),(50,.46,.95,50),(180,.46,.95,50),(-60,.46,.95,50)],440,480,10),bot=([(0,.12,.62,50,.125,0,.10),(50,.12,.62,50,.125,0,.10),(100,.12,.62,50,.125,0,.10),(200,.12,.62,50,.125,0,.10)],440,440,12),sirt=([(180,1.45,.80,50),(140,1.50,.70,50,.0,-.05,.25),(-20,1.50,.70,50,.0,-.05,.25)],560,480,12),kol=([(0,1.33,.75,50,.42,-.06,.05),(180,1.33,.75,50,.42,-.06,.05),(60,1.42,.70,50,.15,-.06,.25)],560,480,10))[what]
if '-' in sys.argv: parts=[p for p in parts if p.name not in sys.argv[sys.argv.index('-')+1:]]
if '+' in sys.argv: parts=[p for p in parts if p.name in sys.argv[sys.argv.index('+')+1:]]
elif what in('boy','bas','gov','yuz'):
    P,F,U,N,O=pickle.load(open(YK+'out/sac0.pkl','rb')); U=[np.c_[np.asarray(q)[:,0],1-(1-np.asarray(q)[:,1])*HAIRV] for q in U] if 'renk' in sys.argv else U; m=imgmat('sac',YK+('boya2.png' if 'renk' in sys.argv else 'out/sac_a.png'),.6,True); objN('sac',P,F,U,N,m)
if 'renk' in sys.argv: from kadin_boya import *; lookt(parts,sys.argv[1],V[0],V[1],V[2],V[3])
else: look(parts,sys.argv[1],V[0],V[1],V[2],V[3])
