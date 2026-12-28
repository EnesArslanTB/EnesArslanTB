# step 2: the body as a volume (x>=0 half): the sculpt stretched and slimmed (the fur adds its own thickness); trunk, tail, paws, eyes, nose, mouth and ears rebuilt
import sys, numpy as np, time; S='/tmp/claude-0/s/501060920150/scratchpad/free/'; sys.path.insert(0,S+'pipe'); from sdf import *
from scipy.interpolate import PchipInterpolator
sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def warp(Q):   # longer trunk; higher ears
    Q=Q.copy(); z=Q[:,2]; d=np.interp(z,[-.12,.18],[-.035,.035]); Q[:,2]=z+d; e=sm(.036,.060,np.abs(Q[:,0]))*sm(.862,.90,Q[:,1])*sm(.47,.50,Q[:,2]); Q[:,1]+=e*(Q[:,1]-.868)*.16; Q[:,0]*=1+e*.04; return Q
def pch(z,K): K=np.array(K); return PchipInterpolator(K[:,0],K[:,1:],axis=0)(np.clip(z,K[0,0],K[-1,0]))
TR=[(-.36,.080,.660,.500),(-.26,.096,.702,.468),(-.17,.100,.718,.452),(-.08,.106,.724,.424),(.02,.114,.729,.396),(.12,.118,.738,.380),(.22,.116,.752,.374),(.32,.108,.775,.385),(.42,.085,.79,.46)]
def trunk(X):
    a,t,b=[pch(X[2][0,0],TR)[:,k][None,None] for k in range(3)]; cy=b+.56*(t-b); y=X[1]-cy; r=np.where(y>0,t-cy,cy-b); u=X[0]/a; v=y/r; k0=np.sqrt(u*u+v*v)+1e-9; k1=np.sqrt((u/a)**2+(v/r)**2)+1e-9; return k0*(k0-1)/k1
def paw(X,c,yaw,s):   # four toes; pads and claws come later
    q=[X[i]-c[i] for i in range(3)]; cy,sy=np.cos(yaw),np.sin(yaw); x=(q[0]*cy-q[2]*sy)/s; z=(q[0]*sy+q[2]*cy)/s; y=q[1]/s; Y=[x,y,z]; d=ell(Y,(0,.028,-.012),(.030,.025,.040)); d=smin(d,ell(Y,(0,.040,.002),(.022,.018,.030)),.015)
    for tx,tz,r in((-.0112,.034,.0130),(.0112,.034,.0130),(-.0265,.017,.0120),(.0265,.017,.0120)): d=smin(d,ell(Y,(tx,.0160,tz),(r*.94,.0160,r*1.75)),.006); d=smin(d,ell(Y,(tx*.93,.030,tz-.014),(r*.85,.012,.018)),.010)
    return smax(d,-(Y[1]-.0005),.004)*s
TAIL=[((0,.640,-.318),.040),((0,.595,-.392),.034),((0,.535,-.452),.036),((0,.455,-.500),.038),((0,.375,-.540),.034),((0,.300,-.568),.022),((0,.250,-.582),.008)]
# face, measured on the sculpt (game space)
EYE=np.array([.0440,.7955,.5620]); ER=.0128; EAX=np.array([.50,.06,.86]); EAX/=np.linalg.norm(EAX)
NOSE=np.array([0,.7200,.6715])
JA=np.array([.712,.548]); JO=np.radians(5)     # jaw joint (y,z), open angle of the rest pose
def rot(H,a): y=H[1]-JA[0]; z=H[2]-JA[1]; c,s=np.cos(a),np.sin(a); return [H[0],JA[0]+y*c+z*s,JA[1]-y*s+z*c]
def almond(X):
    q=np.stack([X[i]-EYE[i] for i in range(3)],-1); a=EAX; r=np.cross([0,1.,0],a); r/=np.linalg.norm(r); v=np.cross(a,r); c,s=np.cos(.24),np.sin(.24); r2=r*c+v*s; v2=-r*s+v*c; x=q@r2; y=q@v2; R=.0175; o=R-.0066; d=np.maximum(np.hypot(x,y+o)-R,np.hypot(x,y-o+.0012)-R); return np.maximum(d,-(q@a))
