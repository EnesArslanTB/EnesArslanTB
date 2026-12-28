# own wolf head as a volume, in a frame of its own: x to the side (x>=0 half), u up, f forward; origin = middle of the brain case
import sys, numpy as np; S='/tmp/claude-0/s/501060920150/scratchpad/free/'; sys.path.insert(0,S+'pipe'); from sdf import *
sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
from scipy.interpolate import PchipInterpolator
O=np.array([0,.822,.500]); PIT=np.radians(-13)   # nose slightly down
CP,SP=np.cos(PIT),np.sin(PIT)
def toh(X): y=X[1]-O[1]; z=X[2]-O[2]; return [X[0],y*CP-z*SP,y*SP+z*CP]          # game -> head frame
def fromh(p): p=np.asarray(p,float); return np.stack([p[...,0],O[1]+p[...,1]*CP+p[...,2]*SP,O[2]-p[...,1]*SP+p[...,2]*CP],-1)
def dirh(p): p=np.asarray(p,float); return np.stack([p[...,0],p[...,1]*CP+p[...,2]*SP,-p[...,1]*SP+p[...,2]*CP],-1)
def curve(f,K): K=np.array(K,float); return PchipInterpolator(K[:,0],K[:,1:],axis=0)(np.clip(f,K[0,0],K[-1,0]))
def loft(H,K,e,f0,f1,ro):   # K: f, half width, top, bottom ; e = squareness ; round ends of radius ro
    c=curve(H[2],K); a,t,b=c[...,0],c[...,1],c[...,2]; m=(t+b)/2; r=(t-b)/2; k0=((np.abs(H[0])/a)**e+(np.abs(H[1]-m)/r)**e)**(1/e)+1e-9; d=(k0-1)*np.minimum(a,r)*np.where(k0>1,1,1); return smax(smax(d,H[2]-f1,ro),f0-H[2],ro)
EYE=np.array([.0345,.0165,.0610]); ER=.0128; EAX=np.array([.56,.10,.82]); EAX/=np.linalg.norm(EAX)   # eyeball and where it looks
LIP=[(-.05,-.043),(.045,-.043),(.075,-.0385),(.12,-.0375),(.17,-.0385),(.21,-.0385)]                 # height of the mouth line
lip=lambda f: curve(f,LIP)[...,0]
UP=[(.02,.050,.040,-.046),(.05,.0445,.0345,-.046),(.08,.0395,.0255,-.0445),(.115,.0355,.0165,-.0435),(.15,.0325,.0095,-.0435),(.18,.0285,.0045,-.0430),(.205,.0240,.0005,-.0410)]
LOW=[(-.05,.044,-.034,-.080),(0,.046,-.038,-.082),(.04,.0400,-.0425,-.0790),(.08,.0335,-.0425,-.0740),(.12,.0280,-.0425,-.0690),(.16,.0235,-.0425,-.0640),(.19,.0195,-.0425,-.0590)]
JA=np.array([-.047,-.005]); JO=np.radians(5.5)    # jaw joint (u,f) and how far it stands open in the rest pose
def jaw(H,a=JO): u=H[1]-JA[0]; f=H[2]-JA[1]; c,s=np.cos(a),np.sin(a); return [H[0],JA[0]+u*c+f*s,JA[1]-u*s+f*c]   # to the closed jaw
def ear(H):
    b=np.array([.0495,.034,-.034]); tip=np.array([.0700,.129,-.026]); L=np.linalg.norm(tip-b); e=(tip-b)/L; n=np.array([.42,0,.90]); n-=e*(n@e); n/=np.linalg.norm(n); w=np.cross(e,n); q=np.stack([H[i]-b[i] for i in range(3)],-1); t=(q@e)/L; s=q@w; d=q@n
    T=np.clip(t,-.25,1); W=.0390*np.clip(1-np.clip(T,0,1)**2.0,0,1)**.62*(1-.10*sm(.10,-.25,T)); W=np.maximum(W,.002); C=.024*(1-T)+.004; u=np.clip(s/W,-1.3,1.3); m=-C*(1-u*u); g=2*C*u/W; f=np.abs(d-m)/np.sqrt(1+g*g)-(.0034-.0014*np.clip(T,0,1)); r=smax(f,np.abs(s)-W,.004); r=smax(r,(t-1.0)*L,.004); return smax(r,(-.22-t)*L,.004),dict(t=t,s=s/W,d=d-m)
