# packs the travellers: data/folk.json (meshes and their own joints, no clips) and tex/g_*
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/pipe'); from pack import *
def qs(P,k,a,step):  # whole steps instead of the full 16 bit range: far smaller
    a=np.asarray(a,np.float64); lo=np.floor(a.min(0)/step)*step; q=np.round((a-lo)/step).astype(np.int64); assert q.max()<65536; d=np.diff(q,axis=0,prepend=0)&0xffff; d=np.where(d>32767,d-65536,d); P.put(k,b''.join(planes(zz(d[:,c])&0xffff) for c in range(a.shape[1])),t='q',n=len(a),c=a.shape[1],lo=[round(float(x),6) for x in lo],sc=[step]*a.shape[1])
def put3(P,n,d):
    for l in range(3):
        v,i=reorder(d,str(l),K); k=f'{n}.{l}.'; w=np.round(v['jw']/255*42).astype(int)*6; w[:,0]+=255-w.sum(1); w=np.clip(w,0,255); j=np.where(w>0,v['ji'],0); qs(P,k+'p',v['pos'],2.5e-4); P.oct(k+'n',v['nrm']); P.idx(k+'i',i); P.u8(k+'j',j); P.u8(k+'w',w); qs(P,k+'u',v['uv'],1/4096); P.u8(k+'l',v['lay']); c=np.zeros((len(w),4),np.uint8); c[:,0]=(v['col'][:,0]//5)*5; P.u8(k+'c',c)
P=Pack(); K=('pos','nrm','uv','lay','ji','jw','col'); rigs={}; tot=0
for k in 'abc':
    n='gezgin_'+k; d=dict(np.load(O+f'char/{n}.npz'))
    put3(P,n,d); rigs[n]={'names':[str(x) for x in d['names']],'par':[int(x) for x in d['par']],'J':[[round(float(q),4) for q in r] for r in d['J']]}
P.save('folk',{'rigs':rigs,'clips':{}}); tot+=os.path.getsize(G+'data/folk.json')
NS=(768,1024,768)
for l in range(3):
    a=Image.open(O+f'char/g{l}_a.png'); n=Image.open(O+f'char/g{l}_n.png'); f=G+f'tex/g_a{l}.webp'; h=G+f'tex/g_n{l}.webp'; (a if l==2 else a.convert('RGB')).save(f,quality=84,method=5,**({'alpha_quality':70,'exact':True} if l==2 else {})); n=n if NS[l]==1024 else n.resize((NS[l],)*2,Image.LANCZOS); n.save(h,quality=80,method=5,alpha_quality=40,exact=True); print(l,os.path.getsize(f),os.path.getsize(h)); tot+=os.path.getsize(f)+os.path.getsize(h)
print('total',tot)