UPL=[(.560,.7120),(.585,.7130),(.605,.7040),(.625,.6955),(.645,.6905),(.665,.6920),(.690,.6950)]   # edge of the upper lip
def body(h=.005):
    z=np.load(S+'work/raw.npz'); P=warp(z['P']); F=z['F']; o=np.array([0,-.02,-.78]); n=(int(.205/h)+1,int(1.02/h)+1,int(1.50/h)+1); D=mesh2sdf(P,F,o,h,n,3).astype(np.float32); X=[q.astype(np.float32) for q in grid(o,h,n)]; x,y,zz=X
    def box(a,b): return tuple(slice(max(0,int((a[i]-o[i])/h)),min(n[i],int((b[i]-o[i])/h)+2)) for i in range(3))
    hd=sm(.44,.52,zz)*sm(.62,.68,y)
    D=D+(.010*sm(.36,.46,y)*(1-hd)+.0065*(1-sm(.36,.46,y))*sm(.08,.16,y)+.003*hd-.0050*sm(.880,.905,y)*sm(.036,.050,x)*sm(.48,.50,zz)).astype(np.float32)
    # trunk
    T=trunk(X); lo=np.where(y>.52,-.225,np.where(y<.46,-.158,-.158-.067*(y-.46)/.06)); wz=sm(0,1,(zz-lo)/.075)*(1-np.where(y<.47,sm(.150,.215,zz),sm(.19,.29,zz))); w=wz*sm(.33,.37,y); D=D*(1-w)+T*w
    # tail: the sculpt's is cut off
    b=box((0,.0,-.78),(.2,.72,-.30)); XX=[q[b] for q in X]; D[b]=smax(D[b],np.minimum(XX[1]-.285,-.352-XX[2]),.022)
    b=box((0,.20,-.70),(.12,.75,-.24)); XX=[q[b] for q in X]; t=np.full(XX[0].shape,1.,np.float32)
    for (p,r),(q,s) in zip(TAIL[:-1],TAIL[1:]): t=np.minimum(t,cap(XX,p,q,r,s))
    D[b]=smin(D[b],t,.03)
    for c,r,sg in(((.06,.440,-.165),.085,.016),((.105,.455,.225),.055,.012)):   # flank fold, elbow
        bb=box((0,c[1]-.14,c[2]-.14),(.2,c[1]+.14,c[2]+.14)); q=D[bb]; m=q.shape[0]-1; g=ni.gaussian_filter(np.concatenate([q[:0:-1],q],0),sg/h)[m:]; k=1-sm(r*.45,r,np.sqrt(((X[0][bb]-c[0])*.8)**2+(X[1][bb]-c[1])**2+(X[2][bb]-c[2])**2)); D[bb]=q*(1-k)+g*k
    # softer folds on neck and shoulders
    G=ni.gaussian_filter(np.concatenate([D[:0:-1],D],0),.0115/h)[n[0]-1:]; k=(sm(.10,.30,y)*(1-sm(.44,.50,zz)*sm(.60,.68,y))).astype(np.float32); D=D*(1-k)+G*k
    G=ni.gaussian_filter(np.concatenate([D[:0:-1],D],0),.0045/h)[n[0]-1:]; k=(sm(.46,.52,zz)*sm(.62,.68,y)*(1-sm(.875,.90,y))).astype(np.float32); D=D*(1-k)+G*k
    # paws
    for c,yw,s,a,ra,e,rb in(((.092,0,.330),.05,1.0,(.088,.150,.283),.0225,(.091,.050,.303),.0265),((.090,0,-.372),.03,.93,(.085,.165,-.414),.0195,(.088,.045,-.396),.0245)):
        b=box((0,-.02,c[2]-.12),(.20,.20,c[2]+.11)); XX=[q[b] for q in X]; k=sm(.085,.125,XX[1]); g=smin(cap(XX,a,e,ra,rb),paw(XX,c,yw,s),.020); D[b]=smin(D[b]*k+(1-k)*np.maximum(D[b],.03),g,.02)
    return D,o,h,X,box
