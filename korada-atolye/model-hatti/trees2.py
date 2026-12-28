# fine pine needles into the leaf sheet, photographed pine bark into its tile
import numpy as np, sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe')
from PIL import Image
import pack as pk, pinefine
S='/tmp/claude-0/s/501060920150/scratchpad/'; O=S+'out/fol/'; f=lambda p,m: np.asarray(Image.open(p).convert(m)).astype(np.float32)/255
A=f(O+'tree_a.png','RGBA').copy(); N=f(O+'tree_n.png','RGB').copy(); c,a,n=pinefine.fine(); A[:512,:512,:3]=c; A[:512,:512,3]=.25+.75*np.clip(a*1.2,0,1); N[:512,:512,:2]=n; N[:512,:512,2]=.72
Image.fromarray((np.clip(A,0,1)*255).astype(np.uint8),'RGBA').save(pk.G+'tex/f_a_tree.webp',quality=86,method=5,alpha_quality=85,exact=True); Image.fromarray((np.clip(N,0,1)*255).astype(np.uint8),'RGB').save(pk.G+'tex/f_n_tree.webp',quality=80,method=5)
g=lambda p,m='RGB': np.asarray(Image.open(p).convert(m).resize((512,512),Image.LANCZOS)).astype(np.float32)/255; U2=S+'src/usertree2/textures/Bark'
q=g(U2+'nor.png'); leaf=(g(U2+'.png'),np.dstack([q[...,0],q[...,1],g(U2+'roug@channels=G.png','L'),np.ones((512,512),np.float32)]))
a,q=pk.fin(*pk.tile_ph('pine_bark',512),.9); l=a.mean(2,keepdims=True); a=(l+(a-l)*.62)*np.array([.86,.80,.74]); own={'pine_bark':(a,q),'bark_brown_02':leaf}
A=np.asarray(Image.open(pk.G+'tex/p_a1.webp').convert('RGB')).copy(); N=np.asarray(Image.open(pk.G+'tex/p_n1.webp').convert('RGBA')).copy(); L=pk.layers()
A=np.zeros((2048,2048,3),np.float32); N=np.zeros((2048,2048,4),np.float32)
for i,n in enumerate(L[16:32]): y,x=(i//4)*512,(i%4)*512; a,q=own[n] if n in own else pk.fin(*pk.tile_ph(n,512)); A[y:y+512,x:x+512]=a[...,:3]; N[y:y+512,x:x+512]=q
Image.fromarray((np.clip(A,0,1)*255+.5).astype(np.uint8)).save(pk.G+'tex/p_a1.webp',quality=82,method=5); Image.fromarray((np.clip(N,0,1)*255+.5).astype(np.uint8),'RGBA').save(pk.G+'tex/p_n1.webp',quality=84,method=5,alpha_quality=60,exact=True); print('ok')
