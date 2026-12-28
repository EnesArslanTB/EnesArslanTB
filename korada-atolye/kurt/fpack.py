# puts the new wolf into the old-style animal pack; every other animal's bytes are copied as they are. args: data | tex
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/free/pipe'); import packf as pack, json, zlib, base64, numpy as np, os
S='/tmp/claude-0/s/501060920150/scratchpad/'; W=S+'free/'
def data():
    j=json.load(open(S+'old/data/beasts.json')); b=zlib.decompress(base64.b64decode(j['z'])); P=pack.Pack(); d=dict(np.load(W+'out/char/wolf.npz')); pack.rigput(P,'wolf',d,('pos','nrm','col','ji','jw','uv','lay'),3); g={'names':[str(x) for x in d['names']],'par':[int(x) for x in d['par']],'J':[[round(float(c),5) for c in v] for v in d['J']]}; cl=pack.clipput(P,'wolf',d); from gait import GAITS
    for c,(f) in(('walk',1.6),('trot',1.8),('run',1.8),('sneak',1.6)): print(c,'speed by feet',cl[c][2],'true',GAITS[c]['V']); cl[c][2]=round(GAITS[c]['V']/f,3)
    o=sorted((e['o'],k) for k,e in j['m'].items()); end=[x[0] for x in o[1:]]+[len(b)]
    for (a,k),e in zip(o,end):
        if k.startswith(('wolf.','wolf@')): continue
        m=dict(j['m'][k]); m.pop('o'); P.put(k,b[a:e],**m)
    X={k:v for k,v in j.items() if k not in('m','z')}; X['rigs']={**X['rigs'],'wolf':g}; X['clips']={**X['clips'],'wolf':cl}; os.makedirs(W+'old/data',exist_ok=True); P.save('beasts',X)
def tex():
    import smallf as sf; from PIL import Image; one=np.ones((1024,1024)); c=np.load(W+'work/coat.npz'); t=np.load(W+'work/tuft.npz'); a=np.load(W+'work/atlas.npz'); z=np.zeros((1024,1024)); T=[(np.dstack([c['a'],one]),np.dstack([c['n'],c['r'],z])),(np.dstack([t['a'],t['al']]),np.dstack([t['n'],t['r'],z])),(np.dstack([a['a'],one]),np.dstack([a['n'],a['r'],z]))]
    A=sf.cur('b_a'); N=sf.cur('b_n','RGB'); r=[np.asarray(Image.open(S+f'out/char/bear0_{k}.png').convert('RGBA').resize((1024,1024),Image.LANCZOS)).astype(np.float32)/255 for k in 'an']; q=(A[1024:2048,1024:],N[1024:2048,1024:]); r=r if sf.same(r,q,'bear0') else q; T.append((r[0],np.dstack([r[1][...,:3],z]))); sf.sheet('b',[(lambda t=t: t) for t in T],1024,int(os.environ.get('QA','80')),int(os.environ.get('QN','46')),40)
[globals()[a]() for a in sys.argv[1:]]