def face(D,o,h,X,box):
    b=box((0,.60,.44),(.16,.99,.72)); H=[q[b] for q in X]; d=D[b]; x,y,z=H
    # eye: old one smoothed away, lids round a ball, almond opening
    s=np.sqrt(sum((H[i]-EYE[i])**2 for i in range(3))); hole=smin(d,ell(H,EYE-EAX*.012,(.020,.018,.020)),.012); k=1-sm(.012,.026,s); d=d*(1-k)+hole*k
    c,q=np.cos(.35),np.sin(.35); R=np.array([[c,-q,0],[q,c,0],[0,0,1]]); d=smin(d,ell(H,(.040,.8130,.5640),(.0220,.0070,.0130),R),.016)      # brow
    d=smin(d,s-ER-.0028,.006)
    # nose
    q=[H[0],H[1]-NOSE[1],H[2]-NOSE[2]]; c,s_=np.cos(.30),np.sin(.30); q=[q[0],q[1]*c+q[2]*s_,-q[1]*s_+q[2]*c]; no=ell(q,(0,0,0),(.0200,.0150,.0145)); no=smin(no,ell(q,(.0105,-.0020,.0010),(.0095,.0120,.0110)),.004); r=np.sqrt(H[0]**2+(H[1]-NOSE[1])**2+(H[2]-NOSE[2])**2)
    d=smax(d,(H[2]-.6795)*.94+(H[1]-.722)*.30,.008); d=smin(d,no,.004); d=smax(d,-ell(q,(.0100,-.0025,.0135),(.0046,.0040,.0085)),.002); d=smax(d,-ell(q,(.0180,-.0058,.0070),(.0060,.0018,.0060)),.0015)
    return b,d,s
def cavity(H):   # what is cut out: between the lips, palate side, tongue side
    x,y,z=H; J=rot(H,JO); ul=pch(z,UPL)[...,0]; w=np.maximum(np.maximum(y-ul,-(J[1]-pch(J[2],UPL)[...,0]+.0012)),.5815-z)
    cu=smin(ell(H,(0,.7035,.6165),(.0225,.0135,.034)),ell(H,(0,.710,.592),(.027,.016,.034)),.012); cu=np.maximum(cu,(.6925-y))
    cl=smin(ell(J,(0,.6960,.6170),(.0170,.0125,.030)),ell(J,(0,.702,.588),(.024,.018,.032)),.012); cl=np.maximum(cl,J[1]-.708); return w,cu,cl
def mouth(H,d,s):
    x,y,z=H; J=rot(H,JO); jl=ell(J,(0,.690,.600),(.030,.027,.060)); jl=smin(jl,ell(J,(0,.690,.635),(.0215,.022,.022)),.014); d=smin(d,np.maximum(jl,J[1]-.704),.010)    # a full lower jaw
    w,cu,cl=cavity(H); d=smax(d,-(w+.0002),.0022); d=smax(d,-np.minimum(cu,cl),.003); al=almond(H); return smax(d,-np.maximum(al,-(s-ER*.35)),.0022)
def make(h,m=True):
    D,o,h,X,box=body(h); b,d,s=face(D,o,h,X,box)
    if m: d=mouth([q[b] for q in X],d,s)
    D[b]=d; return D,o,h,X
if __name__=='__main__':
    from ortho import *
    t=time.time(); hh=float(sys.argv[1]); D,o,h,X=make(hh); P,F=sdf2mesh(D,o,h); print(len(P),len(F),'s',round(time.time()-t,1)); np.savez(S+'work/half.npz',P=P,F=F,D=D.astype(np.float32),o=o,h=h); Pm=P*[-1,1,1]; P=np.concatenate([P,Pm]); F=np.concatenate([F,F[:,::-1]+len(Pm)]); np.savez(S+'work/body.npz',P=P,F=F)
    sheet([view(P,F,'right',(-.75,.75,0,1.0),900),view(P,F,'front',(-.24,.24,0,1.),900),view(P,F,'top',(-.75,.75,-.24,.24),900),view(P,F,'back',(-.24,.24,0,1.),900)],S+'prev/o2.jpg',2)
    sheet([view(P,F,'right',(.38,.72,.60,1.0),2200,step=.02),view(P,F,'front',(-.15,.15,.60,1.0),2200,step=.02)],S+'prev/o3.jpg',2)
