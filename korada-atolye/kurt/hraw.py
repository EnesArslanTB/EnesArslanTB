import sys; S='/tmp/claude-0/s/501060920150/scratchpad/free/'; sys.path.insert(0,S+'pipe'); from ortho import *; from sdf import *; from w2 import warp
z=np.load(S+'work/raw.npz'); P=warp(z['P']); F=z['F']; N=vnorm(P,F)
sheet([view(P,F,'right',(.38,.72,.60,.96),2200,step=.02),view(P,F,'front',(-.15,.15,.60,.96),2200,step=.02),view(P,F,'left',(.38,.72,.60,.96),2200,step=.02),view(P,F,'top',(.38,.72,-.15,.15),2200,step=.02)],S+'prev/hr.jpg',2)
