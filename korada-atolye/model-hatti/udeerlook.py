from ufbx import *
from PIL import Image, ImageDraw
u=U(S+'src/userdeer/source/deer.fbx','deer'); v=u.bind(); print('bind box',v.min(0).round(2),v.max(0).round(2)); print('head',(u.rest[u.names.index('Bip001 Head')][:3,3]).round(2),'pelvis',(u.rest[u.names.index('Bip001 Pelvis')][:3,3]).round(2))
fr=np.arange(1,602,2); G=u.frames('Take 001',fr); np.save(S+'out/char/_deerG.npy',G); ix=u.names.index; P=G[:,:,:3,3]
def sp(n): return np.linalg.norm(np.diff(P[:,ix(n)],axis=0),axis=1)
q=np.stack([sp('Bip001 Pelvis'),sp('Bip001 L Hand'),sp('Bip001 R Foot'),sp('Bip001 Head')],1)
for i in range(0,300,10): print(int(fr[i]),'pelvis',P[i,ix('Bip001 Pelvis')].round(2),'head',P[i,ix('Bip001 Head')].round(2),'speed',q[i:i+10].mean(0).round(3))
