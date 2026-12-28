# places with really visible differences: 24 px cells, by the number of pixels off by more than T. spots.py regex [T] [rows]
import glob,os,re,sys; from PIL import Image; import numpy as np
D='/tmp/claude-0/s/501060920150/scratchpad/dom/'; tot={}; T=int(sys.argv[2]) if len(sys.argv)>2 else 16; N=int(sys.argv[3]) if len(sys.argv)>3 else 30
for f in sorted(glob.glob(D+'out/pic/*.png')):
    n=os.path.basename(f)[:-4]
    if n.endswith('_d') or not re.search(sys.argv[1],n): continue
    a=np.array(Image.open(f).convert('RGB')).astype(int); b=np.array(Image.open(D+'ref/'+n+'.png').convert('RGB')).astype(int); d=np.abs(a-b).max(2)>T; h,w=d.shape; G=24; H=(h+G-1)//G*G; W=(w+G-1)//G*G; e=np.zeros((H,W),bool); e[:h,:w]=d
    c=e.reshape(H//G,G,W//G,G).sum((1,3))
    for y,x in zip(*np.nonzero(c>2)): tot.setdefault((int(x)*G,int(y)*G),[]).append((int(c[y,x]),n))
print(len(tot),'cells')
for k,v in sorted(tot.items(),key=lambda q:-max(z[0] for z in q[1]))[:N]: print(k,len(v),max(v))
