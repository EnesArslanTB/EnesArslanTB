import json,re,sys
from PIL import Image
import numpy as np
Y='/tmp/claude-0/s/501060920150/scratchpad/yk/'
a=np.asarray(Image.open(Y+'sim_eski.png').convert('RGBA')).astype(int); b=np.asarray(Image.open(Y+'sim_yeni.png').convert('RGBA')).astype(int); print(a.shape,b.shape)
t=open(Y+'sim_pos.txt').read().split('\n')[0]; pos=json.loads(json.loads(t)); old=json.loads(json.loads(open(Y+'sim_pos2.txt').read().split('\n')[0])); px=144; cols=a.shape[1]//px; rows=a.shape[0]//px; out=[]
for k,v in pos.items():
    x,y=[float(q.strip('% ')) for q in v.split()]; c=round(x/100*(cols-1)); r=round(y/100*(rows-1)); x2,y2=[float(q.strip('% ')) for q in old[k].split()]; c2=round(x2/100*(cols-1)); r2=round(y2/100*(rows-1)); A=a[r2*px:(r2+1)*px,c2*px:(c2+1)*px]; B=b[r*px:(r+1)*px,c*px:(c+1)*px]; d=np.abs(A-B).max(axis=2); out.append((int((d>8).sum()),int(d.max()),k))
out.sort(reverse=True); print(len(out),'pictures; different:',[o for o in out if o[0]>0][:20]); print('largest single difference in the rest:',max([o[1] for o in out if o[0]==0]))