def almond(H,g=0.):   # prism of the eye opening: two arcs, outer corner higher
    q=np.stack([H[i]-EYE[i] for i in range(3)],-1); a=EAX; r=np.cross([0,1.,0],a); r/=np.linalg.norm(r); v=np.cross(a,r); c,s=np.cos(.20),np.sin(.20); r2=r*c+v*s; v2=-r*s+v*c; x=q@r2; y=q@v2; R=.0170; o=R-.0062; d=np.maximum(np.hypot(x,y+o)-R,np.hypot(x,y-o+.0010)-R)-g; return np.maximum(d,-(q@a)),q@a
def head(X,mouth=True,eyes=True):
    H=toh(X); x,u,f=H; d=ell(H,(0,-.002,-.020),(.066,.056,.090)); d=smin(d,ell(H,(0,.006,.040),(.047,.040,.066)),.035)
    d=smin(d,ell(H,(.045,-.022,.016),(.034,.036,.058)),.025)          # cheek bone
    d=smin(d,ell(H,(.050,-.040,-.045),(.050,.058,.055)),.040)         # fur behind the cheek
    up=loft(H,UP,2.6,.01,.201,.022); d=smin(d,up,.024)
    d=smin(d,ell(H,(.0255,-.030,.158),(.0090,.0125,.034)),.012)        # whisker cushions
    c,s=np.cos(.42),np.sin(.42); R=np.array([[c,-s,0],[s,c,0],[0,0,1]]).T.T; d=smin(d,ell(H,(.030,.0335,.0580),(.0230,.0075,.0170),R),.014)      # brow, outer end higher
    J=jaw(H); low=loft(J,LOW,2.4,-.05,.183,.018); k=.014-.0135*sm(.035,.062,f); d=smin(d,low,k)
    if eyes: s=np.sqrt(sum((H[i]-EYE[i])**2 for i in range(3))); d=smin(d,s-ER-.0030,.006); al,_=almond(H); d=smax(d,-np.maximum(al,-(s-ER*.35)),.0022)
    if mouth:
        cu=ell(H,(0,-.0430,.120),(.0235,.0150,.066)); cu=smin(cu,ell(H,(0,-.045,.060),(.030,.018,.045)),.012); cu=np.maximum(cu,-.046-u)     # palate
        cl=ell(J,(0,-.0430,.110),(.0185,.0150,.062)); cl=smin(cl,ell(J,(0,-.045,.055),(.026,.018,.045)),.012); cl=np.maximum(cl,J[1]+.040)    # floor
        d=smax(d,-np.minimum(cu,cl),.003)
        w=np.maximum(np.maximum(u+.0445,-(J[1]+.0425)),.046-f); d=smax(d,-(w+.0004),.0020)                                                       # wedge between the lips
    nose=ell(H,(0,-.0040,.1950),(.0182,.0142,.0140)); nose=smin(nose,ell(H,(.0100,-.0060,.1955),(.0090,.0110,.0110)),.004); nose=smax(nose,-ell(H,(.0098,-.0065,.2095),(.0044,.0038,.0085)),.002); nose=smax(nose,-ell(H,(.0175,-.0098,.2015),(.0058,.0018,.0060)),.0015); d=smin(d,nose,.004)
    e,_=ear(H); d=smin(d,e,.012); return d
if __name__=='__main__':
    import time; t=time.time(); h=.002; o=np.array([0,.66,.34]); n=(int(.13/h),int(.36/h),int(.40/h)); X=grid(o,h,n); D=head(X); P,F=sdf2mesh(D,o,h); Pm=P*[-1,1,1]; P=np.concatenate([P,Pm]); F=np.concatenate([F,F[:,::-1]+len(Pm)]); np.savez(S+'work/head.npz',P=P,F=F); print(len(F),'s',round(time.time()-t,1))
    from ortho import *
    sheet([view(P,F,'right',(.36,.74,.66,1.0),2300,step=.02),view(P,F,'front',(-.15,.15,.66,1.0),2300,step=.02)],sys.argv[1],2)
