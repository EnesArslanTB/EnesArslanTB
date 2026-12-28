from ufbx import *
u=U(S+'src/userdeer/source/deer.fbx','deer'); V=u.bind(); W=weights(u,V); G=np.load(S+'out/char/_deerG.npy'); fr=np.arange(1,602,2); k=[0,4,8,12,16,20,30,40,60,80, 100,110,120,130,140,148,150,152,154,156, 158,160,162,164,166,168,170,172,174,176, 178,180,184,188,192,196,200,204,208,212, 216,220,224,228,232,236,240,244,250,256]
strip(u,V,W,G[k],[int(fr[i]) for i in k],S+'prev/ud.jpg')
