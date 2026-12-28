# weathering of the baked vehicles: rust, bleached paint, tarnished chrome, dust from below; writes the sheets <name>_a.png / <name>_n.png
import numpy as np, sys
from PIL import Image
O='/tmp/claude-0/s/501060920150/scratchpad/out/cars/'
def h3(i,j,k,s): v=(i*73856093)^(j*19349663)^(k*83492791)^(s*2654435); v=(v*2654435761)&0xffffffff; v=((v>>15)^v)*2246822519&0xffffffff; return ((v>>13)^v).astype(np.float32)/4294967296.
def vn(p,s):
    f=np.floor(p); i=f.astype(np.int64); f=(p-f).astype(np.float32); f=f*f*(3-2*f); r=0
    for a in(0,1):
        for b in(0,1):
            for c in(0,1): r=r+h3(i[:,0]+a,i[:,1]+b,i[:,2]+c,s)*(f[:,0] if a else 1-f[:,0])*(f[:,1] if b else 1-f[:,1])*(f[:,2] if c else 1-f[:,2])
    return r
def fbm(p,s,o=3): r=0;w=.5;t=0
def fbm(p,s,o=3):
    r=0;w=.5;t=0
    for k in range(o): r=r+w*vn(p*2**k+k*17.3,s+k); t+=w; w*=.55
    return r/t
def ss(a,b,x): x=np.clip((x-a)/(b-a),0,1); return x*x*(3-2*x)
def up(a,v): # to twice the size without bleeding over island borders
    if a.shape[0]==2048: return a.astype(np.float32)
    if a.shape[0]!=v.shape[0]: raise SystemExit(str(a.shape))
    q=lambda x: np.asarray(Image.fromarray(x.astype(np.float32),'F').resize((2048,2048),Image.BILINEAR)); w=np.maximum(q(v),1e-4); return np.dstack([q(a[...,c]*v)/w for c in range(a.shape[2])]) if a.ndim==3 else q(a*v)/w
lin=lambda c: np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4); srgb=lambda c: np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-9)**(1/2.4)-.055)
C={ # rust, fading, dust, chrome dulling, unevenness
 'kamyon':(.52,.55,.55,.85,.25),'pikap':(.30,.30,.45,.6,.15),'asker':(.36,.25,.55,.7,.2),'old':(.62,.0,.35,.5,.75),'rusty':(.12,.05,.35,.4,.1),'burnt':(.0,.0,.22,.0,.1),'wreck':(.15,.0,.3,.5,.25),'ambulans':(.12,.0,.3,.3,.1)}
for s0,n in enumerate(C):
    if len(sys.argv)>1 and n not in sys.argv[1:]: continue
    m=np.load(O+n+'_maps.npz'); ru,fa,du,ch,un=C[n]; v=(m['pos'][...,2]>-1).astype(np.float32); pos=up(m['pos'],v); wn=up(m['wn'],v); ao=up(m['ao'],v); ro=up(m['ro'],v); me=up(m['me'],v); c=lin(np.clip(m['col'],0,1)).reshape(-1,3); P=pos.reshape(-1,3).astype(np.float64); A=ao.ravel(); R=ro.ravel().copy(); M=me.ravel().copy(); N=wn.reshape(-1,3); z=P[:,2]; lum=c@np.array([.3,.59,.11]); mx=c.max(1); mn=c.min(1); sat=(mx-mn)/np.maximum(mx,1e-4)
    big=fbm(P*1.3+s0*9,11+s0,3); mid=fbm(P*5.1,41+s0,3); fine=fbm(P*23.,71+s0,3); grit=fbm(P*90.,91+s0,2)
    rub=(mx<.055)&(sat<.35); wood=(sat>.2)&(sat<.72)&(c[:,0]>c[:,2]*1.35)&(c[:,1]>c[:,2]*1.12)&(c[:,0]>.05)&(R>.55)&(M<.2)
    # bleached paint
    g=lum[:,None]; f=(fa*(.55+.6*ss(.35,.65,big)))[:,None]*(~rub)[:,None]; c=c*(1-f)+(g*.55+c*.45+.055)*f*(.8+.45*mid[:,None]); c*=(1+un*(fine-.5)*1.5+un*(big-.5)*1.2)[:,None]
    if n=='kamyon': w=wood[:,None]*.62; c=c*(1-w)+w*(lum[:,None]*np.array([1.05,.98,.88])*1.25*(.6+.8*vn(P*np.array([38.,4.,38.]),5)[:,None]))
    # chrome and bright metal go dull
    b=(np.clip((lum-.35)/.3,0,1)*(sat<.25)*ch*(M>.25))[:,None]; c=c*(1-b)+b*np.array([.20,.175,.15])*(.5+1.*mid[:,None]); R=np.maximum(R,b[:,0]*.62); M*=1-.5*b[:,0]
    # rust: patches, along seams and low down
    q=big*.46+mid*.34+fine*.2+(1-A)*.12+.07*ss(1.2,.2,z)+.045*np.clip(N[:,2],0,1); t0=.70-.34*ru; k=ss(t0,t0+.05+.05*(1-ru),q)*(ru>0)*np.where(rub,.12,1)*np.where(wood,.0,1)*(lum>.004); rc=np.array([.215,.082,.030])*(.45+1.15*fine[:,None])*(.65+.7*grit[:,None]); rc=rc+ss(.52,.75,mid)[:,None]*np.array([.12,.055,.018]); rc=rc*(1-.55*ss(.55,.8,big)[:,None]*(grit[:,None]<.5)); halo=ss(t0-.07,t0,q)*(ru>0)*(~rub)*(~wood); c=c*(1-.30*halo[:,None]*np.array([.4,.8,1.])); c=c*(1-k[:,None])+rc*k[:,None]; R=R*(1-k)+.92*k; M*=1-k
    # dust and dried mud
    d=du*(ss(1.0,.12,z)*.75+.42*np.clip(N[:,2],0,1)**2)*(.35+1.0*ss(.3,.7,mid))*(N[:,2]>-.5); d=np.clip(d,0,.85)[:,None]; c=c*(1-d)+d*np.array([.150,.118,.080])*(.55+.9*fine[:,None]); R=R*(1-d[:,0])+.95*d[:,0]; M*=1-d[:,0]
    a=np.clip(srgb(np.clip(c,0,1)),0,1).reshape(2048,2048,3)*(1-.65+.65*np.clip(ao,0,1))[...,None]; Image.fromarray((a*255+.5).astype(np.uint8)).save(O+n+'_a.png')
    half=lambda x: np.asarray(Image.fromarray(x.reshape(2048,2048).astype(np.float32),'F').resize((1024,1024),Image.BOX)); nm=m['nm'] if m['nm'].shape[0]==1024 else m['nm'].reshape(1024,2,1024,2,3).mean((1,3)); nz=nm[...,2]; nm=nm[...,:2]*2-1; L=np.linalg.norm(nm,axis=2,keepdims=True); nm=nm*np.minimum(1,.72/np.maximum(L,1e-4)); nm[nz<.5]=0; rh=np.clip(half(R),.28,1); mh=np.clip(half(M),0,1); Image.fromarray((np.dstack([nm*.5+.5,rh,1-.5*mh])*255+.5).astype(np.uint8)).save(O+n+'_n.png'); print(n,'rust',round(float((k>.5)[(v>0).repeat(2,0).repeat(2,1).ravel()].mean()),2),flush=True)
