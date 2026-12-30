import sys,json,numpy as np
sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/grip'); import close as c
def quat(m):
    t=np.trace(m)
    if t>0: s=.5/np.sqrt(t+1); return [(m[2,1]-m[1,2])*s,(m[0,2]-m[2,0])*s,(m[1,0]-m[0,1])*s,.25/s]
    i=int(np.argmax(np.diag(m))); j=(i+1)%3; k=(i+2)%3; s=2*np.sqrt(1+m[i,i]-m[j,j]-m[k,k]); q=[0,0,0,0]; q[i]=.25*s; q[3]=(m[k,j]-m[j,k])/s; q[j]=(m[j,i]+m[i,j])/s; q[k]=(m[k,i]+m[i,k])/s; return q
if __name__=='__main__':
    TILT=float(sys.argv[1]) if len(sys.argv)>1 else 0; out=[]
    for r in (.008,.011,.014,.017,.020,.024,.029):
        o=c.grab(r,tilt=TILT); out.append({'r':r,'p':[round(float(v),4) for v in o['c']-c.H],'q':[round(float(v),4) for v in quat(o['R'])],'f':[[round(float(v),4) for v in q] for q in o['q'][4:]]})
    json.dump(out,open(sys.argv[2] if len(sys.argv)>2 else '/tmp/claude-0/s/501060920150/scratchpad/grip/grips.json','w'),separators=(',',':'))
