# MakeHuman (CC0) base mesh, clothes fitting, rig joints and weights in numpy
import numpy as np, json, gzip, os
from scipy.spatial.transform import Rotation as Rot
S='/tmp/claude-0/s/501060920150/scratchpad/'; D=S+'src/mpfb2/src/mpfb/data/'; MH=S+'src/mh/'
def obj(p):
    v=[];vt=[];f=[];g='';fg=[]
    for l in open(p,errors='ignore'):
        a=l.split()
        if not a: continue
        if a[0]=='v': v.append([float(x) for x in a[1:4]])
        elif a[0]=='vt': vt.append([float(x) for x in a[1:3]])
        elif a[0] in('g','o'): g=a[1] if len(a)>1 else ''
        elif a[0]=='f': f.append([[int(q)-1 if q else -1 for q in (x.split('/')+['',''])[:2]] for x in a[1:]]); fg.append(g)
    return np.array(v),np.array(vt),f,fg
def target(v,name,w):
    for l in gzip.open(D+'targets/'+name+'.target.gz','rt'):
        a=l.split()
        if len(a)==4 and a[0][0]!='#': v[int(a[0])]+=w*np.array([float(x) for x in a[1:]])
class Human:
    def __init__(s,targets,scale=.1):
        s.v,s.vt,s.f,s.fg=obj(D+'3dobjs/base.obj'); s.raw=s.v.copy()
        for n,w in targets: target(s.v,n,w)
        s.groups={}
        for f,g in zip(s.f,s.fg): s.groups.setdefault(g,set()).update(i for i,_ in f)
        r=json.load(open(D+'rigs/standard/rig.game_engine.json')); b=r.get('bones',r); s.names=[]; 
        def add(n):
            if n in s.names: return
            p=b[n]['parent']; 
            if p: add(p)
            s.names.append(n)
        for n in b: add(n)
        def pt(e):
            if e['strategy']=='CUBE': return s.v[sorted(s.groups[e['cube_name']])].mean(0)
            if 'vertex_indices' in e: return s.v[e['vertex_indices']].mean(0)
            return s.v[e['vertex_index']]
        s.par=[s.names.index(b[n]['parent']) if b[n]['parent'] else -1 for n in s.names]; s.J=np.array([pt(b[n]['head']) for n in s.names]); s.T=np.array([pt(b[n]['tail']) for n in s.names])
        w=json.load(open(D+'rigs/standard/weights.game_engine.json'))['weights']; s.W=np.zeros((len(s.v),len(s.names)))
        for n,l in w.items():
            if n in s.names:
                for i,q in l: s.W[i,s.names.index(n)]=q
        s.W/=np.maximum(s.W.sum(1,keepdims=True),1e-9)
        # metres, feet on the ground
        y0=s.v[sorted(s.groups['body'])][:,1].min(); s.off=np.array([0,-y0,0]); s.k=scale
        s.J=(s.J+s.off)*scale; s.T=(s.T+s.off)*scale; s.P=(s.v+s.off)*scale
    def body(s,pred=None,groups=('body',)):
        F=[f for f,g in zip(s.f,s.fg) if g in groups and (pred is None or all(pred[i] for i,_ in f))]
        return s.P,s.vt,F,s.W
    def cloth(s,name):
        p=MH+f'clothes/{name}/{name}'; cv,cvt,cf,_=obj(p+'.obj'); sc={}; refs=[]; on=False; dele=[]
        for l in open(p+'.mhclo'):
            a=l.split()
            if not a or a[0][0]=='#': continue
            if a[0] in('x_scale','y_scale','z_scale'): sc[a[0][0]]=(int(a[1]),int(a[2]),float(a[3]))
            elif a[0]=='verts': on=True
            elif a[0]=='delete_verts': on=False; dele=['d']
            elif on and (a[0].lstrip('-').replace('.','').isdigit()): refs.append([float(x) for x in a])
            elif dele and a[0][0].isdigit(): dele+=a
        ax={'x':0,'y':1,'z':2}; S3=np.array([abs(s.v[sc[k][0]][ax[k]]-s.v[sc[k][1]][ax[k]])/sc[k][2] for k in 'xyz'])
        P=np.zeros((len(refs),3)); W=np.zeros((len(refs),len(s.names)))
        for i,r in enumerate(refs):
            if len(r)<9: j=int(r[0]); P[i]=s.v[j]; W[i]=s.W[j]
            else:
                j=[int(x) for x in r[:3]]; b=np.array(r[3:6]); P[i]=b@s.v[j]+np.array(r[6:9])*S3; W[i]=np.clip(b,0,None)@s.W[j]
        W/=np.maximum(W.sum(1,keepdims=True),1e-9); hide=np.zeros(len(s.v),bool); i=1
        while i<len(dele):
            a=int(dele[i]); 
            if i+2<len(dele) and dele[i+1]=='-': hide[a:int(dele[i+2])+1]=True; i+=3
            else: hide[a]=True; i+=1
        return (P+s.off)*s.k,cvt,cf,W,hide
MALE=[('macrodetails/universal-male-young-averagemuscle-averageweight',1.),('macrodetails/caucasian-male-young',1.),('macrodetails/height/male-young-averagemuscle-averageweight-maxheight',.25)]
if __name__=='__main__':
    h=Human(MALE); print(len(h.names),'height',h.P[sorted(h.groups['body'])].max(0),[ (n,np.round(j,2).tolist()) for n,j in zip(h.names,h.J) if n in('pelvis','head','upperarm_l','hand_l','middle_01_l','thigh_l','foot_l','calf_l')])
    for c in ('male_casualsuit05','male_worksuit01','male_casualsuit01','shoes02','shoes04'): P,vt,F,W,hd=h.cloth(c); print(c,len(P),len(F),P.min(0).round(2),P.max(0).round(2),hd.sum())
