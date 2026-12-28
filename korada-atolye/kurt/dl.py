# fetches picked models from the open archive, one after another, each into its own folder: dl.py uidprefix ...
import sys,json,urllib.request,time,os
S='/tmp/claude-0/s/501060920150/scratchpad/'; P=json.load(open(S+'sf/oja/paths.json')); M=json.load(open(S+'free/sf/meta.json')); t0=time.time()
for a in sys.argv[1:]:
    u=next((k for k in M if k.startswith(a)),None) or next(k for k in P if k.startswith(a)); d=S+'free/src/w/'+u[:8]; os.makedirs(d,exist_ok=True); p=d+'/m.glb'
    if os.path.exists(p): print(a,'have'); continue
    if u not in P: print(a,'not in the archive'); continue
    for t in range(3):
        try:
            b=urllib.request.urlopen(urllib.request.Request('https://huggingface.co/datasets/allenai/objaverse/resolve/main/'+P[u],headers={'User-Agent':'model-search/1.0'}),timeout=60).read()
            if b[:4]!=b'glTF': raise ValueError(b[:120])
            open(p,'wb').write(b); print(a,M.get(u,{}).get('name'),len(b)//1024,'KB',flush=True); break
        except Exception as e: print(a,'again',type(e).__name__,str(e)[:140],flush=True); time.sleep(8)
    if time.time()-t0>95: print('time is up'); break
