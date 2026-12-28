# puts the new scrap car into the old-style vehicle pack; all other vehicles' bytes are copied as they are. args: data | tex
import sys; sys.path.insert(0,'/tmp/claude-0/s/501060920150/scratchpad/free/pipe'); import packf as pack, json, zlib, base64, numpy as np, os
S='/tmp/claude-0/s/501060920150/scratchpad/'; W=S+'free/'
def data():
    j=json.load(open(S+'old/data/cars.json')); b=zlib.decompress(base64.b64decode(j['z'])); P=pack.Pack(); d=dict(np.load(W+'out/cars/wreck.npz')); o=sorted((e['o'],k) for k,e in j['m'].items()); end=[x[0] for x in o[1:]]+[len(b)]; done=False
    for (a,k),e in zip(o,end):
        if k.startswith('wreck.'):
            if not done:
                done=True
                for l in range(3): d[f'uv{l}']=np.c_[d[f'uv{l}'][:,0],1-d[f'uv{l}'][:,1]]; d[f'lay{l}']=np.full(len(d[f'pos{l}']),3); v,i=pack.reorder(d,str(l),('pos','nrm','uv','lay')); q=f'wreck.{l}.'; P.q16(q+'p',v['pos']); P.oct(q+'n',v['nrm']); P.q16(q+'u',v['uv']); P.u8(q+'l',v['lay']); P.idx(q+'i',i)
            continue
        m=dict(j['m'][k]); m.pop('o'); P.put(k,b[a:e],**m)
    X={k:v for k,v in j.items() if k not in('m','z')}; X['info']['wreck']={'a':[round(float(x),3) for x in d['pos0'].min(0)],'b':[round(float(x),3) for x in d['pos0'].max(0)],'l':3}; os.makedirs(W+'old/data',exist_ok=True); P.save('cars',X)
def tex():
    import smallf as sf; a=sf.im(W+'out/cars/wreck_a.png'); m=sf.im(W+'out/cars/wreck_n.png'); sf.save(('v_a3','v_n3'),a[...,:3],sf.M(m),72,42)
[globals()[a]() for a in sys.argv[1:]]
